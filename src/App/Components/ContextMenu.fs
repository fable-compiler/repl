module REPL.Components.ContextMenu

open Fable.Ripple.Dom
open Glutinum.Web
open type Glutinum.Web.Exports
open REPL.Components.Button

type MenuItem =
    | Separator
    /// Run is None for an action the browser will not let a page perform, which is shown
    /// greyed rather than left out: a menu without Paste reads as broken.
    | Action of label: string * keys: Key list * run: (unit -> unit) option

type ContextMenu =

    /// The menu sits inside the scrim: a show branch is one element, not a pair.
    static member scrim(onClose: unit -> unit, children: DomItem list) =
        Html.div
            [
                attr.className c.``context-menu__scrim``

                on.click (fun event ->
                    if event.target = event.currentTarget then
                        onClose ()
                )

                on.event ("contextmenu", fun event -> event.preventDefault ())

                Html.fragment children
            ]

    static member private item (collect: HTMLElement -> unit) (item: MenuItem) =
        match item with
        | Separator -> Html.div [ attr.className c.``context-menu__separator`` ]
        | Action(label, keys, run) ->
            Html.button
                [
                    attr.className c.``context-menu__item``
                    attr.role "menuitem"
                    attr.disabled run.IsNone

                    // Keeps the editor focused, so the selection is still there to act on.
                    on.event ("mousedown", fun event -> event.preventDefault ())

                    run |> optionally (fun _ -> attr.ref collect)
                    run |> optionally (fun run -> on.click (fun _ -> run ()))

                    Html.span [ Html.text label ]

                    Html.span
                        [
                            attr.className c.``context-menu__keys``
                            Html.fragment (Shortcut.keys keys)
                        ]
                ]

    static member menu
        (x: float, y: float, onClose: unit -> unit, items: MenuItem list)
        =
        let rows = ResizeArray<HTMLElement>()
        let mutable focused = 0

        let focusAt index =
            if rows.Count > 0 then
                focused <- ((index % rows.Count) + rows.Count) % rows.Count
                rows[focused].focus()

        Html.div
            [
                attr.className c.``context-menu``
                attr.role "menu"
                attr.aria ("label", "Editor actions")

                attr.styleProperty ("left", $"%f{x}px")
                attr.styleProperty ("top", $"%f{y}px")

                attr.ref (fun (el: HTMLElement) ->
                    // The element is not in the document yet when the ref runs.
                    window.setTimeout (
                        (fun () ->
                            let box = el.getBoundingClientRect ()
                            let margin = 8.

                            if box.right > window.innerWidth - margin then
                                el.style.left <-
                                    $"%f{window.innerWidth - box.width - margin}px"

                            if box.bottom > window.innerHeight - margin then
                                el.style.top <-
                                    $"%f{window.innerHeight - box.height - margin}px"

                            focusAt 0
                        ),
                        0
                    )
                    |> ignore
                )

                // Tab and a click move focus too, and the arrows carry on from wherever it went.
                on.event (
                    "focusin",
                    fun event ->
                        match
                            rows.FindIndex(fun row ->
                                obj.ReferenceEquals(row, event.target)
                            )
                        with
                        | -1 -> ()
                        | index -> focused <- index
                )

                on.keyDown (fun event ->
                    match event.key with
                    | "Escape" ->
                        event.preventDefault ()
                        onClose ()
                    | "ArrowDown" ->
                        event.preventDefault ()
                        focusAt (focused + 1)
                    | "ArrowUp" ->
                        event.preventDefault ()
                        focusAt (focused - 1)
                    | "Home" ->
                        event.preventDefault ()
                        focusAt 0
                    | "End" ->
                        event.preventDefault ()
                        focusAt (rows.Count - 1)
                    | _ -> ()
                )

                Html.fragment (items |> List.map (ContextMenu.item rows.Add))
            ]
