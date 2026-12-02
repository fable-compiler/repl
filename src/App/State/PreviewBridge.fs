module REPL.State.PreviewBridge

open Fable.Core.JsInterop
open type Glutinum.Web.Exports

let listen () =
    window.addEventListener (
        "message",
        fun event ->
            let data: obj = event?data

            if
                not (isNullOrUndefined data)
                && unbox<string> data?source = "fable-repl-preview"
            then
                let level =
                    match unbox<string> data?level with
                    | "warn" -> LogLevel.Warning
                    | "error" -> LogLevel.Error
                    | _ -> LogLevel.Info

                Preview.append level (unbox<string> data?text)
    )
