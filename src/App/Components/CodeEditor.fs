module REPL.Components.CodeEditor

open System.Text.RegularExpressions
open Fable.Core
open Fable.Core.JsInterop
open Fable.Ripple
open Fable.Ripple.Dom
open Glutinum
open Glutinum.Web
open type Glutinum.Web.Exports

open type CodemirrorCommands.Exports
open type CodemirrorLanguage.Exports
open type CodemirrorView.Exports

open REPL.Components.Button
open REPL.Components.ContextMenu

module Protocol = REPL.Worker.Protocol

// These bindings give a nested type the same name as the property holding it, which leaves
// the type reachable only through an abbreviation.
type private FieldUpdate<'T> = CodemirrorState.StateFieldSpec.update<'T>

type private OnMouseDown =
    CodemirrorView.EditorView.domEventHandlers__.handlers.mousedown

type private OnContextMenu =
    CodemirrorView.EditorView.domEventHandlers__.handlers.contextmenu

type private Coords = CodemirrorView.EditorView.posAtCoords.coords

/// What an editor is showing. The generated code follows the compilation target, and only
/// two of the five targets have a mode installed, so this cannot be a flag.
[<RequireQualifiedAccess>]
type Language =
    | FSharp
    | JavaScript
    | TypeScript
    | Html
    | Css
    | PlainText

module Language =

    let ofTarget (target: REPL.Targets.Target) =
        match target with
        | REPL.Targets.JavaScript -> Language.JavaScript
        | REPL.Targets.TypeScript -> Language.TypeScript
        | REPL.Targets.Python
        | REPL.Targets.Rust
        | REPL.Targets.Dart -> Language.PlainText

let private tags = LezerHighlight.Exports.tags

let private fSharpLanguage: CodemirrorLanguage.StreamLanguage<obj> =
    CodemirrorLanguage.StreamLanguage.define (
        unbox REPL.CodeMirror.FSharpMode.spec
    )

let private style (tag: LezerHighlight.Tag) (color: string) =
    let spec = CodemirrorLanguage.TagStyle.Create tag
    spec["color"] <- color
    spec

let private bold (spec: CodemirrorLanguage.TagStyle) =
    spec["fontWeight"] <- "500"
    spec

let private highlighting =
    syntaxHighlighting (
        CodemirrorLanguage.HighlightStyle.define (
            ResizeArray
                [
                    style tags.keyword "var(--syntax-keyword)" |> bold
                    style tags.string "var(--syntax-string)"
                    style tags.character "var(--syntax-string)"
                    style tags.number "var(--syntax-number)"
                    style tags.bool "var(--syntax-number)"
                    style tags.comment "var(--syntax-comment)"
                    style tags.meta "var(--syntax-comment)" |> bold
                    style tags.typeName "var(--syntax-type)"
                    style tags.``namespace`` "var(--syntax-type)"
                    style tags.operator "var(--ink-2)"
                    style tags.punctuation "var(--ink-2)"
                ]
        )
    )

/// Lines are 1-based and columns 0-based, as the checker takes and reports them.
let private positionOf (state: CodemirrorState.EditorState) (offset: int) =
    let line = state.doc.lineAt offset

    int line.number, offset - int line.from, line.text

let private offsetOf
    (state: CodemirrorState.EditorState)
    (line: int)
    (column: int)
    =
    let line = state.doc.line (float (max 1 (min line (int state.doc.lines))))

    min (int line.from + column) (int state.doc.length)

let private toLintDiagnostic
    (state: CodemirrorState.EditorState)
    (value: Protocol.Diagnostic)
    =
    let from = offsetOf state value.StartLine value.StartColumn
    let until = offsetOf state value.EndLine value.EndColumn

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

let private classOfTag (tag: string) =
    match tag with
    | "keyword" -> c.``code__token--keyword``
    | "stringLiteral" -> c.``code__token--string``
    | "numericLiteral" -> c.``code__token--number``
    | "class"
    | "struct"
    | "interface"
    | "enum"
    | "union"
    | "record"
    | "delegate"
    | "alias"
    | "module"
    | "namespace"
    | "typeParameter"
    | "unknownType" -> c.``code__token--type``
    | _ -> ""

