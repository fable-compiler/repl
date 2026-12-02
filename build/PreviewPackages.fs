module Build.PreviewPackages

open SimpleExec
open BlackFox.CommandLine
open Build.Workspace

let run () =
    Command.Run(
        "node",
        CmdLine.empty
        |> CmdLine.append Workspace.build.``preview-packages.js``
        |> CmdLine.append VirtualWorkspace.src.App.``public``.js.npm.``.``
        |> CmdLine.toString,
        workingDirectory = root
    )
