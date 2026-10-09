module REPL.Views.Shortcuts

open Fable.Ripple.Dom
open REPL.Components.Button
open REPL.Components.Dialog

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

    /// The keycaps above are already drawn for the platform in use, so the note names the other.
    static member footnote() =
        Dialog.footnote (
            if Platform.isMac then
                "Windows and Linux: use Ctrl in place of \u2318."
            else
                "Mac: use \u2318 in place of Ctrl."
        )

    static member view() =
        Dialog.shortcutGrid
            [
                Shortcuts.group (
                    "Run & share",
                    [
                        "Compile and run",
                        [
                            Mod
                            Enter
                        ]
                        "Share link",
                        [
                            Mod
                            Shift
                            Named "S"
                        ]
                    ]
                )

                Shortcuts.group (
                    "Panels",
                    [
                        "Toggle sidebar",
                        [
                            Mod
                            Named "B"
                        ]
                        "Examples",
                        [
                            Mod
                            Named "K"
                        ]
                        "Console",
                        [
                            Mod
                            Named "J"
                        ]
                        "Shortcuts",
                        [
                            Mod
                            Named "?"
                        ]
                    ]
                )

                Shortcuts.group (
                    "Editor",
                    [
                        "Completion list",
                        [
                            Named "Ctrl"
                            Named "Space"
                        ]
                        "Rename symbol", [ Named "F2" ]
                        "Go to definition", [ Named "F12" ]
                        "Find",
                        [
                            Mod
                            Named "F"
                        ]
                        "Indent selection", [ Tab ]
                        "Toggle comment",
                        [
                            Mod
                            Named "/"
                        ]
                    ]
                )
            ]
