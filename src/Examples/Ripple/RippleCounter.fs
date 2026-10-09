module RippleCounter

open Fable.Ripple
open Fable.Ripple.Dom

// A Var holds a value and tells whatever read it when that value changes.
let count = Var.create 0

let view () =
    Html.div
        [
            attr.className "counter"

            // The Var itself, not count.Value. Handing over the Var is what makes this text
            // follow it; handing over the value would read it once and never again.
            Html.p
                [
                    attr.className "counter__value"
                    Html.text count
                ]

            Html.div
                [
                    attr.className "counter__actions"

                    Html.button
                        [
                            attr.className "counter__button"
                            on.click (fun _ -> count.Set(count.Value - 1))
                            Html.text "-1"
                        ]

                    Html.button
                        [
                            attr.className "counter__button"
                            on.click (fun _ -> count.Set(count.Value + 1))
                            Html.text "+1"
                        ]
                ]
        ]

// mount returns a handle that would tear the view down again. A page that lives as long as
// its view has nothing to do with it.
Html.mount "app" view |> ignore
