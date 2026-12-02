module REPL.Components.SidebarPanel

open Fable.Ripple
open Fable.Ripple.Dom
open REPL.I18n

type SidebarPanel =

    static member panel(content: DomItem list) =
        Html.aside
            [
                attr.className c.``sidebar-panel``

                Html.fragment content
            ]

    static member body(content: DomItem list) =
        Html.div
            [
                attr.className c.``sidebar-panel__body``

                Html.fragment content
            ]

    static member header(text: Signal<string>, onClose, ?actions: DomItem) =
        Html.div
            [
                attr.className c.``sidebar-panel__header``
                Html.span
                    [
                        attr.className c.``sidebar-panel__title``
                        Html.text text
                    ]

                actions |> Option.defaultValue Html.none

                Html.button
                    [
                        attr.className c.``sidebar-panel__close``
                        attr.aria ("label", Language.t.ClosePanel)
                        on.click (fun _ -> onClose ())
                        Icons.cross ()
                    ]
            ]

    static member action(label: string, icon: DomItem, onClick) =
        Html.button
            [
                attr.className c.``sidebar-panel__action``
                attr.title label
                attr.aria ("label", label)
                on.click (fun _ -> onClick ())
                icon
            ]
