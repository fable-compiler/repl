module REPL.I18n.French

let private count (singular: string) (plural: string) (count: int) =
    if count <= 1 then
        $"%i{count} %s{singular}"
    else
        $"%i{count} %s{plural}"

let strings: Strings =
    {
        Run = "Exécuter"
        Compile = "Compiler"
        Share = "Partager"
        LinkCopied = "Lien copié"
        Reset = "Réinitialiser"
        Loading = "Chargement"
        LoadingSet = fun name -> $"Chargement de %s{name}"
        Unavailable = "Indisponible"
        Libraries = "Bibliothèques"
        NoLibrarySet = "aucune"
        CompilesTo = "Compile vers"
        CompilationTarget = "Cible de compilation"
        MoreInSettings = "Plus dans les paramètres"
        ReportAnIssue = "Signaler un problème"
        KeyboardShortcuts = "Raccourcis clavier"
        ThemeSystem = "système"
        ThemeLight = "clair"
        ThemeDark = "sombre"
        ThemeToggle =
            fun current next -> $"Thème %s{current} (passer au thème %s{next})"

        RunsInBrowser = "S'exécute dans le navigateur."
        TypeScriptNote =
            "Sortie seule - le navigateur n'exécute que du JavaScript."
        PythonNote =
            "Sortie seule - nécessite un environnement Python pour s'exécuter."
        RustNote = "Sortie seule - nécessite cargo pour s'exécuter."
        DartNote = "Sortie seule - nécessite le SDK Dart pour s'exécuter."
        BeamNote =
            "Sortie seule - du code Erlang qui nécessite Erlang/OTP pour s'exécuter."

        RippleBlurb = "Signaux et réactivité fine, avec Thoth.Json."
        ReactBlurb = "React via Feliz, avec Elmish et Thoth.Json."
        DefaultSetBlurb =
            "Un ensemble de bibliothèques avec lequel le REPL peut compiler."

        SwitchingTargetNote =
            "Changer de cible relance la compilation. Seul JavaScript s'exécute dans le navigateur."
        Compiler = "Compilateur"
        TypedArrays = "Tableaux typés"
        TypedArraysHelp =
            "Compile les tableaux F# en tableaux typés JS (Int32Array...) au lieu de tableaux simples."
        DefineDebug = "Définir DEBUG"
        DefineDebugHelp =
            "Ajoute le symbole DEBUG, ce qui active les blocs #if DEBUG et les assertions."
        Editor = "Éditeur"
        InlineDiagnostics = "Diagnostics en ligne"
        InlineDiagnosticsHelp =
            "Affiche les messages du compilateur sous la ligne concernée."
        Indentation = "Indentation"
        IndentationHelp = "Nombre d'espaces insérés par Tab."
        FontSize = "Taille du texte"
        FontSizeHelp = "Taille du texte du code, en pixels."
        ResetHeading = "Réinitialisation"
        RestoreDefaults = "Rétablir les valeurs par défaut"
        RestoreDefaultsNote =
            "Remet tous les réglages de ce panneau à leur valeur par défaut. Le thème, la langue et la disposition ne changent pas."
        Language = "Langue"
        LanguageNote =
            "Changer de langue recharge la page. Votre code est conservé."

        Examples = "Exemples"
        Settings = "Paramètres"
        Compilation = "Compilation"
        AboutTheRepl = "À propos du REPL"
        ExpandAllCategories = "Déplier toutes les catégories"
        CollapseAllCategories = "Replier toutes les catégories"
        CollapseSidebar = "Réduire la barre latérale"
        ExpandSidebar = "Déplier la barre latérale"
        ClosePanel = "Fermer le panneau"
        OpenMark = "ouvert"
        OutputOnly = "sortie seule"

        NothingCompiledYet = "Rien n'a encore été compilé."
        Checker = "Vérificateur"
        ParseAndCheck = "Analyse et vérification"
        FableTransform = "Transformation Fable"
        Total = "Total"
        Milliseconds = fun value -> $"%i{value} ms"

        AboutIntro =
            "Le REPL compile le F# en JavaScript entièrement dans votre navigateur. Rien ne quitte la page, sauf si vous partagez un extrait."
        Documentation = "Documentation"
        SourceOnGitHub = "Code source sur GitHub"

        LibrariesIntro =
            "Un seul ensemble est chargé à la fois. Changer d'ensemble prend quelques secondes, conserve votre code et le vérifie à nouveau."
        LibrarySets = "Ensembles de bibliothèques"
        Packages = "Paquets"
        WaitingForCompiler = "En attente du compilateur."
        PackageOnNuget =
            fun name version ->
                $"%s{name} %s{version} sur nuget.org, s'ouvre dans un nouvel onglet"

        RunAndShare = "Exécuter et partager"
        Panels = "Panneaux"
        CompileAndRun = "Compiler et exécuter"
        SaveAndRun = "Enregistrer et exécuter"
        ShareLink = "Partager le lien"
        ToggleSidebar = "Afficher / masquer la barre latérale"
        Console = "Console"
        Shortcuts = "Raccourcis"
        CompletionList = "Liste de complétion"
        RenameSymbol = "Renommer le symbole"
        GoToDefinition = "Aller à la définition"
        Find = "Rechercher"
        IndentSelection = "Indenter la sélection"
        ToggleComment = "Commenter / décommenter"
        FootnoteMac = "Windows et Linux : utilisez Ctrl à la place de ⌘."
        FootnoteOther = "Mac : utilisez ⌘ à la place de Ctrl."

        Cut = "Couper"
        Copy = "Copier"
        Paste = "Coller"
        EditorActions = "Actions de l'éditeur"

        Problems = "Problèmes"
        ErrorCount = count "erreur" "erreurs"
        WarningCount = count "avertissement" "avertissements"
        ClearFilter = "Effacer le filtre"
        MissingLibrary =
            fun name -> $"Ces noms font partie de l'ensemble %s{name}."
        SwitchTo = fun name -> $"Passer à %s{name}"
        Dismiss = "Ignorer"
        ResizePanel = "Faites glisser pour redimensionner le panneau"
        ResizePanels = "Faites glisser pour redimensionner les panneaux"

        LivePreview = "Aperçu en direct"
        StatusCompiling = "Compilation"
        StatusFailed = "Échec"
        StatusCompiled = "Compilé"
        StatusIdle = "En attente"
        Generated = fun target -> $"%s{target} généré"
        Imports = "Imports"
        UsedByYourCode = "Utilisé par votre code :"
        CloseFile = fun file -> $"Fermer %s{file}"
        FileNotLoaded =
            fun file reason -> $"Impossible de charger %s{file} : %s{reason}"

        CopyFailed =
            "Impossible de copier le lien. Copiez-le depuis la barre d'adresse."
        OpenedFirstExample =
            fun reason ->
                $"%s{reason} Le premier exemple est ouvert à la place."
        CodeUnchanged =
            fun reason -> $"%s{reason} Le code affiché n'a pas changé."
        LinkCodeDamaged = "Le code F# de ce lien est endommagé."
        LinkHtmlDamaged = "Le HTML de ce lien est endommagé."
        LinkCssDamaged = "Le CSS de ce lien est endommagé."
        LinkHasNoCode = "Ce lien ne contient pas de code F#."
        LinkBadGist = "Ce lien désigne un gist qui n'existe pas."
        LinkDamaged =
            "Ce lien est endommagé, peut-être tronqué lors de la copie."
        GistNotFound = fun id -> $"Le gist %s{id} n'existe pas sur GitHub."
        GistUnavailable =
            fun id status ->
                $"GitHub n'a pas renvoyé le gist %s{id} (HTTP %i{status}). Réessayez plus tard."
        GistHasNoFSharp =
            fun id -> $"Le gist %s{id} ne contient aucun fichier F#."

        SetNotSwapped =
            fun name message ->
                $"Impossible de changer d'ensemble de bibliothèques, %s{name} reste utilisé. %s{message}"
        SetNotLoaded =
            fun wanted holding message ->
                $"Impossible de charger %s{wanted}, %s{holding} reste utilisé. %s{message}"
    }
