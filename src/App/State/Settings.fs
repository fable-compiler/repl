module REPL.State.Settings

open REPL.Targets

let private encodeTarget (target: Target) = target.Short

let private decodeTarget short =
    Target.all |> List.tryFind (fun target -> target.Short = short)

let target = Setting("target", JavaScript, encodeTarget, decodeTarget)

let typedArrays = Setting.bool "typed-arrays" true
let defineDebug = Setting.bool "define-debug" true

let inlineDiagnostics = Setting.bool "inline-diagnostics" true

let indentSize = Setting.int "indent-size" 4

/// What the Settings panel offers. The theme, the layout splits and the example categories
/// are settings too, and are reached from where they belong rather than from here.
let restoreDefaults () =
    target.Reset()
    typedArrays.Reset()
    defineDebug.Reset()
    inlineDiagnostics.Reset()
    indentSize.Reset()
