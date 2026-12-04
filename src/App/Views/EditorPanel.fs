module REPL.Views.EditorPanel

open Fable.Ripple
open Fable.Ripple.Dom
open REPL.Components.CodeEditor
open REPL.Components.Editor
open REPL.Components.Panel
open REPL.Components.Problems
open REPL.Components.Resizer
open REPL.State
open REPL.State.Session
open REPL.I18n

module Store = REPL.State.Settings

let private problemsHeight = Layout.problemsSplit.Signal |> Signal.map percent

let private tab (dot: DomItem) (name: string) (file: ActiveFile) =
    Panel.tab (
        [
            dot
            Html.text name
        ],
        isActive = (activeFile |> Signal.map (fun current -> current = file)),
        onClick = fun _ -> activeFile.Set file
    )

let private fileSlot (file: ActiveFile) (editor: DomItem) =
    Html.div
        [
            attr.className c.editor__file
            attr.toggleClass (
                c.``editor__file--hidden``,
                activeFile |> Signal.map (fun current -> current <> file)
            )

            editor
        ]

let private problemsHeader () =
    Problems.header
        [
            Problems.title Language.t.Problems

            Html.dynamic (fun () ->
                Problems.errorFilter (
                    Language.t.ErrorCount Compiler.errorCount.Value,
                    isActive = ProblemsFilter.onlyErrors,
                    onClick = fun _ -> ProblemsFilter.toggleErrors ()
                )
            )

            Html.dynamic (fun () ->
                Problems.warningFilter (
                    Language.t.WarningCount Compiler.warningCount.Value,
                    isActive = ProblemsFilter.onlyWarnings,
                    onClick = fun _ -> ProblemsFilter.toggleWarnings ()
                )
            )

            Html.span [ attr.className c.panel__spacer ]

            Html.show (
                ProblemsFilter.isFiltering,
                fun () ->
                    Problems.clear (
                        Language.t.ClearFilter,
                        fun _ -> ProblemsFilter.clear ()
                    )
            )
        ]

let view =
    Panel.panel (
        c.editor,
        [
            attr.styleProperty ("--problems-height", problemsHeight)

            Panel.tabs
                [
                    tab Editor.fileDotFs "Program.fs" FSharpFile
                    tab Editor.fileDotHtml "index.html" HtmlFile
                    tab Editor.fileDotCss "style.css" CssFile

                    Panel.spacer
                ]

            // All three stay mounted: each owns its CodeMirror instance and its history.
            Editor.surface
                [
                    fileSlot
                        FSharpFile
                        (CodeEditor.editor (code, Store.indentSize.Signal))

                    fileSlot
                        HtmlFile
                        (CodeEditor.plain (
                            html,
                            Language.Html,
                            Store.indentSize.Signal
                        ))

                    fileSlot
                        CssFile
                        (CodeEditor.plain (
                            css,
                            Language.Css,
                            Store.indentSize.Signal
                        ))
                ]

            Layout.problemsSplit
            |> grip
                c.``app__grip--flush``
                Language.t.ResizePanel
                (fun ev bounds -> (bounds.bottom - ev.clientY) / bounds.height)

            problemsHeader ()

            Html.dynamic (fun () ->
                match ProblemsFilter.missingLibraries.Value with
                | Some holder ->
                    Problems.hint (
                        Language.t.MissingLibrary holder.Name,
                        Language.t.SwitchTo holder.Name,
                        fun () -> switchTo holder
                    )
                | None -> Html.none
            )

            Html.dynamic (fun () ->
                shareNotice.Value
                |> Html.ofOption (fun notice ->
                    Problems.hint (
                        notice,
                        Language.t.Dismiss,
                        fun () -> shareNotice.Set None
                    )
                )
            )

            Problems.body
                [
                    Html.each (
                        ProblemsFilter.visibleDiagnostics,
                        (fun diagnostic ->
                            $"%s{diagnostic.Location}:%s{diagnostic.Message}"
                        ),
                        fun diagnostic ->
                            Problems.row (
                                diagnostic.Message,
                                diagnostic.Location,
                                code = diagnostic.Code,
                                isWarning = not diagnostic.IsError,
                                onClick =
                                    fun () ->
                                        CodeEditor.reveal (
                                            diagnostic.StartLine,
                                            diagnostic.StartColumn
                                        )
                            )
                    )
                ]
        ]
    )
