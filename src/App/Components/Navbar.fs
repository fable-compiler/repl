module REPL.Components.Navbar

open Fable.Core.JsInterop
open Fable.Ripple
open Fable.Ripple.Dom

type Navbar =

    static member navbar(children) =
        Html.div
            [
                attr.className c.navbar

                Html.fragment children
            ]

    static member brand(children) =
        Html.div
            [
                attr.className c.navbar__brand

                Html.fragment children
            ]

    static member wordmark(text: string) =
        Html.div
            [
                attr.className c.navbar__wordmark

                Html.text text
            ]

    static member product(text: string) =
        Html.div
            [
                attr.className c.navbar__product
                Html.text text
            ]

    static member version
        (
            text: Signal<string>,
            ?isLoading: Signal<bool>,
            ?hasFailed: Signal<bool>
        )
        =
        Html.div
            [
                attr.className c.navbar__version

                isLoading
                |> optionally (fun isLoading ->
                    attr.toggleClass (
                        c.``navbar__version--loading``,
                        isLoading
                    )
                )

                hasFailed
                |> optionally (fun hasFailed ->
                    attr.toggleClass (c.``navbar__version--failed``, hasFailed)
                )

                Html.text text
            ]

    static member start(children: DomItem list) =
        Html.div
            [
                attr.className c.navbar__start

                Html.fragment children
            ]

    static member tail(children: DomItem list) =
        Html.div
            [
                attr.className c.navbar__tail

                Html.fragment children
            ]

    static member theme(children: DomItem list) =
        Html.div
            [
                attr.className c.navbar__theme

                Html.fragment children
            ]

    static member themeOption(icon: DomItem, isActive: Signal<bool>, onClick) =
        Html.button
            [
                attr.className c.``navbar__theme-option``
                attr.toggleClass (c.``navbar__theme-option--active``, isActive)

                on.click (fun _ -> onClick ())

                icon
            ]

    static member themeToggle(icon: DomItem, label: string, onClick) =
        Html.button
            [
                attr.classes
                    [
                        c.button
                        c.``button--icon``
                        c.``button--on-brand``
                        c.``navbar__theme-toggle``
                    ]
                attr.title label
                attr.aria ("label", label)

                on.click (fun _ -> onClick ())

                icon
            ]

    static member link(text: string, href: string, icon: DomItem) =
        Html.a
            [
                attr.className c.navbar__link
                attr.href href
                attr.title text
                attr.aria ("label", text)

                icon

                Html.span
                    [
                        attr.className c.``navbar__link-text``
                        Html.text text
                    ]
            ]

    static member targetAnchor(id: string, children: DomItem list) =
        Html.div
            [
                attr.className c.``navbar__target-anchor``
                attr.id id

                Html.fragment children
            ]

    static member chip
        (
            label: string,
            value: Signal<string>,
            controls: string,
            ?isRunnable: Signal<bool>,
            ?isOpen: Signal<bool>,
            ?isLoading: Signal<bool>,
            ?onClick
        )
        =
        let isOpen = defaultArg isOpen (Signal.constant false)
        let isLoading = defaultArg isLoading (Signal.constant false)

        Html.button
            [
                attr.className c.navbar__chip
                attr.title label
                attr.toggleClass (c.``navbar__chip--open``, isOpen)
                attr.toggleClass (c.``navbar__chip--loading``, isLoading)
                attr.aria ("haspopup", "menu")
                attr.aria ("controls", controls)

                attr.custom (
                    "aria-busy",
                    isLoading
                    |> Signal.map (fun isLoading ->
                        if isLoading then
                            "true"
                        else
                            "false"
                    )
                )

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
                        attr.className c.``navbar__chip-label``
                        Html.text label
                    ]

                isRunnable
                |> optionally (fun isRunnable ->
                    Html.span
                        [
                            attr.className c.navbar__dot
                            attr.toggleClass (
                                c.``navbar__dot--runnable``,
                                isRunnable
                            )
                        ]
                )

                Html.span
                    [
                        attr.className c.``navbar__chip-value``
                        Html.text value
                    ]

                Icons.chevronDown ()
            ]
