namespace REPL.State

open Fable.Ripple
open REPL.I18n

open type Glutinum.Web.Exports

type SidePanel =
    | ExamplesPanel
    | LibrariesPanel
    | SettingsPanel
    | CompilationPanel
    | AboutPanel

    member this.Title =
        match this with
        | ExamplesPanel -> Language.t.Examples
        | LibrariesPanel -> Language.t.Libraries
        | SettingsPanel -> Language.t.Settings
        | CompilationPanel -> Language.t.Compilation
        | AboutPanel -> Language.t.AboutTheRepl

    member this.Icon =
        match this with
        | ExamplesPanel -> Icons.books ()
        | LibrariesPanel -> Icons.packages ()
        | SettingsPanel -> Icons.settings ()
        | CompilationPanel -> Icons.stats ()
        | AboutPanel -> Icons.info ()

module Layout =

    let all =
        [
            ExamplesPanel
            LibrariesPanel
            SettingsPanel
            CompilationPanel
            AboutPanel
        ]

    let editorSplit = Setting.float "editor-split" 0.5
    let outputSplit = Setting.float "output-split" 0.5
    let problemsSplit = Setting.float "problems-split" 0.22

    let private sidebarOpen =
        Var.create (window.matchMedia "(min-width: 900px)").matches
    let private panel = Var.create ExamplesPanel

    let isSidebarOpen: Signal<bool> = sidebarOpen
    let currentPanel: Signal<SidePanel> = panel

    let closeSidebar () = sidebarOpen.Set false
    let toggleSidebar () = sidebarOpen.Set(not sidebarOpen.Value)

    let select (value: SidePanel) =
        if sidebarOpen.Value && panel.Value = value then
            sidebarOpen.Set false
        else
            panel.Set value
            sidebarOpen.Set true
