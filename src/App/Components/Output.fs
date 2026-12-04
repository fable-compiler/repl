module REPL.Components.Output

open Fable.Ripple
open Fable.Ripple.Dom
open REPL.I18n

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

    /// Without allow-same-origin the page has an opaque origin, so its imports are CORS requests.
    /// Chrome intermittently leaves a reused sandboxed frame blank, so every page gets a new one.
    static member frame(page: Signal<string>) =
        Html.switch page (fun page ->
            Html.iframe
                [
                    attr.className c.output__frame
                    attr.title Language.t.LivePreview
                    attr.sandbox "allow-scripts allow-modals allow-forms allow-popups"
                    attr.srcdoc page
                ]
        )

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
