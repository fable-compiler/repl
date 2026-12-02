/// Which sets exist is decided by the build, catalogued in /presets/index.json.
module REPL.Presets

open REPL.I18n

type Preset =
    {
        Name: string
        /// The one line under the name in the menu and in the Libraries panel.
        Blurb: string
    }

let private described =
    [
        "Ripple", Language.t.RippleBlurb
        "React", Language.t.ReactBlurb
    ]
    |> Map.ofList

let describe (name: string) =
    {
        Name = name
        Blurb =
            described
            |> Map.tryFind name
            |> Option.defaultValue Language.t.DefaultSetBlurb
    }

let ripple = describe "Ripple"
let react = describe "React"

/// A name the build no longer catalogues falls back to whichever set it does.
let opening = ripple
