module REPL.Targets

type Target =
    | JavaScript
    | TypeScript
    | Python
    | Rust
    | Dart

    member this.Short =
        match this with
        | JavaScript -> "js"
        | TypeScript -> "ts"
        | Python -> "py"
        | Rust -> "rs"
        | Dart -> "dart"

    member this.Name =
        match this with
        | JavaScript -> "JavaScript"
        | TypeScript -> "TypeScript"
        | Python -> "Python"
        | Rust -> "Rust"
        | Dart -> "Dart"

    member this.Note =
        match this with
        | JavaScript -> "Runs in the browser."
        | TypeScript -> "Output only - the browser only runs JavaScript."
        | Python -> "Output only - needs a Python runtime to execute."
        | Rust -> "Output only - needs cargo to execute."
        | Dart -> "Output only - needs the Dart SDK to execute."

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
        ]
