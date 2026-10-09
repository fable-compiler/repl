module Options

// An option is a value that may be missing, and the compiler makes you say what happens when
// it is. There is no null to forget about.
let stock =
    [
        "fable", 3
        "ripple", 0
        "feliz", 7
    ]
    |> Map.ofList

let describe name =
    match Map.tryFind name stock with
    | Some 0 -> $"%s{name}: out of stock"
    | Some count -> $"%s{name}: %i{count} left"
    | None -> $"%s{name}: not a thing we sell"

[
    "fable"
    "ripple"
    "sutil"
]
|> List.iter (describe >> printfn "%s")

// Option.map works on the inside, so nothing has to be unwrapped to transform it.
let doubled = Map.tryFind "feliz" stock |> Option.map (fun count -> count * 2)

printfn "%A" doubled
printfn "%i" (doubled |> Option.defaultValue 0)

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

// Results chain: the first Error wins and the rest is skipped.
let total =
    [
        "1"
        "2"
        "3"
    ]
    |> List.map parseCount
    |> List.fold
        (fun running next ->
            match running, next with
            | Ok sum, Ok value -> Ok(sum + value)
            | Error reason, _ -> Error reason
            | _, Error reason -> Error reason
        )
        (Ok 0)

printfn "%A" total
