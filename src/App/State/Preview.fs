namespace REPL.State

open Fable.Ripple
open REPL.Worker.Protocol

[<RequireQualifiedAccess>]
type LogLevel =
    | Info
    | Warning
    | Error

type LogEntry =
    {
        Time: string
        Level: LogLevel
        Text: string
    }

module Preview =

    let private entries = Var.createRef List.empty<LogEntry>
    let private document = Var.create ""

    let log: Signal<LogEntry list> = entries
    let page: Signal<string> = document

    let clear () = entries.Set []

    let append (level: LogLevel) (text: string) =
        let now = System.DateTime.Now

        let entry =
            {
                Time = $"%02i{now.Hour}:%02i{now.Minute}:%02i{now.Second}"
                Level = level
                Text = text
            }

        entries.Set(entries.Peek() @ [ entry ])

    let private bridge =
        """
<script>
(function () {
  const send = (level, args) => parent.postMessage({
    source: "fable-repl-preview",
    level,
    text: args.map(a => typeof a === "string" ? a : (() => { try { return JSON.stringify(a) } catch { return String(a) } })()).join(" ")
  }, "*");

  for (const level of ["log", "info", "warn", "error"]) {
    const native = console[level].bind(console);
    console[level] = (...args) => { send(level, args); native(...args); };
  }

  addEventListener("error", (event) => send("error", [event.message]));
  addEventListener("unhandledrejection", (event) => send("error", [String(event.reason)]));
})();
</script>
"""

    /// The three entries must share one copy of react for hooks to work.
    let private imports =
        $"""
<script type="importmap">
{{
  "imports": {{
    "react": "%s{served "js/npm/react.js"}",
    "react-dom": "%s{served "js/npm/react-dom.js"}",
    "react-dom/client": "%s{served "js/npm/react-dom-client.js"}"
  }}
}}
</script>
"""

    let show (code: string) (html: string) (css: string) =
        clear ()

        let page =
            if html.Contains "</body>" then
                html
            else
                REPL.Examples.defaultHtml.Replace(
                    "<div id=\"app\"></div>",
                    html
                )

        // An HTML parser ends a raw-text element at the first `</tag`, in any case.
        let escape (tag: string) (text: string) =
            System.Text.RegularExpressions.Regex.Replace(
                text,
                $"</(%s{tag})",
                "<\\/$1",
                System.Text.RegularExpressions.RegexOptions.IgnoreCase
            )

        let css = escape "style" css
        let code = escape "script" code

        let injected =
            $"""<style>
%s{css}
</style>
%s{bridge}
%s{imports}
<script type="module">
%s{code}
</script>
</body>"""

        let index = page.LastIndexOf "</body>"

        let next =
            page.Substring(0, index) + injected + page.Substring(index + 7)

        // Every show reloads the frame, even with the same page.
        Signal.batch (fun () ->
            document.Set next
            document.Notify()
        )

    let reset () =
        clear ()
        document.Set ""
