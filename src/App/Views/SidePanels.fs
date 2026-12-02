module REPL.Views.SidePanels

open Fable.Ripple
open Fable.Ripple.Dom
open REPL.Components.Sidebar
open REPL.Components.SidebarPanel
open REPL.State
open REPL.State.Session
open REPL.Views.About
open REPL.Views.Compilation
open REPL.Views.Examples
open REPL.Views.Libraries
open REPL.Views.Settings
open REPL.I18n

let private exampleActions =
    Html.show (
        Layout.currentPanel |> Signal.map (fun panel -> panel = ExamplesPanel),
        fun () ->
            Html.div
                [
                    attr.className c.``sidebar-panel__actions``

                    SidebarPanel.action (
                        Language.t.ExpandAllCategories,
                        Icons.expandAll (),
                        ExampleCategories.expandAll
                    )

                    SidebarPanel.action (
                        Language.t.CollapseAllCategories,
                        Icons.collapseAll (),
                        ExampleCategories.collapseAll
                    )
                ]
    )

let private compilation () =
    Html.div
        [
            Html.dynamic (fun () ->
                match Compiler.timings.Value with
                | None -> Compilation.note Language.t.NothingCompiledYet
                | Some timings ->
                    Compilation.view
                        [
                            {
                                Label = Language.t.Checker
                                Milliseconds = int timings.Checker
                            }
                            {
                                Label = Language.t.ParseAndCheck
                                Milliseconds = int timings.Parsing
                            }
                            {
                                Label = Language.t.FableTransform
                                Milliseconds = int timings.Transform
                            }
                        ]
            )
        ]

let private renderSidePanel (panel: SidePanel) =
    match panel with
    | ExamplesPanel -> Examples.view (currentExample, load)
    | LibrariesPanel ->
        Libraries.view (
            Compiler.presets,
            Compiler.currentPreset,
            Compiler.currentPackages,
            switchTo
        )
    | SettingsPanel -> Settings.view ()
    | CompilationPanel -> compilation ()
    | AboutPanel ->
        About.view
            [
                "REPL", Signal.constant REPL.Version.Repl
                "Fable", Compiler.fableVersion
            ]

let private rail () =
    Sidebar.sidebarRail (
        Layout.isSidebarOpen,
        [
            yield!
                Layout.all
                |> List.map (fun panel ->
                    let isActive =
                        Signal.map2
                            (fun isOpen current -> isOpen && current = panel)
                            Layout.isSidebarOpen
                            Layout.currentPanel

                    Sidebar.item (
                        panel.Title,
                        panel.Icon,
                        (fun _ -> Layout.select panel),
                        isActive = isActive
                    )
                )

            Sidebar.filler

            Sidebar.collapse (Layout.isSidebarOpen, Layout.toggleSidebar)
        ]
    )

let view () =
    Sidebar.sidebar
        [
            rail ()

            Html.show (
                Layout.isSidebarOpen,
                fun () ->
                    SidebarPanel.panel
                        [
                            SidebarPanel.header (
                                Layout.currentPanel |> Signal.map _.Title,
                                Layout.closeSidebar,
                                actions = exampleActions
                            )

                            SidebarPanel.body
                                [ Html.switch Layout.currentPanel renderSidePanel ]
                        ]
            )
        ]
