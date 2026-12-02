[<RequireQualifiedAccess>]
module REPL.Components.EditorMenu

open Fable.Core
open Fable.Core.JsInterop
open Fable.Ripple
open Glutinum
open Glutinum.Web
open type Glutinum.Web.Exports

open REPL.Components.Button
open REPL.Components.ContextMenu
open REPL.CodeMirror.Interop
open REPL.CodeMirror.Navigation
open REPL.I18n

let private menuOpen = Var.create false

let mutable private menuAt = 0., 0.

let mutable private target: CodemirrorView.EditorView option = None

let isOpen: Signal<bool> = menuOpen

let position () = menuAt

let close () =
    target <- None
    menuOpen.Set false

/// Closing the menu blurs the editor, and a blurred editor does not draw its selection.
let private act (command: CodemirrorView.EditorView -> bool) () =
    target
    |> Option.iter (fun view ->
        view.focus ()
        command view |> ignore
    )

    close ()

/// execCommand is deprecated but is the only clipboard write a page can make without asking, and has no read.
let private clipboard (command: string) () =
    target |> Option.iter (fun view -> view.focus ())
    document.execCommand command |> ignore
    close ()

let items =
    [
        Action(
            Language.t.GoToDefinition,
            [ Named "F12" ],
            Some(act goToDefinition)
        )
        Action(Language.t.RenameSymbol, [ Named "F2" ], Some(act renameSymbol))
        Separator
        Action(
            Language.t.Cut,
            [
                Mod
                Named "X"
            ],
            Some(clipboard "cut")
        )
        Action(
            Language.t.Copy,
            [
                Mod
                Named "C"
            ],
            Some(clipboard "copy")
        )
        Action(
            Language.t.Paste,
            [
                Mod
                Named "V"
            ],
            None
        )
    ]

let opener: CodemirrorState.Extension =
    CodemirrorView.EditorView.domEventHandlers (
        CodemirrorView.EditorView.domEventHandlers__.handlers.Create(
            contextmenu =
                OnContextMenu(fun event view ->
                    event.preventDefault ()

                    let at =
                        view.posAtCoords (
                            Coords.Create(x = event.clientX, y = event.clientY)
                        )

                    match at with
                    | Some position ->
                        let selection = view.state.selection.main

                        if
                            position < selection.from
                            || position > selection.``to``
                        then
                            moveCursor view position
                    | None -> ()

                    target <- Some view
                    menuAt <- event.clientX, event.clientY
                    menuOpen.Set true

                    U2.Case1 true
                )
        )
    )
