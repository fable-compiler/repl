module ElmishClock

open System
open Elmish
open Elmish.React
open Fable.Core
open Feliz

type Msg = | Tick of DateTime

let init () = DateTime.Now, Cmd.none

let update msg (_: DateTime) =
    match msg with
    | Tick now -> now, Cmd.none

// Elmish owns the timer's lifetime: it calls start when the subscription appears and disposes
// what start returned when it goes away. The id is how it tells one subscription from another.
let timer _ =
    let start dispatch =
        let id = JS.setInterval (fun () -> dispatch (Tick DateTime.Now)) 1000

        { new IDisposable with
            member _.Dispose() = JS.clearInterval id
        }

    [ [ "timer" ], start ]

let view (now: DateTime) _ =
    Html.div
        [
            prop.className "clock"

            prop.children
                [
                    Html.time
                        [
                            prop.className "clock__time"
                            prop.text (now.ToString "HH:mm:ss")
                        ]

                    Html.p
                        [
                            prop.className "clock__date"
                            prop.text (now.ToString "dddd, dd MMMM yyyy")
                        ]
                ]
        ]

Program.mkProgram init update view
|> Program.withSubscription timer
|> Program.withReactSynchronous "app"
|> Program.run
