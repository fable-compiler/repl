/// The library sets the REPL can compile against. Which sets exist is decided by the build,
/// which precompiles one assembly per directory under src/Repl.Lib and catalogues them in
/// /presets/index.json. What is written here is only how they are described on screen.
module REPL.Presets

type Preset =
    {
        Name: string
        /// The one line under the name in the menu and in the Libraries panel.
        Blurb: string
    }

/// A set the build catalogued but nothing here describes still appears, named after its
/// directory, so adding one to the build alone is untidy rather than broken.
let private described =
    [
        "Ripple", "Signals and fine-grained reactivity, with Thoth.Json."
        "React", "React through Feliz, with Elmish and Thoth.Json."
    ]
    |> Map.ofList

let describe (name: string) =
    {
        Name = name
        Blurb =
            described
            |> Map.tryFind name
            |> Option.defaultValue "A library set the REPL can compile against."
    }

/// Named for the examples, which each declare the set they need. The build decides whether
/// a set exists, so a name that is no longer catalogued simply never loads.
let ripple = describe "Ripple"
let react = describe "React"

/// What the REPL opens on when neither a shared link nor the first example asks for one.
/// A name the build no longer catalogues falls back to whichever set it does.
let opening = ripple
