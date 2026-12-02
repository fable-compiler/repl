module REPL.CodeMirror.Languages

open Fable.Core.JsInterop
open Glutinum

open type CodemirrorLanguage.Exports

open REPL.CodeMirror.Interop

[<RequireQualifiedAccess>]
type Language =
    | FSharp
    | JavaScript
    | TypeScript
    | Python
    | Rust
    | Dart
    | Erlang
    | Html
    | Css
    | PlainText

module Language =

    let ofTarget (target: REPL.Targets.Target) =
        match target with
        | REPL.Targets.JavaScript -> Language.JavaScript
        | REPL.Targets.TypeScript -> Language.TypeScript
        | REPL.Targets.Python -> Language.Python
        | REPL.Targets.Rust -> Language.Rust
        | REPL.Targets.Dart -> Language.Dart
        | REPL.Targets.Beam -> Language.Erlang

let private tags = LezerHighlight.Exports.tags

let private fSharpLanguage: CodemirrorLanguage.StreamLanguage<obj> =
    CodemirrorLanguage.StreamLanguage.define (
        unbox REPL.CodeMirror.FSharpMode.spec
    )

let private style (tag: LezerHighlight.Tag) (color: string) =
    let spec = CodemirrorLanguage.TagStyle.Create tag
    spec["color"] <- color
    spec

let private bold (spec: CodemirrorLanguage.TagStyle) =
    spec["fontWeight"] <- "500"
    spec

let highlighting =
    syntaxHighlighting (
        CodemirrorLanguage.HighlightStyle.define (
            ResizeArray
                [
                    style tags.keyword "var(--syntax-keyword)" |> bold
                    style tags.string "var(--syntax-string)"
                    style tags.character "var(--syntax-string)"
                    style tags.number "var(--syntax-number)"
                    style tags.bool "var(--syntax-number)"
                    style tags.comment "var(--syntax-comment)"
                    style tags.meta "var(--syntax-comment)" |> bold
                    style tags.typeName "var(--syntax-type)"
                    style tags.``namespace`` "var(--syntax-type)"
                    style tags.operator "var(--ink-2)"
                    style tags.punctuation "var(--ink-2)"
                ]
        )
    )

/// F# spells `{|`, `|}`, `[|` and `|]` as one token each, but CodeMirror matches the brace alone.
let private fSharpBrackets: CodemirrorState.Extension =
    let mark name =
        CodemirrorView.Decoration.mark (
            CodemirrorView.MarkDecorationSpec.Create(``class`` = name)
        )

    let matched = mark c.``cm-matchingBracket``
    let unmatched = mark c.``cm-nonmatchingBracket``

    let token
        (state: CodemirrorState.EditorState)
        (from: float)
        (until: float)
        =
        let at (start: float) (stop: float) =
            if start < 0. || stop > state.doc.length then
                ""
            else
                state.doc.sliceString (start, stop)

        match at from until with
        | "{"
        | "[" when at until (until + 1.) = "|" -> from, until + 1.
        | "}"
        | "]" when at (from - 1.) from = "|" -> from - 1., until
        | _ -> from, until

    let decorate state (decoration: CodemirrorView.Decoration) (from, until) =
        let from, until = token state from until

        decoration.range (from, until) |> asRange

    let render =
        System.Func<_, _, _>
            (fun
                (result: CodemirrorLanguage.MatchResult)
                (state: CodemirrorState.EditorState) ->
                let decoration =
                    if result.matched then
                        matched
                    else
                        unmatched

                [|
                    decorate
                        state
                        decoration
                        (result.start.from, result.start.``to``)

                    match result.``end`` with
                    | Some part ->
                        decorate state decoration (part.from, part.``to``)
                    | None -> ()
                |]
            )

    bracketMatching (unbox {| renderMatch = render |})

let private javascript: {| typescript: bool |} -> CodemirrorState.Extension =
    import "javascript" "@codemirror/lang-javascript"

let private python: unit -> CodemirrorState.Extension =
    import "python" "@codemirror/lang-python"

let private rustLanguage: obj = import "rustLanguage" "@codemirror/lang-rust"

let private styleTags: obj -> obj = import "styleTags" "@lezer/highlight"

/// @lezer/rust only tags `Attribute`, so `#![...]` and the `#` of `#[...]` stay untagged; an `AttributeItem` also spans the item it annotates.
let private rust: CodemirrorState.Extension =
    let tagged =
        rustLanguage?configure (
            createObj
                [
                    "props"
                    ==> [|
                        styleTags (
                            createObj
                                [
                                    "InnerAttribute/..." ==> tags.meta
                                    "AttributeItem" ==> tags.meta
                                ]
                        )
                    |]
                ]
        )

    tagged?extension

let private dartLanguage: CodemirrorLanguage.StreamLanguage<obj> =
    CodemirrorLanguage.StreamLanguage.define (
        import "dart" "@codemirror/legacy-modes/mode/clike"
    )

let private erlangLanguage: CodemirrorLanguage.StreamLanguage<obj> =
    CodemirrorLanguage.StreamLanguage.define (
        import "erlang" "@codemirror/legacy-modes/mode/erlang"
    )

let private htmlLanguage: unit -> CodemirrorState.Extension =
    import "html" "@codemirror/lang-html"

let private cssLanguage: unit -> CodemirrorState.Extension =
    import "css" "@codemirror/lang-css"

let languageExtensions language : CodemirrorState.Extension list =
    match language with
    | Language.FSharp ->
        [
            fSharpLanguage.extension
            fSharpBrackets
        ]
    | Language.JavaScript -> [ javascript {| typescript = false |} ]
    | Language.TypeScript -> [ javascript {| typescript = true |} ]
    | Language.Python -> [ python () ]
    | Language.Rust -> [ rust ]
    | Language.Dart -> [ dartLanguage.extension ]
    | Language.Erlang -> [ erlangLanguage.extension ]
    | Language.Html -> [ htmlLanguage () ]
    | Language.Css -> [ cssLanguage () ]
    | Language.PlainText -> []
