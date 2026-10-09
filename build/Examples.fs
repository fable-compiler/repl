module Build.Examples

open System.IO
open SimpleExec
open BlackFox.CommandLine
open Build.Workspace

let private examplesRoot = Workspace.src.Examples.``.``

/// Neither is a library set: Core is compiled into every set's check project, and shared
/// holds the stylesheets and the page, which the app reads raw.
let private shared =
    set
        [
            "Core"
            "shared"
        ]

let private registry = Path.Combine(Workspace.src.App.``.``, "Examples.fs")

let private projectOf (preset: string) =
    Path.Combine(examplesRoot, preset, $"Examples.%s{preset}.fsproj")

/// Every sample has to reach the app, and `read` only fails once the page is open.
let private checkRegistry () =
    let text = File.ReadAllText registry

    let files =
        Directory.EnumerateFiles(
            examplesRoot,
            "*.*",
            SearchOption.AllDirectories
        )
        |> Seq.filter (fun file ->
            let relative = Path.GetRelativePath(examplesRoot, file)

            not (relative.StartsWith "obj")
            && not (relative.StartsWith "bin")
            && not (relative.Contains $"%c{Path.DirectorySeparatorChar}obj")
            && not (relative.Contains $"%c{Path.DirectorySeparatorChar}bin")
            && [
                ".fs"
                ".css"
                ".html"
               ]
               |> List.contains (Path.GetExtension file)
        )

    for file in files do
        let relative =
            Path.GetRelativePath(examplesRoot, file).Replace("\\", "/")

        if not (text.Contains $"\"%s{relative}\"") then
            failwith
                $"src/Examples/%s{relative} is read by nothing - add it to %s{Path.GetFileName registry}"

/// The REPL compiles the examples in the browser, where a mistake only shows up as a
/// diagnostic in the panel. A project per library set type-checks them against the packages
/// that set holds, so a broken one fails the build instead.
let check () =
    checkRegistry ()

    for preset in Precompile.presets do
        let project = projectOf preset

        if not (File.Exists project) then
            failwith $"%s{project} is missing - every library set is checked"

        printfn $"Checking %s{Path.GetFileNameWithoutExtension project}"

        Command.Run(
            "dotnet",
            CmdLine.empty
            |> CmdLine.append "build"
            |> CmdLine.append project
            |> CmdLine.append "--nologo"
            |> CmdLine.appendPrefix "--verbosity" "quiet"
            |> CmdLine.toString,
            workingDirectory = root
        )

    let unchecked =
        Directory.EnumerateDirectories examplesRoot
        |> Seq.map Path.GetFileName
        |> Seq.filter (fun name ->
            not (shared.Contains name)
            && not (List.contains name Precompile.presets)
        )
        |> Seq.toArray

    if not (Array.isEmpty unchecked) then
        let names = unchecked |> String.concat ", "

        failwith
            $"src/Examples holds %s{names}, which matches no library set, so nothing checks them"
