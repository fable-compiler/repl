module Build.Precompile

open System.IO
open System.Reflection
open System.Reflection.Metadata
open System.Reflection.PortableExecutable
open System.Text.Json
open System.Text.RegularExpressions
open SimpleExec
open BlackFox.CommandLine
open Build.Workspace

let private projectsRoot = Workspace.src.``Repl.Lib``.``.``

let private outputRoot =
    VirtualWorkspace.src.App.``public``.js.precompiled.``.``

let private metadataRoot = VirtualWorkspace.src.App.``public``.metadata.``.``

let private catalogueRoot = VirtualWorkspace.src.App.``public``.presets.``.``

let private publicRoot = VirtualWorkspace.src.App.``public``.``.``

let private cacheRoot = Path.Combine(root, ".precompile")

/// A library set the REPL can compile against, named after its directory under src/Repl.Lib.
/// Only one is loaded at a time, so sets that declare the same types can both be offered.
let presets =
    Directory.EnumerateDirectories projectsRoot
    |> Seq.map Path.GetFileName
    |> Seq.sort
    |> Seq.toList

/// The precompiled JavaScript imports the copy of fable-library it was built against. The
/// compiler bundle ships the same one, so the imports are pointed at that instead.
let private libraryImport =
    Regex @"(?:\.{1,2}/)+(?:fable_modules/)?fable-library-js[^/""]*/"

let private servedUrl (directory: string) =
    "/" + Path.GetRelativePath(publicRoot, directory).Replace("\\", "/") + "/"

type private Paths =
    {
        Name: string
        /// Holds the .fsproj and its obj directory.
        Directory: string
        Project: string
        Assets: string
        /// Where `fable precompile` writes, which is also where the stamp lives.
        Cache: string
        Out: string
        /// Holds precompiled_info.json and the assembly.
        Modules: string
        ServedJs: string
        ServedJsUrl: string
        ServedMetadata: string
        ServedMetadataUrl: string
        /// What the worker is handed to load the set.
        Manifest: string
    }

let private pathsOf (preset: string) =
    let directory = Path.Combine(projectsRoot, preset)
    let cache = Path.Combine(cacheRoot, preset)
    let out = Path.Combine(cache, "out")
    let servedJs = Path.Combine(outputRoot, preset)
    let servedMetadata = Path.Combine(metadataRoot, preset)

    {
        Name = preset
        Directory = directory
        Project = Path.Combine(directory, $"Repl.Lib.%s{preset}.fsproj")
        Assets = Path.Combine(directory, "obj", "project.assets.json")
        Cache = cache
        Out = out
        Modules = Path.Combine(out, "fable_modules")
        ServedJs = servedJs
        ServedJsUrl = servedUrl servedJs
        ServedMetadata = servedMetadata
        ServedMetadataUrl = servedUrl servedMetadata
        Manifest = Path.Combine(catalogueRoot, preset + ".json")
    }

let private sourceStamp (paths: Paths) =
    Directory.EnumerateFiles(
        paths.Directory,
        "*.*",
        SearchOption.AllDirectories
    )
    |> Seq.filter (fun file ->
        let name = Path.GetFileName file
        name.EndsWith ".fs" || name.EndsWith ".fsproj"
    )
    |> Seq.sort
    |> Seq.map (fun file ->
        $"%s{file}:%i{FileInfo(file).LastWriteTimeUtc.Ticks}"
    )
    |> String.concat ";"

let private run (fableVersion: string) (paths: Paths) =
    Command.Run(
        "dotnet",
        CmdLine.empty
        |> CmdLine.append "dnx"
        |> CmdLine.append $"fable@%s{fableVersion}"
        // Without the separator dnx reads Fable's flags as its own.
        |> CmdLine.append "--"
        |> CmdLine.append "precompile"
        |> CmdLine.append paths.Project
        |> CmdLine.appendPrefix "--outDir" paths.Out
        |> CmdLine.toString,
        workingDirectory = root
    )

let private property (file: string) (name: string) (element: JsonElement) =
    match element.TryGetProperty name with
    | true, value -> value
    | _ -> failwith $"%s{file} declares no %s{name}"

/// One compiled source file: where Fable read it, the module it declares, and the
/// JavaScript it produced, which is absent when the file compiled to nothing.
type private Compiled =
    {
        Source: string
        RootModule: string
        OutPath: string
    }

