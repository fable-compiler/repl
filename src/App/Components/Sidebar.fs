module REPL.Components.Sidebar

open Fable.Ripple
open Fable.Ripple.Dom
open REPL.I18n

type Sidebar =

    static member sidebar(children: DomItem list) =
        Html.div
            [
                attr.className c.sidebar

                Html.fragment children
            ]

    static member sidebarRail(isOpen: Signal<bool>, children: DomItem list) =
        Html.nav
            [
                attr.className c.sidebar__rail
                attr.toggleClass (c.``sidebar--panel-open``, isOpen)

                Html.fragment children
            ]

    static member item
        (label: string, icon: DomItem, onClick, ?isActive: Signal<bool>)
        =
        let isActive = defaultArg isActive (Signal.constant false)

        Html.button
            [
                attr.className c.sidebar__item
                attr.toggleClass (c.``sidebar__item--active``, isActive)
                attr.title label
                attr.aria ("label", label)

                on.click onClick

                icon
            ]

    static member filler = Html.div [ attr.className c.sidebar__filler ]

    static member collapse(isOpen: Signal<bool>, onToggle) =
        let label =
            isOpen
            |> Signal.map (fun isOpen ->
                if isOpen then
                    Language.t.CollapseSidebar
                else
                    Language.t.ExpandSidebar
            )

        Html.button
            [
                attr.className c.sidebar__item
                attr.custom ("title", label)
                attr.custom ("aria-label", label)

                on.click (fun _ -> onToggle ())

                Html.switch
                    isOpen
                    (fun isOpen ->
                        if isOpen then
                            Icons.chevronLeft ()
                        else
                            Icons.chevronRight ()
                    )
            ]
