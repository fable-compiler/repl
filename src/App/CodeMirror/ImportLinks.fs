module REPL.CodeMirror.ImportLinks

open Fable.Core
open Fable.Core.JsInterop
open Fable.Ripple
open Glutinum
open Glutinum.Web
open type Glutinum.Web.Exports
open REPL.State

open REPL.CodeMirror.Interop

let private editorView: obj = import "EditorView" "@codemirror/view"

let private stateEffect: obj = import "StateEffect" "@codemirror/state"

let private syntaxTree: CodemirrorState.EditorState -> obj =
    import "syntaxTree" "@codemirror/language"

let private scrollTo (view: CodemirrorView.EditorView) (offset: int) =
    view?dispatch
        {|
            selection = {| anchor = offset |}
            effects =
                editorView?scrollIntoView (
                    offset,
                    {|
                        y = "start"
                        yMargin = 24
                    |}
                )
        |}
    |> ignore

let private revealName (view: CodemirrorView.EditorView) (name: string) =
    ImportedFiles.declarationOf name (view.state.doc.toString ())
    |> Option.iter (scrollTo view)

let private importsIn
    (importer: string option)
    (state: CodemirrorState.EditorState)
    =
    if Settings.target.Value.RunsInBrowser then
        ImportedFiles.parse importer (state.doc.toString ())
    else
        []

let private linkMark =
    CodemirrorView.Decoration.mark (
        CodemirrorView.MarkDecorationSpec.Create(``class`` = c.``cm-import-link``)
    )

let private marks importer (state: CodemirrorState.EditorState) =
    let mark (from: int) (until: int) =
        linkMark.range (float from, float until) |> asRange

    importsIn importer state
    |> List.collect (fun found ->
        mark found.From found.Until
        :: (found.Names |> List.map (fun name -> mark name.From name.Until))
    )
    |> decorationSet

type private Definition =
    | Imported of url: string * name: string
    | Here of offset: int

type private Usage =
    {
        From: int
        Until: int
        Definition: Definition
    }

let private variableAt (view: CodemirrorView.EditorView) (x: float, y: float) =
    // posAtCoords answers for the empty space after a line too.
    let covers (from: int) (until: int) =
        let start = view?coordsAtPos (from, 1)
        let stop = view?coordsAtPos (until, -1)

        not (isNullOrUndefined start)
        && not (isNullOrUndefined stop)
        && x >= start?left
        && x <= stop?right
        && y >= start?top
        && y <= stop?bottom

    view.posAtCoords (Coords.Create(x = x, y = y))
    |> Option.bind (fun offset ->
        let tree = syntaxTree view.state

        [
            1
            -1
        ]
        |> List.tryPick (fun side ->
            let node = tree?resolveInner (offset, side)
            let from: int = node?from
            let until: int = node?``to``

            if node?name = "VariableName" && covers from until then
                Some(from, until)
            else
                None
        )
    )

let private usageAt importer (view: CodemirrorView.EditorView) point =
    variableAt view point
    |> Option.bind (fun (from, until) ->
        let name = view.state.doc.sliceString (float from, float until)

        importsIn importer view.state
        |> List.tryPick (fun found ->
            found.Names
            |> List.tryFind (fun imported -> imported.Local = name)
            |> Option.map (fun imported -> Imported(found.Url, imported.Name))
        )
        |> Option.orElseWith (fun () ->
            view.state.doc.toString ()
            |> ImportedFiles.declarationOf name
            |> Option.map Here
        )
        |> Option.map (fun definition ->
            {
                From = from
                Until = until
                Definition = definition
            }
        )
    )

let private followLink importer (view: CodemirrorView.EditorView) (offset: int) =
    let within from until = from <= offset && offset <= until

    importsIn importer view.state
    |> List.tryPick (fun found ->
        if within found.From found.Until then
            Some(found.Url, None)
        else
            found.Names
            |> List.tryFind (fun name -> within name.From name.Until)
            |> Option.map (fun name -> found.Url, Some name.Name)
    )
    |> Option.iter (fun (url, name) -> ImportedFiles.openFile url name)

