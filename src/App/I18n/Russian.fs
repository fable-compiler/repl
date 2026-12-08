module REPL.I18n.Russian

let strings: Strings =
    {
        Run = "Запустить"
        Compile = "Скомпилировать"
        Share = "Поделиться"
        LinkCopied = "Ссылка скопирована"
        Reset = "Сбросить"
        Loading = "Загрузка"
        LoadingSet = fun name -> $"Загрузка %s{name}"
        Unavailable = "Недоступно"
        Libraries = "Библиотеки"
        NoLibrarySet = "нет"
        CompilesTo = "Компиляция в"
        CompilationTarget = "Цель компиляции"
        MoreInSettings = "Больше в настройках"
        ReportAnIssue = "Сообщить об ошибке"
        KeyboardShortcuts = "Горячие клавиши"
        ThemeSystem = "системная"
        ThemeLight = "светлая"
        ThemeDark = "тёмная"
        ThemeToggle = fun current next -> $"Тема: %s{current} (далее: %s{next})"

        RunsInBrowser = "Выполняется в браузере."
        TypeScriptNote = "Только вывод - браузер выполняет только JavaScript."
        PythonNote = "Только вывод - для выполнения нужна среда Python."
        RustNote = "Только вывод - для выполнения нужен cargo."
        DartNote = "Только вывод - для выполнения нужен Dart SDK."
        BeamNote = "Только вывод - код Erlang, для выполнения нужен Erlang/OTP."

        RippleBlurb = "Сигналы и точечная реактивность, с Thoth.Json."
        ReactBlurb = "React через Feliz, с Elmish и Thoth.Json."
        DefaultSetBlurb = "Набор библиотек, с которым может компилировать REPL."

        SwitchingTargetNote =
            "Смена цели запускает перекомпиляцию. В браузере выполняется только JavaScript."
        Compiler = "Компилятор"
        TypedArrays = "Типизированные массивы"
        TypedArraysHelp =
            "Компилировать массивы F# в типизированные массивы JS (Int32Array...) вместо обычных."
        DefineDebug = "Определить DEBUG"
        DefineDebugHelp =
            "Добавляет символ DEBUG, что включает блоки #if DEBUG и проверки assert."
        Editor = "Редактор"
        InlineDiagnostics = "Диагностика в строке"
        InlineDiagnosticsHelp =
            "Показывать сообщения компилятора под строкой с проблемой."
        Indentation = "Отступ"
        IndentationHelp = "Количество пробелов, которые вставляет Tab."
        FontSize = "Размер шрифта"
        FontSizeHelp = "Размер текста кода в пикселях."
        ResetHeading = "Сброс"
        RestoreDefaults = "Восстановить по умолчанию"
        RestoreDefaultsNote =
            "Возвращает все параметры этой панели к значениям по умолчанию. Тема, язык и расположение не меняются."
        Language = "Язык"
        LanguageNote =
            "Смена языка перезагружает страницу. Ваш код сохраняется."

        Examples = "Примеры"
        Settings = "Настройки"
        Compilation = "Компиляция"
        AboutTheRepl = "О REPL"
        ExpandAllCategories = "Развернуть все категории"
        CollapseAllCategories = "Свернуть все категории"
        CollapseSidebar = "Свернуть боковую панель"
        ExpandSidebar = "Развернуть боковую панель"
        ClosePanel = "Закрыть панель"
        OpenMark = "открыт"
        OutputOnly = "только вывод"

        NothingCompiledYet = "Ещё ничего не скомпилировано."
        Checker = "Средство проверки"
        ParseAndCheck = "Разбор и проверка"
        FableTransform = "Преобразование Fable"
        Total = "Всего"
        Milliseconds = fun value -> $"%i{value} мс"

        AboutIntro =
            "REPL компилирует F# в JavaScript полностью в вашем браузере. Ничего не покидает страницу, если вы не поделитесь фрагментом кода."
        Documentation = "Документация"
        SourceOnGitHub = "Исходный код на GitHub"

        LibrariesIntro =
            "Одновременно загружен только один набор. Переключение занимает несколько секунд, сохраняет ваш код и проверяет его заново."
        LibrarySets = "Наборы библиотек"
        Packages = "Пакеты"
        WaitingForCompiler = "Ожидание компилятора."
        PackageOnNuget =
            fun name version ->
                $"%s{name} %s{version} на nuget.org, откроется в новой вкладке"

        RunAndShare = "Запуск и публикация"
        Panels = "Панели"
        CompileAndRun = "Скомпилировать и запустить"
        SaveAndRun = "Сохранить и запустить"
        ShareLink = "Поделиться ссылкой"
        ToggleSidebar = "Показать / скрыть боковую панель"
        Console = "Консоль"
        Shortcuts = "Горячие клавиши"
        CompletionList = "Список автодополнения"
        RenameSymbol = "Переименовать символ"
        GoToDefinition = "Перейти к определению"
        Find = "Найти"
        IndentSelection = "Увеличить отступ"
        ToggleComment = "Закомментировать / раскомментировать"
        FootnoteMac = "Windows и Linux: используйте Ctrl вместо ⌘."
        FootnoteOther = "Mac: используйте ⌘ вместо Ctrl."

        Cut = "Вырезать"
        Copy = "Копировать"
        Paste = "Вставить"
        EditorActions = "Действия редактора"

        Problems = "Проблемы"
        ErrorCount = Plural.slavic "ошибка" "ошибки" "ошибок"
        WarningCount =
            Plural.slavic "предупреждение" "предупреждения" "предупреждений"
        ClearFilter = "Сбросить фильтр"
        MissingLibrary =
            fun name -> $"Эти имена есть в наборе библиотек %s{name}."
        SwitchTo = fun name -> $"Перейти на %s{name}"
        Dismiss = "Закрыть"
        ResizePanel = "Перетащите, чтобы изменить размер панели"
        ResizePanels = "Перетащите, чтобы изменить размер панелей"

        LivePreview = "Предпросмотр"
        StatusCompiling = "Компиляция"
        StatusFailed = "Ошибка"
        StatusCompiled = "Скомпилировано"
        StatusIdle = "Ожидание"
        Generated = fun target -> $"Сгенерированный %s{target}"
        Imports = "Импорты"
        UsedByYourCode = "Использует ваш код:"
        CloseFile = fun file -> $"Закрыть %s{file}"
        FileNotLoaded =
            fun file reason -> $"Не удалось загрузить %s{file}: %s{reason}"

        CopyFailed =
            "Не удалось скопировать ссылку. Скопируйте её из адресной строки."
        OpenedFirstExample =
            fun reason -> $"%s{reason} Вместо этого открыт первый пример."
        CodeUnchanged = fun reason -> $"%s{reason} Код на экране не изменён."
        LinkCodeDamaged = "Код F# в этой ссылке повреждён."
        LinkHtmlDamaged = "HTML в этой ссылке повреждён."
        LinkCssDamaged = "CSS в этой ссылке повреждён."
        LinkHasNoCode = "Эта ссылка не содержит кода F#."
        LinkBadGist = "Эта ссылка указывает на несуществующий gist."
        LinkDamaged =
            "Эта ссылка повреждена, возможно, её обрезали при копировании."
        GistNotFound = fun id -> $"На GitHub нет gist %s{id}."
        GistUnavailable =
            fun id status ->
                $"GitHub не отправил gist %s{id} (HTTP %i{status}). Попробуйте позже."
        GistHasNoFSharp = fun id -> $"Gist %s{id} не содержит файла F#."

        SetNotSwapped =
            fun name message ->
                $"Не удалось сменить набор библиотек, поэтому по-прежнему используется %s{name}. %s{message}"
        SetNotLoaded =
            fun wanted holding message ->
                $"Не удалось загрузить %s{wanted}, поэтому по-прежнему используется %s{holding}. %s{message}"
    }
