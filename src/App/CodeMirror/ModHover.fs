module REPL.CodeMirror.ModHover

open Fable.Core
open Fable.Core.JsInterop
open Fable.Ripple
open Glutinum
open Glutinum.Web
open type Glutinum.Web.Exports

open REPL.CodeMirror.Interop

let private stateEffect: obj = import "StateEffect" "@codemirror/state"

let private setUnderline: obj = stateEffect?define ()

let private underlineMark =
    CodemirrorView.Decoration.mark (
        CodemirrorView.MarkDecorationSpec.Create(
            ``class`` = c.``cm-definition-link``
        )
    )

let underline: CodemirrorState.Extension =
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

/// posAtCoords answers for the empty space after a line too.
let covers
    (view: CodemirrorView.EditorView)
    (x: float, y: float)
    (from: int, until: int)
    =
    let start = view?coordsAtPos (from, 1)
    let stop = view?coordsAtPos (until, -1)

    not (isNullOrUndefined start)
    && not (isNullOrUndefined stop)
    && x >= start?left
    && x <= stop?right
    && y >= start?top
    && y <= stop?bottom

[<Literal>]
let private HoverDelay = 25

let follow
    (locate: CodemirrorView.EditorView -> float * float -> (int * int) option)
    (hasDefinition: CodemirrorView.EditorView -> int * int -> JS.Promise<bool>)
    (view: CodemirrorView.EditorView)
    =
    let mutable pointer: (float * float) option = None
    let mutable candidate: (int * int) option = None
    let mutable checkedDoc = view.state.doc
    let mutable isShown = false
    let mutable pending = 0

    let show (range: (int * int) option) =
        isShown <- range.IsSome
        view?dispatch {| effects = setUnderline?``of`` (range) |} |> ignore

    let update (isMod: bool) =
        let wanted =
            if isMod then
                pointer |> Option.bind (locate view)
            else
                None

        let doc = view.state.doc

        if
            wanted <> candidate
            || (wanted.IsSome && not (obj.ReferenceEquals(doc, checkedDoc)))
        then
            JS.clearTimeout pending
            candidate <- wanted
            checkedDoc <- doc

            if isShown then
                show None

            wanted
            |> Option.iter (fun range ->
                let isCurrent () =
                    candidate = wanted
                    && obj.ReferenceEquals(doc, view.state.doc)

                let ask () =
                    if isCurrent () then
                        hasDefinition view range
                        |> Promise.iter (fun found ->
                            if found && isCurrent () then
                                show wanted
                        )

                pending <- JS.setTimeout ask HoverDelay
            )

    let controller: obj = emitJsExpr () "new AbortController()"

    let listen (target: obj) (name: string) (handler: obj -> unit) =
        target?addEventListener (name, handler, {| signal = controller?signal |})
        |> ignore

    listen view.contentDOM "mousemove" (fun event ->
        pointer <- Some(event?clientX, event?clientY)
        update (Platform.isMod (unbox<MouseEvent> event))
    )

    listen view.contentDOM "mouseleave" (fun _ ->
        pointer <- None
        update false
    )

    let onKey event =
        update (Platform.isMod (unbox<KeyboardEvent> event))

    // Hovering an editor does not focus it, so its keys have to be read from the window.
    listen window "keydown" onKey
    listen window "keyup" onKey
    listen window "blur" (fun _ -> update false)

    Signal.onCleanup (fun () ->
        JS.clearTimeout pending
        candidate <- None
        controller?abort () |> ignore
    )
