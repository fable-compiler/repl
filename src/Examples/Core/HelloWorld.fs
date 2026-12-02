module HelloWorld

printfn "Hello from F# running in your browser"

let squares = [ for n in 1..5 -> n, n * n ]

for value, square in squares do
    printfn "%i squared is %i" value square
