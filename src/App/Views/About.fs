module REPL.Views.About

open Fable.Ripple
open Fable.Ripple.Dom
open REPL.I18n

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
                        Html.text Language.t.AboutIntro
                    ]

                yield! versions |> List.map About.row

                Html.div
                    [
                        attr.className c.about__links

                        About.link (
                            Language.t.Documentation,
                            "https://fable.io/docs/"
                        )
                        About.link (
                            Language.t.SourceOnGitHub,
                            "https://github.com/fable-compiler/repl"
                        )
                        About.link (
                            Language.t.ReportAnIssue,
                            "https://github.com/fable-compiler/repl/issues"
                        )
                    ]
            ]
