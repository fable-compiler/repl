module REPL.Views.OutputPanel

open Fable.Ripple
open Fable.Ripple.Dom
open Glutinum.Web
open type Glutinum.Web.Exports
open REPL.Components.CodeEditor
open REPL.Components.Console
open REPL.Components.Imports
open REPL.Components.Output
open REPL.Components.Panel
open REPL.Components.TargetMenu
open REPL.State
open REPL.I18n

module Store = REPL.State.Settings

let runsInBrowser = Store.target.Signal |> Signal.map _.RunsInBrowser

/// Nothing writes to the console for a target the browser cannot run.
let private shownTab =
    Signal.map2
        (fun tab runs ->
            if runs then
                tab
            else
                OutputTab.Generated
        )
        ImportedFiles.currentTab
        runsInBrowser

let private isShown (tab: OutputTab) =
    shownTab |> Signal.map (fun current -> current = tab)

let selectConsole () =
    if runsInBrowser.Peek() then
        ImportedFiles.select OutputTab.Console

let private menuOpen = Var.create false

let private importsMenu =
    {
        Id = "imports-menu"
        Anchor = ""
        Label = Language.t.Imports
        RowClass = c.imports__item
        ActiveClass = c.``imports__item--active``
    }

let private closeMenu () =
    menuOpen.Set false

    document.querySelector<HTMLElement> $".{c.imports__button}"
    |> Option.iter (fun button -> button.focus ())

let private hasImports =
    ImportedFiles.direct |> Signal.map (fun files -> not files.IsEmpty)

let private describe (url: string) =
    ImportedFiles.direct.Value
    |> List.tryFind (fun file -> file.Url = url)
    |> Option.defaultWith (fun () ->
        ImportedFiles.describe Compiler.fableVersion.Value url []
    )

let private importedTab (url: string) =
    let file = Signal.untracked (fun () -> describe url)
    let tab = OutputTab.Imported url

    let isAmbiguous =
        ImportedFiles.openFiles
        |> Signal.map (
            List.exists (fun other ->
                other <> url && other.EndsWith $"/%s{file.FileName}"
            )
        )

    Imports.tab (
        file,
        isShown tab,
        isAmbiguous,
        (fun () -> ImportedFiles.select tab),
        fun () -> ImportedFiles.close url
    )

let private tabs (target: REPL.Targets.Target) =
    Panel.tabs
        [
            Html.div
                [
                    attr.className c.imports__strip

                    Panel.tab (
                        [ Html.text Language.t.Console ],
                        isActive = isShown OutputTab.Console,
                        onClick =
                            fun _ -> ImportedFiles.select OutputTab.Console
                    )

                    Panel.tab (
                        [ Html.text (Language.t.Generated target.Name) ],
                        isActive = isShown OutputTab.Generated,
                        onClick =
                            fun _ -> ImportedFiles.select OutputTab.Generated
                    )

                    Html.each (
                        ImportedFiles.openFiles |> Signal.map Array.ofList,
                        id,
                        importedTab
                    )
                ]

            Html.show (
                hasImports,
                fun () ->
                    Imports.button (
                        ImportedFiles.direct |> Signal.map List.length,
                        importsMenu.Id,
                        menuOpen,
                        fun _ -> menuOpen.Set(not (menuOpen.Peek()))
                    )
            )
        ]

let private importsPopover () =
    let shown = shownTab.Peek()

    let groups =
        ImportedFiles.direct.Value
        |> List.groupBy _.Package
        |> List.map (fun (package, files) ->
            Imports.group (
                package,
                files
                |> List.map (fun file ->
                    Imports.item (
                        file,
                        (shown = OutputTab.Imported file.Url),
                        fun () ->
                            closeMenu ()
                            ImportedFiles.openFile file.Url None
                    )
                )
            )
        )

    TargetMenu.menu (closeMenu, groups, importsMenu)

let private importedFile (url: string) =
    Imports.view
        [
            Html.dynamic (fun () ->
                Imports.path (
                    describe url,
                    fun name -> ImportedFiles.openFile url (Some name)
                )
            )

            Html.dynamic (fun () ->
                match (ImportedFiles.contentOf url).Value with
                | FileContent.Loading -> Imports.message Language.t.Loading
                | FileContent.Failed reason ->
                    Imports.message (
                        Language.t.FileNotLoaded (describe url).Path reason
                    )
                | FileContent.Loaded text ->
                    CodeEditor.readOnly (
                        Signal.constant text,
                        Signal.constant Language.JavaScript,
                        Some url
                    )
            )
        ]

let outputPanel () =
    Panel.panel (
        c.output,
        [
            Panel.header
                [
                    Output.title Language.t.LivePreview
                    Panel.spacer
                    Html.dynamic (fun () ->
                        if Compiler.isBusy.Value then
                            Panel.statusRunning Language.t.StatusCompiling
                        elif Compiler.errorCount.Value > 0 then
                            Panel.statusFailed Language.t.StatusFailed
                        elif Compiler.timings.Value.IsSome then
                            Panel.status Language.t.StatusCompiled
                        else
                            Panel.status Language.t.StatusIdle
                    )
                ]

            Output.preview [ Output.frame Preview.page ]
        ]
    )

let consolePanel =
    Panel.panel (
        c.console,
        [
            Html.dynamic (fun () ->
                let target = Store.target.Signal.Value

                if target.RunsInBrowser then
                    tabs target
                else
                    Panel.header
                        [
                            Panel.title (Language.t.Generated target.Name)
                            Panel.spacer
                            Panel.hint target.Note
                        ]
            )

            Html.dynamic (fun () ->
                match shownTab.Value with
                | OutputTab.Generated ->
                    CodeEditor.readOnly (
                        Compiler.generated,
                        Store.target.Signal |> Signal.map Language.ofTarget,
                        None
                    )
                | OutputTab.Imported url -> importedFile url
                | OutputTab.Console ->
                    Console.body
                        [
                            Html.each (
                                Preview.log |> Signal.map Array.ofList,
                                (fun entry -> $"%s{entry.Time}:%s{entry.Text}"),
                                fun entry ->
                                    Console.row (
                                        entry.Time,
                                        entry.Text,
                                        match entry.Level with
                                        | LogLevel.Warning -> Warning
                                        | LogLevel.Error -> Error
                                        | LogLevel.Info -> Info
                                    )
                            )
                        ]
            )

            Html.show (
                Signal.map2 (&&) menuOpen hasImports,
                fun () -> TargetMenu.scrim (fun _ -> closeMenu ())
            )

            Html.show (
                Signal.map2 (&&) menuOpen hasImports,
                importsPopover
            )
        ]
    )
