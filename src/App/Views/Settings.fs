module REPL.Views.Settings

open Fable.Ripple
open Fable.Ripple.Dom
open REPL.Targets
open REPL.Components.TargetOption
open REPL.Components.Button
open REPL.State
open REPL.I18n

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
        (label: string, help: string, isOn: Signal<bool>, ?onToggle, ?cli: string)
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
                        |> Html.ofOption (fun onToggle ->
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

                        cli
                        |> Html.ofOption (fun cli ->
                            Html.code
                                [
                                    attr.className c.``settings__flag-cli``
                                    Html.text cli
                                ]
                        )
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
        (setting: Setting<bool>, label: string, help: string, ?cli: string)
        =
        Settings.flag (
            label,
            help,
            setting.Signal,
            (fun () -> Setting.toggle setting),
            ?cli = cli
        )

    static member view() =
        Html.div
            [
                Settings.group (
                    Language.t.CompilationTarget,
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

                        Settings.note Language.t.SwitchingTargetNote
                    ]
                )

                Settings.group (
                    Language.t.Compiler,
                    [
                        Settings.toggle (
                            Store.typedArrays,
                            Language.t.TypedArrays,
                            Language.t.TypedArraysHelp,
                            cli = "--typedArrays"
                        )
                        Settings.toggle (
                            Store.defineDebug,
                            Language.t.DefineDebug,
                            Language.t.DefineDebugHelp,
                            cli = "--define DEBUG"
                        )
                    ]
                )

                Settings.group (
                    Language.t.Editor,
                    [
                        Settings.toggle (
                            Store.inlineDiagnostics,
                            Language.t.InlineDiagnostics,
                            Language.t.InlineDiagnosticsHelp
                        )

                        Settings.choice (
                            Language.t.Indentation,
                            Language.t.IndentationHelp,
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

                        Settings.choice (
                            Language.t.FontSize,
                            Language.t.FontSizeHelp,
                            [
                                12
                                13
                                14
                                16
                                18
                                20
                            ]
                            |> List.map (fun size ->
                                let isActive =
                                    Store.fontSize.Signal
                                    |> Signal.map (fun current ->
                                        current = size
                                    )

                                Settings.option (
                                    string size,
                                    isActive,
                                    fun () -> Store.fontSize.Set size
                                )
                            )
                        )
                    ]
                )

                Settings.group (
                    Language.t.Language,
                    [
                        Html.div
                            [
                                attr.className c.settings__options

                                yield!
                                    Language.all
                                    |> List.map (fun language ->
                                        Settings.option (
                                            language.NativeName,
                                            Signal.constant (
                                                language = Language.current
                                            ),
                                            fun () -> Language.change language
                                        )
                                    )
                            ]

                        Settings.note Language.t.LanguageNote
                    ]
                )

                Settings.group (
                    Language.t.ResetHeading,
                    [
                        Button.secondary (
                            Language.t.RestoreDefaults,
                            fun _ -> Store.restoreDefaults ()
                        )

                        Settings.note Language.t.RestoreDefaultsNote
                    ]
                )
            ]
