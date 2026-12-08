namespace REPL.I18n

type Strings =
    {
        Run: string
        Compile: string
        Share: string
        LinkCopied: string
        Reset: string
        Loading: string
        LoadingSet: string -> string
        Unavailable: string
        Libraries: string
        NoLibrarySet: string
        CompilesTo: string
        CompilationTarget: string
        MoreInSettings: string
        ReportAnIssue: string
        KeyboardShortcuts: string
        ThemeSystem: string
        ThemeLight: string
        ThemeDark: string
        ThemeToggle: string -> string -> string

        RunsInBrowser: string
        TypeScriptNote: string
        PythonNote: string
        RustNote: string
        DartNote: string
        BeamNote: string

        RippleBlurb: string
        ReactBlurb: string
        DefaultSetBlurb: string

        SwitchingTargetNote: string
        Compiler: string
        TypedArrays: string
        TypedArraysHelp: string
        DefineDebug: string
        DefineDebugHelp: string
        Editor: string
        InlineDiagnostics: string
        InlineDiagnosticsHelp: string
        Indentation: string
        IndentationHelp: string
        FontSize: string
        FontSizeHelp: string
        ResetHeading: string
        RestoreDefaults: string
        RestoreDefaultsNote: string
        Language: string
        LanguageNote: string

        Examples: string
        Settings: string
        Compilation: string
        AboutTheRepl: string
        ExpandAllCategories: string
        CollapseAllCategories: string
        CollapseSidebar: string
        ExpandSidebar: string
        ClosePanel: string
        OpenMark: string
        OutputOnly: string

        NothingCompiledYet: string
        Checker: string
        ParseAndCheck: string
        FableTransform: string
        Total: string
        Milliseconds: int -> string

        AboutIntro: string
        Documentation: string
        SourceOnGitHub: string

        LibrariesIntro: string
        LibrarySets: string
        Packages: string
        WaitingForCompiler: string
        PackageOnNuget: string -> string -> string

        RunAndShare: string
        Panels: string
        CompileAndRun: string
        SaveAndRun: string
        ShareLink: string
        ToggleSidebar: string
        Console: string
        Shortcuts: string
        CompletionList: string
        RenameSymbol: string
        GoToDefinition: string
        Find: string
        IndentSelection: string
        ToggleComment: string
        FootnoteMac: string
        FootnoteOther: string

        Cut: string
        Copy: string
        Paste: string
        EditorActions: string

        Problems: string
        ErrorCount: int -> string
        WarningCount: int -> string
        ClearFilter: string
        MissingLibrary: string -> string
        SwitchTo: string -> string
        Dismiss: string
        ResizePanel: string
        ResizePanels: string

        LivePreview: string
        StatusCompiling: string
        StatusFailed: string
        StatusCompiled: string
        StatusIdle: string
        Generated: string -> string
        Imports: string
        UsedByYourCode: string
        CloseFile: string -> string
        FileNotLoaded: string -> string -> string

        CopyFailed: string
        OpenedFirstExample: string -> string
        CodeUnchanged: string -> string
        LinkCodeDamaged: string
        LinkHtmlDamaged: string
        LinkCssDamaged: string
        LinkHasNoCode: string
        LinkBadGist: string
        LinkDamaged: string
        GistNotFound: string -> string
        GistUnavailable: string -> int -> string
        GistHasNoFSharp: string -> string

        SetNotSwapped: string -> string -> string
        SetNotLoaded: string -> string -> string -> string
    }

module Plural =

    /// Ukrainian and Russian: 1, 21, 31... / 2-4, 22-24... / everything else, 11-14 included.
    let slavic (one: string) (few: string) (many: string) (count: int) =
        let last = count % 10
        let lastTwo = count % 100

        let word =
            if last = 1 && lastTwo <> 11 then
                one
            elif last >= 2 && last <= 4 && (lastTwo < 12 || lastTwo > 14) then
                few
            else
                many

        $"%i{count} %s{word}"
