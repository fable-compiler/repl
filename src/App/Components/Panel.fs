module REPL.Components.Panel

open Fable.Ripple
open Fable.Ripple.Dom

type Panel =

    static member panel
        (
            blockClass: string,
            children: DomItem list,
            ?modifier: string * Signal<bool>
        )
        =
        Html.section
            [
                attr.classes
                    [
                        c.panel
                        blockClass
                    ]

                modifier
                |> Html.ofOption (fun (name, isOn) ->
                    attr.toggleClass (name, isOn)
                )

                Html.fragment children
            ]

    static member header(children: DomItem list) =
        Html.div
            [
                attr.className c.panel__header

                Html.fragment children
            ]

    static member tabs(children: DomItem list) =
        Html.div
            [
                attr.classes
                    [
                        c.panel__header
                        c.panel__tabs
                    ]

                Html.fragment children
            ]

    static member title(text: string) =
        Html.span
            [
                attr.className c.panel__title
                Html.text text
            ]

    static member tab
        (content: DomItem list, ?isActive: Signal<bool>, ?onClick)
        =
        let isActive = defaultArg isActive (Signal.constant false)

        Html.button
            [
                attr.className c.panel__tab
                attr.toggleClass (c.``panel__tab--active``, isActive)

                onClick |> Html.ofOption on.click

                Html.fragment content
            ]

    static member badgeError(text: string) =
        Html.span
            [
                attr.classes
                    [
                        c.panel__badge
                        c.``panel__badge--error``
                    ]
                Html.text text
            ]

    static member badgeWarning(text: string) =
        Html.span
            [
                attr.classes
                    [
                        c.panel__badge
                        c.``panel__badge--warning``
                    ]
                Html.text text
            ]

    static member spacer = Html.span [ attr.className c.panel__spacer ]

    static member hint(text: string) =
        Html.span
            [
                attr.className c.panel__hint
                Html.text text
            ]

    static member status(text: string) =
        Html.span
            [
                attr.className c.panel__status
                Html.text text
            ]

    static member statusRunning(text: string) =
        Html.span
            [
                attr.classes
                    [
                        c.panel__status
                        c.``panel__status--running``
                    ]
                Html.text text
            ]

    static member statusFailed(text: string) =
        Html.span
            [
                attr.classes
                    [
                        c.panel__status
                        c.``panel__status--failed``
                    ]
                Html.text text
            ]

    static member body(children: DomItem list) =
        Html.div
            [
                attr.className c.panel__body

                Html.fragment children
            ]
