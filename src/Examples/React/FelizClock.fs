module FelizClock

open System
open Fable.Core
open Feliz
open Browser.Dom

type Effects =
    abstract useEffect: setup: Func<Action> * dependencies: obj array -> unit

// Feliz's useEffect overloads that return a cleanup do not compile in the REPL, so React's is bound directly.
[<ImportAll("react")>]
let react: Effects = jsNative

let clock =
    React.memo (fun (_: unit) ->
        let now, setNow = React.useState DateTime.Now

        // The Action the effect returns is its cleanup: React calls it when the clock unmounts.
        react.useEffect (
            (fun () ->
                let id = JS.setInterval (fun () -> setNow DateTime.Now) 1000
                Action(fun () -> JS.clearInterval id)
            ),
            [||]
        )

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
    )

let root = ReactDOM.createRoot (document.getElementById "app")

root.render (React.memoRender<unit> clock)
