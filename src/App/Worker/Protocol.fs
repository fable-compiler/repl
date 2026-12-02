/// Messages between the app and its worker. Both sides compile this file.
module REPL.Worker.Protocol

open Thoth.Json.Core.Auto

/// The only file the worker type-checks. Reported ranges name it.
let fileName = "Program.fs"

[<RequireQualifiedAccess>]
type Severity =
    | Hidden
    | Info
    | Warning
    | Error

type Diagnostic =
    {
        FileName: string
        StartLine: int
        StartColumn: int
        EndLine: int
        EndColumn: int
        Message: string
        Severity: Severity
        /// An FCS number such as "FS0039", or the Fable log tag such as "FABLE".
        Code: string
    }

    member this.Location =
        $"%s{this.FileName}:%i{this.StartLine}:%i{this.StartColumn}"

    member this.IsError = this.Severity = Severity.Error

    member this.IsWarning = this.Severity = Severity.Warning

type Timings =
    {
        Checker: float
        Parsing: float
        Transform: float
    }

type TaggedText =
    {
        Tag: string
        Text: string
    }

/// Overloads arrive as a tooltip each.
type ToolTip =
    {
        Signature: TaggedText[]
        XmlDoc: string[]
        /// The constraints of the signature, a line each.
        TypeMapping: TaggedText[][]
        Remarks: TaggedText[]
    }

type Completion =
    {
        Name: string
        /// The name, in backticks when it needs them.
        Insert: string
        Glyph: string
        FullName: string
    }

/// What `fable precompile` produced, as the browser is told about it.
type Precompiled =
    {
        /// Only the Fable version that wrote a library can read it.
        CompilerVersion: string
        /// Per source file: the path Fable matches, its root module, the URL of its JavaScript.
        Files: (string * string * string)[]
        /// The first member of each chunk below, which is how a name is located.
        InlineExprHeaders: string[]
        /// The bodies of those members, which the assembly does not contain.
        InlineExprChunks: string[]
    }

/// Contents of /presets/<name>.json.
type Manifest =
    {
        Preset: string
        /// Per referenced assembly: its reference name and its URL.
        Assemblies: (string * string)[]
        Precompiled: Precompiled
    }

/// One entry of /presets/index.json.
type Catalogued =
    {
        Name: string
        /// Every package compiled into the set's assembly: its id and its version.
        Packages: (string * string)[]
        /// Names an "is not defined" diagnostic could quote.
        Names: string[]
    }

/// Lines are 1-based, columns 0-based.
type Occurrence =
    {
        Line: int
        StartColumn: int
        EndColumn: int
    }

/// Lines are 1-based, columns 0-based.
type Location =
    {
        FileName: string
        StartLine: int
        StartColumn: int
        EndLine: int
        EndColumn: int
    }

type Declaration =
    | DeclaredAt of Location
    /// A symbol from a referenced assembly.
    | DeclaredOutside of assembly: string * symbol: string
    | NotDeclared

/// Lines are 1-based, columns 0-based.
type Classification =
    {
        StartLine: int
        StartColumn: int
        EndLine: int
        EndColumn: int
        Class: string
    }

type Request =
    /// Answered once, with Started or StartFailed.
    | Start of compilerUrl: string * manifest: Manifest
    /// Answered with Loaded or LoadFailed.
    | Load of manifest: Manifest
    /// Type-checks without emitting.
    | Check of id: int * code: string * options: string[]
    | Compile of
        id: int *
        code: string *
        language: string *
        libraryUrl: string *
        options: string[]
    /// Line is 1-based, column 0-based.
    | Tooltip of id: int * line: int * column: int * lineText: string
    | Complete of id: int * line: int * column: int * lineText: string
    | Describe of id: int * name: string
    | Rename of id: int * line: int * column: int * lineText: string
    | Declaration of id: int * line: int * column: int * lineText: string

type Response =
    | Started of version: string
    | Loaded of preset: string
    /// Nothing is loaded and nothing can be compiled.
    | StartFailed of message: string
    /// The preset named here is still loaded.
    | LoadFailed of preset: string * message: string
    | Checked of id: int * diagnostics: Diagnostic[]
    | Classified of id: int * classification: Classification[]
    | Compiled of
        id: int *
        code: string *
        diagnostics: Diagnostic[] *
        timings: Timings
    | Crashed of id: int * message: string
    | FoundTooltip of id: int * tooltips: ToolTip[]
    | FoundCompletions of id: int * completions: Completion[]
    | FoundDescription of id: int * tooltips: ToolTip[]
    | FoundUses of id: int * occurrences: Occurrence[]
    | FoundDeclaration of id: int * declaration: Declaration

let requestEncoder = Encode.Auto.generateEncoderCached<Request>()
let requestDecoder = Decode.Auto.generateDecoderCached<Request>()

let responseEncoder = Encode.Auto.generateEncoderCached<Response>()
let responseDecoder = Decode.Auto.generateDecoderCached<Response>()
