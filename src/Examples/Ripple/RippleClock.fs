module RippleClock

open System
open Fable.Core
open Fable.Ripple
open Fable.Ripple.Dom

let now = Var.create DateTime.Now

// Started once and never cleared, which is fine for a page that is the clock. The Elmish
// clock shows the same timer with its lifetime handled.
JS.setInterval (fun () -> now.Set DateTime.Now) 1000 |> ignore

let view () =
    Html.div
        [
            attr.className "clock"

            Html.time
                [
                    attr.className "clock__time"
                    Html.text (
                        now
                        |> Signal.map (fun value -> value.ToString "HH:mm:ss")
                    )
                ]

            Html.p
                [
                    attr.className "clock__date"
                    Html.text (
                        now
                        |> Signal.map (fun value ->
                            value.ToString "dddd, dd MMMM yyyy"
                        )
                    )
                ]
        ]

Html.mount "app" view |> ignore