type private Info =
    {
        CompilerVersion: string
        Files: Compiled[]
        InlineExprHeaders: string[]
        /// The packages whose F# sources went into the assembly, as the
        /// "PackageId.Version" directory names Fable gave them.
        Packages: Set<string>
    }

let private readInfo (paths: Paths) =
    let file = Path.Combine(paths.Modules, "precompiled_info.json")

    if not (File.Exists file) then
        failwith $"%s{file} is missing after precompiling %s{paths.Name}"

    use document = JsonDocument.Parse(File.ReadAllText file)
    let node = document.RootElement
    let declared name element = property file name element

    let files =
        (declared "Files" node).EnumerateObject()
        |> Seq.map (fun entry ->
            {
                Source = entry.Name
                RootModule = (declared "RootModule" entry.Value).GetString()
                OutPath = (declared "OutPath" entry.Value).GetString()
            }
        )
        |> Seq.toArray

    let packageOf (source: string) =
        let parts = source.Replace("\\", "/").Split '/'

        match Array.tryFindIndex ((=) "fable_modules") parts with
        | Some index when index + 1 < parts.Length -> Some parts[index + 1]
        | _ -> None

    {
        CompilerVersion = (declared "CompilerVersion" node).GetString()
        Files = files
        InlineExprHeaders =
            match node.TryGetProperty "InlineExprHeaders" with
            | true, value ->
                value.EnumerateArray() |> Seq.map _.GetString() |> Seq.toArray
            | _ -> [||]
        Packages = files |> Seq.choose (_.Source >> packageOf) |> Set.ofSeq
    }

type private Library =
    {
        /// As NuGet writes it: "PackageId/Version".
        Name: string
        Compile: string[]
    }

type private Assets =
    {
        PackageFolders: string[]
        Libraries: Library[]
    }

let private readAssets (paths: Paths) =
    if not (File.Exists paths.Assets) then
        failwith
            $"%s{paths.Assets} is missing - restore %s{Path.GetFileName paths.Project} first"

    use document = JsonDocument.Parse(File.ReadAllText paths.Assets)
    let node = document.RootElement
    let declared name = property paths.Assets name node

    {
        PackageFolders =
            (declared "packageFolders").EnumerateObject()
            |> Seq.map _.Name
            |> Seq.toArray

        Libraries =
            (declared "targets").EnumerateObject()
            |> Seq.collect (fun target -> target.Value.EnumerateObject())
            |> Seq.map (fun library ->
                {
                    Name = library.Name
                    Compile =
                        match library.Value.TryGetProperty "compile" with
                        | true, files ->
                            files.EnumerateObject()
                            |> Seq.map _.Name
                            |> Seq.toArray
                        | _ -> [||]
                }
            )
            |> Seq.toArray
    }

/// A plugin, or what a plugin is built on. Their only job is to be loaded into the compiler,
/// which the browser cannot do. Referencing one makes the compiler emit nothing at all for a
/// file that uses its attributes, without reporting an error.
let private isPlugin (assembly: string) =
    assembly.EndsWith ".Plugin"
    || assembly.EndsWith "CompilerPlugins"
    || assembly = "Fable.AST"

/// Whether the set adds anything a user could open from this package: either Fable merged
/// its sources, or it carries a reference assembly that is served alongside the set.
let private offers (core: Set<string>) (info: Info) (library: Library) =
    info.Packages.Contains(library.Name.Replace("/", "."))
    || library.Compile
       |> Array.exists (fun file ->
           let assembly =
               Path.GetFileNameWithoutExtension(Path.GetFileName file)

           file.EndsWith ".dll"
           && not (isPlugin assembly)
           && not (core.Contains assembly)
       )

