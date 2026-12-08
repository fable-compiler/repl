module REPL.CodeMirror.ImportLinks

open Fable.Core
open Fable.Core.JsInterop
open Fable.Ripple
open Glutinum
open Glutinum.Web
open REPL.State

open REPL.CodeMirror.Interop

let private editorView: obj = import "EditorView" "@codemirror/view"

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

            if
                node?name = "VariableName"
                && ModHover.covers view (x, y) (from, until)
            then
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

let underlineOnMod (importer: string option) =
    ModHover.follow
        (fun view point ->
            usageAt importer view point
            |> Option.map (fun usage -> usage.From, usage.Until)
        )
        (fun _ _ -> Promise.lift true)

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
        ModHover.underline
        clicks
    ]

let followReveal (url: string) (view: CodemirrorView.EditorView) =
    Signal.autorun (fun () ->
        match ImportedFiles.reveal.Value with
        | Some reveal when reveal.Url = url -> revealName view reveal.Name
        | _ -> ()
    )
