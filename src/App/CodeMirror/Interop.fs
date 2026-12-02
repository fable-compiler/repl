module REPL.CodeMirror.Interop

open Fable.Core
open Fable.Ripple
open Glutinum
open Glutinum.Web

// These bindings name a nested type after the property holding it, which leaves it reachable only through an abbreviation.
type FieldUpdate<'T> = CodemirrorState.StateFieldSpec.update<'T>

type OnMouseDown =
    CodemirrorView.EditorView.domEventHandlers__.handlers.mousedown

type OnContextMenu =
    CodemirrorView.EditorView.domEventHandlers__.handlers.contextmenu

type Coords = CodemirrorView.EditorView.posAtCoords.coords

/// Lines are 1-based and columns 0-based, as the checker takes and reports them.
let positionOf (state: CodemirrorState.EditorState) (offset: int) =
    let line = state.doc.lineAt offset

    int line.number, offset - int line.from, line.text

let offsetOf (state: CodemirrorState.EditorState) (line: int) (column: int) =
    let line = state.doc.line (float (max 1 (min line (int state.doc.lines))))

    min (int line.from + column) (int state.doc.length)

let toRange
    (state: CodemirrorState.EditorState)
    (startLine: int, startColumn: int)
    (endLine: int, endColumn: int)
    =
    offsetOf state startLine startColumn, offsetOf state endLine endColumn

let selectionRange (from: int, until: int) =
    CodemirrorState.EditorSelection.range (float from, float until)

let asRange (range: obj) =
    unbox<CodemirrorState.Range<CodemirrorView.Decoration>> range

let decorationSet
    (ranges: CodemirrorState.Range<CodemirrorView.Decoration> seq)
    =
    CodemirrorView.Decoration.set (ResizeArray ranges, true)

let selectRanges
    (view: CodemirrorView.EditorView)
    (main: int)
    (ranges: CodemirrorState.SelectionRange seq)
    =
    view.dispatch (
        CodemirrorState.TransactionSpec.Create(
            selection =
                CodemirrorState.EditorSelection.create (
                    ResizeArray ranges,
                    float main
                ),
            scrollIntoView = true
        )
    )

let moveCursor (view: CodemirrorView.EditorView) (offset: float) =
    view.dispatch (
        CodemirrorState.TransactionSpec.Create(
            selection =
                U2.Case1(
                    CodemirrorState.EditorSelection.create (
                        ResizeArray
                            [ CodemirrorState.EditorSelection.cursor offset ],
                        0.
                    )
                )
        )
    )

let setDoc (view: CodemirrorView.EditorView) (text: string) =
    let change =
        CodemirrorState.ChangeSpec.Cases.Case1.Create(
            from = 0.,
            insert = text,
            ``to`` = view.state.doc.length
        )

    view.dispatch (
        CodemirrorState.TransactionSpec.Create(
            changes = CodemirrorState.ChangeSpec.Case1 change
        )
    )

let mount
    (el: HTMLElement)
    (doc: string)
    (extensions: CodemirrorState.Extension list)
    =
    CodemirrorView.Exports.EditorView(
        CodemirrorView.EditorViewConfig.Create(
            doc = U2.Case1 doc,
            extensions =
                CodemirrorState.Extension.ExtensionArray(ResizeArray extensions),
            parent = U2.Case1(el :> Element)
        )
    )

let follow (view: CodemirrorView.EditorView) (text: Signal<string>) =
    Signal.autorun (fun () ->
        let next = text.Value

        if next <> view.state.doc.toString () then
            setDoc view next
    )

let syncTo (target: Var<string>) =
    CodemirrorView.EditorView.updateListener.``of`` (fun update ->
        if update.docChanged then
            target.Set(update.state.doc.toString ())
    )

type Followed =
    {
        Extension: CodemirrorState.Extension
        Follow: CodemirrorView.EditorView -> unit
    }

/// CodeMirror reads its configuration once, when the state is built.
let followCompartment
    (signal: Signal<'T>)
    (toExtensions: 'T -> CodemirrorState.Extension list)
    =
    let compartment = CodemirrorState.Exports.Compartment()

    {
        Extension =
            compartment.``of`` (ResizeArray(toExtensions (signal.Peek())))
        Follow =
            fun view ->
                let mutable first = true

                Signal.autorun (fun () ->
                    let extensions = ResizeArray(toExtensions signal.Value)

                    if first then
                        first <- false
                    else
                        view.dispatch (
                            CodemirrorState.TransactionSpec.Create(
                                effects =
                                    U2.Case1(
                                        compartment.reconfigure extensions
                                    )
                            )
                        )
                )
    }
