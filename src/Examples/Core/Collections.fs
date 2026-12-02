module Collections

let words =
    [
        "fig"
        "banana"
        "apple"
        "kiwi"
        "blueberry"
        "cherry"
    ]

words
|> List.filter (fun word -> String.length word > 4)
|> List.sortBy String.length
|> List.iter (printfn "%s")

let total = [ 1..10 ] |> List.sumBy (fun n -> n * n)

printfn "sum of squares: %i" total

// Array and Seq carry the same functions as List.
let lengths = words |> List.map String.length |> List.toArray

printfn "longest: %i" (Array.max lengths)

// A seq is lazy: nothing is filtered until Seq.iter asks for the elements.
seq { 1..10 } |> Seq.filter (fun n -> n % 3 = 0) |> Seq.iter (printfn "%i")

let grouped =
    words
    |> List.groupBy (fun word -> word[0])
    |> List.map (fun (letter, items) -> letter, List.length items)

for letter, count in grouped do
    printfn "%c: %i" letter count
