module REPL.State.Settings

open Fable.Ripple
open REPL.Targets

open type Glutinum.Web.Exports

let private encodeTarget (target: Target) = target.Short

let private decodeTarget short =
    Target.all |> List.tryFind (fun target -> target.Short = short)

let target = Setting("target", JavaScript, encodeTarget, decodeTarget)

let typedArrays = Setting.bool "typed-arrays" true
let defineDebug = Setting.bool "define-debug" true

let inlineDiagnostics = Setting.bool "inline-diagnostics" true

let indentSize = Setting.int "indent-size" 4

let fontSize = Setting.int "font-size" 13

let applyFontSize () =
    Signal.autorun (fun () ->
        document.documentElement.style.setProperty (
            "--text-code",
            Some $"{fontSize.Signal.Value}px"
        )
    )

let restoreDefaults () =
    target.Reset()
    typedArrays.Reset()
    defineDebug.Reset()
    inlineDiagnostics.Reset()
    indentSize.Reset()
    fontSize.Reset()
