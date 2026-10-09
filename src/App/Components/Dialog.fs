module REPL.Components.Dialog

open Fable.Ripple.Dom
open Glutinum.Web
open type Glutinum.Web.Exports

type Dialog =

    static member scrim(children: DomItem list, ?onClick) =
        Html.div
            [
                attr.className c.dialog__scrim

                onClick |> optionally on.click

                Html.fragment children
            ]

    static member dialog(label: string, children: DomItem list, ?isWide: bool) =
        Html.div
            [
                attr.className c.dialog
                attr.toggleClass (c.``dialog--wide``, defaultArg isWide false)

                attr.role "dialog"
                attr.aria ("modal", "true")
                attr.aria ("label", label)

                attr.ref (fun (el: HTMLElement) ->
                    // The element is not in the document yet when the ref runs.
                    window.setTimeout (
                        (fun () ->
                            el.querySelector $".{c.dialog__close}"
                            |> Option.iter (fun close ->
                                (unbox<HTMLElement> close).focus()
                            )
                        ),
                        0
                    )
                    |> ignore
                )

                Html.fragment children
            ]

    static member header(title: string, ?onClose) =
        Html.div
            [
                attr.className c.dialog__header

                Html.span
                    [
                        attr.className c.dialog__title
                        Html.text title
                    ]

                Html.button
                    [
                        attr.className c.dialog__close

                        onClose
                        |> optionally (fun onClose ->
                            on.click (fun _ -> onClose ())
                        )

                        Icons.cross ()
                    ]
            ]

    static member body(children: DomItem list) =
        Html.div
            [
                attr.className c.dialog__body

                Html.fragment children
            ]

    static member shareUrl(url: string) =
        Html.div
            [
                attr.className c.``dialog__share-url``
                Html.text url
            ]

    static member shortcutGrid(groups: DomItem list) =
        Html.div
            [
                attr.className c.``dialog__shortcut-grid``

                Html.fragment groups
            ]

    static member shortcutTitle(text: string) =
        Html.div
            [
                attr.className c.``dialog__shortcut-title``
                Html.text text
            ]

    static member shortcutGroup(rows: DomItem list) =
        Html.div
            [
                attr.className c.``dialog__shortcut-group``

                Html.fragment rows
            ]

    static member shortcutRow(what: string, keys: DomItem list) =
        Html.div
            [
                attr.className c.``dialog__shortcut-row``

                Html.span
                    [
                        attr.className c.``dialog__shortcut-what``
                        Html.text what
                    ]

                Html.kbd
                    [
                        attr.className c.dialog__keys
                        Html.fragment keys
                    ]
            ]

    static member footnote(text: string) =
        Html.div
            [
                attr.className c.dialog__footnote
                Html.text text
            ]
