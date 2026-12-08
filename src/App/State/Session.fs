module REPL.State.Session

open Fable.Core
open Fable.Core.JsInterop
open Fable.Ripple
open Glutinum.Web
open type Glutinum.Web.Exports
open REPL.Components.CodeEditor
open REPL.I18n

module Store = REPL.State.Settings

type ActiveFile =
    | FSharpFile
    | HtmlFile
    | CssFile

let activeFile = Var.create FSharpFile

let opening = REPL.ShareLink.read window.location.hash

let private isShared = opening.IsSome

/// A share link wins over the saved draft.
let saved =
    if isShared then
        None
    else
        Draft.read ()

let html =
    saved
    |> Option.bind _.Html
    |> Option.defaultValue REPL.Examples.defaultHtml
    |> Var.create

let css =
    Var.create (
        match saved with
        | Some draft -> draft.Css
        | None when isShared -> ""
        | None -> REPL.Examples.first.Css
    )

let currentExample =
    Var.create (
        match saved with
        | Some draft -> draft.Example |> Option.defaultValue ""
        | None when isShared -> ""
        | None -> REPL.Examples.firstKey
    )

let defaultCode = REPL.Examples.first.Code

let code =
    Var.create (
        match saved with
        | Some draft -> draft.Code
        | None when isShared -> ""
        | None -> defaultCode
    )

let private saveDraft () =
    let text = code.Value

    // Empty while a share link is still being read.
    if text <> "" then
        Draft.save
            {
                Code = text
                Html =
                    Some html.Value
                    |> Option.filter (fun html -> html <> REPL.Examples.defaultHtml)
                Css = css.Value
                Example =
                    Some currentExample.Value |> Option.filter (fun key -> key <> "")
                // No set is known until the compiler starts.
                Libs =
                    Compiler.currentPreset.Value
                    |> Option.map _.Name
                    |> Option.orElse (saved |> Option.bind _.Libs)
            }

Signal.autorun saveDraft

let shareNotice: Var<string option> = Var.create None

let shareLabel = Var.create Language.t.Share

let private loadPreset (preset: REPL.Presets.Preset) =
    Compiler.load preset
    |> Promise.map (fun () -> Compiler.compile (code.Peek()))
    // A rejected load has already put the compiler status back.
    |> Promise.catchEnd ignore

let switchTo (preset: REPL.Presets.Preset) =
    Preview.reset ()
    ImportedFiles.closeAll ()
    currentExample.Set ""
    loadPreset preset

/// Safari rejects a clipboard write that starts after the click, unless it is given a promise.
let private copy (link: JS.Promise<string>) : JS.Promise<unit> =
    let clipboard = navigator.clipboard

    // Pages served over plain HTTP have no clipboard.
    if isNullOrUndefined clipboard then
        Promise.reject (exn "No clipboard")
    elif jsTypeof ClipboardItem = "function" && not (isNullOrUndefined clipboard?write) then
        let blob =
            link
            |> Promise.map (fun text ->
                Blob.Create(
                    ResizeArray [ BlobPart.String text ],
                    BlobPropertyBag.Create(``type`` = "text/plain")
                )
            )

        clipboard.write (
            ResizeArray [ ClipboardItem.Create(unbox (createObj [ "text/plain" ==> blob ])) ]
        )
    else
        link |> Promise.bind clipboard.writeText

let share _ =
    let link =
        REPL.ShareLink.build
            {
                Code = code.Value
                Html =
                    Some html.Value
                    |> Option.filter (fun html -> html <> REPL.Examples.defaultHtml)
                Css = css.Value
                Libs = Compiler.currentPreset.Value |> Option.map _.Name
                Target = Some Store.target.Value
            }
        |> Promise.map (fun hash ->
            window.history.pushState (null, "", hash)
            window.location.href
        )

    copy link
    |> Promise.map (fun () ->
        shareNotice.Set None
        shareLabel.Set Language.t.LinkCopied

        JS.setTimeout (fun () -> shareLabel.Set Language.t.Share) 2000
        |> ignore
    )
    |> Promise.catchEnd (fun _ -> shareNotice.Set(Some Language.t.CopyFailed))

let show (shared: REPL.ShareLink.Shared) =
    ImportedFiles.closeAll ()
    code.Set shared.Code
    CodeEditor.replace shared.Code
    html.Set(shared.Html |> Option.defaultValue REPL.Examples.defaultHtml)
    css.Set shared.Css
    activeFile.Set FSharpFile
    currentExample.Set ""
    shareNotice.Set None
    shared.Target |> Option.iter Store.target.Set

let load (key: string) (example: REPL.Examples.Example) =
    ImportedFiles.closeAll ()
    code.Set example.Code
    CodeEditor.replace example.Code
    html.Set example.Html
    css.Set example.Css
    activeFile.Set FSharpFile
    currentExample.Set key
    Compiler.clear ()
    Preview.reset ()

    match example.Preset with
    | Some preset -> loadPreset preset
    | None -> Compiler.compile example.Code

let reset _ =
    load REPL.Examples.firstKey REPL.Examples.first
    window.history.replaceState (null, "", window.location.pathname)

let run _ = Compiler.run code.Value

let saveAndRun _ =
    saveDraft ()
    run ()

let openFirst (reason: string) =
    shareNotice.Set(Some(Language.t.OpenedFirstExample reason))

    window.history.replaceState (
        null,
        "",
        window.location.pathname + window.location.search
    )

    code.Set defaultCode
    CodeEditor.replace defaultCode
    css.Set REPL.Examples.first.Css
    currentExample.Set REPL.Examples.firstKey

let mutable private latestHash = ""

let follow (hash: string) =
    latestHash <- hash

    REPL.ShareLink.read hash
    |> Option.iter (fun link ->
        link
        |> Promise.map (fun shared ->
            if hash <> latestHash then
                failwith "superseded"

            show shared
            Compiler.clear ()
            Preview.reset ()

            match shared.Libs with
            | Some libs -> loadPreset (REPL.Presets.describe libs)
            | None -> Compiler.compile shared.Code
        )
        |> Promise.catchEnd (fun error ->
            if hash = latestHash then
                shareNotice.Set(Some(Language.t.CodeUnchanged error.Message))
        )
    )
