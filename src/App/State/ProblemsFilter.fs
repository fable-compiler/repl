module REPL.State.ProblemsFilter

open Fable.Ripple
open REPL.Worker.Protocol

let onlyErrors = Var.create false
let onlyWarnings = Var.create false

let isFiltering =
    Signal.map2 (fun errors warnings -> errors || warnings) onlyErrors onlyWarnings

let toggleErrors () =
    onlyWarnings.Set false
    onlyErrors.Set(not onlyErrors.Value)

let toggleWarnings () =
    onlyErrors.Set false
    onlyWarnings.Set(not onlyWarnings.Value)

let clear () =
    onlyErrors.Set false
    onlyWarnings.Set false

let visibleDiagnostics =
    Signal.map2
        (fun (diagnostics: Diagnostic[]) (errors, warnings) ->
            if errors = warnings then
                diagnostics
            else
                diagnostics
                |> Array.filter (fun diagnostic -> diagnostic.IsError = errors)
        )
        Compiler.diagnostics
        (Signal.map2 (fun e w -> e, w) onlyErrors onlyWarnings)

/// FCS quotes the name it could not resolve: "The value or constructor 'Feliz' is not defined".
let private undefinedName (diagnostic: Diagnostic) =
    if diagnostic.Code <> "FS0039" then
        None
    else
        match diagnostic.Message.Split '\'' with
        | [| _; name; _ |] -> Some name
        | _ -> None

let missingLibraries =
    Compiler.diagnostics
    |> Signal.map (fun diagnostics ->
        let holders =
            diagnostics
            |> Array.filter _.IsError
            |> Array.choose (undefinedName >> Option.bind Compiler.holderOf)
            |> Array.distinct

        match holders with
        | [| holder |] -> Some holder
        | _ -> None
    )
