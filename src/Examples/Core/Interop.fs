module Interop

open Fable.Core
open Fable.Core.JsInterop

// [<Import>] binds a named export of an ES module. In the REPL, a URL from an ESM CDN works.
[<Import("camelCase", "https://esm.sh/change-case@5")>]
let camelCase: string -> string = jsNative

// importMember does the same, taking the export's name from the value it is bound to.
let kebabCase: string -> string = importMember "https://esm.sh/change-case@5"

printfn "%s" (camelCase "Fable REPL example")
printfn "%s" (kebabCase "Fable REPL example")

// emitJsExpr inlines JavaScript, with $0, $1... standing for the arguments.
let typeOf (value: obj) : string = emitJsExpr value "typeof $0"

printfn "%s %s" (typeOf "text") (typeOf 1)

// An interface describes the shape of a JavaScript object. Members are called as written.
type NumberFormat =
    abstract format: value: float -> string

// A [<StringEnum>] compiles each case to a string, here the units Intl expects.
[<StringEnum>]
type TimeUnit =
    | Day
    | Week
    | Month

type RelativeTimeFormat =
    abstract format: value: float * unit: TimeUnit -> string

// [<Emit>] on a member: $0 is the object it is called on, $1... are the arguments.
type IntlBindings =
    [<Emit("new $0.NumberFormat($1, { style: 'currency', currency: $2 })")>]
    abstract currency: locale: string * code: string -> NumberFormat

    [<Emit("new $0.RelativeTimeFormat($1, { numeric: 'auto' })")>]
    abstract relativeTime: locale: string -> RelativeTimeFormat

// [<Global>] binds a value the browser already has, by its JavaScript name.
[<Global>]
let Intl: IntlBindings = jsNative

printfn "%s" (Intl.currency("en-GB", "GBP").format 1234.5)

let inEnglish = Intl.relativeTime "en"

printfn "%s, %s" (inEnglish.format (-1.0, Day)) (inEnglish.format (2.0, Week))

// U2 is an erased union: a value that is one of two JavaScript types, checked at runtime.
let describe (value: U2<string, float>) =
    match value with
    | U2.Case1 text -> $"the text %s{text}"
    | U2.Case2 number -> $"the number %g{number}"

printfn "%s and %s" (describe !^"hello") (describe !^42.0)

// An anonymous record is a plain JavaScript object, so it crosses over as one.
let point =
    {|
        x = 1
        y = 2
    |}

printfn "%s" (JS.JSON.stringify point)

// createObj builds one whose keys are decided at runtime, and ? reads a member dynamically.
let dynamic =
    createObj
        [
            "name" ==> "Ada"
            "born" ==> 1815
        ]

let name: string = dynamic?name
let born: int = dynamic?born

printfn "%s was born in %i" name born
