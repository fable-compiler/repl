module Main

open Fable.Ripple
open Fable.Ripple.Dom
open Fable.Core
open Fable.Core.JsInterop
open REPL.Components.Button
open REPL.Components.CodeEditor
open REPL.Components.Panel
open REPL.Components.Navbar
open REPL.Components.TargetMenu
open REPL.Components.ContextMenu
open REPL.Components.TargetOption
open REPL.Components.PresetOption
open REPL.Components.Sidebar
open REPL.Components.SidebarPanel
open REPL.Components.Editor
open REPL.Components.Output
open REPL.Components.Console
open REPL.Components.Problems
open REPL.Components.Dialog
open REPL.Targets
open REPL.State
open REPL.Worker.Protocol
open Glutinum.Web
open type Glutinum.Web.Exports

module Store = REPL.State.Settings

open REPL.Views.Examples
open REPL.Views.Libraries
open REPL.Views.Settings
open REPL.Views.Compilation
open REPL.Views.About
open REPL.Views.Shortcuts

importSideEffects "./css/base.css"

let outputBasis =
    Layout.outputSplit.Signal |> Signal.map (fun r -> $"%.4f{r * 100.}%%")


let problemsHeight =
    Layout.problemsSplit.Signal |> Signal.map (fun r -> $"%.4f{r * 100.}%%")

let resizer
    (tooltip: string)
    (ratioOf: PointerEvent -> DOMRect -> float)
    (target: Setting<float>)
    =
    let initial = target.Value
    let mutable isDragging = false

    let gripOf (ev: PointerEvent) = ev.currentTarget.Value :?> HTMLElement

    let stop (ev: PointerEvent) =
        if isDragging then
            (gripOf ev).releasePointerCapture ev.pointerId
            isDragging <- false

    Html.fragment
        [
            attr.title tooltip

            on.pointerDown (fun ev ->
                (gripOf ev).setPointerCapture ev.pointerId
                isDragging <- true
                ev.preventDefault ()
            )

            on.pointerMove (fun ev ->
                if isDragging then
                    let bounds =
                        (gripOf ev).parentElement.Value.getBoundingClientRect()

                    target.Set(ratioOf ev bounds)
            )

            on.pointerUp stop
            on.pointerCancel stop

            on.dblClick (fun _ -> target.Set initial)
        ]

type private ActiveFile =
    | FSharpFile
    | HtmlFile
    | CssFile

let private activeFile = Var.create FSharpFile

let private html = Var.create REPL.Examples.defaultHtml

/// A link carries code and nothing else, so what the page opens with is that code and not a
/// sample: no stylesheet of its own, and nothing for the Examples panel to mark as current.
let private isShared = window.location.hash.Contains "code="

let private css =
    Var.create (
        if isShared then
            ""
        else
            REPL.Examples.first.Css
    )

let private currentExample =
    Var.create (
        if isShared then
            ""
        else
            REPL.Examples.firstKey
    )

let private targetMenuOpen = Var.create false

let private presetMenuOpen = Var.create false

let private defaultCode = REPL.Examples.first.Code

/// The code is carried in the fragment, so a link needs no server. The library set goes with
/// it: a snippet only compiles against the libraries it was written for.
let private fragment =
    window.location.hash.TrimStart '#'
    |> fun hash -> hash.Split '&'
    |> Array.choose (fun part ->
        match part.Split([| '=' |], 2) with
        | [| key; value |] -> Some(key, value)
        | _ -> None
    )
    |> Map.ofArray

let private sharedCode =
    fragment
    |> Map.tryFind "code"
    |> Option.bind (fun value ->
        try
            Some(LZString.decompressFromEncodedURIComponent value)
        with _ ->
            None
    )

let private sharedPreset = fragment |> Map.tryFind "libs"

let private code = Var.create (sharedCode |> Option.defaultValue defaultCode)


/// Nothing compiled against the set being left is worth keeping on screen, and a rejected
/// switch has already put the status back to what it holds.
let private switchTo (preset: REPL.Presets.Preset) =
    Preview.reset ()
    currentExample.Set ""

    Compiler.load preset
    |> Promise.map (fun () -> Compiler.compile (code.Peek()))
    |> Promise.catchEnd ignore


