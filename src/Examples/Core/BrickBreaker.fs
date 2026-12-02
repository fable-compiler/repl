module BrickBreaker

open Fable.Core.JsInterop
open Glutinum.Web
open type Glutinum.Web.Exports

type Rect =
    {
        X: float
        Y: float
        W: float
        H: float
    }

let overlaps a b =
    a.X < b.X + b.W && b.X < a.X + a.W && a.Y < b.Y + b.H && b.Y < a.Y + a.H

type Brick =
    {
        Box: Rect
        Colour: string
        Points: int
    }

type Ball =
    {
        X: float
        Y: float
        Vx: float
        Vy: float
    }

type Phase =
    | Serving
    | Playing
    | Over of won: bool

type State =
    {
        Paddle: float
        Ball: Ball
        Bricks: Brick list
        Lives: int
        Score: int
        Phase: Phase
    }

let width, height = 480.0, 360.0
let paddleW, paddleY, radius = 72.0, 330.0, 6.0

let rows =
    [
        "#f87171", 50
        "#fb923c", 40
        "#facc15", 30
        "#4ade80", 20
        "#60a5fa", 10
    ]

let newGame () =
    {
        Paddle = (width - paddleW) / 2.0
        Ball =
            {
                X = 0.0
                Y = 0.0
                Vx = 0.0
                Vy = 0.0
            }
        Bricks =
            [
                for row, (colour, points) in List.indexed rows do
                    for column in 0..7 do
                        let box =
                            {
                                X = 8.0 + float column * 58.5
                                Y = 40.0 + float row * 22.0
                                W = 52.0
                                H = 16.0
                            }

                        {
                            Box = box
                            Colour = colour
                            Points = points
                        }
            ]
        Lives = 3
        Score = 0
        Phase = Serving
    }

let held = System.Collections.Generic.HashSet<string>()
let mutable pointer: float option = None
let mutable launch = false

let ballBox (ball: Ball) =
    {
        X = ball.X - radius
        Y = ball.Y - radius
        W = radius * 2.0
        H = radius * 2.0
    }

let movePaddle dt state =
    let keys =
        (if held.Contains "ArrowRight" then
             1.0
         else
             0.0)
        - (if held.Contains "ArrowLeft" then
               1.0
           else
               0.0)

    let wanted =
        pointer
        |> Option.map (fun x -> x - paddleW / 2.0)
        |> Option.defaultValue (state.Paddle + keys * 420.0 * dt)

    pointer <- None
    { state with Paddle = max 0.0 (min (width - paddleW) wanted) }

let moveBall dt state =
    let ball = state.Ball

    let next =
        { ball with
            X = ball.X + ball.Vx * dt
            Y = ball.Y + ball.Vy * dt
        }

    let paddle =
        {
            X = state.Paddle
            Y = paddleY
            W = paddleW
            H = 10.0
        }

    let next =
        if next.X < radius || next.X > width - radius then
            { next with
                X = ball.X
                Vx = -next.Vx
            }
        elif next.Y < radius then
            { next with
                Y = ball.Y
                Vy = -next.Vy
            }
        elif next.Vy > 0.0 && overlaps (ballBox next) paddle then
            let offset =
                (next.X - (state.Paddle + paddleW / 2.0)) / (paddleW / 2.0)

            { next with
                Vx = offset * 300.0
                Vy = -(abs next.Vy) * 1.02
            }
        else
            next

    match
        state.Bricks
        |> List.tryFind (fun brick -> overlaps (ballBox next) brick.Box)
    with
    | None -> { state with Ball = next }
    | Some hit ->
        // A ball that was already level with the brick hit its side, not its top or bottom.
        let fromSide =
            ball.Y + radius > hit.Box.Y
            && ball.Y - radius < hit.Box.Y + hit.Box.H

        let bounced =
            if fromSide then
                { next with
                    X = ball.X
                    Vx = -next.Vx
                }
            else
                { next with
                    Y = ball.Y
                    Vy = -next.Vy
                }

        { state with
            Ball = bounced
            Bricks = List.except [ hit ] state.Bricks
            Score = state.Score + hit.Points
        }

