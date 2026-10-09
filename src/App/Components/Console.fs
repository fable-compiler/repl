module REPL.Components.Console

open Fable.Ripple.Dom

type Severity =
    | Info
    | Warning
    | Error

    member this.ClassName =
        match this with
        | Info -> c.``console__row--info``
        | Warning -> c.``console__row--warning``
        | Error -> c.``console__row--error``

type Console =

    static member body(rows: DomItem list) =
        Html.div
            [
                attr.className c.console__body

                Html.fragment rows
            ]

    static member row(time: string, message: string, severity: Severity) =
        Html.div
            [
                attr.classes
                    [
                        c.console__row
                        severity.ClassName
                    ]

                Html.span
                    [
                        attr.className c.console__time
                        Html.text time
                    ]

                Html.span
                    [
                        attr.className c.console__message
                        Html.text message
                    ]
            ]