let private onClick importer (event: MouseEvent) (view: CodemirrorView.EditorView) =
    let isLink =
        not (isNull (event.target?closest ("." + c.``cm-import-link``)))

    if isLink && view.state.selection.main.empty then
        view.posAtCoords (Coords.Create(x = event.clientX, y = event.clientY))
        |> Option.iter (fun offset -> followLink importer view (int offset))
    elif Platform.isMod event then
        usageAt importer view (event.clientX, event.clientY)
        |> Option.iter (fun usage ->
            match usage.Definition with
            | Imported(url, name) -> ImportedFiles.openFile url (Some name)
            | Here offset -> scrollTo view offset
        )

let private setUnderline: obj = stateEffect?define ()

let private underlineMark =
    CodemirrorView.Decoration.mark (
        CodemirrorView.MarkDecorationSpec.Create(
            ``class`` = c.``cm-definition-link``
        )
    )

let private underline: CodemirrorState.Extension =
    let field =
        CodemirrorState.StateField.define (
            CodemirrorState.StateFieldSpec.Create(
                create = (fun _ -> CodemirrorView.Decoration.none),
                update =
                    FieldUpdate<_>(fun current transaction ->
                        let effects: obj[] = transaction?effects

                        match
                            effects
                            |> Array.tryFind (fun effect -> effect?is (setUnderline))
                        with
                        | Some effect ->
                            let range: (int * int) option = effect?value

                            match range with
                            | Some(from, until) ->
                                decorationSet
                                    [
                                        underlineMark.range (
                                            float from,
                                            float until
                                        )
                                        |> asRange
                                    ]
                            | None -> CodemirrorView.Decoration.none
                        | None when transaction.docChanged ->
                            CodemirrorView.Decoration.none
                        | None -> current
                    ),
                provide =
                    fun field -> CodemirrorView.EditorView.decorations.from field
            )
        )

    field.extension

let underlineOnMod (importer: string option) (view: CodemirrorView.EditorView) =
    let mutable pointer: (float * float) option = None
    let mutable shown: (int * int) option = None

    let update (isMod: bool) =
        let wanted =
            if isMod then
                pointer
                |> Option.bind (usageAt importer view)
                |> Option.map (fun usage -> usage.From, usage.Until)
            else
                None

        if wanted <> shown then
            shown <- wanted
            view?dispatch {| effects = setUnderline?``of`` (wanted) |} |> ignore

    // Keys reach the window only: the pane is not focused by hovering it.
    let controller: obj = emitJsExpr () "new AbortController()"

    let listen (target: obj) (name: string) (handler: obj -> unit) =
        target?addEventListener (name, handler, {| signal = controller?signal |})
        |> ignore

    listen view.dom "mousemove" (fun event ->
        pointer <- Some(event?clientX, event?clientY)
        update (Platform.isMod (unbox<MouseEvent> event))
    )

    listen view.dom "mouseleave" (fun _ ->
        pointer <- None
        update false
    )

    let onKey event =
        update (Platform.isMod (unbox<KeyboardEvent> event))

    listen window "keydown" onKey
    listen window "keyup" onKey
    listen window "blur" (fun _ -> update false)

    Signal.onCleanup (fun () -> controller?abort () |> ignore)

/// `importer` is the URL of the file shown, or None for the generated code.
let links (importer: string option) : CodemirrorState.Extension list =
    let field =
        CodemirrorState.StateField.define (
            CodemirrorState.StateFieldSpec.Create(
                create = marks importer,
                update =
                    FieldUpdate<_>(fun current transaction ->
                        if transaction.docChanged then
                            marks importer transaction.state
                        else
                            current
                    ),
                provide =
                    fun field -> CodemirrorView.EditorView.decorations.from field
            )
        )

    let clicks: CodemirrorState.Extension =
        editorView?domEventHandlers (
            createObj
                [
                    "click"
                    ==> System.Func<_, _, _>(fun event view ->
                        onClick importer event view
                    )
                ]
        )

    [
        field.extension
        underline
        clicks
    ]

let followReveal (url: string) (view: CodemirrorView.EditorView) =
    Signal.autorun (fun () ->
        match ImportedFiles.reveal.Value with
        | Some reveal when reveal.Url = url -> revealName view reveal.Name
        | _ -> ()
    )
