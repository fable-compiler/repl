module Json

open Thoth.Json.Core
open Thoth.Json.JavaScript

type Book =
    {
        Title: string
        Year: int
        Tags: string list
    }

// A decoder says how to read each field. It is a value, so it composes like any other.
let book =
    Decode.object (fun get ->
        {
            Title = get.Required.Field "title" Decode.string
            Year = get.Required.Field "year" Decode.int
            Tags =
                get.Optional.Field "tags" (Decode.list Decode.string)
                |> Option.defaultValue []
        }
    )

let encode (value: Book) =
    Encode.object
        [
            "title", Encode.string value.Title
            "year", Encode.int value.Year
            "tags", value.Tags |> List.map Encode.string |> Encode.list
        ]

let good =
    """{ "title": "Domain Modeling Made Functional", "year": 2018, "tags": ["fsharp"] }"""

match Decode.fromString book good with
| Ok value ->
    printfn "%A" value
    printfn "%s" (Encode.toString 0 (encode value))
| Error error -> printfn "could not read it: %s" error

// The point of decoding rather than casting: a wrong shape is reported, not discovered later
// as undefined. Thoth names the field and says what it found.
let bad = """{ "title": "Not yet written", "year": "soon" }"""

match Decode.fromString book bad with
| Ok value -> printfn "%A" value
| Error error -> printfn "%s" error