let private append (parent: HTMLElement) (className: string) (text: string) =
    let span = document.createElement "span"
    span.textContent <- text
    span.className <- className

    parent.appendChild span |> ignore

let private appendTagged
    (parent: HTMLElement)
    (className: string)
    (runs: Protocol.TaggedText[])
    =
    if not (Array.isEmpty runs) then
        let row = document.createElement "div"
        row.className <- className

        for run in runs do
            append row (classOfTag run.Tag) run.Text

        parent.appendChild row |> ignore

let private tooltipDom (tooltips: Protocol.ToolTip[]) =
    let dom = document.createElement "div"

    for tooltip in tooltips do
        appendTagged dom c.``editor__tooltip-signature`` tooltip.Signature

        for line in tooltip.XmlDoc do
            if line.Trim() <> "" then
                let row = document.createElement "div"
                row.className <- c.``editor__tooltip-doc``
                row.textContent <- line

                dom.appendChild row |> ignore

        for constraints in tooltip.TypeMapping do
            appendTagged dom c.``editor__tooltip-constraint`` constraints

        appendTagged dom c.``editor__tooltip-doc`` tooltip.Remarks

    dom

let private tooltipSource =
    CodemirrorView.HoverTooltipSource(fun view position _ ->
        let line, column, lineText = positionOf view.state (int position)

        REPL.State.Compiler.tooltip line column lineText
        |> Promise.map (fun found ->
            let tooltips = found |> Option.defaultValue [||]

            if Array.isEmpty tooltips then
                None
            else
                // Tooltip is an interface the binding gives no constructor for.
                unbox<CodemirrorView.Tooltip>
                    {|
                        pos = position
                        above = true
                        create = fun _ -> {| dom = tooltipDom tooltips |}
                    |}
                |> U2.Case1
                |> Some
        )
        |> U3.Case3
        |> Some
    )

// The binding types this one as obj.
let private hover: CodemirrorState.Extension =
    unbox (hoverTooltip tooltipSource)

/// CodeMirror draws an icon per completion type. Fable.Standalone lowercases the glyph, so
/// these are matched in lower case, and anything unknown falls back to the "abc" icon.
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

    // After a dot there is no prefix to match, and that is exactly where the members of
    // what precedes it should be offered.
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
                |> Array.map (fun (completion: Protocol.Completion) ->
                    let item =
                        CodemirrorAutocomplete.Completion.Create(
                            label = completion.Name,
                            ``type`` = iconFor completion.Glyph,
                            detail = completion.FullName,
                            info =
                                U2.Case2(fun _ ->
                                    REPL.State.Compiler.describe
                                        completion.Name
                                    |> Promise.map (fun found ->
                                        match found with
                                        | Some tooltips when
                                            not (Array.isEmpty tooltips)
                                            ->
                                            box (tooltipDom tooltips)
                                        | _ -> null
                                    )
                                    |> unbox
                                )
                        )

                    if completion.Insert <> completion.Name then
                        item.apply <- Some(U2.Case1 completion.Insert)

                    item
                )

            // Keywords are never offered by the checker, so they are added here. Only after a
            // dot would they be wrong, and there the checker is answering about members.
            let keywords =
                if afterDot then
                    [||]
                else
                    REPL.CodeMirror.Keywords.all
                    |> List.map (fun (name, description) ->
                        CodemirrorAutocomplete.Completion.Create(
                            label = name,
                            ``type`` = "keyword",
                            detail = description
                        )
                    )
                    |> Array.ofList

            let from =
                match word with
                | Some word -> word.from
                | None -> float position

            CodemirrorAutocomplete.CompletionResult.Create(
                from = from,
                options = ResizeArray(Array.append fromChecker keywords)
            )
            |> Some
        )
        |> U2.Case2
        |> Some

let private completions =
    CodemirrorAutocomplete.Exports.autocompletion (
        CodemirrorAutocomplete.CompletionConfig.Create(
            ``override`` = ResizeArray [ completionSource ]
        )
    )

