module Build.Commands.Build

open Spectre.Console.Cli
open EasyBuild.Tools.Fable
open EasyBuild.Tools.Vite
open Build.Workspace

let run () =
    Build.Pipeline.prepare ()

    Fable.build (
        workingDirectory = Workspace.src.App.``.``,
        outDir = VirtualWorkspace.src.App.fableBuild.``.``
    )

    Vite.build (workingDirectory = Workspace.src.App.``.``)

type BuildSettings() =
    inherit CommandSettings()

type BuildCommand() =
    inherit Command<BuildSettings>()

    override _.Execute(context, settings, cancellationToken) =
        run ()
        0
