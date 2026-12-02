module REPL.CodeMirror.Completion

open System.Text.RegularExpressions
open Fable.Core
open Fable.Core.JsInterop
open Glutinum

open REPL.CodeMirror.Interop

module Protocol = REPL.Worker.Protocol

/// Fable.Standalone lowercases the glyph. CodeMirror draws the "abc" icon for an unknown type.
let private iconFor (glyph: string) =
    match glyph.ToLowerInvariant() with
    | "class" -> "class"
    | "enum" -> "enum"
    | "value"
    | "variable" -> "variable"
    | "interface" -> "interface"
    | "module" -> "namespace"
    | "method" -> "method"
    | "function" -> "function"
    | "property"
    | "field" -> "property"
    | "event" -> "variable"
    | "typeparameter" -> "type"
    | _ -> "text"

let private fromChecker (completion: Protocol.Completion) =
    let item =
        CodemirrorAutocomplete.Completion.Create(
            label = completion.Name,
            ``type`` = iconFor completion.Glyph,
            detail = completion.FullName,
            info =
                U2.Case2(fun _ ->
                    REPL.State.Compiler.describe completion.Name
                    |> Promise.map (fun found ->
                        match found with
                        | Some tooltips when not (Array.isEmpty tooltips) ->
                            box (REPL.CodeMirror.Tooltips.tooltipDom tooltips)
                        | _ -> null
                    )
                    |> unbox
                )
        )

    if completion.Insert <> completion.Name then
        item.apply <- Some(U2.Case1 completion.Insert)

    item

let private keywords =
    REPL.CodeMirror.Keywords.all
    |> List.map (fun (name, description) ->
        CodemirrorAutocomplete.Completion.Create(
            label = name,
            ``type`` = "keyword",
            detail = description
        )
    )
    |> Array.ofList

let private completionSource
    (context: CodemirrorAutocomplete.CompletionContext)
    : U2<
          CodemirrorAutocomplete.CompletionResult,
          JS.Promise<CodemirrorAutocomplete.CompletionResult option>
       > option
    =
    let state = context.state
    let position = int context.pos
    let line, column, lineText = positionOf state position
    let word = context.matchBefore (Regex @"[\w']+$")

    let afterDot =
        position > 0
        && state.doc.sliceString (float (position - 1), float position) = "."

    if word.IsNone && not afterDot && not context.explicit then
        None
    else

        REPL.State.Compiler.complete line column lineText
        |> Promise.map (fun completions ->
            let fromChecker =
                completions
                |> Option.defaultValue [||]
                |> Array.map fromChecker

            let keywords =
                if afterDot then
                    [||]
                else
                    keywords

            let from =
                match word with
                | Some word -> word.from
                | None -> float position

            let result =
                CodemirrorAutocomplete.CompletionResult.Create(
                    from = from,
                    options = ResizeArray(Array.append fromChecker keywords)
                )

            // The binding's Create overload cannot take validFor, and a .NET Regex would carry the stateful g flag.
            result?validFor <- emitJsExpr () "/^[\\w']*$/"

            Some result
        )
        |> U2.Case2
        |> Some

let completions =
    CodemirrorAutocomplete.Exports.autocompletion (
        CodemirrorAutocomplete.CompletionConfig.Create(
            ``override`` = ResizeArray [ completionSource ]
        )
    )
