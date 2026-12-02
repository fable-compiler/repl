module REPL.Keyboard

open Fable.Ripple
open Fable.Ripple.Dom
open Glutinum.Web
open type Glutinum.Web.Exports
open REPL.Components.Dialog
open REPL.State
open REPL.Views.Shortcuts
open REPL.I18n

let shortcutsOpen = Var.create false

let openShortcuts () = shortcutsOpen.Set true

let private closeShortcuts () =
    shortcutsOpen.Set false

    document.querySelector<HTMLElement> $".{c.navbar__tail} .{c.``button--icon``}"
    |> Option.iter (fun button -> button.focus ())

let shortcutsDialog () =
    Dialog.scrim (
        [
            Dialog.dialog (
                Language.t.KeyboardShortcuts,
                [
                    Dialog.header (Language.t.KeyboardShortcuts, closeShortcuts)
                    Shortcuts.view ()
                    Shortcuts.footnote ()
                ],
                isWide = true
            )
        ],
        onClick =
            fun event ->
                if event.target = event.currentTarget then
                    closeShortcuts ()
    )

let private onKeyDown (event: KeyboardEvent) =
    let isMod = Platform.isMod event

    let handle action =
        event.preventDefault ()
        event.stopPropagation ()
        action ()

    if event.key = "Escape" && shortcutsOpen.Peek() then
        handle closeShortcuts
    // Which keys carry a question mark is up to the layout.
    elif isMod && not event.altKey && event.key = "?" then
        handle (fun () ->
            if shortcutsOpen.Peek() then
                closeShortcuts ()
            else
                openShortcuts ()
        )
    elif isMod && not event.altKey && event.shiftKey then
        match event.key.ToLowerInvariant() with
        | "s" -> handle (fun () -> Session.share ())
        | _ -> ()
    elif isMod && not event.altKey && not event.shiftKey then
        match event.key.ToLowerInvariant() with
        | "enter" ->
            if not (Compiler.isBusy.Peek()) then
                handle (fun () -> Session.run ())
        | "s" ->
            if Compiler.isBusy.Peek() then
                handle ignore
            else
                handle (fun () -> Session.saveAndRun ())
        | "b" -> handle Layout.toggleSidebar
        | "k" -> handle (fun () -> Layout.select ExamplesPanel)
        | "j" -> handle REPL.Views.OutputPanel.selectConsole
        | _ -> ()

let listen () =
    // Capture phase: CodeMirror binds Mod-Enter to inserting a blank line.
    window.addEventListener (WindowEventMap.Keys.keydown, onKeyDown, true)
