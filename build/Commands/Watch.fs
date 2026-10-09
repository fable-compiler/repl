module Build.Commands.Watch

open System
open System.IO
open SimpleExec
open BlackFox.CommandLine
open Spectre.Console.Cli
open System.ComponentModel
open EasyBuild.Tools.Fable
open EasyBuild.Tools.FableCssModules
open EasyBuild.Tools.Vite
open EasyBuild.Tools.Npm
open EasyBuild.Tools.Nodemon
open Build.Workspace
open Build.FableCssClasses

type WatchSettings() =
    inherit CommandSettings()

type WatchCommand() =
    inherit Command<WatchSettings>()

    override _.Execute(context, settings, cancellationToken) =

        Build.Pipeline.prepare ()

        [
            Fable.watch (
                workingDirectory = Workspace.src.App.``.``,
                outDir = VirtualWorkspace.src.App.fableBuild.``.``,
                verbose = true
            )
            |> Async.AwaitTask

            Vite.watch (workingDirectory = Workspace.src.App.``.``)
            |> Async.AwaitTask

            // Nodemon.runAsync (
            //     extensions = "module.css",
            //     exec = "fcm",
            //     workingDirectory = Workspace.src.App.``.``
            // )
            // |> Async.AwaitTask

            Nodemon.runAsync (
                extensions = "css",
                exec = FableCssClasses.command (),
                noStdin = true,
                workingDirectory = Workspace.src.App.``.``
            )
            |> Async.AwaitTask

        ]
        |> Async.Parallel
        |> Async.RunSynchronously
        |> ignore

        0
