module REPL.Tests.Main

open Scriptorium.Quill

open type Scriptorium.Quill.Runner

[<EntryPoint>]
let main _ =
    promise {
        let! examples = Examples.discover ()

        if List.isEmpty examples then
            failwith "The examples sidebar lists no example"

        runTests [ Examples.tests examples; Workspace.tests; Editor.tests; Imports.tests ] |> ignore
    }
    |> Promise.start

    0
