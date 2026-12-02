module REPL.Views.Shortcuts

open Fable.Ripple.Dom
open REPL.Components.Button
open REPL.Components.Dialog
open REPL.I18n

type Shortcuts =

    static member private group(title: string, rows: (string * Key list) list) =
        Dialog.shortcutGroup
            [
                Dialog.shortcutTitle title

                yield!
                    rows
                    |> List.map (fun (what, keys) ->
                        Dialog.shortcutRow (what, Shortcut.keys keys)
                    )
            ]

    static member footnote() =
        Dialog.footnote (
            if Platform.isMac then
                Language.t.FootnoteMac
            else
                Language.t.FootnoteOther
        )

    static member view() =
        Dialog.shortcutGrid
            [
                Shortcuts.group (
                    Language.t.RunAndShare,
                    [
                        Language.t.CompileAndRun,
                        [
                            Mod
                            Enter
                        ]
                        Language.t.SaveAndRun,
                        [
                            Mod
                            Named "S"
                        ]
                        Language.t.ShareLink,
                        [
                            Mod
                            Shift
                            Named "S"
                        ]
                    ]
                )

                Shortcuts.group (
                    Language.t.Panels,
                    [
                        Language.t.ToggleSidebar,
                        [
                            Mod
                            Named "B"
                        ]
                        Language.t.Examples,
                        [
                            Mod
                            Named "K"
                        ]
                        Language.t.Console,
                        [
                            Mod
                            Named "J"
                        ]
                        Language.t.Shortcuts,
                        [
                            Mod
                            Named "?"
                        ]
                    ]
                )

                Shortcuts.group (
                    Language.t.Editor,
                    [
                        Language.t.CompletionList,
                        [
                            Named "Ctrl"
                            Named "Space"
                        ]
                        Language.t.RenameSymbol, [ Named "F2" ]
                        Language.t.GoToDefinition, [ Named "F12" ]
                        Language.t.Find,
                        [
                            Mod
                            Named "F"
                        ]
                        Language.t.IndentSelection, [ Tab ]
                        Language.t.ToggleComment,
                        [
                            Mod
                            Named "/"
                        ]
                    ]
                )
            ]
