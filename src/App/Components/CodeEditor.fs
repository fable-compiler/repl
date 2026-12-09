module REPL.Components.CodeEditor

open Fable.Ripple
open Fable.Ripple.Dom
open Glutinum
open Glutinum.Web

open type CodemirrorLanguage.Exports

open REPL.CodeMirror.Interop
open REPL.CodeMirror.Languages

type Language = REPL.CodeMirror.Languages.Language

module Language =
    let ofTarget = REPL.CodeMirror.Languages.Language.ofTarget

[<RequireQualifiedAccess>]
module EditorMenu =
    let isOpen = REPL.Components.EditorMenu.isOpen

    let position = REPL.Components.EditorMenu.position

    let close = REPL.Components.EditorMenu.close

    let items = REPL.Components.EditorMenu.items

let mutable private current: CodemirrorView.EditorView option = None

let private indentation (size: int) =
    [ indentUnit.``of`` (String.replicate size " ") ]

/// CodeMirror does not notice a font size changed through CSS.
let private remeasureOnFontSize =
    {
        Extension = unbox (ResizeArray())
        Follow =
            fun view ->
                Signal.autorun (fun () ->
                    REPL.State.Settings.fontSize.Signal.Value |> ignore
                    view.requestMeasure ()
                )
    }

let private surface
    (classes: string list)
    (text: Signal<string>)
    (followed: Followed list)
    (extensions: CodemirrorState.Extension list)
    (onMount: CodemirrorView.EditorView -> unit)
    =
    let followed =
        followCompartment
            REPL.State.Theme.isDark
            (fun isDark ->
                [ CodemirrorView.EditorView.darkTheme.``of`` isDark ]
            )
        :: remeasureOnFontSize
        :: followed

    Html.div
        [
            attr.classes classes

            attr.ref (fun (el: HTMLElement) ->
                let view =
                    mount
                        el
                        (text.Peek())
                        [
                            Codemirror.Exports.basicSetup
                            for item in followed do
                                item.Extension
                            highlighting
                            yield! extensions
                        ]

                for item in followed do
                    item.Follow view

                onMount view
                Signal.onCleanup view.destroy
            )
        ]

type CodeEditor =

    /// `importer` is the URL of the file shown, or None for the generated code.
    static member readOnly
        (
            text: Signal<string>,
            language: Signal<Language>,
            importer: string option
        )
        =
        surface
            [
                c.``code-editor``
                c.``code-editor--read-only``
            ]
            text
            [ followCompartment language languageExtensions ]
            [
                CodemirrorState.EditorState.readOnly.``of`` true
                yield! REPL.CodeMirror.ImportLinks.links importer
            ]
            (fun view ->
                follow view text
                REPL.CodeMirror.ImportLinks.underlineOnMod importer view

                importer
                |> Option.iter (fun url ->
                    REPL.CodeMirror.ImportLinks.followReveal url view
                )
            )

    static member replace(text: string) =
        current |> Option.iter (fun view -> setDoc view text)

    /// Lines are 1-based and columns 0-based, as diagnostics report them.
    static member reveal(line: int, column: int) =
        match current with
        | Some view ->
            let offset = offsetOf view.state line column

            selectRanges
                view
                0
                [ CodemirrorState.EditorSelection.cursor (float offset) ]

            view.focus ()
        | None -> ()

    static member plain
        (text: Var<string>, language: Language, indentSize: Signal<int>)
        =
        surface
            [ c.``code-editor`` ]
            text
            []
            [
                yield! languageExtensions language
                yield! indentation (indentSize.Peek())
                syncTo text
            ]
            (fun view -> follow view text)

    static member editor(code: Var<string>, indentSize: Signal<int>) =
        surface
            [ c.``code-editor`` ]
            code
            [ followCompartment indentSize indentation ]
            [
                yield! languageExtensions Language.FSharp
                REPL.CodeMirror.Navigation.keymap (fun () -> indentSize.Peek())
                CodemirrorLint.Exports.lintGutter ()
                REPL.CodeMirror.Decorations.inlineDiagnostics
                CodemirrorState.Exports.Prec.highest (
                    REPL.CodeMirror.Decorations.semanticField.extension
                )
                REPL.CodeMirror.Navigation.goToDefinitionOnModClick
                REPL.CodeMirror.ModHover.underline
                REPL.Components.EditorMenu.opener
                REPL.CodeMirror.Tooltips.hover
                REPL.CodeMirror.Completion.completions
                syncTo code
            ]
            (fun view ->
                current <- Some view

                Signal.onCleanup (fun () ->
                    match current with
                    | Some held when obj.ReferenceEquals(held, view) ->
                        current <- None
                    | _ -> ()
                )

                REPL.CodeMirror.Decorations.pushDiagnostics view
                REPL.CodeMirror.Navigation.underlineOnMod view
            )
