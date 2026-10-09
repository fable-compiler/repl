module REPL.Views.Settings

open Fable.Ripple
open Fable.Ripple.Dom
open REPL.Targets
open REPL.Components.TargetOption
open REPL.Components.Button
open REPL.State

module Store = REPL.State.Settings

type Settings =

    static member group(title: string, children: DomItem list) =
        Html.div
            [
                attr.className c.settings__group

                Html.span
                    [
                        attr.className c.``settings__group-title``
                        Html.text title
                    ]

                Html.fragment children
            ]

    // The input must stay directly before the switch: :checked + .settings__switch styles it.
    static member flag
        (label: string, help: string, isOn: Signal<bool>, ?onToggle)
        =
        Html.label
            [
                attr.className c.settings__flag

                Html.input
                    [
                        attr.className c.settings__input
                        attr.type' "checkbox"
                        attr.checked' isOn

                        onToggle
                        |> optionally (fun onToggle ->
                            on.checkedChange (fun _ -> onToggle ())
                        )
                    ]

                Html.span [ attr.className c.settings__switch ]

                Html.span
                    [
                        Html.span
                            [
                                attr.className c.``settings__flag-label``
                                Html.text label
                            ]

                        Html.span
                            [
                                attr.className c.``settings__flag-help``
                                Html.text help
                            ]
                    ]
            ]

    static member choice(label: string, help: string, options: DomItem list) =
        Html.div
            [
                attr.className c.settings__choice

                Html.span
                    [
                        Html.span
                            [
                                attr.className c.``settings__flag-label``
                                Html.text label
                            ]

                        Html.span
                            [
                                attr.className c.``settings__flag-help``
                                Html.text help
                            ]
                    ]

                Html.div
                    [
                        attr.className c.settings__options
                        Html.fragment options
                    ]
            ]

    static member option
        (text: string, isActive: Signal<bool>, onClick: unit -> unit)
        =
        Html.button
            [
                attr.className c.settings__option
                attr.toggleClass (c.``settings__option--active``, isActive)
                on.click (fun _ -> onClick ())
                Html.text text
            ]

    static member note(text: string) =
        Html.p
            [
                attr.className c.settings__note
                Html.text text
            ]

    static member private toggle
        (setting: Setting<bool>, label: string, help: string)
        =
        Settings.flag (
            label,
            help,
            setting.Signal,
            fun () -> Setting.toggle setting
        )

    static member view() =
        Html.div
            [
                Settings.group (
                    "Compilation target",
                    [
                        TargetOption.list (
                            Target.all
                            |> List.map (fun target ->
                                let isActive =
                                    Store.target.Signal
                                    |> Signal.map (fun current ->
                                        current = target
                                    )

                                TargetOption.option (
                                    target,
                                    isActive = isActive,
                                    onClick = Store.target.Set
                                )
                            )
                        )

                        Settings.note
                            "Switching target recompiles. Only JavaScript runs in the browser."
                    ]
                )

                Settings.group (
                    "Compiler",
                    [
                        Settings.toggle (
                            Store.typedArrays,
                            "Typed arrays",
                            "Compile F# arrays to JS typed arrays (Int32Array...) instead of plain arrays."
                        )
                        Settings.toggle (
                            Store.defineDebug,
                            "Define DEBUG",
                            "Adds the DEBUG symbol, enabling #if DEBUG blocks and assertions."
                        )
                    ]
                )

                Settings.group (
                    "Editor",
                    [
                        Settings.toggle (
                            Store.inlineDiagnostics,
                            "Inline diagnostics",
                            "Show compiler messages under the offending line."
                        )

                        Settings.choice (
                            "Indentation",
                            "Number of spaces inserted by Tab.",
                            [
                                2
                                4
                                8
                            ]
                            |> List.map (fun size ->
                                let isActive =
                                    Store.indentSize.Signal
                                    |> Signal.map (fun current ->
                                        current = size
                                    )

                                Settings.option (
                                    string size,
                                    isActive,
                                    fun () -> Store.indentSize.Set size
                                )
                            )
                        )
                    ]
                )

                Settings.group (
                    "Reset",
                    [
                        Button.secondary (
                            "Restore defaults",
                            fun _ -> Store.restoreDefaults ()
                        )

                        Settings.note
                            "Puts everything on this panel back to its default. The theme and the layout are not affected."
                    ]
                )
            ]
