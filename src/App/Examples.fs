/// One module per folder under src/Examples.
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

/// Relative to where Fable writes this module, as the glob below is.
[<Literal>]
let private root = "../../Examples/"

/// Vite only expands a literal pattern; the check projects write obj/ and bin/ under src/Examples.
let private files: obj =
    emitJsExpr
        ()
        """import.meta.glob(["../../Examples/**/*.{fs,html,css}", "!../../Examples/**/obj/**", "!../../Examples/**/bin/**"], { query: "?raw", import: "default", eager: true })"""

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
            Code = read "Core/HelloWorld.fs"
            Html = defaultHtml
            Css = noCss
        }

    let shapes =
        {
            Name = "Records and unions"
            Blurb = "Model data with F# types and pattern matching."
            Preset = None
            Code = read "Core/Records.fs"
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
                "Bind ES modules, globals and inline JavaScript, with interfaces and string enums."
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
            Blurb = "A button and a value, with a Var keeping the page in step."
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
            Code = read "Ripple/RippleTodos.fs"
            Html = defaultHtml
            Css = read "shared/todos.css"
        }

    let clock =
        {
            Name = "Clock"
            Blurb = "A time that ticks every second, with no redraw you write."
            Preset = Some Presets.ripple
            Code = read "Ripple/RippleClock.fs"
            Html = defaultHtml
            Css = read "shared/clock.css"
        }

    let signals =
        {
            Name = "Signals"
            Blurb = "A total that keeps itself right as its parts change."
            Preset = Some Presets.ripple
            Code = read "Ripple/RippleSignals.fs"
            Html = defaultHtml
            Css = noCss
        }

    let randomUsers =
        {
            Name = "Random users"
            Blurb =
                "Loads people from an API and shows loading, error and result."
            Preset = Some Presets.ripple
            Code = read "Ripple/RippleRandomUsers.fs"
            Html = defaultHtml
            Css = read "shared/random-users.css"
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
            Blurb = "A time that ticks every second, from an effect that clears its timer."
            Preset = Some Presets.react
            Code = read "React/FelizClock.fs"
            Html = defaultHtml
            Css = read "shared/clock.css"
        }

    let elmishCounter =
        {
            Name = "Counter"
            Blurb = "A counter written as a model, messages, an update and a view."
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

    let elmishCommands =
        {
            Name = "useElmish and commands"
            Blurb =
                "Elmish inside a React component, with a command that resets the count a second later."
            Preset = Some Presets.react
            Code = read "React/ElmishCommands.fs"
            Html = defaultHtml
            Css = read "shared/counter.css"
        }

    let elmishRandomUsers =
        {
            Name = "Random users"
            Blurb =
                "Loads people from an API in a command and decodes them with Thoth.Json."
            Preset = Some Presets.react
            Code = read "React/ElmishRandomUsers.fs"
            Html = defaultHtml
            Css = read "shared/random-users.css"
        }

module private Games =

    let platformer =
        {
            Name = "Platformer"
            Blurb =
                "Run and jump across ledges, collect every gem, then reach the door."
            Preset = None
            Code = read "Core/Platformer.fs"
            Html = defaultHtml
            Css = read "shared/game.css"
        }

    let brickBreaker =
        {
            Name = "Brick breaker"
            Blurb = "Bounce a ball off a paddle to clear a wall of bricks."
            Preset = None
            Code = read "Core/BrickBreaker.fs"
            Html = defaultHtml
            Css = read "shared/game.css"
        }

    let gameOfLife =
        {
            Name = "Game of Life"
            Blurb =
                "Conway's cellular automaton on a canvas: click cells to flip them, then play."
            Preset = Some Presets.ripple
            Code = read "Ripple/GameOfLife.fs"
            Html = defaultHtml
            Css = read "Ripple/GameOfLife.css"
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
            Title = "Games"
            Items =
                [
                    Games.platformer
                    Games.brickBreaker
                    Games.gameOfLife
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
                    React.elmishCommands
                    React.elmishRandomUsers
                ]
        }
    ]

/// Sample names are only unique within a category.
let key (categoryTitle: string) (example: Example) =
    $"%s{categoryTitle}/%s{example.Name}"

let private opening = List.head all

let first = List.head opening.Items

let firstKey = key opening.Title first