let private target (view: CodemirrorView.EditorView) =
    CodemirrorState.StateCommand.target.Create(
        state = view.state,
        dispatch = view.dispatch
    )

/// Takes the highlighted completion when the list is open. Otherwise indents the selected
/// lines, or fills to the next tab stop when the selection is a bare cursor.
let private indentOrFill (indentSize: unit -> int) =
    fun (view: CodemirrorView.EditorView) ->
        let state = view.state
        let cursor = state.selection.main

        if CodemirrorAutocomplete.Exports.acceptCompletion view then
            true
        elif not cursor.empty then
            indentMore (target view)
        else
            let line = state.doc.lineAt cursor.head

            let column = int (cursor.head - line.from)

            let size = indentSize ()

            view.dispatch (
                state.replaceSelection (
                    String.replicate (size - column % size) " "
                )
            )

            true

let private tabKeymap (indentSize: unit -> int) =
    CodemirrorView.KeyBinding.Create(
        key = "Tab",
        run = indentOrFill indentSize,
        shift = fun view -> indentLess (target view)
    )

let private selectRanges
    (view: CodemirrorView.EditorView)
    (main: int)
    (ranges: CodemirrorState.SelectionRange seq)
    =
    view.dispatch (
        CodemirrorState.TransactionSpec.Create(
            selection =
                CodemirrorState.EditorSelection.create (
                    ResizeArray ranges,
                    float main
                ),
            scrollIntoView = true
        )
    )

/// Puts a cursor on every use of the symbol under the cursor, so typing the new name replaces
/// them together. Which uses those are is the checker's answer rather than a text match, so a
/// name shadowed elsewhere is left alone.
let private renameSymbol (view: CodemirrorView.EditorView) =
    let line, column, lineText =
        positionOf view.state (int view.state.selection.main.head)

    REPL.State.Compiler.uses line column lineText
    |> Promise.iter (fun found ->
        let occurrences = found |> Option.defaultValue [||]

        if not (Array.isEmpty occurrences) then
            let cursor = int view.state.selection.main.head

            let ranges =
                occurrences
                |> Array.map (fun occurrence ->
                    let from =
                        offsetOf
                            view.state
                            occurrence.Line
                            occurrence.StartColumn

                    let until =
                        offsetOf
                            view.state
                            occurrence.Line
                            occurrence.EndColumn

                    CodemirrorState.EditorSelection.range (
                        float from,
                        float until
                    )
                )

            let main =
                ranges
                |> Array.tryFindIndex (fun range ->
                    cursor >= int range.from && cursor <= int range.``to``
                )
                |> Option.defaultValue 0

            selectRanges view main ranges
    )
    |> ignore

    true

/// A symbol from a referenced assembly names a file the editor does not hold.
let private goToDefinition (view: CodemirrorView.EditorView) =
    let line, column, lineText =
        positionOf view.state (int view.state.selection.main.head)

    REPL.State.Compiler.declaration line column lineText
    |> Promise.iter (fun found ->
        match found with
        | Protocol.DeclaredAt location when
            location.FileName = Protocol.fileName
            ->
            let from =
                offsetOf view.state location.StartLine location.StartColumn

            let until = offsetOf view.state location.EndLine location.EndColumn

            selectRanges
                view
                0
                [
                    CodemirrorState.EditorSelection.range (
                        float from,
                        float until
                    )
                ]

            view.focus ()
        | _ -> ()
    )
    |> ignore

    true

/// F2 is what every editor binds rename to, and Mod-r is the other one people reach for.
let private renameKeymap =
    [
        CodemirrorView.KeyBinding.Create(key = "F2", run = renameSymbol)
        CodemirrorView.KeyBinding.Create(
            key = "Mod-r",
            run = renameSymbol,
            preventDefault = true
        )
        CodemirrorView.KeyBinding.Create(
            key = "Ctrl-r",
            run = renameSymbol,
            preventDefault = true
        )
    ]

