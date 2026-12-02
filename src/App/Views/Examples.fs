module REPL.Views.Examples

open Fable.Ripple
open Fable.Ripple.Dom
open REPL.I18n

type Examples =

    static member category(children: DomItem list) =
        Html.div
            [
                attr.className c.examples__category

                Html.fragment children
            ]

    static member toggle
        (title: string, count: string, isOpen: Signal<bool>, ?onClick)
        =
        Html.button
            [
                attr.className c.examples__toggle

                attr.custom (
                    "aria-expanded",
                    isOpen
                    |> Signal.map (fun isOpen ->
                        if isOpen then
                            "true"
                        else
                            "false"
                    )
                )

                onClick |> optionally on.click

                Html.span
                    [
                        attr.className c.examples__caret
                        Html.text "▶"
                    ]

                Html.text title

                Html.span
                    [
                        attr.className c.examples__count
                        Html.text count
                    ]
            ]

    static member items(children: DomItem list) =
        Html.div
            [
                attr.className c.examples__items

                Html.fragment children
            ]

    static member item
        (
            name: string,
            blurb: string,
            ?isActive: Signal<bool>,
            ?isOpen: bool,
            ?isOutputOnly: bool,
            ?onClick
        )
        =
        let isActive = defaultArg isActive (Signal.constant false)

        Html.button
            [
                attr.className c.examples__item
                attr.toggleClass (c.``examples__item--active``, isActive)

                onClick |> optionally on.click

                Html.span
                    [
                        attr.className c.``examples__item-top``

                        Html.span
                            [
                                attr.className c.``examples__item-name``
                                Html.text name
                            ]

                        if defaultArg isOpen false then
                            Html.span
                                [
                                    attr.className c.``examples__open-mark``
                                    Html.text Language.t.OpenMark
                                ]
                        else
                            Html.none

                        if defaultArg isOutputOnly false then
                            Html.span
                                [
                                    attr.className c.``examples__output-only``
                                    Html.text Language.t.OutputOnly
                                ]
                        else
                            Html.none
                    ]

                Html.span
                    [
                        attr.className c.``examples__item-blurb``
                        Html.text blurb
                    ]
            ]

    static member view
        (
            current: Signal<string>,
            onPick: string -> REPL.Examples.Example -> unit
        )
        =
        Html.div
            [
                yield!
                    REPL.Examples.all
                    |> List.map (fun category ->
                        let isOpen =
                            REPL.State.ExampleCategories.isOpen category.Title

                        Examples.category
                            [
                                Examples.toggle (
                                    category.Title,
                                    string (List.length category.Items),
                                    isOpen,
                                    onClick =
                                        fun _ ->
                                            REPL.State.ExampleCategories.toggle
                                                category.Title
                                )

                                Html.show (
                                    isOpen,
                                    fun () ->
                                        Examples.items
                                            [
                                                yield!
                                                    category.Items
                                                    |> List.map (fun example ->
                                                        let key =
                                                            REPL.Examples.key
                                                                category.Title
                                                                example

                                                        Examples.item (
                                                            example.Name,
                                                            example.Blurb,
                                                            isActive =
                                                                (current
                                                                 |> Signal.map (
                                                                     (=) key
                                                                 )),
                                                            onClick =
                                                                fun _ ->
                                                                    onPick
                                                                        key
                                                                        example
                                                        )
                                                    )
                                            ]
                                )
                            ]
                    )
            ]
