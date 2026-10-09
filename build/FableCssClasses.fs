module Build.FableCssClasses

open SimpleExec
open BlackFox.CommandLine
open Build.Workspace

[<RequireQualifiedAccess>]
type FableCssClasses =

    static member private arguments
        (
            source: string option,
            outFile: string option,
            isInternal: bool option,
            camelCase: bool option
        )
        =
        CmdLine.empty
        |> CmdLine.append Workspace.src.``fable-css-classes``.``cli.js``
        |> CmdLine.append (defaultArg source ".")
        |> CmdLine.appendPrefix "--outFile" (defaultArg outFile "CssClasses.fs")
        |> CmdLine.appendIf (not (defaultArg isInternal true)) "--no-internal"
        |> CmdLine.appendIf (defaultArg camelCase false) "--camelCase"
        |> CmdLine.toString

    static member command(?source, ?outFile, ?isInternal, ?camelCase) =
        "node "
        + FableCssClasses.arguments (source, outFile, isInternal, camelCase)

    static member run
        (?source, ?outFile, ?isInternal, ?camelCase, ?workingDirectory)
        =
        Command.Run(
            "node",
            FableCssClasses.arguments (source, outFile, isInternal, camelCase),
            workingDirectory = defaultArg workingDirectory ""
        )
