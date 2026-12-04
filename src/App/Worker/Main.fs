/// Loaded as a module worker by State/Compiler.fs.
module REPL.Worker.Main

open Fable.Core
open Fable.Core.JsInterop
open Fable.Standalone
open Thoth.Json.Core
open Thoth.Json.JavaScript
open REPL.Worker.Protocol

[<Global>]
let private self: obj = jsNative

type private IFableInit =
    abstract init: unit -> IFableManager

/// Vite cannot import a file from /public as a module, and the UMD bundle must run in global scope.
let private loadCompiler (url: string) : JS.Promise<unit> =
    emitJsExpr url "fetch($0).then(r => r.text()).then(src => (0, eval)(src))"

let private compiler () : IFableInit =
    emitJsExpr () "globalThis.__FABLE_STANDALONE__"

/// readAllBytes has to be synchronous, so every assembly is fetched up front.
let private getAssemblyReader
    (getUrl: string -> string, assemblies: string[])
    : JS.Promise<string -> byte[]>
    =
    importMember "@fable-org/fable-standalone/src/Worker/util.js"

let private projectName = "project.fsproj"

let private measure (f: unit -> 'T) =
    let before: float = self?performance?now()
    let result = f ()

    result, self?performance?now() - before

let private toDiagnostic (error: Fable.Standalone.Error) =
    {
        FileName = error.FileName
        StartLine = error.StartLine
        StartColumn = error.StartColumn
        EndLine = error.EndLine
        EndColumn = error.EndColumn
        Message = error.Message

        Severity =
            match error.Severity with
            | DiagnosticSeverity.Hidden -> Severity.Hidden
            | DiagnosticSeverity.Info -> Severity.Info
            | DiagnosticSeverity.Warning -> Severity.Warning
            | DiagnosticSeverity.Error -> Severity.Error

        Code = error.Code
    }

let private toTagged (text: Fable.Standalone.TaggedText) =
    {
        Tag = unbox text.Tag
        Text = text.Text
    }

let private toToolTip (tip: Fable.Standalone.ToolTip) =
    {
        Signature = tip.Signature |> Array.map toTagged
        XmlDoc = tip.XmlDoc
        TypeMapping = tip.TypeMapping |> Array.map (Array.map toTagged)
        Remarks = tip.Remarks |> Array.map toTagged
    }

let private toClassification (item: SemanticClassification) =
    {
        StartLine = item.Range.StartLine
        StartColumn = item.Range.StartColumn
        EndLine = item.Range.EndLine
        EndColumn = item.Range.EndColumn
        Class = unbox item.Type
    }

/// Imports of inlined members can contain a `..` segment that no key carries.
let private normalize (path: string) =
    let parts = ResizeArray()

    for part in path.Split '/' do
        if part = ".." && parts.Count > 0 && parts[parts.Count - 1] <> ".." then
            parts.RemoveAt(parts.Count - 1)
        elif part <> "." then
            parts.Add part

    String.concat "/" parts

/// Precompiled libraries and the served fable-library are JavaScript only.
let private libraryFor (language: string) (libraryUrl: string) =
    match language with
    | "py" -> "fable-library-py"
    | "rs" -> "fable-library-rust"
    | "dart" -> "fable-library-dart"
    | "beam" -> "fable-library-beam"
    | _ -> libraryUrl

/// An inlined member keeps its fable-library import relative to the folder the library was precompiled in.
let private libraryFile =
    System.Text.RegularExpressions.Regex "/fable-library-js[^/]*/(.+)$"

type private Writer
    (served: Map<string, string>, language: string, libraryUrl: string) =
    let builder = System.Text.StringBuilder()

    let resolve (path: string) =
        let path = normalize path

        match Map.tryFind path served with
        | Some url -> url
        | None ->
            let found = libraryFile.Match path

            if found.Success then
                $"%s{libraryUrl}/%s{found.Groups[1].Value}"
            else
                path

    interface IWriter with
        member _.Write(text) =
            async { return builder.Append text |> ignore }

        member _.MakeImportPath(path) =
            match language with
            | "py" ->
                path
                    .Replace("/", ".")
                    .Replace("-", "_")
                    .Replace(".py", "")
                    .ToLowerInvariant()
            | "js"
            | "ts" -> resolve path
            | _ -> path

        member _.AddSourceMapping(_) = ()
        member _.Dispose() = ()

    member _.Result = builder.ToString().Trim()

let private precompiledInfo (value: Precompiled) (chunks: string[]) =
    let roots =
        value.Files
        |> Array.map (fun (path, rootModule, _) -> path, rootModule)
        |> Map.ofArray

    { new IPrecompiledInfo with
        // Fable.Naming.fablePrecompile, which the worker cannot reference.
        member _.DllPath = "Fable.Precompiled.dll"
        member _.TryGetRootModule(path) = Map.tryFind path roots
        member _.InlineExprHeaders = value.InlineExprHeaders
        member _.ReadInlineExprsChunk(index) = chunks[index]
    }

type private Ready =
    {
        Manager: IFableManager
        mutable Checker: IChecker
        mutable CheckerTime: float
        /// FCS bakes these into the checker.
        mutable Options: string[]
        mutable Results: IParseAndCheckResults option
        mutable Preset: string
        mutable References: string[]
        mutable Read: string -> byte[]
        mutable Precompiled: IPrecompiledInfo option
        /// Source path to the URL of its compiled JavaScript.
        mutable Served: Map<string, string>
        /// Items of the last completion, valid only for the checker that produced them.
        mutable Offered: CompletionItem[]
    }

let mutable private state: Ready option = None

let private post (response: Response) =
    self?postMessage (Encode.toString 0 (responseEncoder response))

[<Literal>]
let private typedArraysFlag = "--typedArrays"

/// Fable reads --typedArrays; FCS does not know it.
let private fSharpOptions (options: string[]) =
    options |> Array.filter (fun option -> option <> typedArraysFlag)

let private reconfigure (ready: Ready) (options: string[]) =
    if ready.Options <> options then
        let checker, time =
            measure (fun () ->
                ready.Manager.CreateChecker(
                    ready.References,
                    ready.Read,
                    options
                )
            )

        ready.Checker <- checker
        ready.CheckerTime <- time
        ready.Options <- options

let private check (ready: Ready) (code: string) =
    let results =
        ready.Manager.ParseAndCheckFileInProject(
            ready.Checker,
            fileName,
            projectName,
            [| fileName |],
            [| code |],
            ?precompiledInfo = ready.Precompiled
        )

    ready.Results <- Some results
    results

let private classify (ready: Ready) (results: IParseAndCheckResults) =
    ready.Manager.GetSemanticClassification results
    |> Array.map toClassification

let private load (manager: IFableManager) (manifest: Manifest) =
    promise {
        let names = manifest.Assemblies |> Array.map fst
        let urls = Map.ofArray manifest.Assemblies

        let! reader =
            getAssemblyReader ((fun name -> Map.find name urls), names)

        let precompiled = manifest.Precompiled

        // A library written by another Fable cannot be read by this one.
        let! info =
            if precompiled.CompilerVersion = manager.Version then
                precompiled.InlineExprChunks
                |> Array.map (fun url ->
                    emitJsExpr url "fetch($0).then(r => r.text())"
                    : JS.Promise<string>
                )
                |> Promise.all
                |> Promise.map (fun chunks ->
                    Some(precompiledInfo precompiled chunks)
                )
            else
                Promise.lift None

        let served =
            match info with
            | Some _ ->
                precompiled.Files
                |> Array.map (fun (path, _, outPath) -> normalize path, outPath)
                |> Map.ofArray
            | None -> Map.empty

        return names, reader, info, served
    }

let private start compilerUrl (manifest: Manifest) (options: string[]) =
    promise {
        do! loadCompiler compilerUrl

        let manager = (compiler ()).init()
        let! names, reader, info, served = load manager manifest

        let checker, time =
            measure (fun () -> manager.CreateChecker(names, reader, options))

        state <-
            Some
                {
                    Manager = manager
                    Checker = checker
                    CheckerTime = time
                    Options = options
                    Results = None
                    Preset = manifest.Preset
                    References = names
                    Read = reader
                    Precompiled = info
                    Served = served
                    Offered = [||]
                }

        post (Started manager.Version)
    }

let private reload (ready: Ready) (manifest: Manifest) =
    promise {
        let! names, reader, info, served = load ready.Manager manifest

        let checker, time =
            measure (fun () ->
                ready.Manager.CreateChecker(names, reader, ready.Options)
            )

        ready.Checker <- checker
        ready.CheckerTime <- time
        ready.Results <- None
        ready.Preset <- manifest.Preset
        ready.References <- names
        ready.Read <- reader
        ready.Precompiled <- info
        ready.Served <- served
        ready.Offered <- [||]

        post (Loaded manifest.Preset)
    }

let private compile
    (ready: Ready)
    id
    (code: string)
    (language: string)
    (libraryUrl: string)
    (typedArrays: bool)
    =
    promise {
        let results, parsing = measure (fun () -> check ready code)
        let errors = results.Errors
        post (Classified(id, classify ready results))

        if
            errors
            |> Array.exists (fun error ->
                error.Severity = DiagnosticSeverity.Error
            )
        then
            post (
                Compiled(
                    id,
                    "",
                    Array.map toDiagnostic errors,
                    {
                        Checker = ready.CheckerTime
                        Parsing = parsing
                        Transform = 0.
                    }
                )
            )
        else
            // Fable's JS async only unwinds the stack every 2000 binds; CompileToTargetAst needs an empty one.
            do! Async.Sleep 0 |> Async.StartAsPromise

            let fable, transform =
                measure (fun () ->
                    ready.Manager.CompileToTargetAst(
                        libraryFor language libraryUrl,
                        results,
                        fileName,
                        Some typedArrays,
                        language
                    )
                )

            let writer = new Writer(ready.Served, language, libraryUrl)

            do!
                ready.Manager.PrintTargetAst(fable, writer)
                |> Async.StartAsPromise

            post (
                Compiled(
                    id,
                    writer.Result,
                    Array.append errors fable.FableErrors
                    |> Array.map toDiagnostic,
                    {
                        Checker = ready.CheckerTime
                        Parsing = parsing
                        Transform = transform
                    }
                )
            )
    }

/// Only symbols declared in the checked file can be renamed.
let private uses
    (ready: Ready)
    (results: IParseAndCheckResults)
    (line: int)
    (column: int)
    (lineText: string)
    =
    match
        ready.Manager.GetSymbolAtLocation(results, line, column, lineText)
    with
    | None -> [||]
    | Some symbol ->
        let found = ready.Manager.GetUsesOfSymbolInFile(results, symbol)

        if found |> Array.exists (fun item -> item.IsDefinition) then
            found
            |> Array.map (fun item ->
                {
                    Line = item.Range.StartLine
                    StartColumn = item.Range.StartColumn
                    EndColumn = item.Range.EndColumn
                }
            )
        else
            [||]

let private idOf (request: Request) =
    match request with
    | Start _
    | Load _ -> None
    | Check(id, _, _)
    | Compile(id, _, _, _, _)
    | Tooltip(id, _, _, _)
    | Complete(id, _, _, _)
    | Describe(id, _)
    | Rename(id, _, _, _)
    | Declaration(id, _, _, _) -> Some id

/// Every request must get a reply, even without a checker.
let private notLoaded (request: Request) =
    let message = "The compiler is not loaded."

    match request with
    | Start _
    | Load _ -> StartFailed message
    | Check(id, _, _) -> Checked(id, [||])
    | Compile(id, _, _, _, _) -> Crashed(id, message)
    | Tooltip(id, _, _, _) -> FoundTooltip(id, [||])
    | Complete(id, _, _, _) -> FoundCompletions(id, [||])
    | Describe(id, _) -> FoundDescription(id, [||])
    | Rename(id, _, _, _) -> FoundUses(id, [||])
    | Declaration(id, _, _, _) -> FoundDeclaration(id, NotDeclared)

let private handle (request: Request) =
    promise {
        try
            match request, state with
            | Start(compilerUrl, manifest), None ->
                return! start compilerUrl manifest [||]

            | Load manifest, Some ready when manifest.Preset <> ready.Preset ->
                return! reload ready manifest

            | Load _, Some ready -> post (Loaded ready.Preset)

            | Check(id, code, options), Some ready ->
                reconfigure ready (fSharpOptions options)
                let results = check ready code
                post (Checked(id, Array.map toDiagnostic results.Errors))
                post (Classified(id, classify ready results))

            | Compile(id, code, language, libraryUrl, options), Some ready ->
                reconfigure ready (fSharpOptions options)

                return!
                    compile
                        ready
                        id
                        code
                        language
                        libraryUrl
                        (Array.contains typedArraysFlag options)

            | Tooltip(id, line, column, lineText), Some ready ->
                match ready.Results with
                | Some results ->
                    post (
                        FoundTooltip(
                            id,
                            ready.Manager.GetToolTips(
                                results,
                                line,
                                column,
                                lineText
                            )
                            |> Array.map toToolTip
                        )
                    )
                | None -> post (FoundTooltip(id, [||]))

            | Complete(id, line, column, lineText), Some ready ->
                match ready.Results with
                | Some results ->
                    let items =
                        ready.Manager.GetCompletionsAtLocation(
                            results,
                            line,
                            column,
                            lineText
                        )

                    ready.Offered <- items

                    let found =
                        items
                        |> Array.map (fun item ->
                            {
                                Name = item.Completion.NameInList
                                Insert = item.Completion.NameInCode
                                Glyph = unbox item.Completion.Glyph
                                FullName = item.Completion.FullName
                            }
                        )

                    post (FoundCompletions(id, found))
                | None -> post (FoundCompletions(id, [||]))

            | Describe(id, name), Some ready ->
                let found =
                    match
                        ready.Offered
                        |> Array.tryFind (fun item ->
                            item.Completion.NameInList = name
                        )
                    with
                    | Some item -> item.GetDescription() |> Array.map toToolTip
                    | None -> [||]

                post (FoundDescription(id, found))

            | Rename(id, line, column, lineText), Some ready ->
                match ready.Results with
                | Some results ->
                    post (
                        FoundUses(id, uses ready results line column lineText)
                    )
                | None -> post (FoundUses(id, [||]))

            | Declaration(id, line, column, lineText), Some ready ->
                match ready.Results with
                | Some results ->
                    let found =
                        match
                            ready.Manager.GetDeclarationLocation(
                                results,
                                line,
                                column,
                                lineText
                            )
                        with
                        | DeclarationLocation.Found range ->
                            DeclaredAt
                                {
                                    FileName = range.FileName
                                    StartLine = range.StartLine
                                    StartColumn = range.StartColumn
                                    EndLine = range.EndLine
                                    EndColumn = range.EndColumn
                                }
                        | DeclarationLocation.External(assembly, symbol) ->
                            DeclaredOutside(assembly, symbol)
                        | DeclarationLocation.NotFound _ -> NotDeclared

                    post (FoundDeclaration(id, found))
                | None -> post (FoundDeclaration(id, NotDeclared))

            | Start _, Some ready -> post (Started ready.Manager.Version)
            | request, None -> post (notLoaded request)
        with error ->
            match request, state with
            | Start _, _ -> post (StartFailed error.Message)
            | Load manifest, None -> post (StartFailed error.Message)
            // reload mutates nothing until every fetch has resolved.
            | Load _, Some ready ->
                post (LoadFailed(ready.Preset, error.Message))
            | request, _ ->
                match idOf request with
                | Some id -> post (Crashed(id, error.Message))
                | None -> ()
    }

let private queue = ResizeArray<Request>()

let mutable private draining = false

/// A later Check or Compile reports diagnostics for newer code.
let private superseded (request: Request) =
    match request with
    | Check _ ->
        queue.Exists(fun later ->
            match later with
            | Check _
            | Compile _ -> true
            | _ -> false
        )
    | _ -> false

/// Messages sent during a check are only queued once the event loop runs.
let private drain () =
    promise {
        try
            while queue.Count > 0 do
                // Async.Sleep compiles to setTimeout, not a microtask.
                do! Async.Sleep 0 |> Async.StartAsPromise

                let request = queue[0]
                queue.RemoveAt 0

                if not (superseded request) then
                    do! handle request
        finally
            draining <- false
    }

let private enqueue (request: Request) =
    queue.Add request

    if not draining then
        draining <- true
        drain () |> Promise.start

self?addEventListener (
    "message",
    fun event ->
        let payload: string = event?data

        match Decode.fromString requestDecoder payload with
        | Ok request -> enqueue request
        | Error message -> JS.console.error ("[worker] " + message)
)
