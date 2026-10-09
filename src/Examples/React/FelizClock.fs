module FelizClock

open System
open Fable.Core
open Feliz
open Browser.Dom

// React.memo is how a component is declared without the Feliz compiler plugin, which the
// browser cannot load. [<ReactComponent>] is the same thing with the plugin, and
// React.memoRender is what hands it to the root.
let clock =
    React.memo (fun (_: unit) ->
        let now, setNow = React.useState DateTime.Now

        // The useEffect overloads that return a cleanup need the Feliz compiler plugin,
        // which the browser cannot load, so this interval is never cleared. The Elmish clock
        // shows the same timer with its lifetime handled.
        React.useEffect (
            (fun () ->
                JS.setInterval (fun () -> setNow DateTime.Now) 1000 |> ignore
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
