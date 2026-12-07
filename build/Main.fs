module Build.Main

open SimpleExec
open Build.Commands.Build
open Build.Commands.Watch
open Build.Commands.Test
open Spectre.Console.Cli

[<EntryPoint>]
let main args =

    if System.Environment.GetEnvironmentVariable "ACT" = null then
        Command.Run("dotnet", "husky install")

    let app = CommandApp()

    app.Configure(fun config ->
        config.Settings.ApplicationName <- "./build.sh"
        config.UseStrictParsing() |> ignore

        config.AddCommand<WatchCommand>("watch") |> ignore
        config.AddCommand<BuildCommand>("build") |> ignore
        config.AddCommand<TestCommand>("test") |> ignore

    )

    app.Run(args)
