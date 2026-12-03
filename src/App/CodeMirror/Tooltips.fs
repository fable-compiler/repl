module REPL.CodeMirror.Tooltips

open Fable.Core
open Glutinum
open Glutinum.Web
open type Glutinum.Web.Exports

open type CodemirrorView.Exports

open REPL.CodeMirror.Interop

module Protocol = REPL.Worker.Protocol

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
    | "unionCase"
    | "activePatternCase" -> c.``code__token--union-case``
    | "field"
    | "recordField"
    | "property"
    | "event" -> c.``code__token--property``
    | "function"
    | "method"
    | "member"
    | "moduleBinding" -> c.``code__token--function``
    | "parameter"
    | "local" -> c.``code__token--value``
    | "operator"
    | "punctuation" -> c.``code__token--punctuation``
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
    // Locals come with a Remarks entry that holds no text.
    if runs |> Array.exists (fun run -> run.Text.Trim() <> "") then
        let row = document.createElement "div"
        row.className <- className

        for run in runs do
            append row (classOfTag run.Tag) run.Text

        parent.appendChild row |> ignore

let tooltipDom (tooltips: Protocol.ToolTip[]) =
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
let hover: CodemirrorState.Extension = unbox (hoverTooltip tooltipSource)
