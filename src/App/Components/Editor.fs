module REPL.Components.Editor

open Fable.Ripple
open Fable.Ripple.Dom

type Editor =

    static member fileDotFs =
        Html.span
            [
                attr.classes
                    [
                        c.``editor__file-dot``
                        c.``editor__file-dot--fs``
                    ]
            ]

    static member fileDotHtml =
        Html.span
            [
                attr.classes
                    [
                        c.``editor__file-dot``
                        c.``editor__file-dot--html``
                    ]
            ]

    static member fileDotCss =
        Html.span
            [
                attr.classes
                    [
                        c.``editor__file-dot``
                        c.``editor__file-dot--css``
                    ]
            ]

    static member surface(children: DomItem list) =
        Html.div
            [
                attr.className c.editor__surface

                Html.fragment children
            ]
