module REPL.I18n.Kazakh

let strings: Strings =
    {
        Run = "Орындау"
        Compile = "Компиляциялау"
        Share = "Тарату"
        LinkCopied = "Сілтеме көшірілді"
        Reset = "Қайта бастау"
        Loading = "Жүктелуде"
        LoadingSet = fun name -> $"%s{name} жүктелуде"
        Unavailable = "Қолжетімсіз"
        Libraries = "Кітапханалар"
        NoLibrarySet = "жоқ"
        CompilesTo = "Мақсатты тіл"
        CompilationTarget = "Компиляция мақсаты"
        MoreInSettings = "Толығырақ баптауларда"
        ReportAnIssue = "Қате туралы хабарлау"
        KeyboardShortcuts = "Пернетақта тіркесімдері"
        ThemeSystem = "жүйелік"
        ThemeLight = "ашық"
        ThemeDark = "қараңғы"
        ThemeToggle =
            fun current next -> $"Тақырып: %s{current} (келесі: %s{next})"

        RunsInBrowser = "Браузерде орындалады."
        TypeScriptNote = "Тек шығыс код - браузер тек JavaScript орындайды."
        PythonNote = "Тек шығыс код - орындау үшін Python ортасы керек."
        RustNote = "Тек шығыс код - орындау үшін cargo керек."
        DartNote = "Тек шығыс код - орындау үшін Dart SDK керек."
        BeamNote = "Тек шығыс код - Erlang коды, орындау үшін Erlang/OTP керек."

        RippleBlurb = "Сигналдар мен нүктелік реактивтілік, Thoth.Json-мен."
        ReactBlurb = "Feliz арқылы React, Elmish және Thoth.Json-мен."
        DefaultSetBlurb = "REPL компиляциялай алатын кітапханалар жиыны."

        SwitchingTargetNote =
            "Мақсатты ауыстырсаңыз, код қайта компиляцияланады. Браузерде тек JavaScript орындалады."
        Compiler = "Компилятор"
        TypedArrays = "Типтелген массивтер"
        TypedArraysHelp =
            "F# массивтерін қарапайым массив орнына JS типтелген массивтеріне (Int32Array...) компиляциялау."
        DefineDebug = "DEBUG анықтау"
        DefineDebugHelp =
            "DEBUG символын қосады: #if DEBUG блоктары мен assert тексерулері іске қосылады."
        Editor = "Редактор"
        InlineDiagnostics = "Жолдағы диагностика"
        InlineDiagnosticsHelp =
            "Компилятор хабарламаларын қате жолдың астында көрсету."
        Indentation = "Шегініс"
        IndentationHelp = "Tab қоятын бос орын саны."
        FontSize = "Қаріп өлшемі"
        FontSizeHelp = "Код мәтінінің өлшемі, пиксельмен."
        ResetHeading = "Қалпына келтіру"
        RestoreDefaults = "Әдепкі мәндерді қайтару"
        RestoreDefaultsNote =
            "Осы панельдегі барлық баптауды әдепкі мәнге қайтарады. Тақырып, тіл және орналасу өзгермейді."
        Language = "Интерфейс тілі"
        LanguageNote =
            "Тілді ауыстырсаңыз, бет қайта жүктеледі. Кодыңыз сақталады."

        Examples = "Мысалдар"
        Settings = "Баптаулар"
        Compilation = "Компиляция"
        AboutTheRepl = "REPL жайлы"
        ExpandAllCategories = "Барлық санатты ашу"
        CollapseAllCategories = "Барлық санатты жабу"
        CollapseSidebar = "Сайдбарды жию"
        ExpandSidebar = "Сайдбарды ашу"
        ClosePanel = "Панельді жабу"
        OpenMark = "ашық"
        OutputOnly = "тек шығыс код"

        NothingCompiledYet = "Әлі ештеңе компиляцияланған жоқ."
        Checker = "Тексеруші"
        ParseAndCheck = "Талдау және тексеру"
        FableTransform = "Fable түрлендіруі"
        Total = "Барлығы"
        Milliseconds = fun value -> $"%i{value} мс"

        AboutIntro =
            "REPL F# кодын толығымен браузеріңізде JavaScript-ке компиляциялайды. Код үзіндісін таратпасаңыз, ештеңе беттен шықпайды."
        Documentation = "Құжаттама"
        SourceOnGitHub = "GitHub-тағы бастапқы код"

        LibrariesIntro =
            "Бір уақытта тек бір жиын жүктеледі. Ауыстыру бірнеше секунд алады, кодыңыз сақталып, қайта тексеріледі."
        LibrarySets = "Кітапхана жиындары"
        Packages = "Пакеттер"
        WaitingForCompiler = "Компилятор күтілуде."
        PackageOnNuget =
            fun name version ->
                $"nuget.org сайтындағы %s{name} %s{version}, жаңа бетте ашылады"

        RunAndShare = "Орындау және тарату"
        Panels = "Панельдер"
        CompileAndRun = "Компиляциялап орындау"
        SaveAndRun = "Сақтап орындау"
        ShareLink = "Сілтемені тарату"
        ToggleSidebar = "Сайдбарды ашу / жабу"
        Console = "Консоль"
        Shortcuts = "Тіркесімдер"
        CompletionList = "Толықтыру тізімі"
        RenameSymbol = "Символ атауын өзгерту"
        GoToDefinition = "Анықтамаға өту"
        Find = "Іздеу"
        IndentSelection = "Шегіністі үлкейту"
        ToggleComment = "Түсініктеме қосу / алу"
        FootnoteMac = "Windows және Linux: ⌘ орнына Ctrl пайдаланыңыз."
        FootnoteOther = "Mac: Ctrl орнына ⌘ пайдаланыңыз."

        Cut = "Қиып алу"
        Copy = "Көшіру"
        Paste = "Қою"
        EditorActions = "Редактор әрекеттері"

        Problems = "Мәселелер"
        ErrorCount = fun count -> $"%i{count} қате"
        WarningCount = fun count -> $"%i{count} ескерту"
        ClearFilter = "Сүзгіні тазарту"
        MissingLibrary =
            fun name -> $"Бұл атаулар %s{name} кітапхана жиынында бар."
        SwitchTo = fun name -> $"%s{name} жиынына ауысу"
        Dismiss = "Жабу"
        ResizePanel = "Панель өлшемін өзгерту үшін сүйреңіз"
        ResizePanels = "Панельдер өлшемін өзгерту үшін сүйреңіз"

        LivePreview = "Алдын ала қарау"
        StatusCompiling = "Компиляциялануда"
        StatusFailed = "Сәтсіз"
        StatusCompiled = "Компиляцияланды"
        StatusIdle = "Күту"
        Generated = fun target -> $"Жасалған %s{target}"
        Imports = "Импорттар"
        UsedByYourCode = "Кодыңыз қолданады:"
        CloseFile = fun file -> $"%s{file} файлын жабу"
        FileNotLoaded =
            fun file reason -> $"%s{file} файлын жүктеу мүмкін болмады: %s{reason}"

        CopyFailed =
            "Сілтеме көшірілмеді. Оны браузердің адрес жолынан көшіріп алыңыз."
        OpenedFirstExample =
            fun reason -> $"%s{reason} Оның орнына бірінші мысал ашылды."
        CodeUnchanged = fun reason -> $"%s{reason} Экрандағы код өзгермеді."
        LinkCodeDamaged = "Бұл сілтемедегі F# коды бүлінген."
        LinkHtmlDamaged = "Бұл сілтемедегі HTML бүлінген."
        LinkCssDamaged = "Бұл сілтемедегі CSS бүлінген."
        LinkHasNoCode = "Бұл сілтемеде F# коды жоқ."
        LinkBadGist = "Бұл сілтеме жоқ gist-ке нұсқайды."
        LinkDamaged =
            "Бұл сілтеме бүлінген, көшіргенде қысқарып қалған болуы мүмкін."
        GistNotFound = fun id -> $"GitHub-та %s{id} gist-і жоқ."
        GistUnavailable =
            fun id status ->
                $"GitHub %s{id} gist-ін жібермеді (HTTP %i{status}). Кейінірек қайталап көріңіз."
        GistHasNoFSharp = fun id -> $"%s{id} gist-інде F# файлы жоқ."

        SetNotSwapped =
            fun name message ->
                $"Кітапхана жиыны ауыстырылмады, сондықтан %s{name} әлі қолданыста. %s{message}"
        SetNotLoaded =
            fun wanted holding message ->
                $"%s{wanted} жүктелмеді, сондықтан %s{holding} әлі қолданыста. %s{message}"
    }
