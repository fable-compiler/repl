module REPL.CodeMirror.Navigation

open Fable.Core
open Fable.Core.JsInterop
open Glutinum
open Glutinum.Web
open type Glutinum.Web.Exports

open type CodemirrorCommands.Exports

open REPL.CodeMirror.Interop

module Protocol = REPL.Worker.Protocol

let private target (view: CodemirrorView.EditorView) =
    CodemirrorState.StateCommand.target.Create(
        state = view.state,
        dispatch = view.dispatch
    )

let private indentOrFill (indentSize: unit -> int) =
    fun (view: CodemirrorView.EditorView) ->
        let state = view.state
        let cursor = state.selection.main

        if CodemirrorAutocomplete.Exports.acceptCompletion view then
            true
        elif not cursor.empty then
            indentMore (target view)
        else
            let line = state.doc.lineAt cursor.head

            let column = int (cursor.head - line.from)

            let size = indentSize ()

            view.dispatch (
                state.replaceSelection (
                    String.replicate (size - column % size) " "
                )
            )

            true

let private tabKeymap (indentSize: unit -> int) =
    CodemirrorView.KeyBinding.Create(
        key = "Tab",
        run = indentOrFill indentSize,
        shift = fun view -> indentLess (target view)
    )

let private positionOfCursor (view: CodemirrorView.EditorView) =
    positionOf view.state (int view.state.selection.main.head)

let renameSymbol (view: CodemirrorView.EditorView) =
    let line, column, lineText = positionOfCursor view

    REPL.State.Compiler.uses line column lineText
    |> Promise.iter (fun found ->
        let occurrences = found |> Option.defaultValue [||]

        if not (Array.isEmpty occurrences) then
            let cursor = int view.state.selection.main.head

            let ranges =
                occurrences
                |> Array.map (fun occurrence ->
                    toRange
                        view.state
                        (occurrence.Line, occurrence.StartColumn)
                        (occurrence.Line, occurrence.EndColumn)
                    |> selectionRange
                )

            let main =
                ranges
                |> Array.tryFindIndex (fun range ->
                    cursor >= int range.from && cursor <= int range.``to``
                )
                |> Option.defaultValue 0

            selectRanges view main ranges
    )
    |> ignore

    true

/// A symbol from a referenced assembly names a file the editor does not hold.
let goToDefinition (view: CodemirrorView.EditorView) =
    let line, column, lineText = positionOfCursor view

    REPL.State.Compiler.declaration line column lineText
    |> Promise.iter (fun found ->
        match found with
        | Protocol.DeclaredAt location when
            location.FileName = Protocol.fileName
            ->
            let range =
                toRange
                    view.state
                    (location.StartLine, location.StartColumn)
                    (location.EndLine, location.EndColumn)

            selectRanges view 0 [ selectionRange range ]

            view.focus ()
        | _ -> ()
    )
    |> ignore

    true

/// Printf format specifiers are classified too, but are not symbols.
let private onSymbol (state: CodemirrorState.EditorState) =
    let head = state.selection.main.head
    let mutable found = false

    let marks = state.field REPL.CodeMirror.Decorations.semanticField

    marks.between (
        head,
        head,
        fun _ _ mark ->
            if mark.spec?``class`` <> c.``cm-semantic-constant`` then
                found <- true

            U2.Case1()
    )

    found

/// A key event is handled or left to the browser synchronously, before the checker could answer.
let private renameAtSymbol (view: CodemirrorView.EditorView) =
    onSymbol view.state && renameSymbol view

let keymap (indentSize: unit -> int) =
    // ReadonlyArray is an interface with no constructor; a JS array satisfies it.
    CodemirrorView.Exports.keymap.``of`` (
        unbox
            [|
                tabKeymap indentSize
                CodemirrorView.KeyBinding.Create(
                    key = "F2",
                    run = renameAtSymbol
                )
                CodemirrorView.KeyBinding.Create(
                    key = "Mod-r",
                    run = renameAtSymbol
                )
                if Platform.isMac then
                    CodemirrorView.KeyBinding.Create(
                        key = "Ctrl-r",
                        run = renameAtSymbol
                    )
                CodemirrorView.KeyBinding.Create(
                    key = "F12",
                    run = goToDefinition,
                    preventDefault = true
                )
                // Chrome keeps F12 for its developer tools.
                CodemirrorView.KeyBinding.Create(
                    key = "Mod-F12",
                    run = goToDefinition,
                    preventDefault = true
                )
            |]
    )

let goToDefinitionOnModClick: CodemirrorState.Extension =
    CodemirrorView.EditorView.domEventHandlers (
        CodemirrorView.EditorView.domEventHandlers__.handlers.Create(
            mousedown =
                OnMouseDown(fun event view ->
                    if Platform.isMod event then
                        // The click has to land and move the cursor first.
                        window.setTimeout (
                            (fun () -> goToDefinition view |> ignore),
                            0
                        )
                        |> ignore

                    U2.Case1 false
                )
        )
    )
