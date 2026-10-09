module REPL.Components.PresetOption

open Fable.Ripple
open Fable.Ripple.Dom
open REPL.Presets

type PresetOption =

    /// One library set to pick. `role` differs by where the row is: a radio inside the
    /// navbar menu, a pressable button in the Libraries panel.
    static member private row
        (
            preset: Preset,
            isActive: Signal<bool>,
            onClick,
            role: string,
            checkedAttribute: string
        )
        =
        let flag =
            isActive
            |> Signal.map (fun isActive ->
                if isActive then
                    "true"
                else
                    "false"
            )

        Html.button
            [
                attr.className c.``preset-option``
                attr.toggleClass (c.``preset-option--active``, isActive)
                attr.role role
                attr.custom (checkedAttribute, flag)

                on.click (fun _ -> onClick preset)

                Html.span
                    [
                        attr.className c.``preset-option__name``
                        Html.text preset.Name
                    ]

                Html.span
                    [
                        attr.className c.``preset-option__note``
                        Html.text preset.Blurb
                    ]
            ]

    static member option(preset: Preset, isActive: Signal<bool>, onClick) =
        PresetOption.row (
            preset,
            isActive,
            onClick,
            "menuitemradio",
            "aria-checked"
        )

    static member pressable(preset: Preset, isActive: Signal<bool>, onClick) =
        PresetOption.row (preset, isActive, onClick, "button", "aria-pressed")
