module RippleTodos

open Fable.Ripple
open Fable.Ripple.Dom

// Done is a Var of its own, so toggling one todo changes that row and nothing else. The list
// Var only changes when a todo is added or removed.
type Todo =
    {
        Id: int
        Text: string
        Done: Var<bool>
    }

let private todo id text isDone =
    {
        Id = id
        Text = text
        Done = Var.create isDone
    }

let items =
    Var.create
        [
            todo 1 "Read the Ripple docs" true
            todo 2 "Build a view" false
        ]

let draft = Var.create ""

let add () =
    let text = draft.Value.Trim()

    if text <> "" then
        let nextId =
            (items.Value |> List.map (fun item -> item.Id) |> List.fold max 0)
            + 1

        items.Set(items.Value @ [ todo nextId text false ])
        draft.Set ""

let remove id =
    items.Value |> List.filter (fun item -> item.Id <> id) |> items.Set

let row (item: Todo) =
    Html.li
        [
            // Given a signal rather than a string, the class follows it.
            attr.className (
                item.Done
                |> Signal.map (fun isDone ->
                    if isDone then
                        "todo todo--done"
                    else
                        "todo"
                )
            )

            Html.input
                [
                    attr.type' "checkbox"
                    attr.checked' item.Done
                    on.checkedChange item.Done.Set
                ]

            Html.span
                [
                    attr.className "todo__text"
                    Html.text item.Text
                ]

            Html.button
                [
                    attr.className "todo__remove"
                    attr.custom ("aria-label", "Remove")
                    on.click (fun _ -> remove item.Id)
                    Html.text "x"
                ]
        ]

let view () =
    Html.div
        [
            attr.className "todos"

            Html.h1
                [
                    attr.className "todos__title"
                    Html.text "Todos"
                ]

            Html.div
                [
                    attr.className "todos__new"

                    Html.input
                        [
                            attr.className "todos__input"
                            attr.placeholder "What needs doing?"
                            attr.value draft
                            on.input (fun (text: string) -> draft.Set text)
                            on.keyDown (fun event ->
                                if event.key = "Enter" then
                                    add ()
                            )
                        ]

                    Html.button
                        [
                            attr.className "todos__add"
                            on.click (fun _ -> add ())
                            Html.text "Add"
                        ]
                ]

            Html.ul
                [
                    attr.className "todos__list"

                    // Keyed by identity, so adding or removing a todo leaves every other row
                    // standing. Nothing rebuilds a row when its text is ticked off.
                    Html.each (
                        items |> Signal.map Array.ofList,
                        (fun item -> item.Id),
                        row
                    )
                ]
        ]

Html.mount "app" view |> ignore
