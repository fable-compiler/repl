/// The messages the app and its worker exchange. Both sides compile this file, so the shape on
/// the wire is whatever Auto makes of these types and nothing else ever reads it.
module REPL.Worker.Protocol

open Thoth.Json.Core.Auto

/// The one file the worker type-checks, which is what the ranges it reports name.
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
        /// What to insert, which is the name in backticks when it needs them.
        Insert: string
        Glyph: string
        FullName: string
    }

/// What `fable precompile` produced, as the browser is told about it.
type Precompiled =
    {
        /// The Fable that wrote it. A library is only readable by the one that did.
        CompilerVersion: string
        /// For each source file: what Fable matches it on, its root module, and where its
        /// compiled JavaScript is served.
        Files: (string * string * string)[]
        /// The first member of each chunk below, which is how a name is located.
        InlineExprHeaders: string[]
        /// The bodies of those members. F# keeps an inline body out of the assembly.
        InlineExprChunks: string[]
    }

/// A library set the checker can be built against, as the build wrote it to
/// /presets/<name>.json. Only one is loaded at a time.
type Manifest =
    {
        Preset: string
        /// Each assembly the checker references: the name it is referenced under, and where
        /// it is served.
        Assemblies: (string * string)[]
        Precompiled: Precompiled
    }

/// One library set as the build catalogued it in /presets/index.json, which the app reads
/// before it starts the worker.
type Catalogued =
    {
        Name: string
        /// Every package compiled into the set's assembly: its id and its version.
        Packages: (string * string)[]
        /// Every name the set defines that an "is not defined" diagnostic could quote, so a
        /// missing one can be traced back to the set that holds it.
        Names: string[]
    }

/// Where one use of a renamed symbol sits. Lines are 1-based, columns 0-based, as the
/// checker reports them.
type Occurrence =
    {
        Line: int
        StartColumn: int
        EndColumn: int
    }

/// Where a symbol is declared. Lines are 1-based, columns 0-based, as the checker reports
/// them.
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
    /// A symbol from a referenced assembly, which has no source to go to.
    | DeclaredOutside of assembly: string * symbol: string
    | NotDeclared

/// Lines are 1-based, columns 0-based, as the checker reports them.
type Classification =
    {
        StartLine: int
        StartColumn: int
        EndLine: int
        EndColumn: int
        Class: string
    }

type Request =
    /// Loads the compiler and builds the type checker. Answered once, with Started or
    /// StartFailed.
    | Start of compilerUrl: string * manifest: Manifest
    /// Builds the checker again against another library set. Answered with Loaded or
    /// LoadFailed, which leaves the previous set in place.
    | Load of manifest: Manifest
    /// Type-checks without emitting. Sent while typing, so it carries an id to supersede.
    | Check of id: int * code: string * options: string[]
    | Compile of
        id: int *
        code: string *
        language: string *
        libraryUrl: string *
        options: string[]
    /// Line is 1-based and column 0-based, which is what the checker expects.
    | Tooltip of id: int * line: int * column: int * lineText: string
    | Complete of id: int * line: int * column: int * lineText: string
    /// The checker only formats a completion's documentation when it is asked for it.
    | Describe of id: int * name: string
    /// Every use of the symbol at the position.
    | Rename of id: int * line: int * column: int * lineText: string
    | Declaration of id: int * line: int * column: int * lineText: string

type Response =
    | Started of version: string
    | Loaded of preset: string
    /// Nothing is loaded and nothing can be compiled.
    | StartFailed of message: string
    /// The switch failed and the set named here is still loaded, so the session survives.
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