let update dt state =
    let state = movePaddle dt state
    let fire = launch
    launch <- false

    match state.Phase with
    | Over _ ->
        if fire then
            newGame ()
        else
            state
    | Serving ->
        let ball =
            {
                X = state.Paddle + paddleW / 2.0
                Y = paddleY - radius - 1.0
                Vx = 0.0
                Vy = 0.0
            }

        if fire then
            { state with
                Ball =
                    { ball with
                        Vx = 120.0
                        Vy = -280.0
                    }
                Phase = Playing
            }
        else
            { state with Ball = ball }
    | Playing ->
        let state = moveBall dt state

        if List.isEmpty state.Bricks then
            { state with Phase = Over true }
        elif state.Ball.Y > height + radius then
            if state.Lives = 1 then
                { state with
                    Lives = 0
                    Phase = Over false
                }
            else
                { state with
                    Lives = state.Lives - 1
                    Phase = Serving
                }
        else
            state

let canvas = document.createElement HTMLElementTagNameMap.Keys.canvas
canvas.width <- width
canvas.height <- height
let context = canvas.getContext_2d().Value

let fill (colour: string) (r: Rect) =
    context.fillStyle <- !^colour
    context.fillRect (r.X, r.Y, r.W, r.H)

let text (colour: string) (size: int) (value: string) x y =
    context.fillStyle <- !^colour
    context.font <- $"bold %i{size}px system-ui, sans-serif"
    context.textAlign <- CanvasTextAlign.center
    context.fillText (value, x, y)

let draw state =
    fill
        "#0c0a09"
        {
            X = 0.0
            Y = 0.0
            W = width
            H = height
        }

    text "#a8a29e" 14 $"Score %i{state.Score}" 60.0 22.0
    text "#a8a29e" 14 $"Lives %i{state.Lives}" (width - 60.0) 22.0

    for brick in state.Bricks do
        fill brick.Colour brick.Box

    fill
        "#e7e5e4"
        {
            X = state.Paddle
            Y = paddleY
            W = paddleW
            H = 10.0
        }

    context.fillStyle <- !^"#ffffff"
    context.beginPath ()
    context.arc (state.Ball.X, state.Ball.Y, radius, 0.0, 2.0 * System.Math.PI)
    context.fill ()

    match state.Phase with
    | Serving ->
        text
            "#e7e5e4"
            16
            "Space or click to launch, mouse or arrows to move"
            (width / 2.0)
            250.0
    | Over won ->
        text
            "#fde68a"
            32
            (if won then
                 "Cleared!"
             else
                 "Game over")
            (width / 2.0)
            220.0

        text "#e7e5e4" 16 "Space or click to play again" (width / 2.0) 250.0
    | Playing -> ()

    // Keys only reach the preview once it has focus, which a click gives it.
    if not (document.hasFocus ()) then
        fill
            "rgba(12, 10, 9, 0.7)"
            {
                X = 0.0
                Y = 0.0
                W = width
                H = height
            }

        text "#ffffff" 22 "Click here to play" (width / 2.0) (height / 2.0)

let mutable state = newGame ()
let mutable last = 0.0

let rec frame (time: float) =
    let dt =
        if last = 0.0 then
            0.0
        else
            min ((time - last) / 1000.0) (1.0 / 30.0)

    last <- time
    state <- update dt state
    draw state
    requestAnimationFrame frame |> ignore

window.addEventListener (
    WindowEventMap.Keys.keydown,
    fun event ->
        held.Add event.key |> ignore

        if event.key = " " then
            launch <- true

        if event.key.StartsWith "Arrow" || event.key = " " then
            event.preventDefault ()
)

window.addEventListener (
    WindowEventMap.Keys.keyup,
    fun event -> held.Remove event.key |> ignore
)

// offsetX is in CSS pixels, and the canvas may be drawn smaller than its own size.
canvas.addEventListener (
    "pointermove",
    fun (event: Event) ->
        let mouse = event :?> MouseEvent
        pointer <- Some(mouse.offsetX * width / canvas.clientWidth)
)

canvas.addEventListener ("click", fun _ -> launch <- true)

match document.getElementById "app" with
| Some app -> app.appendChild canvas |> ignore
| None -> console.error "The page has no element with id 'app'."

requestAnimationFrame frame |> ignore
