module REPL.Components.Resizer

open Fable.Ripple
open Fable.Ripple.Dom
open Glutinum.Web
open REPL.State

type attr with

    static member cssVar(name: string, value: Signal<string>) =
        attr.ref (fun (el: HTMLElement) ->
            let style = el.style

            Signal.autorun (fun () -> style.setProperty (name, Some value.Value))
        )

let percent (ratio: float) = $"%.4f{ratio * 100.}%%"

let private resizer
    (tooltip: string)
    (ratioOf: PointerEvent -> DOMRect -> float)
    (target: Setting<float>)
    =
    let initial = target.Value
    let mutable isDragging = false

    let gripOf (ev: PointerEvent) = ev.currentTarget.Value :?> HTMLElement

    let stop (ev: PointerEvent) =
        if isDragging then
            (gripOf ev).releasePointerCapture ev.pointerId
            isDragging <- false

    Html.fragment
        [
            attr.title tooltip

            on.pointerDown (fun ev ->
                (gripOf ev).setPointerCapture ev.pointerId
                isDragging <- true
                ev.preventDefault ()
            )

            on.pointerMove (fun ev ->
                if isDragging then
                    let bounds =
                        (gripOf ev).parentElement.Value.getBoundingClientRect()

                    target.Set(ratioOf ev bounds)
            )

            on.pointerUp stop
            on.pointerCancel stop

            on.dblClick (fun _ -> target.Set initial)
        ]

let grip
    (modifier: string)
    (tooltip: string)
    (ratioOf: PointerEvent -> DOMRect -> float)
    (target: Setting<float>)
    =
    Html.div
        [
            attr.classes
                [
                    c.app__grip
                    modifier
                ]

            resizer tooltip ratioOf target
        ]
