module Collections

let words =
    [
        "fable"
        "ripple"
        "compiler"
        "browser"
        "repl"
    ]

words
|> List.filter (fun word -> String.length word > 4)
|> List.sortBy String.length
|> List.iter (printfn "%s")

let total = [ 1..10 ] |> List.sumBy (fun n -> n * n)

printfn "sum of squares: %i" total

// Array and Seq carry the same functions. A seq is lazy, so nothing runs until it is asked
// for an element, which is why the filter here only happens inside the iter.
let lengths = words |> List.map String.length |> List.toArray

printfn "longest: %i" (Array.max lengths)

seq { 1..10 } |> Seq.filter (fun n -> n % 3 = 0) |> Seq.iter (printfn "%i")

let grouped =
    words
    |> List.groupBy (fun word -> word[0])
    |> List.map (fun (letter, items) -> letter, List.length items)

printfn "%A" grouped
