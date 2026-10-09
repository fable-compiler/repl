module Promises

open Fable.Core

// The promise builder runs each do! and let! in turn, the way async does.
let slow (label: string) (ms: int) =
    promise {
        do! Promise.sleep ms
        printfn "%s finished after %ims" label ms
        return label
    }

// Started together, awaited once. The whole thing takes as long as the slowest.
promise {
    printfn "starting"

    // The results come back in the order they were asked for, not the order they finished.
    let! results =
        Promise.all
            [
                slow "first" 300
                slow "second" 100
                slow "third" 200
            ]

    printfn "all done: %s" (String.concat ", " results)

    // A rejected promise surfaces as an exception, so try/with catches it.
    try
        do! Promise.reject (exn "this one fails")
    with error ->
        printfn "caught: %s" error.Message
}
|> Promise.start
