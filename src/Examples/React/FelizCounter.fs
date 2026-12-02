module FelizCounter

open Feliz
open Browser.Dom

// React.memo is how a component is declared without the Feliz compiler plugin, which the
// browser cannot load. [<ReactComponent>] is the same thing with the plugin, and
// React.memoRender is what hands it to the root.
let counter =
    React.memo (fun (_: unit) ->
        let count, setCount = React.useState 0

        Html.div
            [
                prop.className "counter"

                prop.children
                    [
                        Html.p
                            [
                                prop.className "counter__value"
                                prop.text count
                            ]

                        Html.div
                            [
                                prop.className "counter__actions"

                                prop.children
                                    [
                                        Html.button
                                            [
                                                prop.className
                                                    "counter__button"
                                                prop.onClick (fun _ ->
                                                    setCount (count - 1)
                                                )
                                                prop.text "-1"
                                            ]

                                        Html.button
                                            [
                                                prop.className
                                                    "counter__button"
                                                prop.onClick (fun _ ->
                                                    setCount (count + 1)
                                                )
                                                prop.text "+1"
                                            ]
                                    ]
                            ]
                    ]
            ]
    )

let root = ReactDOM.createRoot (document.getElementById "app")

root.render (React.memoRender<unit> counter)
