module REPL.Components.Output

open Fable.Core.JsInterop
open Fable.Ripple
open Fable.Ripple.Dom

type Output =

    static member title(text: string) =
        Html.span
            [
                attr.className c.output__title
                Html.text text
            ]

    static member preview(children: DomItem list) =
        Html.div
            [
                attr.className c.output__preview

                Html.fragment children
            ]

    /// Runs the compiled page. Same-origin, so its imports resolve against /js/repl and what
    /// it prints can reach the console panel.
    static member frame(page: Signal<string>) =
        Html.iframe
            [
                attr.className c.output__frame
                attr.title "Live preview"

                attr.ref (fun (el: Glutinum.Web.HTMLElement) ->
                    Signal.autorun (fun () -> el?srcdoc <- page.Value)
                )
            ]

    static member previewCard(children: DomItem list) =
        Html.div
            [
                attr.className c.``output__preview-card``

                Html.fragment children
            ]

    static member previewValue(text: string) =
        Html.span
            [
                attr.className c.``output__preview-value``
                Html.text text
            ]

    static member generated(lines: DomItem list) =
        Html.div
            [
                attr.classes
                    [
                        c.output__generated
                        c.code
                    ]

                Html.fragment lines
            ]

    static member failure(children: DomItem list) =
        Html.div
            [
                attr.className c.output__failure

                Html.fragment children
            ]

    static member failureCard
        (title: string, timing: string, actions: DomItem list)
        =
        Html.div
            [
                attr.className c.``output__failure-card``

                Html.div
                    [
                        attr.className c.``output__failure-title``
                        Html.text title
                    ]

                Html.span
                    [
                        attr.className c.``output__failure-timing``
                        Html.text timing
                    ]

                Html.div
                    [
                        attr.className c.``output__failure-actions``

                        Html.fragment actions
                    ]
            ]
