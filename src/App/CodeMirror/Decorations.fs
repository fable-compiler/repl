module REPL.CodeMirror.Decorations

open System.Text.RegularExpressions
open Fable.Ripple
open Glutinum

open REPL.CodeMirror.Interop

module Protocol = REPL.Worker.Protocol

let private toLintDiagnostic
    (state: CodemirrorState.EditorState)
    (value: Protocol.Diagnostic)
    =
    let from, until =
        toRange
            state
            (value.StartLine, value.StartColumn)
            (value.EndLine, value.EndColumn)

    let severity =
        match value.Severity with
        | Protocol.Severity.Error -> CodemirrorLint.Severity.error
        | Protocol.Severity.Warning -> CodemirrorLint.Severity.warning
        | Protocol.Severity.Info -> CodemirrorLint.Severity.info
        | Protocol.Severity.Hidden -> CodemirrorLint.Severity.hint

    CodemirrorLint.Diagnostic.Create(
        from = float from,
        ``to`` = float (max until (from + 1)),
        severity = severity,
        message = value.Message
    )

let pushDiagnostics (view: CodemirrorView.EditorView) =
    Signal.autorun (fun () ->
        let found =
            REPL.State.Compiler.diagnostics.Value
            |> Array.map (toLintDiagnostic view.state)

        // Read so a new classification re-runs this.
        REPL.State.Compiler.classification.Value |> ignore

        view.dispatch (
            CodemirrorLint.Exports.setDiagnostics (
                view.state,
                ResizeArray found
            )
        )
    )

/// The message is drawn by CSS from the data-message attribute.
let private inlineDiagnosticMarks (state: CodemirrorState.EditorState) =
    REPL.State.Compiler.diagnostics.Peek()
    |> Array.filter (fun diagnostic ->
        diagnostic.StartLine >= 1
        && diagnostic.StartLine <= int state.doc.lines
    )
    |> Array.sortBy (fun diagnostic -> diagnostic.StartLine)
    |> Array.map (fun diagnostic ->
        let line = state.doc.line (float diagnostic.StartLine)

        // FCS lays its messages out over several padded lines.
        let message = Regex.Replace(diagnostic.Message, @"\s+", " ")

        let decoration =
            CodemirrorView.Decoration.line (
                CodemirrorView.LineDecorationSpec.Create(
                    ``class`` =
                        (if diagnostic.IsError then
                             c.``cm-inline-error``
                         else
                             c.``cm-inline-warning``),
                    attributes = unbox {| ``data-message`` = message |}
                )
            )

        decoration.range line.from |> asRange
    )
    |> decorationSet

let inlineDiagnostics: CodemirrorState.Extension =
    let build (state: CodemirrorState.EditorState) =
        if REPL.State.Settings.inlineDiagnostics.Value then
            inlineDiagnosticMarks state
        else
            CodemirrorView.Decoration.none

    let field =
        CodemirrorState.StateField.define (
            CodemirrorState.StateFieldSpec.Create(
                create = build,
                update =
                    FieldUpdate<_>(fun _ transaction -> build transaction.state),
                provide =
                    fun field ->
                        CodemirrorView.EditorView.decorations.from field
            )
        )

    field.extension

/// Plaintext is the checker's "nothing to add" class.
let private semanticClass (name: string) =
    match name with
    | "referenceType"
    | "valueType"
    | "type"
    | "typeDef"
    | "interface"
    | "enumeration"
    | "delegate"
    | "exception"
    | "disposableType"
    | "typeArgument"
    | "constructorForReferenceType"
    | "constructorForValueType"
    | "unionCase" -> c.``cm-semantic-type``
    | "module"
    | "namespace" -> c.``cm-semantic-module``
    | "function"
    | "method"
    | "extensionMethod"
    | "intrinsicFunction"
    | "computationExpression"
    | "recordFieldAsFunction" -> c.``cm-semantic-function``
    | "value"
    | "localValue"
    | "disposableTopLevelValue"
    | "disposableLocalValue"
    | "namedArgument" -> c.``cm-semantic-value``
    | "property"
    | "field"
    | "recordField"
    | "unionCaseField"
    | "event" -> c.``cm-semantic-property``
    | "literal"
    | "printf" -> c.``cm-semantic-constant``
    | "operator" -> c.``cm-semantic-operator``
    | "mutableVar" -> $"{c.``cm-semantic-value``} {c.``cm-semantic-mutable``}"
    | "mutableRecordField" ->
        $"{c.``cm-semantic-property``} {c.``cm-semantic-mutable``}"
    | _ -> ""

let private semanticMarks (state: CodemirrorState.EditorState) =
    REPL.State.Compiler.classification.Peek()
    |> Array.choose (fun item ->
        match semanticClass item.Class with
        | "" -> None
        | className ->
            let from, until =
                toRange
                    state
                    (item.StartLine, item.StartColumn)
                    (item.EndLine, item.EndColumn)

            if until > from then
                let decoration =
                    CodemirrorView.Decoration.mark (
                        CodemirrorView.MarkDecorationSpec.Create(
                            ``class`` = className
                        )
                    )

                Some(decoration.range (float from, float until) |> asRange)
            else
                None
    )
    |> decorationSet

/// The classification describes the document the checker last saw, not the current one.
let semanticField =
    CodemirrorState.StateField.define (
        CodemirrorState.StateFieldSpec.Create(
            create = semanticMarks,
            update =
                FieldUpdate<_>(fun marks transaction ->
                    if transaction.docChanged then
                        marks.map transaction.changes
                    else
                        semanticMarks transaction.state
                ),
            provide =
                fun field -> CodemirrorView.EditorView.decorations.from field
        )
    )