let private moveCursor (view: CodemirrorView.EditorView) (offset: float) =
    view.dispatch (
        CodemirrorState.TransactionSpec.Create(
            selection =
                U2.Case1(
                    CodemirrorState.EditorSelection.create (
                        ResizeArray
                            [ CodemirrorState.EditorSelection.cursor offset ],
                        0.
                    )
                )
        )
    )

let private menuOpen = Var.create false

/// Where the menu was opened, in viewport coordinates. Read once as it is built, so it is
/// held outside the reactive graph.
let mutable private menuAt = 0., 0.

/// Ctrl or Cmd clicking a name is the other way an editor offers go to definition. A right
/// click opens the editor's menu in place of the browser's.
let private mouseHandlers: CodemirrorState.Extension =
    CodemirrorView.EditorView.domEventHandlers (
        CodemirrorView.EditorView.domEventHandlers__.handlers.Create(
            mousedown =
                OnMouseDown(fun event view ->
                    let isMod =
                        if Platform.isMac then
                            event.metaKey
                        else
                            event.ctrlKey

                    if isMod then
                        // The click has to land and move the cursor first.
                        window.setTimeout (
                            (fun () -> goToDefinition view |> ignore),
                            0
                        )
                        |> ignore

                    U2.Case1 false
                ),
            contextmenu =
                OnContextMenu(fun event view ->
                    event.preventDefault ()

                    // The menu acts on where the click landed, unless that is inside a
                    // selection the user has already made.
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

                    menuAt <- event.clientX, event.clientY
                    menuOpen.Set true

                    U2.Case1 true
                )
        )
    )

/// F12 is the editor convention, and Mod-F12 is here because Chrome keeps F12 for itself.
let private definitionKeymap =
    [
        CodemirrorView.KeyBinding.Create(
            key = "F12",
            run = goToDefinition,
            preventDefault = true
        )
        CodemirrorView.KeyBinding.Create(
            key = "Mod-F12",
            run = goToDefinition,
            preventDefault = true
        )
    ]

/// CodeMirror picks its light or dark chrome from this facet and reads it once, when the
/// state is built, so every editor carries it in a compartment and follows the theme.
type private Darkness() =
    let compartment = CodemirrorState.Exports.Compartment()

    let setting (isDark: bool) =
        ResizeArray [ CodemirrorView.EditorView.darkTheme.``of`` isDark ]

    member _.Extension =
        compartment.``of`` (setting (REPL.State.Theme.isDark.Peek()))

    member _.Follow(view: CodemirrorView.EditorView) =
        let mutable first = true

        Signal.autorun (fun () ->
            let isDark = REPL.State.Theme.isDark.Value

            if first then
                first <- false
            else
                view.dispatch (
                    CodemirrorState.TransactionSpec.Create(
                        effects =
                            U2.Case1(compartment.reconfigure (setting isDark))
                    )
                )
        )

let mutable private current: CodemirrorView.EditorView option = None

/// The editor's own menu, opened by a right click and drawn by the app shell.
[<RequireQualifiedAccess>]
module EditorMenu =
    let isOpen: Signal<bool> = menuOpen

    let position () = menuAt

    let close () = menuOpen.Set false

    /// The editor is focused before the command runs: closing the menu blurs it, and a
    /// command that lands a selection has nowhere to draw it while it is blurred.
    let private act (command: CodemirrorView.EditorView -> bool) () =
        current
        |> Option.iter (fun view ->
            view.focus ()
            command view |> ignore
        )

        close ()

    /// execCommand is deprecated but is the only clipboard write a page can make without
    /// asking. There is no matching read, so paste is listed dead and only its key works.
    let private clipboard (command: string) () =
        current |> Option.iter (fun view -> view.focus ())
        emitJsStatement command "document.execCommand($0)"
        close ()

    let items =
        [
            Action(
                "Go to definition",
                [ Named "F12" ],
                Some(act goToDefinition)
            )
            Action("Rename symbol", [ Named "F2" ], Some(act renameSymbol))
            Separator
            Action(
                "Cut",
                [
                    Mod
                    Named "X"
                ],
                Some(clipboard "cut")
            )
            Action(
                "Copy",
                [
                    Mod
                    Named "C"
                ],
                Some(clipboard "copy")
            )
            Action(
                "Paste",
                [
                    Mod
                    Named "V"
                ],
                None
            )
        ]

