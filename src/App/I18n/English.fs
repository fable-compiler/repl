module REPL.I18n.English

let private count (singular: string) (plural: string) (count: int) =
    if count = 1 then
        $"1 %s{singular}"
    else
        $"%i{count} %s{plural}"

let strings: Strings =
    {
        Run = "Run"
        Compile = "Compile"
        Share = "Share"
        LinkCopied = "Link copied"
        Reset = "Reset"
        Loading = "Loading"
        LoadingSet = fun name -> $"Loading %s{name}"
        Unavailable = "Unavailable"
        Libraries = "Libraries"
        NoLibrarySet = "none"
        CompilesTo = "Compiles to"
        CompilationTarget = "Compilation target"
        MoreInSettings = "More in Settings"
        ReportAnIssue = "Report an issue"
        KeyboardShortcuts = "Keyboard shortcuts"
        ThemeSystem = "system"
        ThemeLight = "light"
        ThemeDark = "dark"
        ThemeToggle =
            fun current next -> $"Theme: %s{current} (switch to %s{next})"

        RunsInBrowser = "Runs in the browser."
        TypeScriptNote = "Output only - the browser only runs JavaScript."
        PythonNote = "Output only - needs a Python runtime to execute."
        RustNote = "Output only - needs cargo to execute."
        DartNote = "Output only - needs the Dart SDK to execute."
        BeamNote = "Output only - Erlang code that needs Erlang/OTP to execute."

        RippleBlurb = "Signals and fine-grained reactivity, with Thoth.Json."
        ReactBlurb = "React through Feliz, with Elmish and Thoth.Json."
        DefaultSetBlurb = "A library set the REPL can compile against."

        SwitchingTargetNote =
            "Switching target recompiles. Only JavaScript runs in the browser."
        Compiler = "Compiler"
        TypedArrays = "Typed arrays"
        TypedArraysHelp =
            "Compile F# arrays to JS typed arrays (Int32Array...) instead of plain arrays."
        DefineDebug = "Define DEBUG"
        DefineDebugHelp =
            "Adds the DEBUG symbol, enabling #if DEBUG blocks and assertions."
        Editor = "Editor"
        InlineDiagnostics = "Inline diagnostics"
        InlineDiagnosticsHelp =
            "Show compiler messages under the offending line."
        Indentation = "Indentation"
        IndentationHelp = "Number of spaces inserted by Tab."
        FontSize = "Font size"
        FontSizeHelp = "Size of the code text, in pixels."
        ResetHeading = "Reset"
        RestoreDefaults = "Restore defaults"
        RestoreDefaultsNote =
            "Puts everything on this panel back to its default. The theme, the language and the layout are not affected."
        Language = "Language"
        LanguageNote =
            "Changing the language reloads the page. Your code is kept."

        Examples = "Examples"
        Settings = "Settings"
        Compilation = "Compilation"
        AboutTheRepl = "About the REPL"
        ExpandAllCategories = "Expand all categories"
        CollapseAllCategories = "Collapse all categories"
        CollapseSidebar = "Collapse the sidebar"
        ExpandSidebar = "Expand the sidebar"
        ClosePanel = "Close the panel"
        OpenMark = "open"
        OutputOnly = "output only"

        NothingCompiledYet = "Nothing has been compiled yet."
        Checker = "Checker"
        ParseAndCheck = "Parse and check"
        FableTransform = "Fable transform"
        Total = "Total"
        Milliseconds = fun value -> $"%i{value} ms"

        AboutIntro =
            "The REPL compiles F# to JavaScript entirely in your browser. Nothing leaves the page unless you share a snippet."
        Documentation = "Documentation"
        SourceOnGitHub = "Source on GitHub"

        LibrariesIntro =
            "One set is loaded at a time. Switching takes a few seconds, keeps your code, and checks it again."
        LibrarySets = "Library sets"
        Packages = "Packages"
        WaitingForCompiler = "Waiting for the compiler."
        PackageOnNuget =
            fun name version ->
                $"%s{name} %s{version} on nuget.org, opens in a new tab"

        RunAndShare = "Run & share"
        Panels = "Panels"
        CompileAndRun = "Compile and run"
        SaveAndRun = "Save and run"
        ShareLink = "Share link"
        ToggleSidebar = "Toggle sidebar"
        Console = "Console"
        Shortcuts = "Shortcuts"
        CompletionList = "Completion list"
        RenameSymbol = "Rename symbol"
        GoToDefinition = "Go to definition"
        Find = "Find"
        IndentSelection = "Indent selection"
        ToggleComment = "Toggle comment"
        FootnoteMac = "Windows and Linux: use Ctrl in place of ⌘."
        FootnoteOther = "Mac: use ⌘ in place of Ctrl."

        Cut = "Cut"
        Copy = "Copy"
        Paste = "Paste"
        EditorActions = "Editor actions"

        Problems = "Problems"
        ErrorCount = count "error" "errors"
        WarningCount = count "warning" "warnings"
        ClearFilter = "Clear filter"
        MissingLibrary =
            fun name -> $"Those names are in the %s{name} library set."
        SwitchTo = fun name -> $"Switch to %s{name}"
        Dismiss = "Dismiss"
        ResizePanel = "Drag to resize the panel"
        ResizePanels = "Drag to resize panels"

        LivePreview = "Live preview"
        StatusCompiling = "Compiling"
        StatusFailed = "Failed"
        StatusCompiled = "Compiled"
        StatusIdle = "Idle"
        Generated = fun target -> $"Generated %s{target}"
        Imports = "Imports"
        UsedByYourCode = "Used by your code:"
        CloseFile = fun file -> $"Close %s{file}"
        FileNotLoaded =
            fun file reason -> $"Could not load %s{file}: %s{reason}"

        CopyFailed =
            "The link could not be copied. Copy it from the address bar."
        OpenedFirstExample =
            fun reason -> $"%s{reason} The first example is open instead."
        CodeUnchanged =
            fun reason -> $"%s{reason} The code on screen is unchanged."
        LinkCodeDamaged = "The F# code in this link is damaged."
        LinkHtmlDamaged = "The HTML in this link is damaged."
        LinkCssDamaged = "The CSS in this link is damaged."
        LinkHasNoCode = "This link has no F# code in it."
        LinkBadGist = "This link names a gist that does not exist."
        LinkDamaged =
            "This link is damaged, perhaps cut short when it was copied."
        GistNotFound = fun id -> $"There is no gist %s{id} on GitHub."
        GistUnavailable =
            fun id status ->
                $"GitHub did not send gist %s{id} (HTTP %i{status}). Try again later."
        GistHasNoFSharp = fun id -> $"Gist %s{id} has no F# file in it."

        SetNotSwapped =
            fun name message ->
                $"The library set could not be swapped, so %s{name} is still in use. %s{message}"
        SetNotLoaded =
            fun wanted holding message ->
                $"%s{wanted} could not be loaded, so %s{holding} is still in use. %s{message}"
    }
