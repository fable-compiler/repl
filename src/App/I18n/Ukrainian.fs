module REPL.I18n.Ukrainian

let strings: Strings =
    {
        Run = "Запустити"
        Compile = "Скомпілювати"
        Share = "Поділитися"
        LinkCopied = "Посилання скопійовано"
        Reset = "Скинути"
        Loading = "Завантаження"
        LoadingSet = fun name -> $"Завантаження %s{name}"
        Unavailable = "Недоступно"
        Libraries = "Бібліотеки"
        NoLibrarySet = "немає"
        CompilesTo = "Компіляція в"
        CompilationTarget = "Ціль компіляції"
        MoreInSettings = "Більше в налаштуваннях"
        ReportAnIssue = "Повідомити про помилку"
        KeyboardShortcuts = "Гарячі клавіші"
        ThemeSystem = "системна"
        ThemeLight = "світла"
        ThemeDark = "темна"
        ThemeToggle = fun current next -> $"Тема: %s{current} (далі: %s{next})"

        RunsInBrowser = "Виконується в браузері."
        TypeScriptNote = "Лише вивід - браузер виконує тільки JavaScript."
        PythonNote = "Лише вивід - для виконання потрібне середовище Python."
        RustNote = "Лише вивід - для виконання потрібен cargo."
        DartNote = "Лише вивід - для виконання потрібен Dart SDK."
        BeamNote = "Лише вивід - код Erlang, для виконання потрібен Erlang/OTP."

        RippleBlurb = "Сигнали та точкова реактивність, з Thoth.Json."
        ReactBlurb = "React через Feliz, з Elmish та Thoth.Json."
        DefaultSetBlurb = "Набір бібліотек, з яким може компілювати REPL."

        SwitchingTargetNote =
            "Зміна цілі запускає перекомпіляцію. У браузері виконується лише JavaScript."
        Compiler = "Компілятор"
        TypedArrays = "Типізовані масиви"
        TypedArraysHelp =
            "Компілювати масиви F# у типізовані масиви JS (Int32Array...) замість звичайних."
        DefineDebug = "Визначити DEBUG"
        DefineDebugHelp =
            "Додає символ DEBUG, що вмикає блоки #if DEBUG та перевірки assert."
        Editor = "Редактор"
        InlineDiagnostics = "Діагностика в рядку"
        InlineDiagnosticsHelp =
            "Показувати повідомлення компілятора під рядком з проблемою."
        Indentation = "Відступ"
        IndentationHelp = "Кількість пробілів, які вставляє Tab."
        FontSize = "Розмір шрифту"
        FontSizeHelp = "Розмір тексту коду в пікселях."
        ResetHeading = "Скидання"
        RestoreDefaults = "Відновити типові"
        RestoreDefaultsNote =
            "Повертає всі параметри цієї панелі до типових значень. Тема, мова та розташування не змінюються."
        Language = "Мова"
        LanguageNote =
            "Зміна мови перезавантажує сторінку. Ваш код зберігається."

        Examples = "Приклади"
        Settings = "Налаштування"
        Compilation = "Компіляція"
        AboutTheRepl = "Про REPL"
        ExpandAllCategories = "Розгорнути всі категорії"
        CollapseAllCategories = "Згорнути всі категорії"
        CollapseSidebar = "Згорнути бічну панель"
        ExpandSidebar = "Розгорнути бічну панель"
        ClosePanel = "Закрити панель"
        OpenMark = "відкрито"
        OutputOnly = "лише вивід"

        NothingCompiledYet = "Ще нічого не скомпільовано."
        Checker = "Засіб перевірки"
        ParseAndCheck = "Розбір і перевірка"
        FableTransform = "Перетворення Fable"
        Total = "Усього"
        Milliseconds = fun value -> $"%i{value} мс"

        AboutIntro =
            "REPL компілює F# у JavaScript повністю у вашому браузері. Ніщо не залишає сторінку, якщо ви не поділитеся фрагментом коду."
        Documentation = "Документація"
        SourceOnGitHub = "Код на GitHub"

        LibrariesIntro =
            "Одночасно завантажено лише один набір. Перемикання триває кілька секунд, зберігає ваш код і перевіряє його знову."
        LibrarySets = "Набори бібліотек"
        Packages = "Пакети"
        WaitingForCompiler = "Очікування компілятора."
        PackageOnNuget =
            fun name version ->
                $"%s{name} %s{version} на nuget.org, відкривається в новій вкладці"

        RunAndShare = "Запуск і поширення"
        Panels = "Панелі"
        CompileAndRun = "Скомпілювати та запустити"
        SaveAndRun = "Зберегти та запустити"
        ShareLink = "Поділитися посиланням"
        ToggleSidebar = "Показати / сховати бічну панель"
        Console = "Консоль"
        Shortcuts = "Гарячі клавіші"
        CompletionList = "Список автодоповнення"
        RenameSymbol = "Перейменувати символ"
        GoToDefinition = "Перейти до визначення"
        Find = "Знайти"
        IndentSelection = "Збільшити відступ"
        ToggleComment = "Закоментувати / розкоментувати"
        FootnoteMac = "Windows і Linux: використовуйте Ctrl замість ⌘."
        FootnoteOther = "Mac: використовуйте ⌘ замість Ctrl."

        Cut = "Вирізати"
        Copy = "Копіювати"
        Paste = "Вставити"
        EditorActions = "Дії редактора"

        Problems = "Проблеми"
        ErrorCount = Plural.slavic "помилка" "помилки" "помилок"
        WarningCount = Plural.slavic "попередження" "попередження" "попереджень"
        ClearFilter = "Скинути фільтр"
        MissingLibrary = fun name -> $"Ці імена є в наборі бібліотек %s{name}."
        SwitchTo = fun name -> $"Перейти на %s{name}"
        Dismiss = "Закрити"
        ResizePanel = "Перетягніть, щоб змінити розмір панелі"
        ResizePanels = "Перетягніть, щоб змінити розмір панелей"

        LivePreview = "Попередній перегляд"
        StatusCompiling = "Компіляція"
        StatusFailed = "Помилка"
        StatusCompiled = "Скомпільовано"
        StatusIdle = "Очікування"
        Generated = fun target -> $"Згенерований %s{target}"
        Imports = "Імпорти"
        UsedByYourCode = "Використовує ваш код:"
        CloseFile = fun file -> $"Закрити %s{file}"
        FileNotLoaded =
            fun file reason -> $"Не вдалося завантажити %s{file}: %s{reason}"

        CopyFailed =
            "Не вдалося скопіювати посилання. Скопіюйте його з адресного рядка."
        OpenedFirstExample =
            fun reason -> $"%s{reason} Натомість відкрито перший приклад."
        CodeUnchanged = fun reason -> $"%s{reason} Код на екрані не змінено."
        LinkCodeDamaged = "Код F# у цьому посиланні пошкоджено."
        LinkHtmlDamaged = "HTML у цьому посиланні пошкоджено."
        LinkCssDamaged = "CSS у цьому посиланні пошкоджено."
        LinkHasNoCode = "Це посилання не містить коду F#."
        LinkBadGist = "Це посилання вказує на gist, якого не існує."
        LinkDamaged =
            "Це посилання пошкоджене, можливо, його обрізали під час копіювання."
        GistNotFound = fun id -> $"На GitHub немає gist %s{id}."
        GistUnavailable =
            fun id status ->
                $"GitHub не надіслав gist %s{id} (HTTP %i{status}). Спробуйте пізніше."
        GistHasNoFSharp = fun id -> $"Gist %s{id} не містить файлу F#."

        SetNotSwapped =
            fun name message ->
                $"Не вдалося змінити набір бібліотек, тому досі використовується %s{name}. %s{message}"
        SetNotLoaded =
            fun wanted holding message ->
                $"Не вдалося завантажити %s{wanted}, тому досі використовується %s{holding}. %s{message}"
    }