/// Diagnostics drawn at the end of the line they belong to. The message rides on an attribute
/// so CSS can render it, which avoids a widget class for one line of text.
let private inlineDiagnostics (state: CodemirrorState.EditorState) =
    let marks =
        REPL.State.Compiler.diagnostics.Peek()
        |> Array.filter (fun diagnostic ->
            diagnostic.StartLine >= 1
            && diagnostic.StartLine <= int state.doc.lines
        )
        |> Array.sortBy (fun diagnostic -> diagnostic.StartLine)
        |> Array.map (fun diagnostic ->
            let line = state.doc.line (float diagnostic.StartLine)

            // FCS lays its messages out over several lines with padding, which has to
            // collapse to fit on one.
            let message =
                System.Text.RegularExpressions.Regex.Replace(
                    diagnostic.Message,
                    @"\s+",
                    " "
                )

            let decoration =
                CodemirrorView.Decoration.line (
                    CodemirrorView.LineDecorationSpec.Create(
                        ``class`` =
                            (if diagnostic.IsError then
                                 "cm-inline-error"
                             else
                                 "cm-inline-warning"),
                        attributes = unbox {| ``data-message`` = message |}
                    )
                )

            decoration.range line.from
        )
        |> Array.map (fun range ->
            unbox<CodemirrorState.Range<CodemirrorView.Decoration>> range
        )

    CodemirrorView.Decoration.set (ResizeArray marks, true)

/// A field rather than a computed facet: diagnostics arrive after the document has settled,
/// and a field is recomputed on every transaction, including the one that pushes them in.
let private inlineDiagnosticsExtension: CodemirrorState.Extension =
    let build (state: CodemirrorState.EditorState) =
        if REPL.State.Settings.inlineDiagnostics.Value then
            inlineDiagnostics state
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

/// Every class SemanticClass reports, less Plaintext, which is the checker saying it has
/// nothing to add.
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
    | "unionCase" -> "cm-semantic-type"
    | "module"
    | "namespace" -> "cm-semantic-module"
    | "function"
    | "method"
    | "extensionMethod"
    | "intrinsicFunction"
    | "computationExpression"
    | "recordFieldAsFunction" -> "cm-semantic-function"
    | "value"
    | "localValue"
    | "disposableTopLevelValue"
    | "disposableLocalValue"
    | "namedArgument" -> "cm-semantic-value"
    | "property"
    | "field"
    | "recordField"
    | "unionCaseField"
    | "event" -> "cm-semantic-property"
    | "literal"
    | "printf" -> "cm-semantic-constant"
    | "operator" -> "cm-semantic-operator"
    | "mutableVar" -> "cm-semantic-value cm-semantic-mutable"
    | "mutableRecordField" -> "cm-semantic-property cm-semantic-mutable"
    | _ -> ""

let private semanticMarks (state: CodemirrorState.EditorState) =
    let marks =
        REPL.State.Compiler.classification.Peek()
        |> Array.choose (fun item ->
            let className = semanticClass item.Class

            if className = "" then
                None
            else
                let from = offsetOf state item.StartLine item.StartColumn
                let until = offsetOf state item.EndLine item.EndColumn

                if until > from then
                    let decoration =
                        CodemirrorView.Decoration.mark (
                            CodemirrorView.MarkDecorationSpec.Create(
                                ``class`` = className
                            )
                        )

                    Some(
                        unbox<CodemirrorState.Range<CodemirrorView.Decoration>>(
                            decoration.range (float from, float until)
                        )
                    )
                else
                    None
        )

    CodemirrorView.Decoration.set (ResizeArray marks, true)

/// The classification describes the document the checker last saw, not the current one.
let private semanticExtension: CodemirrorState.Extension =
    let field =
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
                    fun field ->
                        CodemirrorView.EditorView.decorations.from field
            )
        )

    field.extension

