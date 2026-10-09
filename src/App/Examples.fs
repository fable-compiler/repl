/// The samples offered in the Examples panel. What they hold is the real files under
/// src/Examples, grouped here the same way: one module per folder there.
module REPL.Examples

open Fable.Core
open Fable.Core.JsInterop

type Example =
    {
        Name: string
        Blurb: string
        /// The library set it needs. None runs under whichever one is loaded.
        Preset: Presets.Preset option
        Code: string
        Html: string
        Css: string
    }

type Category =
    {
        Title: string
        Items: Example list
    }

/// Where Fable writes this module, which is what the glob below is relative to. The two have
/// to agree, so they are declared together.
[<Literal>]
let private root = "../../Examples/"

/// Vite reads the pattern at build time and inlines every match, so it has to be a literal.
/// The check projects build into src/Examples, and their output is not example source.
let private files: obj =
    emitJsExpr
        ()
        """import.meta.glob(["../../Examples/**/*.{fs,html,css}", "!../../Examples/**/obj/**", "!../../Examples/**/bin/**"], { query: "?raw", import: "default", eager: true })"""

/// A sample the build knows about and the bundle does not would be a blank page, so what is
/// missing is shown as the sample instead, named and in the editor.
let private read (path: string) : string =
    let text: string = emitJsExpr (files, root, path) "$0[$1 + $2]"

    if isNullOrUndefined text then
        $"// No example file at src/Examples/%s{path}"
    else
        text

let defaultHtml = read "shared/default.html"

let private noCss = ""

module private Core =

    let counter =
        {
            Name = "Counter"
            Blurb = "A button and a value, built straight from the DOM."
            Preset = None
            Code = read "Core/Counter.fs"
            Html = defaultHtml
            Css = read "shared/counter.css"
        }

    let hello =
        {
            Name = "Hello world"
            Blurb = "Print to the console and read the generated code."
            Preset = None
            Code = read "Core/Hello.fs"
            Html = defaultHtml
            Css = noCss
        }

    let shapes =
        {
            Name = "Records and unions"
            Blurb = "Model data with F# types and pattern matching."
            Preset = None
            Code = read "Core/Shapes.fs"
            Html = defaultHtml
            Css = noCss
        }

    let collections =
        {
            Name = "Collections"
            Blurb =
                "Filter, sort, sum and group, over lists, arrays and sequences."
            Preset = None
            Code = read "Core/Collections.fs"
            Html = defaultHtml
            Css = noCss
        }

    let interop =
        {
            Name = "JavaScript interop"
            Blurb =
                "Reach JavaScript directly: emit, globals and dynamic access."
            Preset = None
            Code = read "Core/Interop.fs"
            Html = defaultHtml
            Css = noCss
        }

    let options =
        {
            Name = "Options and results"
            Blurb = "Say that a value is missing, or why it could not be read."
            Preset = None
            Code = read "Core/Options.fs"
            Html = defaultHtml
            Css = noCss
        }

    let json =
        {
            Name = "JSON"
            Blurb =
                "Read JSON into F# types, write it back, and see a bad shape reported."
            Preset = None
            Code = read "Core/Json.fs"
            Html = defaultHtml
            Css = noCss
        }

    let promises =
        {
            Name = "Promises"
            Blurb = "Run three slow things at once and handle one that fails."
            Preset = None
            Code = read "Core/Promises.fs"
            Html = defaultHtml
            Css = noCss
        }

