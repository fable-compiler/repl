module REPL.Components.Problems

open Fable.Ripple
open Fable.Ripple.Dom

type Problems =

    static member header(children: DomItem list) =
        Html.div
            [
                attr.className c.problems__header

                Html.fragment children
            ]

    static member title(text: string) =
        Html.span
            [
                attr.className c.problems__title
                Html.text text
            ]

    static member errorFilter(text: string, ?isActive: Signal<bool>, ?onClick) =
        Problems.filter (c.``problems__filter--error``, text, isActive, onClick)

    static member warningFilter
        (text: string, ?isActive: Signal<bool>, ?onClick)
        =
        Problems.filter (
            c.``problems__filter--warning``,
            text,
            isActive,
            onClick
        )

    static member private filter
        (severityClass, text: string, isActive, onClick)
        =
        let isActive = defaultArg isActive (Signal.constant false)

        Html.button
            [
                attr.classes
                    [
                        c.problems__filter
                        severityClass
                    ]
                attr.toggleClass (c.``problems__filter--active``, isActive)

                onClick |> optionally on.click

                Html.text text
            ]

    static member clear(text: string, ?onClick) =
        Html.button
            [
                attr.className c.problems__clear

                onClick |> optionally on.click

                Html.text text
            ]

    /// Shown above the rows when every one of them has the same cause: the name is in
    /// another library set. One click is the whole fix, so the row carries the button.
    static member hint(message: string, action: string, onClick: unit -> unit) =
        Html.div
            [
                attr.className c.problems__hint

                Html.span
                    [
                        attr.className c.problems__message
                        Html.text message
                    ]

                Html.button
                    [
                        attr.className c.problems__switch

                        on.click (fun _ -> onClick ())

                        Html.text action
                    ]
            ]

    static member body(rows: DomItem list) =
        Html.div
            [
                attr.className c.problems__body

                Html.fragment rows
            ]

    /// A Fable message carries its log tag in place of a number, and either can be empty.
    static member row
        (
            message: string,
            location: string,
            ?code: string,
            ?isWarning: bool,
            ?onClick: unit -> unit
        )
        =
        Html.div
            [
                attr.className c.problems__row
                attr.toggleClass (
                    c.``problems__row--warning``,
                    defaultArg isWarning false
                )

                onClick
                |> optionally (fun onClick -> on.click (fun _ -> onClick ()))

                Html.span [ attr.className c.problems__dot ]

                code
                |> Option.filter (fun code -> code <> "")
                |> optionally (fun code ->
                    Html.span
                        [
                            attr.className c.problems__code
                            Html.text code
                        ]
                )

                Html.span
                    [
                        attr.className c.problems__message
                        Html.text message
                    ]

                Html.span
                    [
                        attr.className c.problems__location
                        Html.text location
                    ]
            ]
