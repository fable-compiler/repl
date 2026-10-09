/// Runs Fable.Standalone off the main thread. Loaded as a module worker by State/Compiler.fs.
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

/// A UMD bundle served as a static asset. Vite refuses to resolve a file in /public as a
/// module, so it is fetched and evaluated instead: indirect eval runs it in the worker's
/// global scope, which is where the bundle puts the compiler.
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

/// An inlined member can be imported through the directory it was inlined from, which leaves
/// a .. segment in the path no key carries.
let private normalize (path: string) =
    let parts = ResizeArray()

    for part in path.Split '/' do
        if part = ".." && parts.Count > 0 && parts[parts.Count - 1] <> ".." then
            parts.RemoveAt(parts.Count - 1)
        elif part <> "." then
            parts.Add part

    String.concat "/" parts

type private Writer(served: Map<string, string>) =
    let builder = System.Text.StringBuilder()

    interface IWriter with
        member _.Write(text) =
            async { return builder.Append text |> ignore }

        /// An import of a precompiled source file has to point at where its JavaScript is
        /// served, not at the path it was compiled from.
        member _.MakeImportPath(path) =
            Map.tryFind (normalize path) served |> Option.defaultValue path

        member _.AddSourceMapping(_) = ()
        member _.Dispose() = ()

    /// Fable brackets its output with blank lines, which are noise in the panel and in the
    /// page the preview runs.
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
        /// What the checker was built with. FCS bakes these in, so changing them rebuilds it.
        mutable Options: string[]
        /// What tooltips and completions are answered from, so they never re-check.
        mutable Results: IParseAndCheckResults option
        /// The library set loaded, and what it takes to check against it.
        mutable Preset: string
        mutable References: string[]
        mutable Read: string -> byte[]
        mutable Precompiled: IPrecompiledInfo option
        /// Source path to the URL its compiled JavaScript is served from.
        mutable Served: Map<string, string>
        /// GetDescription formats the tooltip on every call, so the items the last completion
        /// offered are kept to describe. They belong to the checker that produced them.
        mutable Offered: CompletionItem[]
    }

let mutable private state: Ready option = None

let private post (response: Response) =
    self?postMessage (Encode.toString 0 (responseEncoder response))

/// FCS holds its options, so a change to them means a new checker.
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

/// Everything a preset takes to check against: its assemblies, read in full because
/// readAllBytes is synchronous, and its precompiled library.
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

/// Swapping the preset means a new checker, so whatever the old one answered is dropped.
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
            // Fable's JS async only unwinds the stack every 2000 binds; CompileToTargetAst
            // recurses over the whole AST and needs an empty one.
            do! Async.Sleep 0 |> Async.StartAsPromise

            let fable, transform =
                measure (fun () ->
                    ready.Manager.CompileToTargetAst(
                        libraryUrl,
                        results,
                        fileName,
                        None,
                        language
                    )
                )

            let writer = new Writer(ready.Served)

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

/// The checker answers about the file it was given, so a symbol that file does not declare
/// has no definition here to rewrite.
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

/// Whatever is asked of a worker that holds no checker is still answered, so nothing on the
/// other side waits on a reply that is never coming.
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
                reconfigure ready options
                let results = check ready code
                post (Checked(id, Array.map toDiagnostic results.Errors))
                post (Classified(id, classify ready results))

            | Compile(id, code, language, libraryUrl, options), Some ready ->
                reconfigure ready options
                return! compile ready id code language libraryUrl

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
            // Nothing was swapped: reload mutates only once every fetch has resolved, so
            // the set named here is still the one loaded.
            | Load _, Some ready ->
                post (LoadFailed(ready.Preset, error.Message))
            | request, _ ->
                match idOf request with
                | Some id -> post (Crashed(id, error.Message))
                | None -> ()
    }

let private queue = ResizeArray<Request>()

let mutable private draining = false

/// Compile checks the code it is given, so a check queued ahead of one has nothing of its
/// own left to report.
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

/// Checking blocks the worker, so a request sent while one runs is not delivered until the
/// next time the event loop is reached: yielding between requests is what puts it in the
/// queue, and so what makes a superseded check visible as one.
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
