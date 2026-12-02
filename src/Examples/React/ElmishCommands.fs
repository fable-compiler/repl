module ElmishCommands

open Elmish
open Feliz
open Feliz.UseElmish
open Browser.Dom

type Msg =
    | Increment
    | Decrement
    | ResetLater
    | Reset

let init () = 0, Cmd.none

let update msg count =
    match msg with
    | Increment -> count + 1, Cmd.none
    | Decrement -> count - 1, Cmd.none
    | ResetLater ->
        count,
        // A command is work Elmish runs for you, dispatching the message you name when it
        // finishes. Nothing here touches the model directly.
        Cmd.OfPromise.perform
            (fun () -> Promise.sleep 1000)
            ()
            (fun () -> Reset)
    | Reset -> 0, Cmd.none

let counter =
    React.memo (fun (_: unit) ->
        let count, dispatch = React.useElmish (init, update)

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
                                                    dispatch Decrement
                                                )
                                                prop.text "-1"
                                            ]

                                        Html.button
                                            [
                                                prop.className
                                                    "counter__button"
                                                prop.onClick (fun _ ->
                                                    dispatch Increment
                                                )
                                                prop.text "+1"
                                            ]

                                        Html.button
                                            [
                                                prop.className
                                                    "counter__button"
                                                prop.onClick (fun _ ->
                                                    dispatch ResetLater
                                                )
                                                prop.text "reset in 1s"
                                            ]
                                    ]
                            ]
                    ]
            ]
    )

let root = ReactDOM.createRoot (document.getElementById "app")

root.render (React.memoRender<unit> counter)
