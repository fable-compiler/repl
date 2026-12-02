module REPL.Views.Compilation

open Fable.Ripple.Dom
open REPL.I18n

type Phase =
    {
        Label: string
        Milliseconds: int
    }

type Compilation =

    static member private row(phase: Phase, longest: int, isTotal: bool) =
        Html.div
            [
                attr.className c.compilation__row
                attr.toggleClass (c.``compilation__row--total``, isTotal)

                Html.span
                    [
                        attr.className c.compilation__label
                        Html.text phase.Label
                    ]

                Html.div
                    [
                        attr.className c.compilation__bar

                        Html.span
                            [
                                attr.className c.compilation__fill
                                attr.style
                                    $"width: %.1f{float phase.Milliseconds / float longest * 100.}%%"
                            ]
                    ]

                Html.span
                    [
                        attr.className c.compilation__value
                        Html.text (Language.t.Milliseconds phase.Milliseconds)
                    ]
            ]

    static member note(text: string) =
        Html.p
            [
                attr.className c.compilation__note
                Html.text text
            ]

    static member view(phases: Phase list) =
        let total =
            {
                Label = Language.t.Total
                Milliseconds =
                    phases |> List.sumBy (fun phase -> phase.Milliseconds)
            }

        Html.div
            [
                attr.className c.compilation

                yield!
                    phases
                    |> List.map (fun phase ->
                        Compilation.row (phase, total.Milliseconds, false)
                    )

                Compilation.row (total, total.Milliseconds, true)
            ]
