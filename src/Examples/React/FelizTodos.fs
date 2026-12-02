module FelizTodos

open Feliz
open Browser.Dom

type Todo =
    {
        Id: int
        Text: string
        Done: bool
    }

let todoList =
    React.memo (fun (_: unit) ->
        let items, setItems =
            React.useState
                [
                    {
                        Id = 1
                        Text = "Read the Feliz docs"
                        Done = true
                    }
                    {
                        Id = 2
                        Text = "Write a component"
                        Done = false
                    }
                ]

        let draft, setDraft = React.useState ""

        let add () =
            let text = draft.Trim()

            if text <> "" then
                let nextId =
                    (items |> List.map (fun item -> item.Id) |> List.fold max 0)
                    + 1

                setItems (
                    items
                    @ [
                        {
                            Id = nextId
                            Text = text
                            Done = false
                        }
                    ]
                )

                setDraft ""

        let remove id =
            items |> List.filter (fun item -> item.Id <> id) |> setItems

        let toggle id =
            items
            |> List.map (fun item ->
                if item.Id = id then
                    { item with Done = not item.Done }
                else
                    item
            )
            |> setItems

        let row (item: Todo) =
            Html.li
                [
                    prop.key item.Id
                    prop.className (
                        if item.Done then
                            "todo todo--done"
                        else
                            "todo"
                    )

                    prop.children
                        [
                            Html.input
                                [
                                    prop.type' "checkbox"
                                    prop.isChecked item.Done
                                    prop.onChange (fun (_: bool) ->
                                        toggle item.Id
                                    )
                                ]

                            Html.span
                                [
                                    prop.className "todo__text"
                                    prop.text item.Text
                                ]

                            Html.button
                                [
                                    prop.className "todo__remove"
                                    prop.ariaLabel "Remove"
                                    prop.onClick (fun _ -> remove item.Id)
                                    prop.text "x"
                                ]
                        ]
                ]

        Html.div
            [
                prop.className "todos"

                prop.children
                    [
                        Html.h1
                            [
                                prop.className "todos__title"
                                prop.text "Todos"
                            ]

                        Html.div
                            [
                                prop.className "todos__new"

                                prop.children
                                    [
                                        Html.input
                                            [
                                                prop.className "todos__input"
                                                prop.placeholder
                                                    "What needs doing?"
                                                prop.value draft
                                                prop.onChange
                                                    (fun (text: string) ->
                                                        setDraft text
                                                    )
                                                prop.onKeyDown (fun event ->
                                                    if
                                                        event.key = "Enter"
                                                    then
                                                        add ()
                                                )
                                            ]

                                        Html.button
                                            [
                                                prop.className "todos__add"
                                                prop.onClick (fun _ -> add ())
                                                prop.text "Add"
                                            ]
                                    ]
                            ]

                        Html.ul
                            [
                                prop.className "todos__list"
                                prop.children (items |> List.map row)
                            ]
                    ]
            ]
    )

let root = ReactDOM.createRoot (document.getElementById "app")

root.render (React.memoRender<unit> todoList)
