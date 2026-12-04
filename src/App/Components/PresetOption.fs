module REPL.Components.PresetOption

open Fable.Ripple
open Fable.Ripple.Dom
open REPL.Presets

type PresetOption =

    /// `role` is a radio in the navbar menu and a pressable button in the Libraries panel.
    static member private row
        (
            preset: Preset,
            isActive: Signal<bool>,
            onClick,
            role: string,
            state: string
        )
        =
        Html.button
            [
                attr.className c.``preset-option``
                attr.toggleClass (c.``preset-option--active``, isActive)
                attr.role role
                attr.aria (state, isActive)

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
            "checked"
        )

    static member pressable(preset: Preset, isActive: Signal<bool>, onClick) =
        PresetOption.row (preset, isActive, onClick, "button", "pressed")
