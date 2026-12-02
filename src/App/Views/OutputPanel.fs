module REPL.Views.OutputPanel

open Fable.Ripple
open Fable.Ripple.Dom
open REPL.Components.CodeEditor
open REPL.Components.Console
open REPL.Components.Output
open REPL.Components.Panel
open REPL.State
open REPL.I18n

module Store = REPL.State.Settings

let private showGenerated = Var.create false

let runsInBrowser = Store.target.Signal |> Signal.map _.RunsInBrowser

/// Nothing writes to the console for a target the browser cannot run.
let private isGenerated =
    Signal.map2
        (fun wanted runs -> wanted || not runs)
        showGenerated
        runsInBrowser

let selectConsole () =
    if runsInBrowser.Peek() then
        showGenerated.Set false

let outputPanel () =
    Panel.panel (
        c.output,
        [
            Panel.header
                [
                    Output.title Language.t.LivePreview
                    Panel.spacer
                    Html.dynamic (fun () ->
                        if Compiler.isBusy.Value then
                            Panel.statusRunning Language.t.StatusCompiling
                        elif Compiler.errorCount.Value > 0 then
                            Panel.statusFailed Language.t.StatusFailed
                        elif Compiler.timings.Value.IsSome then
                            Panel.status Language.t.StatusCompiled
                        else
                            Panel.status Language.t.StatusIdle
                    )
                ]

            Output.preview [ Output.frame Preview.page ]
        ]
    )

let consolePanel =
    Panel.panel (
        c.console,
        [
            Html.dynamic (fun () ->
                let target = Store.target.Signal.Value

                if target.RunsInBrowser then
                    Panel.tabs
                        [
                            Panel.tab (
                                [ Html.text Language.t.Console ],
                                isActive = (isGenerated |> Signal.map not),
                                onClick = fun _ -> showGenerated.Set false
                            )
                            Panel.tab (
                                [
                                    Html.text (
                                        Language.t.Generated target.Name
                                    )
                                ],
                                isActive = isGenerated,
                                onClick = fun _ -> showGenerated.Set true
                            )
                        ]
                else
                    Panel.header
                        [
                            Panel.title (Language.t.Generated target.Name)
                            Panel.spacer
                            Panel.hint target.Note
                        ]
            )

            Html.dynamic (fun () ->
                if isGenerated.Value then
                    CodeEditor.readOnly (
                        Compiler.generated,
                        Store.target.Signal |> Signal.map Language.ofTarget
                    )
                else
                    Console.body
                        [
                            Html.each (
                                Preview.log |> Signal.map Array.ofList,
                                (fun entry -> $"%s{entry.Time}:%s{entry.Text}"),
                                fun entry ->
                                    Console.row (
                                        entry.Time,
                                        entry.Text,
                                        match entry.Level with
                                        | LogLevel.Warning -> Warning
                                        | LogLevel.Error -> Error
                                        | LogLevel.Info -> Info
                                    )
                            )
                        ]
            )
        ]
    )
