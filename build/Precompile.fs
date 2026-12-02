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

/// Only one preset is loaded at a time, so presets may declare the same types.
let presets =
    Directory.EnumerateDirectories projectsRoot
    |> Seq.map Path.GetFileName
    |> Seq.sort
    |> Seq.toList

/// The compiler bundle ships the same fable-library the precompiled JavaScript imports.
let private libraryImport =
    Regex @"(?:\.{1,2}/)+(?:fable_modules/)?fable-library-js[^/""]*/"

/// Relative to the app's base URL, which the app prefixes at runtime.
let private servedUrl (directory: string) =
    Path.GetRelativePath(publicRoot, directory).Replace("\\", "/") + "/"

let private libraryOutput =
    Path.Combine(VirtualWorkspace.src.App.``public``.js.repl.``.``, "fable-library-js")

type private Paths =
    {
        Name: string
        Directory: string
        Project: string
        Assets: string
        Cache: string
        Out: string
        Modules: string
        ServedJs: string
        ServedJsUrl: string
        ServedMetadata: string
        ServedMetadataUrl: string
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
        // CI has no terminal to confirm the first download of this version.
        |> CmdLine.append "--yes"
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

/// OutPath may not exist when the file compiled to nothing.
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
        /// "PackageId.Version" names of the packages whose sources went into the assembly.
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

/// Referencing a plugin makes the compiler silently emit nothing for a file that uses its attributes.
let private isPlugin (assembly: string) =
    assembly.EndsWith ".Plugin"
    || assembly.EndsWith "CompilerPlugins"
    || assembly = "Fable.AST"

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

/// A missing transitive reference makes the checker report an internal error on first use.
let private copyReferences (paths: Paths) (info: Info) (assets: Assets) =
    let core = CompilerAssets.coreAssemblies () |> Set.ofArray

    let libraries =
        assets.Libraries
        // With both referenced, F# resolves members to the package, which has no sources for Fable.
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

            let library =
                Path
                    .GetRelativePath(Path.GetDirectoryName target, libraryOutput)
                    .Replace("\\", "/")

            File.WriteAllText(
                target,
                libraryImport.Replace(File.ReadAllText file, library + "/")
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

    File.Copy(
        Path.Combine(paths.Modules, "Fable.Precompiled.dll"),
        Path.Combine(
            paths.ServedMetadata,
            "Fable.Precompiled.dll" + CompilerAssets.AssemblySuffix
        ),
        true
    )

    copyReferences paths info assets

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

/// Names an "is not defined" diagnostic could quote.
let private namesOf (paths: Paths) =
    let assembly = Path.Combine(paths.Modules, "Fable.Precompiled.dll")
    use stream = File.OpenRead assembly
    use reader = new PEReader(stream)
    let metadata = reader.GetMetadataReader()
    let names = System.Collections.Generic.HashSet<string>()

    // Compiler-generated names, which cannot be written in source.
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

let private writeManifest (paths: Paths) (info: Info) =
    let files =
        info.Files
        // Fable records an output path even for sources it emitted nothing for.
        |> Array.filter (fun file -> File.Exists file.OutPath)
        // Fable represents the Precompiled.Files tuples as arrays at runtime.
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

    // CompilerAssets.run cleans the served metadata directory on every run.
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

let runIfNeeded () =
    let versions = CompilerAssets.versions ()

    if List.isEmpty presets then
        failwith $"%s{projectsRoot} holds no library set to precompile"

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
