module Build.PreviewPackages

open SimpleExec
open BlackFox.CommandLine
open Build.Workspace

/// Bundles the npm packages the preview imports by name into ES modules it can resolve.
let run () =
    Command.Run(
        "node",
        CmdLine.empty
        |> CmdLine.append Workspace.build.``preview-packages.js``
        |> CmdLine.append VirtualWorkspace.src.App.``public``.js.npm.``.``
        |> CmdLine.toString,
        workingDirectory = root
    )
