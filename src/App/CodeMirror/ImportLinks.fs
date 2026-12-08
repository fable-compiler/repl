module REPL.CodeMirror.ImportLinks

open System.Text.RegularExpressions
open Fable.Core
open Fable.Core.JsInterop
open Fable.Ripple
open Glutinum
open Glutinum.Web
open REPL.State

open REPL.CodeMirror.Interop

let private identifier = Regex @"[\w$]+"

let private editorView: obj = import "EditorView" "@codemirror/view"

let private revealName (view: CodemirrorView.EditorView) (name: string) =
    ImportedFiles.declarationOf name (view.state.doc.toString ())
    |> Option.iter (fun offset ->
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
    )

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

let private identifierAt (state: CodemirrorState.EditorState) (offset: int) =
    let _, column, text = positionOf state offset

    identifier.Matches text
    |> Seq.tryFind (fun found ->
        found.Index <= column && column <= found.Index + found.Length
    )
    |> Option.map _.Value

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

let private goToDefinition
    importer
    (view: CodemirrorView.EditorView)
    (offset: int)
    =
    identifierAt view.state offset
    |> Option.iter (fun word ->
        importsIn importer view.state
        |> List.tryPick (fun found ->
            found.Names
            |> List.tryFind (fun name -> name.Local = word)
            |> Option.map (fun name -> found.Url, name.Name)
        )
        |> function
            | Some(url, name) -> ImportedFiles.openFile url (Some name)
            | None -> revealName view word
    )

let private onClick importer (event: MouseEvent) (view: CodemirrorView.EditorView) =
    let isLink =
        not (isNull (event.target?closest ("." + c.``cm-import-link``)))

    let at =
        view.posAtCoords (Coords.Create(x = event.clientX, y = event.clientY))

    match at with
    | Some offset when isLink && view.state.selection.main.empty ->
        followLink importer view (int offset)
    | Some offset when Platform.isMod event ->
        goToDefinition importer view (int offset)
    | _ -> ()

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
        clicks
    ]

let followReveal (url: string) (view: CodemirrorView.EditorView) =
    Signal.autorun (fun () ->
        match ImportedFiles.reveal.Value with
        | Some reveal when reveal.Url = url -> revealName view reveal.Name
        | _ -> ()
    )
