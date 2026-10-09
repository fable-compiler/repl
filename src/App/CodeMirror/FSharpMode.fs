module REPL.CodeMirror.FSharpMode

open System.Collections.Generic
open System.Text.RegularExpressions
open Fable.Core
open Fable.Core.JsInterop
open Glutinum.CodemirrorStreamparser
open Glutinum.Types.UnionCases

/// Fable's Regex always carries the global flag, which CodeMirror's `match` reads as a
/// request for every hit in the line.
let private regex (pattern: string) = JS.Constructors.RegExp.Create(pattern)

type private Quote =
    | Quoted
    | Verbatim
    | Triple

type private Mode =
    | Code
    | Comment
    | Text of quote: Quote * interpolated: bool

type private State =
    {
        mutable Mode: Mode
        /// Nesting level of (* *), which F# allows to contain further comments.
        mutable Depth: int
        /// Interpolated strings suspended by a { } hole, with the brace depth inside each.
        mutable Holes: (Mode * int) list
    }

let private keywords =
    HashSet
        [
            "abstract"
            "and"
            "as"
            "assert"
            "base"
            "begin"
            "class"
            "default"
            "delegate"
            "do"
            "done"
            "downcast"
            "downto"
            "elif"
            "else"
            "end"
            "exception"
            "extern"
            "finally"
            "fixed"
            "for"
            "fun"
            "function"
            "global"
            "if"
            "in"
            "inherit"
            "inline"
            "interface"
            "internal"
            "lazy"
            "let"
            "match"
            "member"
            "module"
            "mutable"
            "namespace"
            "new"
            "of"
            "open"
            "or"
            "override"
            "private"
            "public"
            "rec"
            "return"
            "select"
            "static"
            "struct"
            "then"
            "to"
            "try"
            "type"
            "upcast"
            "use"
            "val"
            "void"
            "when"
            "while"
            "with"
            "yield"
            // Reserved for future use, highlighted so they do not read as identifiers.
            "atomic"
            "break"
            "checked"
            "component"
            "const"
            "constraint"
            "constructor"
            "continue"
            "eager"
            "event"
            "external"
            "functor"
            "include"
            "method"
            "mixin"
            "object"
            "parallel"
            "process"
            "protected"
            "pure"
            "sealed"
            "tailcall"
            "trait"
            "virtual"
            "volatile"
        ]

/// Keywords that take a trailing ! inside a computation expression.
let private banged =
    HashSet
        [
            "and"
            "do"
            "let"
            "match"
            "return"
            "use"
            "yield"
        ]

/// Type abbreviations from FSharp.Core: identifiers, but they name types.
let private primitives =
    HashSet
        [
            "array"
            "bigint"
            "bool"
            "byref"
            "byte"
            "char"
            "decimal"
            "double"
            "exn"
            "float"
            "float32"
            "inref"
            "int"
            "int16"
            "int32"
            "int64"
            "list"
            "nativeint"
            "obj"
            "option"
            "outref"
            "ref"
            "sbyte"
            "seq"
            "single"
            "string"
            "uint"
            "uint16"
            "uint32"
            "uint64"
            "unativeint"
            "unit"
            "voption"
        ]

let private identStart = regex @"[A-Za-z_]"
let private identPart = regex @"[A-Za-z0-9_']"
let private upper = regex @"[A-Z]"
let private digit = regex @"[0-9]"
let private operator = regex @"[!%&*+\-./<=>@^|~?:]"
let private punctuation = regex @"[()\[\]{},;]"

/// (* opens a comment, but (*) is the multiplication operator.
let private commentOpen = regex @"^\*(?!\))"

let private number =
    regex
        @"^(?:0[xX][0-9a-fA-F_]+|0[oO][0-7_]+|0[bB][01_]+|[0-9][0-9_]*(?:\.[0-9_]*)?(?:[eE][+-]?[0-9]+)?)"

let private numberSuffix =
    regex @"^(?:UL|uL|Ul|ul|uy|us|un|lf|LF|[uUysnlLIfFmM])"

