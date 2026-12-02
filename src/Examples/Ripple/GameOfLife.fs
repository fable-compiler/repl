module GameOfLife

open Fable.Core.JsInterop
open Fable.Ripple
open Fable.Ripple.Dom
open Glutinum.Web
open type Glutinum.Web.Exports

let columns = 48
let rows = 32
let size = 12.0

let mutable cells: bool array = Array.zeroCreate (columns * rows)

let running = Var.create false
let generation = Var.create 0
let alive = Var.create 0

let count () =
    alive.Set(cells |> Array.filter id |> Array.length)

let index x y =
    // The edges wrap around, so a glider leaving on the right comes back on the left.
    ((y + rows) % rows) * columns + ((x + columns) % columns)

let neighbours x y =
    let mutable total = 0

    for dy in -1 .. 1 do
        for dx in -1 .. 1 do
            if (dx, dy) <> (0, 0) && cells[index (x + dx) (y + dy)] then
                total <- total + 1

    total

let step () =
    cells <-
        Array.init
            (columns * rows)
            (fun i ->
                let x, y = i % columns, i / columns

                match cells[i], neighbours x y with
                | true, (2 | 3) -> true
                | false, 3 -> true
                | _ -> false
            )

    Signal.batch (fun () ->
        generation.Set(generation.Value + 1)
        count ()
    )

let reset (fill: int -> bool) =
    cells <- Array.init (columns * rows) fill

    Signal.batch (fun () ->
        generation.Set 0
        count ()
    )

let place (pattern: (int * int) list) (left: int) (top: int) =
    for x, y in pattern do
        cells[index (left + x) (top + y)] <- true

let glider =
    [
        1, 0
        2, 1
        0, 2
        1, 2
        2, 2
    ]

let pentomino =
    [
        1, 0
        2, 0
        0, 1
        1, 1
        1, 2
    ]

let canvas = document.createElement HTMLElementTagNameMap.Keys.canvas
canvas.width <- float columns * size
canvas.height <- float rows * size
canvas.className <- "life__board"

let context = canvas.getContext_2d().Value

let draw () =
    context.fillStyle <- !^"#0f172a"
    context.fillRect (0.0, 0.0, canvas.width, canvas.height)
    context.fillStyle <- !^"#34d399"

    cells
    |> Array.iteri (fun i isAlive ->
        if isAlive then
            let x, y = i % columns, i / columns

            context.fillRect (
                float x * size + 1.0,
                float y * size + 1.0,
                size - 2.0,
                size - 2.0
            )
    )

canvas.addEventListener (
    "click",
    fun (event: Event) ->
        let mouse = event :?> MouseEvent
        // offsetX is in CSS pixels, and the canvas may be drawn smaller than its own size.
        let scale = canvas.width / canvas.clientWidth

        let i =
            index
                (int (mouse.offsetX * scale / size))
                (int (mouse.offsetY * scale / size))

        cells[i] <- not cells[i]
        count ()
)

// requestAnimationFrame calls back once per screen refresh, with a timestamp in ms.
let mutable last = 0.0

let rec frame (time: float) =
    if running.Peek() && time - last > 100.0 then
        last <- time
        step ()

    draw ()
    requestAnimationFrame frame |> ignore

let random = System.Random()

let button
    (label: Signal<string>)
    (onClick: unit -> unit)
    (disabled: Signal<bool>)
    =
    Html.button
        [
            attr.className "life__button"
            attr.disabled disabled
            on.click (fun _ -> onClick ())
            Html.text label
        ]

let never = Signal.constant false

let view () =
    Html.div
        [
            attr.className "life"

            Html.div
                [
                    attr.className "life__controls"

                    button
                        (running
                         |> Signal.map (fun isRunning ->
                             if isRunning then
                                 "Pause"
                             else
                                 "Play"
                         ))
                        (fun () -> running.Set(not running.Value))
                        never

                    // Stepping by hand while the loop also steps would skip generations.
                    button (Signal.constant "Step") step running
                    button
                        (Signal.constant "Random")
                        (fun () -> reset (fun _ -> random.NextDouble() < 0.25))
                        never
                    button
                        (Signal.constant "Clear")
                        (fun () -> reset (fun _ -> false))
                        never
                ]

            Html.node canvas

            Html.p
                [
                    attr.className "life__status"
                    Html.text (
                        Signal.map2
                            (fun generation alive ->
                                $"Generation %i{generation} - %i{alive} alive"
                            )
                            generation
                            alive
                    )
                ]
        ]

place glider 2 2
place glider 12 4
place pentomino 30 14
count ()

Html.mount "app" view |> ignore

requestAnimationFrame frame |> ignore