let private shortcutsOpen = Var.create false

/// Closing puts focus back on the button that opened it, as a dialog is expected to.
let private closeShortcuts () =
    shortcutsOpen.Set false

    document.querySelector $".{c.navbar__tail} .{c.``button--icon``}"
    |> Option.iter (fun button -> (unbox<HTMLElement> button).focus())

let private shortcutsDialog () =
    Dialog.scrim (
        [
            Dialog.dialog (
                "Keyboard shortcuts",
                [
                    Dialog.header ("Keyboard shortcuts", closeShortcuts)
                    Shortcuts.view ()
                    Shortcuts.footnote ()
                ],
                isWide = true
            )
        ],
        onClick =
            fun event ->
                if event.target = event.currentTarget then
                    closeShortcuts ()
    )

let private editorMenu () =
    let x, y = EditorMenu.position ()

    ContextMenu.scrim (
        EditorMenu.close,
        [ ContextMenu.menu (x, y, EditorMenu.close, EditorMenu.items) ]
    )

let private targetPopover =
    {
        Id = "target-menu"
        Anchor = "target-anchor"
        Label = "Compilation target"
        RowClass = c.``target-option``
        ActiveClass = c.``target-option--active``
    }

let private presetPopover =
    {
        Id = "preset-menu"
        Anchor = "preset-anchor"
        Label = "Libraries"
        RowClass = c.``preset-option``
        ActiveClass = c.``preset-option--active``
    }

/// Closing by any route puts focus back where it came from, as a menu is expected to.
let private closeMenu (popover: Popover) (isOpen: Var<bool>) () =
    isOpen.Set false

    document.querySelector $"#{popover.Anchor} .{c.navbar__chip}"
    |> Option.iter (fun chip -> (unbox<HTMLElement> chip).focus())

let private closeTargetMenu = closeMenu targetPopover targetMenuOpen

let private closePresetMenu = closeMenu presetPopover presetMenuOpen

let private targetMenu () =
    TargetMenu.menu (
        closeTargetMenu,
        [
            TargetMenu.heading "Compiles to"

            TargetMenu.list (
                Target.all
                |> List.map (fun target ->
                    let isActive =
                        Store.target.Signal
                        |> Signal.map (fun current -> current = target)

                    TargetOption.option (
                        target,
                        isActive = isActive,
                        onClick =
                            fun target ->
                                Store.target.Set target
                                closeTargetMenu ()
                    )
                )
            )

            TargetMenu.footer (
                "More in Settings",
                fun _ ->
                    closeTargetMenu ()
                    Layout.select SettingsPanel
            )
        ],
        targetPopover
    )

let private presetMenu () =
    TargetMenu.menu (
        closePresetMenu,
        [
            TargetMenu.heading "Libraries"

            Html.each (
                Compiler.presets |> Signal.map Array.ofList,
                _.Name,
                fun preset ->
                    let isActive =
                        Compiler.currentPreset
                        |> Signal.map (fun current -> current = Some preset)

                    PresetOption.option (
                        preset,
                        isActive,
                        fun preset ->
                            switchTo preset
                            closePresetMenu ()
                    )
            )
            |> List.singleton
            |> TargetMenu.list
        ],
        presetPopover
    )

/// Only the Examples panel has categories to fold, so the slot is empty for the others.
let private exampleActions =
    Html.show (
        Layout.currentPanel |> Signal.map (fun panel -> panel = ExamplesPanel),
        fun () ->
            Html.div
                [
                    attr.className c.``sidebar-panel__actions``

                    SidebarPanel.action (
                        "Expand all categories",
                        Icons.expandAll (),
                        ExampleCategories.expandAll
                    )

                    SidebarPanel.action (
                        "Collapse all categories",
                        Icons.collapseAll (),
                        ExampleCategories.collapseAll
                    )
                ]
    )

