module REPL.Components.TargetMenu

open Fable.Core
open Fable.Core.JsInterop
open Fable.Ripple
open Fable.Ripple.Dom
open Glutinum.Web
open type Glutinum.Web.Exports

let private rows (rowClass: string) (menu: HTMLElement) : HTMLElement[] =
    emitJsExpr (menu, rowClass) "Array.from($0.querySelectorAll('.' + $1))"

/// One navbar popover: what it is called, and the row classes its arrow keys walk. Swapping
/// two of these strings used to compile and break only keyboard navigation.
type Popover =
    {
        /// Also what the chip's aria-controls points at.
        Id: string
        Anchor: string
        Label: string
        RowClass: string
        ActiveClass: string
    }

type TargetMenu =

    static member scrim(?onClick) =
        Html.div
            [
                attr.className c.``target-menu__scrim``

                onClick |> optionally on.click
            ]

    static member menu
        (onClose: unit -> unit, children: DomItem list, popover: Popover)
        =
        let id = popover.Id
        let label = popover.Label
        let rowClass = popover.RowClass
        let activeClass = popover.ActiveClass

        Html.div
            [
                attr.className c.``target-menu``
                attr.id id
                attr.role "menu"
                attr.aria ("label", label)

                attr.ref (fun (el: HTMLElement) ->
                    // The element is not in the document yet when the ref runs.
                    window.setTimeout (
                        (fun () ->
                            let items = rows rowClass el

                            items
                            |> Array.tryFind (fun item ->
                                item.classList.contains activeClass
                            )
                            |> Option.orElse (Array.tryHead items)
                            |> Option.iter (fun item -> item.focus ())
                        ),
                        0
                    )
                    |> ignore
                )

                on.keyDown (fun event ->
                    let items = rows rowClass (unbox event.currentTarget)

                    let index =
                        items
                        |> Array.tryFindIndex (fun item ->
                            obj.ReferenceEquals(item, document.activeElement)
                        )
                        |> Option.defaultValue 0

                    let focusAt offset =
                        if items.Length > 0 then
                            let count = items.Length
                            let next = ((offset % count) + count) % count
                            items[next].focus()

                    match event.key with
                    | "Escape" ->
                        event.preventDefault ()
                        onClose ()
                    | "ArrowDown" ->
                        event.preventDefault ()
                        focusAt (index + 1)
                    | "ArrowUp" ->
                        event.preventDefault ()
                        focusAt (index - 1)
                    | "Home" ->
                        event.preventDefault ()
                        focusAt 0
                    | "End" ->
                        event.preventDefault ()
                        focusAt (items.Length - 1)
                    | _ -> ()
                )

                Html.fragment children
            ]

    static member heading(text: string) =
        Html.div
            [
                attr.className c.``target-menu__heading``
                Html.text text
            ]

    static member list(options: DomItem list) =
        Html.div
            [
                attr.classes
                    [
                        c.``target-menu__list``
                        c.``target-list``
                    ]

                Html.fragment options
            ]

    static member footer(text: string, ?onClick) =
        Html.button
            [
                attr.className c.``target-menu__footer``
                attr.role "menuitem"

                onClick |> optionally on.click

                Html.text text
            ]
