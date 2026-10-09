module ElmishCounter

open Elmish
open Elmish.React
open Feliz

type Msg =
    | Increment
    | Decrement

let init () = 0

let update msg count =
    match msg with
    | Increment -> count + 1
    | Decrement -> count - 1

let view (count: int) dispatch =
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
                                            prop.className "counter__button"
                                            prop.onClick (fun _ ->
                                                dispatch Decrement
                                            )
                                            prop.text "-1"
                                        ]

                                    Html.button
                                        [
                                            prop.className "counter__button"
                                            prop.onClick (fun _ ->
                                                dispatch Increment
                                            )
                                            prop.text "+1"
                                        ]
                                ]
                        ]
                ]
        ]

Program.mkSimple init update view
|> Program.withReactSynchronous "app"
|> Program.run