let private renderSidePanel
    (onPick: string -> REPL.Examples.Example -> unit)
    (panel: SidePanel)
    =
    match panel with
    | ExamplesPanel -> Examples.view (currentExample, onPick)
    | LibrariesPanel ->
        Libraries.view (
            Compiler.presets,
            Compiler.currentPreset,
            Compiler.currentPackages,
            switchTo
        )
    | SettingsPanel -> Settings.view ()
    | CompilationPanel ->
        Html.div
            [
                Html.dynamic (fun () ->
                    match Compiler.timings.Value with
                    | None -> Compilation.note "Nothing has been compiled yet."
                    | Some timings ->
                        Compilation.view
                            [
                                {
                                    Label = "Checker"
                                    Milliseconds = int timings.Checker
                                }
                                {
                                    Label = "Parse and check"
                                    Milliseconds = int timings.Parsing
                                }
                                {
                                    Label = "Fable transform"
                                    Milliseconds = int timings.Transform
                                }
                            ]
                )
            ]
    | AboutPanel -> About.view [ "Fable", Compiler.fableVersion ]


let private showGenerated = Var.create false

let private onlyErrors = Var.create false
let private onlyWarnings = Var.create false

/// With neither chip picked everything shows; picking one narrows to it.
let private visibleDiagnostics =
    Signal.map2
        (fun (diagnostics: Diagnostic[]) (errors, warnings) ->
            if errors = warnings then
                diagnostics
            else
                diagnostics
                |> Array.filter (fun diagnostic -> diagnostic.IsError = errors)
        )
        Compiler.diagnostics
        (Signal.map2 (fun e w -> e, w) onlyErrors onlyWarnings)

/// FCS quotes the name it could not resolve. Every one of these reads "... 'Feliz' is not
/// defined", so the quoted part is the only thing worth matching on.
let private undefinedName (diagnostic: Diagnostic) =
    if diagnostic.Code <> "FS0039" then
        None
    else
        match diagnostic.Message.Split '\'' with
        | [| _; name; _ |] -> Some name
        | _ -> None

/// The library set that would resolve the errors on screen, when they all point at the same
/// one. Nothing is suggested while they disagree: the code would need more than a switch.
let private missingLibraries =
    Compiler.diagnostics
    |> Signal.map (fun diagnostics ->
        let holders =
            diagnostics
            |> Array.filter _.IsError
            |> Array.choose (undefinedName >> Option.bind Compiler.holderOf)
            |> Array.distinct

        match holders with
        | [| holder |] -> Some holder
        | _ -> None
    )

let private shareLabel = Var.create "Share"

let private share _ =
    let encoded = LZString.compressToEncodedURIComponent code.Value

    let libs =
        Compiler.currentPreset.Value
        |> Option.map (fun preset -> $"libs=%s{preset.Name}&")
        |> Option.defaultValue ""

    window.history.pushState (null, "", $"#%s{libs}code=%s{encoded}")

    window.navigator.clipboard.writeText window.location.href
    |> Promise.iter (fun () -> shareLabel.Set "Link copied")
    |> ignore

    JS.setTimeout (fun () -> shareLabel.Set "Share") 2000 |> ignore

let private load (key: string) (example: REPL.Examples.Example) =
    code.Set example.Code
    CodeEditor.replace example.Code
    html.Set example.Html
    css.Set example.Css
    activeFile.Set FSharpFile
    currentExample.Set key
    Compiler.clear ()
    Preview.reset ()

    match example.Preset with
    | Some preset ->
        Compiler.load preset
        |> Promise.map (fun () -> Compiler.compile example.Code)
        |> Promise.catchEnd ignore
    | None -> Compiler.compile example.Code

let private reset _ =
    load REPL.Examples.firstKey REPL.Examples.first
    window.history.replaceState (null, "", window.location.pathname)

let private run _ = Compiler.compile code.Value

