module Main

open Fable.Ripple
open Fable.Ripple.Dom
open Fable.Core
open Fable.Core.JsInterop
open REPL.State
open REPL.State.Session
open type Glutinum.Web.Exports

module Store = REPL.State.Settings

importSideEffects "./css/base.css"

REPL.Keyboard.listen ()

PreviewBridge.listen ()

Signal.autorun (fun () ->
    let code = Compiler.generated.Value
    Compiler.reruns.Value |> ignore

    if code <> "" && Store.target.Value.RunsInBrowser then
        Preview.show code html.Value css.Value
)

Signal.autorun (fun () ->
    Store.target.Signal.Value |> ignore
    Store.typedArrays.Signal.Value |> ignore
    Store.defineDebug.Signal.Value |> ignore

    Compiler.clear ()
    Preview.reset ()
    Compiler.compile (code.Peek())
)

Theme.start ()
Store.applyFontSize ()

/// Compiler.compile is dropped while the compiler is still starting.
let mutable private hasRun = false

Signal.autorun (fun () ->
    if Compiler.currentStatus.Value.IsReady && not hasRun then
        hasRun <- true
        Compiler.compile (code.Peek())
)

let private start (libs: string option) =
    Compiler.start (
        libs
        |> Option.orElse (REPL.Examples.first.Preset |> Option.map _.Name)
        |> Option.orElse (Some REPL.Presets.opening.Name)
    )

match opening with
| None -> start (saved |> Option.bind _.Libs)
| Some link ->
    // Gists carry no library set.
    let waits =
        match REPL.ShareLink.parse window.location.hash with
        | REPL.ShareLink.Gist _ -> false
        | _ -> true

    if not waits then
        start None

    link
    |> Promise.map (fun shared ->
        show shared

        if waits then
            start shared.Libs
        else
            Compiler.compile shared.Code
    )
    |> Promise.catchEnd (fun error ->
        openFirst error.Message

        if waits then
            start None
        else
            Compiler.compile defaultCode
    )

window.addEventListener ("hashchange", fun _ -> follow window.location.hash)

Compiler.watch code 400

document.documentElement.setAttribute ("lang", REPL.I18n.Language.current.Code)

Html.mount "root" REPL.Views.Shell.view |> ignore