/// Everything the library is built against has to be referenced too, or the checker reports
/// an internal error on the first use of a type it cannot resolve. What every set references
/// is served once, so only what this one adds is copied.
let private copyReferences (paths: Paths) (info: Info) (assets: Assets) =
    let core = CompilerAssets.coreAssemblies () |> Set.ofArray

    let libraries =
        assets.Libraries
        // Referencing both the package and the precompiled assembly makes the member
        // ambiguous, and F# picks the package, which carries no sources for Fable to compile.
        |> Array.filter (fun library ->
            not (info.Packages.Contains(library.Name.Replace("/", ".")))
        )

    let separator = string Path.DirectorySeparatorChar

    for library in libraries do
        for file in library.Compile do
            let name = Path.GetFileName file
            let assembly = Path.GetFileNameWithoutExtension name

            if
                name.EndsWith ".dll"
                && not (isPlugin assembly)
                && not (core.Contains assembly)
            then
                let relative =
                    Path.Combine(
                        library.Name.Replace("/", separator).ToLowerInvariant(),
                        file.Replace("/", separator)
                    )

                let target =
                    Path.Combine(
                        paths.ServedMetadata,
                        name + CompilerAssets.AssemblySuffix
                    )

                if not (File.Exists target) then
                    match
                        assets.PackageFolders
                        |> Array.tryPick (fun folder ->
                            let source = Path.Combine(folder, relative)

                            if File.Exists source then
                                Some source
                            else
                                None
                        )
                    with
                    | Some source -> File.Copy(source, target)
                    | None ->
                        let tried = assets.PackageFolders |> String.concat ", "

                        failwith
                            $"%s{library.Name} declares %s{file}, which is in none of: %s{tried}"

let private copyAssets (paths: Paths) (info: Info) (assets: Assets) =
    for file in
        Directory.EnumerateFiles(paths.Out, "*.js", SearchOption.AllDirectories) do
        let relative = Path.GetRelativePath(paths.Out, file).Replace("\\", "/")

        if not (relative.Contains "fable-library-js") then
            let target = Path.Combine(paths.ServedJs, relative)
            Directory.CreateDirectory(Path.GetDirectoryName target) |> ignore

            File.WriteAllText(
                target,
                libraryImport.Replace(
                    File.ReadAllText file,
                    "/js/repl/fable-library-js/"
                )
            )

    let inlineExprs = Path.Combine(paths.Modules, "inline_exprs")

    if Directory.Exists inlineExprs then
        for chunk in Directory.EnumerateFiles(inlineExprs, "*.browser.json") do
            let target =
                Path.Combine(
                    paths.ServedJs,
                    "fable_modules",
                    "inline_exprs",
                    Path.GetFileName chunk
                )

            Directory.CreateDirectory(Path.GetDirectoryName target) |> ignore
            File.Copy(chunk, target, true)

    // The checker reads it alongside the other references.
    File.Copy(
        Path.Combine(paths.Modules, "Fable.Precompiled.dll"),
        Path.Combine(
            paths.ServedMetadata,
            "Fable.Precompiled.dll" + CompilerAssets.AssemblySuffix
        ),
        true
    )

    copyReferences paths info assets

/// What the set offers, which is every package a user can open from. The project the set is
/// built from is not a package, so it is not one of them.
let private packagesOf (info: Info) (assets: Assets) =
    let core = CompilerAssets.coreAssemblies () |> Set.ofArray

    assets.Libraries
    |> Array.filter (offers core info)
    |> Array.choose (fun library ->
        match library.Name.Split '/' with
        | [| id; version |] ->
            Some
                [|
                    id
                    version
                |]
        | _ -> None
    )
    |> Array.sortBy Array.head

/// Every name the set defines that could appear in an "is not defined" diagnostic: each
/// namespace, each of its segments, and every top-level type and module.
let private namesOf (paths: Paths) =
    let assembly = Path.Combine(paths.Modules, "Fable.Precompiled.dll")
    use stream = File.OpenRead assembly
    use reader = new PEReader(stream)
    let metadata = reader.GetMetadataReader()
    let names = System.Collections.Generic.HashSet<string>()

    // Compiler-generated names: closures carry @, anonymous records are <>f__AnonymousType,
    // and neither can be written in source, so neither can go missing from it.
    let generated =
        [|
            "@"
            "$"
            "<"
            ">"
        |]

    let add (name: string) =
        if
            name <> ""
            && not (generated |> Array.exists (fun mark -> name.Contains mark))
        then
            names.Add name |> ignore

    for handle in metadata.TypeDefinitions do
        let definition = metadata.GetTypeDefinition handle

        if
            definition.Attributes.HasFlag TypeAttributes.Public
            && not definition.IsNested
        then
            let declared = metadata.GetString definition.Name

            let name =
                match declared.IndexOf '`' with
                | -1 -> declared
                | index -> declared.Substring(0, index)

            if not (name.EndsWith "DebugTypeProxy") then
                add name

                // F# compiles `module X` next to a `type X` as the type `XModule`.
                if name.EndsWith "Module" then
                    add (name.Substring(0, name.Length - 6))

            match metadata.GetString definition.Namespace with
            | "" -> ()
            | ns ->
                let parts = ns.Split '.'

                for part in parts do
                    add part

                for length in 1 .. parts.Length do
                    add (String.concat "." parts[0 .. length - 1])

    names |> Seq.sort |> Seq.toArray

