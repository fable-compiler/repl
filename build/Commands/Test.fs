module Build.Commands.Test

open System
open System.ComponentModel
open System.Diagnostics
open System.Net.Http
open Spectre.Console.Cli
open SimpleExec
open EasyBuild.Tools.Fable
open Build.Workspace

type TestSettings() =
    inherit CommandSettings()

    [<CommandOption("--skip-build")>]
    [<Description("Test the app already built in src/App/dist")>]
    member val SkipBuild = false with get, set

let private port = 4173

let private url = $"http://localhost:%i{port}/repl/"

let private startPreview () =
    let info =
        ProcessStartInfo(
            "npx",
            $"vite preview --port %i{port} --strictPort",
            WorkingDirectory = Workspace.src.App.``.``
        )

    let server = Process.Start info
    use client = new HttpClient()
    let deadline = DateTime.Now.AddSeconds 30.

    let rec waitForServer () =
        let isUp =
            try
                client.GetAsync(url).Result.IsSuccessStatusCode
            with _ ->
                false

        if not isUp then
            if server.HasExited || DateTime.Now > deadline then
                failwith $"vite preview did not answer on %s{url}"

            Threading.Thread.Sleep 250
            waitForServer ()

    waitForServer ()
    server

type TestCommand() =
    inherit Command<TestSettings>()

    override _.Execute(context, settings, cancellationToken) =
        if not settings.SkipBuild then
            Build.Commands.Build.run ()

        // The runners of GitHub Actions lack the system libraries Chromium needs.
        let withDeps =
            if isNull (Environment.GetEnvironmentVariable "CI") then
                ""
            else
                " --with-deps"

        Command.Run("npx", $"playwright install chromium%s{withDeps}")

        let server = startPreview ()

        try
            Environment.SetEnvironmentVariable("REPL_URL", url)

            Fable.build (
                workingDirectory = Workspace.tests.Browser.``.``,
                outDir = "fableBuild",
                runScript = true
            )
        finally
            server.Kill true

        0