/// A char literal, to tell 'a' apart from the type parameter 'a.
let private character =
    regex
        """^(?:\\(?:u[0-9a-fA-F]{4}|U[0-9a-fA-F]{8}|x[0-9a-fA-F]{2}|[0-7]{3}|[\\'"ntbrafv0])|[^\\'])'B?"""

let private ate (result: U2<string, unit>) = not (isNullOrUndefined result)

/// Undefined past the end of the line, which the binding types as the unit case.
let private next (stream: StringStream) = (stream.next ()).AsCase1

let private matched (stream: StringStream) (pattern: Regex) =
    not (isNullOrUndefined (stream.``match`` pattern))

/// peek returns undefined past the end of the line, which every regex here would accept.
let private peeked (stream: StringStream) =
    if stream.eol () then
        ""
    else
        stream.peek () |> Option.defaultValue ""

let private suspend (state: State) =
    state.Holes <- (state.Mode, 0) :: state.Holes

    state.Mode <- Code

let private openBrace (state: State) =
    match state.Holes with
    | (mode, depth) :: rest -> state.Holes <- (mode, depth + 1) :: rest
    | [] -> ()

let private closeBrace (state: State) =
    match state.Holes with
    | (mode, 0) :: rest ->
        state.Holes <- rest
        state.Mode <- mode
    | (mode, depth) :: rest -> state.Holes <- (mode, depth - 1) :: rest
    | [] -> ()

let private tokenComment (stream: StringStream) (state: State) =
    let mutable finished = false

    while not finished && not (stream.eol ()) do
        let ch = next stream

        if ch = "*" && ate (stream.eat ")") then
            state.Depth <- state.Depth - 1

            if state.Depth <= 0 then
                state.Mode <- Code
                finished <- true
        elif ch = "(" && ate (stream.eat "*") then
            state.Depth <- state.Depth + 1

    "comment"

let private tokenQuoted
    (stream: StringStream)
    (state: State)
    (interpolated: bool)
    =
    let mutable finished = false

    while not finished && not (stream.eol ()) do
        let ch = next stream

        if ch = "\\" then
            next stream |> ignore
        elif ch = "\"" then
            state.Mode <- Code
            finished <- true
        elif interpolated && ch = "{" then
            if peeked stream = "{" then
                next stream |> ignore
            else
                suspend state
                finished <- true

    // A single-quoted string cannot span lines, so an unclosed one ends with the line.
    if not finished then
        state.Mode <- Code

    "string"

let private tokenVerbatim
    (stream: StringStream)
    (state: State)
    (interpolated: bool)
    =
    let mutable finished = false

    while not finished && not (stream.eol ()) do
        let ch = next stream

        if ch = "\"" then
            if peeked stream = "\"" then
                next stream |> ignore
            else
                state.Mode <- Code
                finished <- true
        elif interpolated && ch = "{" then
            if peeked stream = "{" then
                next stream |> ignore
            else
                suspend state
                finished <- true

    "string"

let private tokenTriple
    (stream: StringStream)
    (state: State)
    (interpolated: bool)
    =
    let mutable finished = false

    while not finished && not (stream.eol ()) do
        let ch = next stream

        if ch = "\"" && ate (stream.eat "\"") && ate (stream.eat "\"") then
            state.Mode <- Code
            finished <- true
        elif interpolated && ch = "{" then
            if peeked stream = "{" then
                next stream |> ignore
            else
                suspend state
                finished <- true

    "string"

/// Dispatches on the quotes following an opening ", which has already been consumed.
let private tokenOpenQuote
    (stream: StringStream)
    (state: State)
    (interpolated: bool)
    =
    if ate (stream.eat "\"") then
        if ate (stream.eat "\"") then
            state.Mode <- Text(Triple, interpolated)
            tokenTriple stream state interpolated
        else
            "string"
    else
        state.Mode <- Text(Quoted, interpolated)
        tokenQuoted stream state interpolated

let private tokenVerbatimOpen
    (stream: StringStream)
    (state: State)
    (interpolated: bool)
    =
    next stream |> ignore

    state.Mode <- Text(Verbatim, interpolated)
    tokenVerbatim stream state interpolated

let private tokenQuotedIdent (stream: StringStream) =
    let mutable finished = false

    while not finished && not (stream.eol ()) do
        if next stream = "`" && peeked stream = "`" then
            next stream |> ignore

            finished <- true

    "variableName"