/// F# spells `{|`, `|}`, `[|` and `|]` as one token each, but CodeMirror matches the brace
/// on its own, so the highlight is widened over the pipe beside it.
let private fSharpBrackets: CodemirrorState.Extension =
    let mark name =
        CodemirrorView.Decoration.mark (
            CodemirrorView.MarkDecorationSpec.Create(``class`` = name)
        )

    let matched = mark "cm-matchingBracket"
    let unmatched = mark "cm-nonmatchingBracket"

    let token
        (state: CodemirrorState.EditorState)
        (from: float)
        (until: float)
        =
        let at (start: float) (stop: float) =
            if start < 0. || stop > state.doc.length then
                ""
            else
                state.doc.sliceString (start, stop)

        match at from until with
        | "{"
        | "[" when at until (until + 1.) = "|" -> from, until + 1.
        | "}"
        | "]" when at (from - 1.) from = "|" -> from - 1., until
        | _ -> from, until

    let decorate state (decoration: CodemirrorView.Decoration) (from, until) =
        let from, until = token state from until

        decoration.range (from, until)
        |> unbox<CodemirrorState.Range<CodemirrorView.Decoration>>

    let render =
        System.Func<_, _, _>
            (fun
                (result: CodemirrorLanguage.MatchResult)
                (state: CodemirrorState.EditorState) ->
                let decoration =
                    if result.matched then
                        matched
                    else
                        unmatched

                [|
                    decorate
                        state
                        decoration
                        (result.start.from, result.start.``to``)

                    match result.``end`` with
                    | Some part ->
                        decorate state decoration (part.from, part.``to``)
                    | None -> ()
                |]
            )

    CodemirrorLanguage.Exports.bracketMatching (
        unbox {| renderMatch = render |}
    )

let private javascript: {| typescript: bool |} -> CodemirrorState.Extension =
    import "javascript" "@codemirror/lang-javascript"

let private htmlLanguage: unit -> CodemirrorState.Extension =
    import "html" "@codemirror/lang-html"

let private cssLanguage: unit -> CodemirrorState.Extension =
    import "css" "@codemirror/lang-css"

let private languageExtensions language : CodemirrorState.Extension list =
    match language with
    | Language.FSharp ->
        [
            fSharpLanguage.extension
            fSharpBrackets
        ]
    | Language.JavaScript -> [ javascript {| typescript = false |} ]
    | Language.TypeScript -> [ javascript {| typescript = true |} ]
    | Language.Html -> [ htmlLanguage () ]
    | Language.Css -> [ cssLanguage () ]
    | Language.PlainText -> []

/// CodeMirror reads its language once, when the state is built, and the generated code changes
/// language with the compilation target, so it goes in a compartment.
type private Mode(language: Signal<Language>) =
    let compartment = CodemirrorState.Exports.Compartment()

    let setting (language: Language) =
        ResizeArray(languageExtensions language)

    member _.Extension = compartment.``of`` (setting (language.Peek()))

    member _.Follow(view: CodemirrorView.EditorView) =
        let mutable first = true

        Signal.autorun (fun () ->
            let extensions = setting language.Value

            if first then
                first <- false
            else
                view.dispatch (
                    CodemirrorState.TransactionSpec.Create(
                        effects = U2.Case1(compartment.reconfigure extensions)
                    )
                )
        )

let private mount
    (el: HTMLElement)
    (doc: string)
    (extensions: CodemirrorState.Extension list)
    =
    CodemirrorView.Exports.EditorView(
        CodemirrorView.EditorViewConfig.Create(
            doc = U2.Case1 doc,
            extensions =
                CodemirrorState.Extension.ExtensionArray(ResizeArray extensions),
            parent = U2.Case1(el :> Element)
        )
    )

