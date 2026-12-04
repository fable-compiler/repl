module REPL.Views.Shell

open Fable.Ripple
open Fable.Ripple.Dom
open REPL.Components.CodeEditor
open REPL.Components.ContextMenu
open REPL.Components.Resizer
open REPL.State
open REPL.Views.OutputPanel
open REPL.I18n

let private workspace () =
    Html.main
        [
            attr.className c.app__main

            attr.styleProperty (
                "--split-left",
                Layout.editorSplit.Signal |> Signal.map (fun left -> $"%.4f{left}")
            )

            attr.styleProperty (
                "--split-right",
                Layout.editorSplit.Signal
                |> Signal.map (fun left -> $"%.4f{1. - left}")
            )

            Html.div
                [
                    attr.classes
                        [
                            c.app__column
                            c.``app__column--editor``
                        ]

                    EditorPanel.view
                ]

            Layout.editorSplit
            |> grip
                c.``app__grip--vertical``
                Language.t.ResizePanels
                (fun ev bounds -> (ev.clientX - bounds.left) / bounds.width)

            Html.div
                [
                    attr.classes
                        [
                            c.app__column
                            c.``app__column--output``
                        ]

                    attr.styleProperty (
                        "--output-basis",
                        Layout.outputSplit.Signal |> Signal.map percent
                    )

                    Html.show (runsInBrowser, outputPanel)

                    Html.show (
                        runsInBrowser,
                        fun () ->
                            Layout.outputSplit
                            |> grip
                                c.``app__grip--horizontal``
                                Language.t.ResizePanels
                                (fun ev bounds ->
                                    (ev.clientY - bounds.top) / bounds.height
                                )
                    )

                    consolePanel
                ]
        ]

let private editorMenu () =
    let x, y = EditorMenu.position ()

    ContextMenu.scrim (
        EditorMenu.close,
        [ ContextMenu.menu (x, y, EditorMenu.close, EditorMenu.items) ]
    )

let view () =
    Html.div
        [
            attr.className c.app

            Html.div [ attr.className c.app__hairline ]

            Header.view ()

            Html.div
                [
                    attr.className c.app__body

                    SidePanels.view ()

                    workspace ()
                ]

            Html.show (REPL.Keyboard.shortcutsOpen, REPL.Keyboard.shortcutsDialog)

            Html.show (EditorMenu.isOpen, editorMenu)
        ]