let private editorPanel =
    Panel.panel (
        c.editor,
        [
            attr.ref (fun (el: HTMLElement) ->
                let style = el.style

                Signal.autorun (fun () ->
                    style.setProperty (
                        "--problems-height",
                        Some problemsHeight.Value
                    )
                )
            )

            Panel.tabs
                [
                    let tab (dot: DomItem) (name: string) file =
                        Panel.tab (
                            [
                                dot
                                Html.text name
                            ],
                            isActive =
                                (activeFile
                                 |> Signal.map (fun current -> current = file)),
                            onClick = fun _ -> activeFile.Set file
                        )

                    tab Editor.fileDotFs "Program.fs" FSharpFile
                    tab Editor.fileDotHtml "index.html" HtmlFile
                    tab Editor.fileDotCss "style.css" CssFile

                    Panel.spacer
                ]

            // All three stay mounted: each owns its CodeMirror instance and its history.
            Editor.surface
                [
                    Html.div
                        [
                            attr.className c.editor__file
                            attr.toggleClass (
                                c.``editor__file--hidden``,
                                activeFile
                                |> Signal.map (fun f -> f <> FSharpFile)
                            )

                            CodeEditor.editor (code, Store.indentSize.Signal)
                        ]

                    Html.div
                        [
                            attr.className c.editor__file
                            attr.toggleClass (
                                c.``editor__file--hidden``,
                                activeFile
                                |> Signal.map (fun f -> f <> HtmlFile)
                            )

                            CodeEditor.plain (
                                html,
                                Language.Html,
                                Store.indentSize.Signal
                            )
                        ]

                    Html.div
                        [
                            attr.className c.editor__file
                            attr.toggleClass (
                                c.``editor__file--hidden``,
                                activeFile |> Signal.map (fun f -> f <> CssFile)
                            )

                            CodeEditor.plain (
                                css,
                                Language.Css,
                                Store.indentSize.Signal
                            )
                        ]
                ]

            Html.div
                [
                    attr.classes
                        [
                            c.app__grip
                            c.``app__grip--flush``
                        ]

                    Layout.problemsSplit
                    |> resizer
                        "Drag to resize the panel"
                        (fun ev bounds ->
                            (bounds.bottom - ev.clientY) / bounds.height
                        )
                ]

            Problems.header
                [
                    Problems.title "Problems"

                    Html.dynamic (fun () ->
                        Problems.errorFilter (
                            plural Compiler.errorCount.Value "error",
                            isActive = onlyErrors,
                            onClick =
                                fun _ ->
                                    onlyWarnings.Set false
                                    onlyErrors.Set(not onlyErrors.Value)
                        )
                    )

                    Html.dynamic (fun () ->
                        Problems.warningFilter (
                            plural Compiler.warningCount.Value "warning",
                            isActive = onlyWarnings,
                            onClick =
                                fun _ ->
                                    onlyErrors.Set false
                                    onlyWarnings.Set(not onlyWarnings.Value)
                        )
                    )

                    Html.span [ attr.className c.panel__spacer ]

                    Html.show (
                        Signal.map2
                            (fun errors warnings -> errors || warnings)
                            onlyErrors
                            onlyWarnings,
                        fun () ->
                            Problems.clear (
                                "Clear filter",
                                fun _ ->
                                    onlyErrors.Set false
                                    onlyWarnings.Set false
                            )
                    )
                ]

            Html.dynamic (fun () ->
                match missingLibraries.Value with
                | Some holder ->
                    Problems.hint (
                        $"Those names are in the %s{holder.Name} library set.",
                        $"Switch to %s{holder.Name}",
                        fun () -> switchTo holder
                    )
                | None -> Html.none
            )

            Problems.body
                [
                    Html.each (
                        visibleDiagnostics,
                        (fun diagnostic ->
                            $"%s{diagnostic.Location}:%s{diagnostic.Message}"
                        ),
                        fun diagnostic ->
                            Problems.row (
                                diagnostic.Message,
                                diagnostic.Location,
                                code = diagnostic.Code,
                                isWarning = not diagnostic.IsError,
                                onClick =
                                    fun () ->
                                        CodeEditor.reveal (
                                            diagnostic.StartLine,
                                            diagnostic.StartColumn
                                        )
                            )
                    )
                ]
        ]
    )

