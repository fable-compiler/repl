module REPL.Views.About

open Fable.Ripple
open Fable.Ripple.Dom

type About =

    static member private row(label: string, value: Signal<string>) =
        Html.div
            [
                attr.className c.about__row

                Html.span
                    [
                        attr.className c.about__label
                        Html.text label
                    ]

                Html.span
                    [
                        attr.className c.about__value
                        Html.text value
                    ]
            ]

    static member private link(text: string, href: string) =
        Html.a
            [
                attr.className c.about__link
                attr.href href
                Html.text text
            ]

    static member view(versions: (string * Signal<string>) list) =
        Html.div
            [
                attr.className c.about

                Html.p
                    [
                        attr.className c.about__intro
                        Html.text
                            "The REPL compiles F# to JavaScript entirely in your browser. Nothing leaves the page unless you share a snippet."
                    ]

                yield! versions |> List.map About.row

                Html.div
                    [
                        attr.className c.about__links

                        About.link ("Documentation", "https://fable.io/docs/")
                        About.link (
                            "Source on GitHub",
                            "https://github.com/fable-compiler/repl"
                        )
                        About.link (
                            "Report an issue",
                            "https://github.com/fable-compiler/repl/issues"
                        )
                    ]
            ]
