module Build.Commands.Build

open Spectre.Console.Cli
open EasyBuild.Tools.Fable
open EasyBuild.Tools.Vite
open Build.Workspace

type BuildSettings() =
    inherit CommandSettings()

type BuildCommand() =
    inherit Command<BuildSettings>()

    override _.Execute(context, settings, cancellationToken) =

        Build.Pipeline.prepare ()

        Fable.build (
            workingDirectory = Workspace.src.App.``.``,
            outDir = VirtualWorkspace.src.App.fableBuild.``.``
        )

        Vite.build (workingDirectory = Workspace.src.App.``.``)

        0
