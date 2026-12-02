module REPL.Targets

open REPL.I18n

type Target =
    | JavaScript
    | TypeScript
    | Python
    | Rust
    | Dart
    | Beam

    member this.Short =
        match this with
        | JavaScript -> "js"
        | TypeScript -> "ts"
        | Python -> "py"
        | Rust -> "rs"
        | Dart -> "dart"
        | Beam -> "beam"

    member this.Name =
        match this with
        | JavaScript -> "JavaScript"
        | TypeScript -> "TypeScript"
        | Python -> "Python"
        | Rust -> "Rust"
        | Dart -> "Dart"
        | Beam -> "BEAM"

    member this.Note =
        match this with
        | JavaScript -> Language.t.RunsInBrowser
        | TypeScript -> Language.t.TypeScriptNote
        | Python -> Language.t.PythonNote
        | Rust -> Language.t.RustNote
        | Dart -> Language.t.DartNote
        | Beam -> Language.t.BeamNote

    member this.RunsInBrowser =
        match this with
        | JavaScript -> true
        | _ -> false

module Target =

    let all =
        [
            JavaScript
            TypeScript
            Python
            Rust
            Dart
            Beam
        ]