module private Ripple =

    let counter =
        {
            Name = "Counter"
            Blurb = "The same counter, with a Var keeping the page in step."
            Preset = Some Presets.ripple
            Code = read "Ripple/RippleCounter.fs"
            Html = defaultHtml
            Css = read "shared/counter.css"
        }

    let todos =
        {
            Name = "Todo list"
            Blurb = "Add, tick off and remove items in a keyed list."
            Preset = Some Presets.ripple
            Code = read "Ripple/Todos.fs"
            Html = defaultHtml
            Css = read "shared/todos.css"
        }

    let clock =
        {
            Name = "Clock"
            Blurb = "A time that ticks every second, with no redraw you write."
            Preset = Some Presets.ripple
            Code = read "Ripple/Clock.fs"
            Html = defaultHtml
            Css = read "shared/clock.css"
        }

    let signals =
        {
            Name = "Signals"
            Blurb = "A total that keeps itself right as its parts change."
            Preset = Some Presets.ripple
            Code = read "Ripple/Signals.fs"
            Html = defaultHtml
            Css = noCss
        }

    let randomUsers =
        {
            Name = "Random users"
            Blurb =
                "Loads people from an API and shows loading, error and result."
            Preset = Some Presets.ripple
            Code = read "Ripple/RandomUsers.fs"
            Html = defaultHtml
            Css = read "Ripple/RandomUsers.css"
        }

module private React =

    let felizCounter =
        {
            Name = "Counter"
            Blurb = "A button and a value, the smallest interactive app."
            Preset = Some Presets.react
            Code = read "React/FelizCounter.fs"
            Html = defaultHtml
            Css = read "shared/counter.css"
        }

    let felizTodos =
        {
            Name = "Todo list"
            Blurb = "Add, tick off and remove items in a keyed list."
            Preset = Some Presets.react
            Code = read "React/FelizTodos.fs"
            Html = defaultHtml
            Css = read "shared/todos.css"
        }

    let felizClock =
        {
            Name = "Clock"
            Blurb = "A time that ticks every second, started in an effect."
            Preset = Some Presets.react
            Code = read "React/FelizClock.fs"
            Html = defaultHtml
            Css = read "shared/clock.css"
        }

    let elmishCounter =
        {
            Name = "Counter"
            Blurb = "The same counter, as a message, an update and a view."
            Preset = Some Presets.react
            Code = read "React/ElmishCounter.fs"
            Html = defaultHtml
            Css = read "shared/counter.css"
        }

    let elmishClock =
        {
            Name = "Clock"
            Blurb =
                "A ticking time whose timer Elmish starts and stops for you."
            Preset = Some Presets.react
            Code = read "React/ElmishClock.fs"
            Html = defaultHtml
            Css = read "shared/clock.css"
        }

    let useElmishCounter =
        {
            Name = "Counter with a delay"
            Blurb = "A counter that resets a second after you ask it to."
            Preset = Some Presets.react
            Code = read "React/UseElmishCounter.fs"
            Html = defaultHtml
            Css = read "shared/counter.css"
        }

let all =
    [
        {
            Title = "Getting started"
            Items =
                [
                    Core.counter
                    Core.hello
                ]
        }
        {
            Title = "F# language"
            Items =
                [
                    Core.shapes
                    Core.options
                    Core.collections
                ]
        }
        {
            Title = "Fable"
            Items =
                [
                    Core.interop
                    Core.promises
                    Core.json
                ]
        }
        {
            Title = "Fable.Ripple"
            Items =
                [
                    Ripple.counter
                    Ripple.signals
                    Ripple.todos
                    Ripple.clock
                    Ripple.randomUsers
                ]
        }
        {
            Title = "Feliz"
            Items =
                [
                    React.felizCounter
                    React.felizTodos
                    React.felizClock
                ]
        }
        {
            Title = "Elmish"
            Items =
                [
                    React.elmishCounter
                    React.elmishClock
                    React.useElmishCounter
                ]
        }
    ]

/// Two categories can offer a sample with the same name, so the name alone does not say which
/// one is on screen. The category it sits in completes it.
let key (categoryTitle: string) (example: Example) =
    $"%s{categoryTitle}/%s{example.Name}"

let private opening = List.head all

/// What the REPL opens on: whatever is offered first.
let first = List.head opening.Items

let firstKey = key opening.Title first
