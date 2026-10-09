module Interop

open Fable.Core
open Fable.Core.JsInterop

// A binding to something the host already has. Nothing is generated for it: the name is
// used as written. Fable already binds this one as JS.JSON; what follows is what declaring
// a global it does not know looks like.
[<Global>]
let JSON: obj = jsNative

// Inline JavaScript, with $0 and $1 standing for the arguments. This is the last resort: it
// is for what the host can do and F# has no word for, like typeof, not for arithmetic.
let typeOf (value: obj) : string = emitJsExpr value "typeof $0"

printfn "%s" (typeOf "text")
printfn "%s" (typeOf 1)
printfn "%s" (typeOf JSON)

// An anonymous record is a plain JavaScript object, so it crosses over as one.
let point =
    {|
        x = 1
        y = 2
    |}

printfn "%s" (JSON?stringify(point))

// createObj builds one where the keys are decided at runtime.
let dynamic =
    createObj
        [
            "name" ==> "Ada"
            "born" ==> 1815
        ]

printfn "%s" (JSON?stringify(dynamic))

// Reading back out of an untyped value. ? is a dynamic member access, and the result is
// whatever the binding says it is.
let name: string = dynamic?name
let born: int = dynamic?born

printfn "%s was born in %i" name born

// An F# list is not an array, so what crosses over has to be converted.
let squares = [ 1..5 ] |> List.map (fun n -> n * n)

printfn "%s" (JSON?stringify(List.toArray squares))
