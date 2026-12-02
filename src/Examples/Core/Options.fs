module Options

// An option is a value that may be missing, and the compiler makes you say what happens when
// it is. There is no null to forget about.
let stock =
    [
        "apple", 3
        "banana", 0
        "cherry", 7
    ]
    |> Map.ofList

let describe name =
    match Map.tryFind name stock with
    | Some 0 -> $"%s{name}: out of stock"
    | Some count -> $"%s{name}: %i{count} left"
    | None -> $"%s{name}: not a thing we sell"

[
    "apple"
    "banana"
    "mango"
]
|> List.iter (describe >> printfn "%s")

// Option.map works on the inside, so nothing has to be unwrapped to transform it.
let doubled name =
    Map.tryFind name stock |> Option.map (fun count -> count * 2)

// Some is erased in the generated JavaScript, so %A would print Some 14 as 14. Match instead.
let show (value: int option) =
    match value with
    | Some count -> $"Some %i{count}"
    | None -> "None"

printfn "cherry doubled: %s" (show (doubled "cherry"))
printfn "mango doubled: %s" (show (doubled "mango"))
printfn "mango doubled, or 0: %i" (doubled "mango" |> Option.defaultValue 0)

// A Result says why it failed, which an option cannot. Error carries whatever you want.
let parseCount (text: string) =
    match System.Int32.TryParse text with
    | true, value when value >= 0 -> Ok value
    | true, _ -> Error $"%s{text} is negative"
    | false, _ -> Error $"%s{text} is not a number"

let report text =
    match parseCount text with
    | Ok value -> printfn "parsed %i" value
    | Error reason -> printfn "rejected: %s" reason

[
    "12"
    "-3"
    "seven"
]
|> List.iter report

// Result.bind chains steps that can fail: the first Error wins and the rest is skipped.
let add (first: string) (second: string) =
    parseCount first
    |> Result.bind (fun a -> parseCount second |> Result.map (fun b -> a + b))

let sum first second =
    match add first second with
    | Ok total -> printfn "%s + %s = %i" first second total
    | Error reason -> printfn "could not add: %s" reason

sum "2" "3"
sum "2" "three"