let private tokenWord (stream: StringStream) =
    stream.eatWhile (fun ch -> identPart.IsMatch ch) |> ignore

    let word = stream.current ()

    if banged.Contains word && peeked stream = "!" then
        next stream |> ignore

        "keyword"
    elif keywords.Contains word then
        "keyword"
    elif word = "true" || word = "false" then
        "bool"
    elif word = "null" then
        "null"
    elif primitives.Contains word then
        "typeName"
    elif upper.IsMatch(word.Substring(0, 1)) then
        if peeked stream = "." then
            "namespace"
        else
            "typeName"
    else
        "variableName"

let private tokenCode (stream: StringStream) (state: State) =
    if stream.eatSpace () then
        null
    else

        let ch = next stream

        if ch = "(" && matched stream commentOpen then
            state.Depth <- 1
            state.Mode <- Comment
            tokenComment stream state

        elif ch = "/" && ate (stream.eat "/") then
            stream.skipToEnd ()
            "comment"

        elif ch = "\"" then
            tokenOpenQuote stream state false

        elif ch = "@" && peeked stream = "\"" then
            tokenVerbatimOpen stream state false

        elif ch = "$" && peeked stream = "\"" then
            next stream |> ignore

            tokenOpenQuote stream state true

        elif ch = "$" && peeked stream = "@" then
            next stream |> ignore

            if peeked stream = "\"" then
                tokenVerbatimOpen stream state true
            else
                "operator"

        elif
            ch = "#"
            && stream.``string``.Substring(0, int stream.start).Trim() = ""
        then
            stream.eatWhile (fun c -> identPart.IsMatch c) |> ignore

            "meta"

        elif digit.IsMatch ch then
            stream.backUp 1

            matched stream number |> ignore

            matched stream numberSuffix |> ignore

            "number"

        elif ch = "'" then
            if matched stream character then
                "character"
            else
                stream.eatWhile (fun c -> identPart.IsMatch c) |> ignore

                "typeName"

        elif ch = "^" && upper.IsMatch(peeked stream) then
            stream.eatWhile (fun c -> identPart.IsMatch c) |> ignore

            "typeName"

        elif ch = "`" && peeked stream = "`" then
            next stream |> ignore

            tokenQuotedIdent stream

        elif ch = "{" then
            openBrace state
            "punctuation"

        elif ch = "}" then
            closeBrace state
            "punctuation"

        elif
            (ch = "[" && (peeked stream = "<" || peeked stream = "|"))
            || (ch = ">" && peeked stream = "]")
            || (ch = "|" && peeked stream = "]")
        then
            next stream |> ignore

            "punctuation"

        elif identStart.IsMatch ch then
            tokenWord stream

        elif operator.IsMatch ch then
            stream.eatWhile (fun c -> operator.IsMatch c) |> ignore

            "operator"

        elif punctuation.IsMatch ch then
            "punctuation"

        else
            null

let private token (stream: StringStream) (state: State) =
    match state.Mode with
    | Code -> tokenCode stream state
    | Comment -> tokenComment stream state
    | Text(Quoted, interpolated) -> tokenQuoted stream state interpolated
    | Text(Verbatim, interpolated) -> tokenVerbatim stream state interpolated
    | Text(Triple, interpolated) -> tokenTriple stream state interpolated

/// The single quote is left out: in F# it opens a type parameter far more often than a string.
let private languageData =
    {|
        commentTokens =
            {|
                line = "//"
                block =
                    {|
                        ``open`` = "(*"
                        close = "*)"
                    |}
            |}
        closeBrackets =
            {|
                brackets =
                    [|
                        "("
                        "["
                        "{"
                        "\""
                    |]
            |}
    |}

let spec: obj =
    {|
        name = "fsharp"

        startState =
            fun _ ->
                {
                    Mode = Code
                    Depth = 0
                    Holes = []
                }

        copyState =
            fun state ->
                {
                    Mode = state.Mode
                    Depth = state.Depth
                    Holes = state.Holes
                }

        token = token
        languageData = languageData
    |}