/// Everything the worker is handed to load the set: where each assembly it references is
/// served, where each precompiled source file went, and the inline member bodies, which F#
/// keeps out of the assembly.
let private writeManifest (paths: Paths) (info: Info) =
    let files =
        info.Files
        // Fable records an output path for every source, including ones it emitted nothing
        // for. Publishing those would assert URLs that are not served.
        |> Array.filter (fun file -> File.Exists file.OutPath)
        // Shaped as the app's Precompiled record is at runtime: field names as declared, and
        // a tuple as an array.
        |> Array.map (fun file ->
            [|
                file.Source
                file.RootModule
                paths.ServedJsUrl
                + Path
                    .GetRelativePath(paths.Out, file.OutPath)
                    .Replace("\\", "/")
            |]
        )

    let chunks =
        info.InlineExprHeaders
        |> Array.mapi (fun index _ ->
            paths.ServedJsUrl
            + $"fable_modules/inline_exprs/inline_exprs_%i{index}.browser.json"
        )

    let served (directory: string) (url: string) =
        Directory.EnumerateFiles(
            directory,
            "*.dll" + CompilerAssets.AssemblySuffix
        )
        |> Seq.map CompilerAssets.assemblyName
        |> Seq.sort
        |> Seq.map (fun name ->
            [|
                name
                url + name + ".dll" + CompilerAssets.AssemblySuffix
            |]
        )

    let manifest =
        {|
            Preset = paths.Name
            Assemblies =
                Seq.append
                    (served metadataRoot (servedUrl metadataRoot))
                    (served paths.ServedMetadata paths.ServedMetadataUrl)
                |> Seq.toArray

            Precompiled =
                {|
                    CompilerVersion = info.CompilerVersion
                    Files = files
                    InlineExprHeaders = info.InlineExprHeaders
                    InlineExprChunks = chunks
                |}
        |}

    File.WriteAllText(paths.Manifest, JsonSerializer.Serialize manifest)

let private runOne (fableVersion: string) (preset: string) =
    let paths = pathsOf preset

    if not (File.Exists paths.Project) then
        failwith
            $"%s{paths.Directory} holds no %s{Path.GetFileName paths.Project}"

    let stampFile = Path.Combine(paths.Cache, ".stamp")
    let stamp = $"%s{fableVersion}|%s{sourceStamp paths}"

    if File.Exists stampFile && File.ReadAllText stampFile = stamp then
        printfn $"Precompiled %s{preset} is up to date"
    else
        printfn
            $"Precompiling %s{preset} with Fable %s{fableVersion} - this takes a minute"

        if Directory.Exists paths.Cache then
            Directory.Delete(paths.Cache, true)

        Directory.CreateDirectory paths.Cache |> ignore
        run fableVersion paths
        File.WriteAllText(stampFile, stamp)

    // Copied every time: the asset step cleans the directories it owns, so a skipped
    // precompile still has to put its output back.
    let info = readInfo paths
    let assets = readAssets paths

    Directory.CreateDirectory paths.ServedJs |> ignore
    Directory.CreateDirectory paths.ServedMetadata |> ignore

    copyAssets paths info assets
    writeManifest paths info

    {|
        Name = preset
        Packages = packagesOf info assets
        Names = namesOf paths
    |}

/// Compiles each library set once so the REPL can offer it, and says where everything went.
let runIfNeeded () =
    let versions = CompilerAssets.versions ()

    if List.isEmpty presets then
        failwith $"%s{projectsRoot} holds no library set to precompile"

    // Owned whole: a set that is no longer built must not leave its output or its manifest
    // behind for the app to load.
    for directory in
        [
            outputRoot
            catalogueRoot
        ] do
        if Directory.Exists directory then
            Directory.Delete(directory, true)

        Directory.CreateDirectory directory |> ignore

    let catalogue = presets |> List.map (runOne versions.Fable)

    File.WriteAllText(
        Path.Combine(catalogueRoot, "index.json"),
        JsonSerializer.Serialize catalogue
    )