let private runsInBrowser = Store.target.Signal |> Signal.map _.RunsInBrowser

/// Nothing writes to the console for a target the browser cannot run.
let private isGenerated =
    Signal.map2
        (fun wanted runs -> wanted || not runs)
        showGenerated
        runsInBrowser

let private selectConsole () =
    if runsInBrowser.Peek() then
        showGenerated.Set false

let private outputPanel () =
    Panel.panel (
        c.output,
        [
            Panel.header
                [
                    Output.title "Live preview"
                    Panel.spacer
                    Html.dynamic (fun () ->
                        Panel.status (
                            if Compiler.isBusy.Value then
                                "Compiling"
                            elif Compiler.errorCount.Value > 0 then
                                "Failed"
                            elif Compiler.timings.Value.IsSome then
                                "Compiled"
                            else
                                "Idle"
                        )
                    )
                ]

            Output.preview [ Output.frame Preview.page ]
        ]
    )

let private consolePanel =
    Panel.panel (
        c.console,
        [
            Html.dynamic (fun () ->
                let target = Store.target.Signal.Value

                if target.RunsInBrowser then
                    Panel.tabs
                        [
                            Panel.tab (
                                [ Html.text "Console" ],
                                isActive = (isGenerated |> Signal.map not),
                                onClick = fun _ -> showGenerated.Set false
                            )
                            Panel.tab (
                                [ Html.text $"Generated %s{target.Name}" ],
                                isActive = isGenerated,
                                onClick = fun _ -> showGenerated.Set true
                            )
                        ]
                else
                    Panel.header
                        [
                            Panel.title $"Generated %s{target.Name}"
                            Panel.spacer
                            Panel.hint target.Note
                        ]
            )

            Html.dynamic (fun () ->
                if isGenerated.Value then
                    CodeEditor.readOnly (
                        Compiler.generated,
                        Store.target.Signal |> Signal.map Language.ofTarget
                    )
                else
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
        ]
    )

let main =
    Html.main
        [
            attr.className c.app__main

            attr.ref (fun (el: HTMLElement) ->
                let style = el.style

                Signal.autorun (fun () ->
                    let left = Layout.editorSplit.Signal.Value
                    style.setProperty ("--split-left", Some $"%.4f{left}")

                    style.setProperty (
                        "--split-right",
                        Some $"%.4f{1. - left}"
                    )
                )
            )

            Html.div
                [
                    attr.classes
                        [
                            c.app__column
                            c.``app__column--editor``
                        ]

                    editorPanel
                ]

            Html.div
                [
                    attr.classes
                        [
                            c.app__grip
                            c.``app__grip--vertical``
                        ]

                    Layout.editorSplit
                    |> resizer
                        "Drag to resize panels"
                        (fun ev bounds ->
                            (ev.clientX - bounds.left) / bounds.width
                        )
                ]

            Html.div
                [
                    attr.classes
                        [
                            c.app__column
                            c.``app__column--output``
                        ]

                    attr.ref (fun (el: HTMLElement) ->
                        let style = el.style

                        Signal.autorun (fun () ->
                            style.setProperty (
                                "--output-basis",
                                Some outputBasis.Value
                            )
                        )
                    )

                    Html.show (runsInBrowser, outputPanel)

                    Html.show (
                        runsInBrowser,
                        fun () ->
                            Html.div
                                [
                                    attr.classes
                                        [
                                            c.app__grip
                                            c.``app__grip--horizontal``
                                        ]

                                    Layout.outputSplit
                                    |> resizer
                                        "Drag to resize panels"
                                        (fun ev bounds ->
                                            (ev.clientY - bounds.top)
                                            / bounds.height
                                        )
                                ]
                    )

                    consolePanel
                ]
        ]

let view () =

    let themeOption (theme: Theme) =
        let isActive =
            Theme.current |> Signal.map (fun current -> theme = current)

        Navbar.themeOption (theme.Icon, isActive, fun () -> Theme.set theme)

    Html.div
        [
            attr.className c.app

            Html.div [ attr.className c.app__hairline ]

            Navbar.navbar
                [
                    Navbar.brand
                        [
                            Navbar.wordmark "Fable"
                            Navbar.product "REPL"
                            Navbar.version (
                                Signal.map2
                                    (fun (status: CompilerStatus) version ->
                                        match status with
                                        | Starting _ -> "Loading"
                                        | Switching(_, wanted) ->
                                            $"Loading %s{wanted.Name}"
                                        | Failed _ -> "Unavailable"
                                        | Ready _ ->
                                            if version = "" then
                                                ""
                                            else
                                                $"v%s{version}"
                                    )
                                    Compiler.currentStatus
                                    Compiler.fableVersion,
                                isLoading =
                                    (Compiler.currentStatus
                                     |> Signal.map _.IsLoading),
                                hasFailed =
                                    (Compiler.currentStatus
                                     |> Signal.map (fun status ->
                                         match status with
                                         | Failed _ -> true
                                         | _ -> false
                                     ))
                            )
                        ]

                    Navbar.start
                        [
                            Button.onBrandPrimary (
                                Store.target.Signal
                                |> Signal.map (fun target ->
                                    if target.RunsInBrowser then
                                        "Run"
                                    else
                                        "Compile"
                                ),
                                run,
                                isBusy = Compiler.isBusy,
                                shortcut = Shortcut.modEnter,
                                icon = Icons.play ()
                            )
                            Html.dynamic (fun () ->
                                Button.onBrand (shareLabel.Value, share)
                            )

                            Button.onBrand ("Reset", reset)
                        ]

                    Navbar.tail
                        [
                            Navbar.targetAnchor (
                                presetPopover.Anchor,
                                [
                                    Navbar.chip (
                                        "Libraries",
                                        Compiler.currentPreset
                                        |> Signal.map (
                                            Option.map _.Name
                                            >> Option.defaultValue "none"
                                        ),
                                        presetPopover.Id,
                                        isLoading =
                                            (Compiler.currentStatus
                                             |> Signal.map _.IsLoading),
                                        isOpen = presetMenuOpen,
                                        onClick =
                                            fun _ ->
                                                presetMenuOpen.Set(
                                                    not presetMenuOpen.Value
                                                )
                                    )

                                    Html.show (
                                        presetMenuOpen,
                                        fun () ->
                                            TargetMenu.scrim (fun _ ->
                                                closePresetMenu ()
                                            )
                                    )

                                    Html.show (presetMenuOpen, presetMenu)
                                ]
                            )

                            Navbar.targetAnchor (
                                targetPopover.Anchor,
                                [
                                    Navbar.chip (
                                        "Compiles to",
                                        Store.target.Signal
                                        |> Signal.map (fun target ->
                                            target.Name
                                        ),
                                        targetPopover.Id,
                                        isRunnable =
                                            (Store.target.Signal
                                             |> Signal.map (fun target ->
                                                 target.RunsInBrowser
                                             )),
                                        isOpen = targetMenuOpen,
                                        onClick =
                                            fun _ ->
                                                targetMenuOpen.Set(
                                                    not targetMenuOpen.Value
                                                )
                                    )

                                    Html.show (
                                        targetMenuOpen,
                                        fun () ->
                                            TargetMenu.scrim (fun _ ->
                                                closeTargetMenu ()
                                            )
                                    )

                                    Html.show (targetMenuOpen, targetMenu)
                                ]
                            )

                            Navbar.link (
                                "Report an issue",
                                "https://github.com/fable-compiler/repl/issues"
                            )

                            Button.iconOnBrand (
                                Icons.keyboard (),
                                (fun _ -> shortcutsOpen.Set true),
                                "Keyboard shortcuts"
                            )

                            Navbar.theme
                                [ yield! Theme.all |> List.map themeOption ]
                        ]
                ]

            Html.div
                [
                    attr.className c.app__body

                    Sidebar.sidebar
                        [
                            Sidebar.sidebarRail (
                                Layout.isSidebarOpen,
                                [
                                    yield!
                                        Layout.all
                                        |> List.map (fun panel ->
                                            let isActive =
                                                Signal.map2
                                                    (fun isOpen current ->
                                                        isOpen
                                                        && current = panel
                                                    )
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

                                    Sidebar.collapse (
                                        Layout.isSidebarOpen,
                                        Layout.toggleSidebar
                                    )
                                ]
                            )

                            Html.show (
                                Layout.isSidebarOpen,
                                fun () ->
                                    SidebarPanel.panel
                                        [
                                            SidebarPanel.header (
                                                Layout.currentPanel
                                                |> Signal.map (fun panel ->
                                                    panel.Title
                                                ),
                                                Layout.closeSidebar,
                                                actions = exampleActions
                                            )

                                            SidebarPanel.body
                                                [
                                                    Html.switch
                                                        Layout.currentPanel
                                                        (renderSidePanel load)
                                                ]
                                        ]
                            )
                        ]

                    main
                ]

            Html.show (shortcutsOpen, shortcutsDialog)

            Html.show (EditorMenu.isOpen, editorMenu)
        ]

// Captured, because CodeMirror binds Mod-Enter to inserting a blank line and would
// otherwise do that as well when the shortcut is pressed inside the editor.
window.addEventListener (
    "keydown",
    (fun event ->
        let event = unbox<KeyboardEvent> event

        let isMod =
            if Platform.isMac then
                event.metaKey
            else
                event.ctrlKey

        let handle action =
            event.preventDefault ()
            event.stopPropagation ()
            action ()

        if event.key = "Escape" && shortcutsOpen.Peek() then
            handle closeShortcuts
        // Which keys carry a question mark is up to the layout.
        elif isMod && not event.altKey && event.key = "?" then
            handle (fun () ->
                if shortcutsOpen.Peek() then
                    closeShortcuts ()
                else
                    shortcutsOpen.Set true
            )
        elif isMod && not event.altKey && event.shiftKey then
            match event.key with
            | "s"
            | "S" -> handle (fun () -> share ())
            | _ -> ()
        elif isMod && not event.altKey && not event.shiftKey then
            match event.key with
            | "Enter" ->
                if not (Compiler.isBusy.Peek()) then
                    handle (fun () -> run ())
            | "b"
            | "B" -> handle Layout.toggleSidebar
            | "k"
            | "K" -> handle (fun () -> Layout.select ExamplesPanel)
            | "j"
            | "J" -> handle selectConsole
            | _ -> ()
    ),
    true
)

window.addEventListener (
    "message",
    fun event ->
        let data: obj = event?data

        if
            not (isNullOrUndefined data)
            && unbox<string> data?source = "fable-repl-preview"
        then
            let level =
                match unbox<string> data?level with
                | "warn" -> LogLevel.Warning
                | "error" -> LogLevel.Error
                | _ -> LogLevel.Info

            Preview.append level (unbox<string> data?text)
)

// A successful compile for a browser target becomes the page the preview runs.
Signal.autorun (fun () ->
    let code = Compiler.generated.Value

    if code <> "" && Store.target.Value.RunsInBrowser then
        Preview.show code html.Value css.Value
)

// A target change leaves the last output in the wrong language, so it is compiled again.
Signal.autorun (fun () ->
    Store.target.Signal.Value |> ignore

    Compiler.clear ()
    Preview.reset ()
    Compiler.compile (code.Peek())
)


Theme.start ()

/// A compile is dropped while the compiler is still starting, so the code the page opened
/// with waits here for it. Only the first time: every switch compiles on its own.
let mutable private hasRun = false

Signal.autorun (fun () ->
    if Compiler.currentStatus.Value.IsReady && not hasRun then
        hasRun <- true
        Compiler.compile (code.Peek())
)

Compiler.start (
    sharedPreset
    |> Option.orElse (REPL.Examples.first.Preset |> Option.map _.Name)
    |> Option.orElse (Some REPL.Presets.opening.Name)
)

Compiler.watch code 400

Html.mount "root" view |> ignore
