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

/// Runs the generated code in an iframe and collects what it prints.
module Preview =

    let private entries = Var.create List.empty<LogEntry>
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

    /// Forwards what the generated code prints to the page that hosts it. The iframe is
    /// same-origin, which is what lets the compiled imports resolve against /js/repl.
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

    /// The generated code imports react by name, which a browser only resolves through a
    /// map. The three entries share one copy of react, so hooks see a single renderer.
    let private imports =
        """
<script type="importmap">
{
  "imports": {
    "react": "/js/npm/react.js",
    "react-dom": "/js/npm/react-dom.js",
    "react-dom/client": "/js/npm/react-dom-client.js"
  }
}
</script>
"""

    /// The page is the user's own HTML with the stylesheet, the console bridge and the
    /// compiled module put in before it closes.
    let show (code: string) (html: string) (css: string) =
        clear ()

        // Wrapped in the same shell the HTML tab starts with, so deleting the closing tags
        // there does not quietly give the preview a different page.
        let page =
            if html.Contains "</body>" then
                html
            else
                REPL.Examples.defaultHtml.Replace(
                    "<div id=\"app\"></div>",
                    html
                )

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

        document.Set(
            page.Substring(0, index) + injected + page.Substring(index + 7)
        )

    let reset () =
        clear ()
        document.Set ""
