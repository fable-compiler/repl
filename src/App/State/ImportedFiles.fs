namespace REPL.State

open System.Text.RegularExpressions
open Fable.Core
open Fable.Ripple
open Glutinum.Web
open type Glutinum.Web.Exports

/// Offsets are 0-based positions in the importing file.
type ImportedName =
    {
        Name: string
        Local: string
        From: int
        Until: int
    }

type Import =
    {
        Url: string
        Names: ImportedName list
        /// Where the path is written, quotes excluded.
        From: int
        Until: int
    }

type ImportedFile =
    {
        Url: string
        Package: string
        Path: string
        Names: string list
    }

    member this.FileName = this.Path.Substring(this.Path.LastIndexOf '/' + 1)

[<RequireQualifiedAccess>]
type OutputTab =
    | Console
    | Generated
    | Imported of url: string

[<RequireQualifiedAccess>]
type FileContent =
    | Loading
    | Loaded of string
    | Failed of message: string

type Reveal =
    {
        Url: string
        Name: string
    }

module ImportedFiles =

    let private libraryRoot = served "js/repl/fable-library-js/"
    let private precompiledRoot = served "js/precompiled/"

    let private statement =
        Regex(
            @"^(?:import|export)\s+(\{[^}]*\}|\*(?:\s+as\s+[\w$]+)?|[\w$]+)\s*from\s*[""']([^""']+)[""']",
            RegexOptions.Multiline
        )

    let private specifier = Regex @"([\w$]+)(?:\s+as\s+([\w$]+))?"

    let private package = Regex @"fable_modules/(.+?)\.(\d+\.\d+\.\d+[^/]*)/(.+)$"

    let private resolve (importer: string option) (path: string) =
        let url =
            if path.StartsWith "/" then
                Some path
            elif path.StartsWith "." then
                importer
                |> Option.map (fun importer ->
                    URL.Create(path, window.location.origin + importer).pathname
                )
            else
                None

        url
        |> Option.filter (fun url ->
            url.StartsWith libraryRoot || url.StartsWith precompiledRoot
        )

    let private namesIn (offset: int) (clause: string) =
        if clause.StartsWith "{" then
            [
                for found in specifier.Matches clause do
                    let name = found.Groups[1].Value

                    {
                        Name = name
                        Local =
                            if found.Groups[2].Success then
                                found.Groups[2].Value
                            else
                                name
                        From = offset + found.Index
                        Until = offset + found.Index + found.Length
                    }
            ]
        else
            []

    let parse (importer: string option) (code: string) : Import list =
        [
            for found in statement.Matches code do
                let clause = found.Groups[1].Value
                let path = found.Groups[2].Value

                match resolve importer path with
                | Some url ->
                    let until = found.Index + found.Length - 1

                    {
                        Url = url
                        Names =
                            namesIn
                                (found.Index + found.Value.IndexOf clause)
                                clause
                        From = until - path.Length
                        Until = until
                    }
                | None -> ()
        ]

    let declarationOf (name: string) (code: string) =
        let name = Regex.Escape name

        let find pattern =
            let found = Regex.Match(code, pattern, RegexOptions.Multiline)

            if found.Success then
                Some found.Index
            else
                None

        find
            $@"^(?:export )?(?:default )?(?:async )?(?:function\*?|class|const|let|var) {name}(?![\w$])"
        |> Option.orElseWith (fun () ->
            find $@"^export \{{[^}}]*(?<![\w$]){name}(?![\w$])"
        )

    let describe (version: string) (url: string) (names: string list) =
        let found = package.Match url

        let package, path =
            if url.StartsWith libraryRoot then
                $"fable-library %s{version}".Trim(), url.Substring libraryRoot.Length
            elif found.Success then
                $"%s{found.Groups[1].Value} %s{found.Groups[2].Value}",
                found.Groups[3].Value
            else
                "", url.Substring precompiledRoot.Length

        {
            Url = url
            Package = package
            Path = path
            Names = names
        }

    let direct: Signal<ImportedFile list> =
        Signal.computed (fun () ->
            if Settings.target.Signal.Value.RunsInBrowser then
                let version = Compiler.fableVersion.Value

                parse None Compiler.generated.Value
                |> List.groupBy _.Url
                |> List.map (fun (url, imports) ->
                    imports
                    |> List.collect _.Names
                    |> List.map _.Name
                    |> List.distinct
                    |> describe version url
                )
            else
                []
        )

    let private opened = Var.create List.empty<string>
    let private selected = Var.create OutputTab.Console
    let private revealed = Var.createRef<Reveal option> None

    let openFiles: Signal<string list> = opened
    let currentTab: Signal<OutputTab> = selected
    let reveal: Signal<Reveal option> = revealed

    let private contents =
        System.Collections.Generic.Dictionary<string, Var<FileContent>>()

    let private fetchInto (content: Var<FileContent>) (url: string) =
        content.Set FileContent.Loading

        promise {
            let! response = fetch url

            if response.ok then
                let! text = response.text ()
                content.Set(FileContent.Loaded text)
            else
                content.Set(
                    FileContent.Failed
                        $"%i{int response.status} %s{response.statusText}"
                )
        }
        |> Promise.catchEnd (fun error ->
            content.Set(FileContent.Failed error.Message)
        )

    let contentOf (url: string) : Signal<FileContent> =
        match contents.TryGetValue url with
        | true, content -> content
        | _ ->
            let content = Var.create FileContent.Loading
            contents[url] <- content
            fetchInto content url
            content

    let select (tab: OutputTab) = selected.Set tab

    let private retryFailed (url: string) =
        match contents.TryGetValue url with
        | true, content ->
            match content.Peek() with
            | FileContent.Failed _ -> fetchInto content url
            | _ -> ()
        | _ -> ()

    let openFile (url: string) (name: string option) =
        retryFailed url

        Signal.batch (fun () ->
            if not (List.contains url (opened.Peek())) then
                opened.Set(opened.Peek() @ [ url ])

            revealed.Set(
                name
                |> Option.map (fun name ->
                    {
                        Url = url
                        Name = name
                    }
                )
            )

            selected.Set(OutputTab.Imported url)
        )

    let close (url: string) =
        let files = opened.Peek()
        let index = files |> List.findIndex ((=) url)
        let remaining = files |> List.removeAt index

        Signal.batch (fun () ->
            opened.Set remaining

            if selected.Peek() = OutputTab.Imported url then
                remaining
                |> List.tryItem index
                |> Option.orElse (List.tryLast remaining)
                |> Option.map OutputTab.Imported
                |> Option.defaultValue OutputTab.Generated
                |> selected.Set
        )

    let closeAll () =
        Signal.batch (fun () ->
            opened.Set []
            revealed.Set None

            match selected.Peek() with
            | OutputTab.Imported _ -> selected.Set OutputTab.Generated
            | _ -> ()
        )

    Signal.autorun (fun () ->
        Settings.target.Signal.Value |> ignore
        closeAll ()
    )