let private setDoc (view: CodemirrorView.EditorView) (text: string) =
    let change =
        CodemirrorState.ChangeSpec.Cases.Case1.Create(
            from = 0.,
            insert = text,
            ``to`` = view.state.doc.length
        )

    view.dispatch (
        CodemirrorState.TransactionSpec.Create(
            changes = CodemirrorState.ChangeSpec.Case1 change
        )
    )

let private follow (view: CodemirrorView.EditorView) (text: Signal<string>) =
    Signal.autorun (fun () ->
        let next = text.Value

        if next <> view.state.doc.toString () then
            setDoc view next
    )

let private syncTo (target: Var<string>) =
    CodemirrorView.EditorView.updateListener.``of`` (fun update ->
        if update.docChanged then
            target.Set(update.state.doc.toString ())
    )

type CodeEditor =

    /// Shows compiler output. Read-only, and coloured with the same style as the editor.
    static member readOnly(text: Signal<string>, language: Signal<Language>) =
        let darkness = Darkness()
        let mode = Mode(language)

        Html.div
            [
                attr.classes
                    [
                        c.``code-editor``
                        c.``code-editor--read-only``
                    ]

                attr.ref (fun (el: HTMLElement) ->
                    let view =
                        mount
                            el
                            (text.Peek())
                            [
                                Codemirror.Exports.basicSetup
                                darkness.Extension

                                mode.Extension
                                highlighting

                                CodemirrorState.EditorState.readOnly.``of``
                                    true
                            ]

                    darkness.Follow view
                    mode.Follow view
                    follow view text
                )
            ]


    /// Replaces the whole document, which the editor otherwise owns.
    static member replace(text: string) =
        current |> Option.iter (fun view -> setDoc view text)

    /// Puts the cursor at a 1-based line and 0-based column, as diagnostics report them.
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

    /// An editor for the supporting files. No checker, so no diagnostics or completion.
    static member plain
        (text: Var<string>, language: Language, indentSize: Signal<int>)
        =
        let darkness = Darkness()

        Html.div
            [
                attr.className c.``code-editor``

                attr.ref (fun (el: HTMLElement) ->
                    let view =
                        mount
                            el
                            (text.Peek())
                            [
                                Codemirror.Exports.basicSetup
                                darkness.Extension

                                yield! languageExtensions language

                                highlighting

                                indentUnit.``of`` (
                                    String.replicate (indentSize.Peek()) " "
                                )

                                syncTo text
                            ]

                    darkness.Follow view
                    follow view text
                )
            ]

    static member editor(code: Var<string>, indentSize: Signal<int>) =
        let indentation = CodemirrorState.Exports.Compartment()
        let darkness = Darkness()

        let spaces () =
            ResizeArray
                [ indentUnit.``of`` (String.replicate indentSize.Value " ") ]

        // ReadonlyArray is an interface with no constructor; a JS array satisfies it.
        let keys =
            CodemirrorView.Exports.keymap.``of`` (
                unbox
                    [|
                        tabKeymap (fun () -> indentSize.Peek())
                        yield! renameKeymap
                        yield! definitionKeymap
                    |]
            )

        Html.div
            [
                attr.className c.``code-editor``

                attr.ref (fun (el: HTMLElement) ->
                    let view =
                        mount
                            el
                            (code.Peek())
                            [
                                Codemirror.Exports.basicSetup
                                darkness.Extension

                                yield! languageExtensions Language.FSharp

                                highlighting
                                keys
                                indentation.``of`` (spaces ())
                                CodemirrorLint.Exports.lintGutter ()
                                inlineDiagnosticsExtension
                                semanticExtension
                                mouseHandlers
                                hover
                                completions
                                syncTo code
                            ]

                    current <- Some view
                    darkness.Follow view

                    // Diagnostics are produced by the compiler, so they are pushed in rather
                    // than computed by a lint source.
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

                    let mutable first = true

                    Signal.autorun (fun () ->
                        let extension = spaces ()

                        if first then
                            first <- false
                        else
                            view.dispatch (
                                CodemirrorState.TransactionSpec.Create(
                                    effects =
                                        U2.Case1(
                                            indentation.reconfigure extension
                                        )
                                )
                            )
                    )
                )
            ]
