module Build.CompilerAssets

open System.IO
open System.Text.Json
open Build.Workspace

#nowarn 1104

/// GitHub Pages compresses by content type and will not compress a .dll.
[<Literal>]
let AssemblySuffix = ".txt"

type Versions =
    {
        Standalone: string
        Metadata: string
        /// The Fable this build of the browser compiler was made from.
        Fable: string
    }

    member this.Stamp =
        $"fable-standalone %s{this.Standalone}, fable-metadata %s{this.Metadata}, Fable %s{this.Fable}"

type private Standalone =
    VirtualWorkspace.``node_modules``.``@fable-org``.``fable-standalone``

type private Metadata =
    VirtualWorkspace.``node_modules``.``@fable-org``.``fable-metadata``

let private compilerOutput = VirtualWorkspace.src.App.``public``.js.repl.``.``

let private metadataOutput = VirtualWorkspace.src.App.``public``.metadata.``.``

let private workerSource = Workspace.src.Standalone.``.``

let private stampFile = Path.Combine(compilerOutput, ".assets")

let private propertyOf (manifest: string) (name: string) =
    if not (File.Exists manifest) then
        failwith $"%s{manifest} is missing - run npm install"

    use document = JsonDocument.Parse(File.ReadAllText manifest)

    match document.RootElement.TryGetProperty name with
    | true, value -> value.GetString()
    | _ -> failwith $"%s{manifest} declares no %s{name}"

let versions () =
    {
        Standalone = propertyOf Standalone.``package.json`` "version"
        Metadata = propertyOf Metadata.``package.json`` "version"
        Fable = propertyOf Standalone.``package.json`` "fableVersion"
    }

let private copyInto
    (destination: string)
    (source: string)
    (pattern: string)
    (keep: string -> bool)
    (rename: string -> string)
    =
    for file in
        Directory.EnumerateFiles(source, pattern, SearchOption.AllDirectories) do
        let name = Path.GetRelativePath(source, file)

        if keep name then
            let target = Path.Combine(destination, rename name)

            Directory.CreateDirectory(Path.GetDirectoryName target) |> ignore
            File.Copy(file, target, true)

/// The name an assembly is served and referenced under, from the file it was copied to.
let assemblyName (file: string) =
    Path.GetFileNameWithoutExtension(Path.GetFileNameWithoutExtension file)

/// Fable.Metadata.coreAssemblies lives inside the compiler and ships in no package, so every
/// library set is told to reference what was copied here.
let coreAssemblies () =
    let assemblies =
        Directory.EnumerateFiles(metadataOutput, "*.dll" + AssemblySuffix)
        |> Seq.map assemblyName
        |> Seq.sort
        |> Seq.toArray

    if Array.isEmpty assemblies then
        failwith
            $"%s{metadataOutput} holds no assemblies - CompilerAssets.run must come first"

    assemblies

let private clean (directory: string) =
    if Directory.Exists directory then
        Directory.Delete(directory, true)

/// Copies the browser build of Fable and the assemblies it type-checks against into
/// the assets Vite serves. Nothing is compiled: both come from npm.
let run () =
    let versions = versions ()

    // The precompile step adds to this directory, so it is rebuilt every time: what it added
    // last time must not outlive the run that wanted it.
    clean metadataOutput

    copyInto
        metadataOutput
        Metadata.lib.``.``
        "*.dll"
        // Its JavaScript is not served, so referencing it would type-check and then fail.
        (fun name -> name <> "Fable.Repl.Lib.dll")
        (fun name -> name + AssemblySuffix)

    if File.Exists stampFile && File.ReadAllText stampFile = versions.Stamp then
        printfn $"Compiler assets are up to date ({versions.Stamp})"
    else
        printfn $"Copying compiler assets ({versions.Stamp})"

        clean compilerOutput

        copyInto compilerOutput Standalone.dist.``.`` "*" (fun _ -> true) id

        // Interfaces.fs is compiled into the app, so it has to come from the same release
        // as the compiler bundle the worker loads.
        copyInto workerSource Standalone.src.``.`` "*.fs" (fun _ -> true) id

        File.WriteAllText(stampFile, versions.Stamp)
