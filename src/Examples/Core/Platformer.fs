module Platformer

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

let rect x y w h =
    {
        X = x
        Y = y
        W = w
        H = h
    }

let overlaps a b =
    a.X < b.X + b.W && b.X < a.X + a.W && a.Y < b.Y + b.H && b.Y < a.Y + a.H

type Player =
    {
        Box: Rect
        Vx: float
        Vy: float
        Grounded: bool
        FacingLeft: bool
    }

type Game =
    | Playing of Player * gems: Rect list
    | Won

let width, height = 640.0, 360.0
let gravity, runSpeed, jumpSpeed = 1500.0, 230.0, 560.0

let platforms =
    [
        rect 0.0 330.0 220.0 30.0
        rect 290.0 330.0 350.0 30.0
        rect 110.0 262.0 90.0 14.0
        rect 20.0 196.0 80.0 14.0
        rect 260.0 212.0 90.0 14.0
        rect 400.0 162.0 90.0 14.0
        rect 530.0 112.0 110.0 14.0
    ]

let door = rect 596.0 72.0 28.0 40.0

let start =
    let player =
        {
            Box = rect 30.0 290.0 22.0 26.0
            Vx = 0.0
            Vy = 0.0
            Grounded = false
            FacingLeft = false
        }

    Playing(
        player,
        [
            rect 54.0 170.0 12.0 12.0
            rect 300.0 186.0 12.0 12.0
            rect 249.0 236.0 12.0 12.0
            rect 440.0 136.0 12.0 12.0
        ]
    )

let held = System.Collections.Generic.HashSet<string>()
let isHeld keys = keys |> List.exists held.Contains

// Moving one axis at a time means a collision can only be on that axis, so it is easy to undo.
let moveX (player: Player) dt =
    let box = { player.Box with X = player.Box.X + player.Vx * dt }

    match platforms |> List.tryFind (overlaps box) with
    | Some wall when player.Vx > 0.0 ->
        { player with Box = { box with X = wall.X - box.W } }
    | Some wall -> { player with Box = { box with X = wall.X + wall.W } }
    | None ->
        { player with
            Box = { box with X = max 0.0 (min (width - box.W) box.X) }
        }

let moveY (player: Player) dt =
    let box = { player.Box with Y = player.Box.Y + player.Vy * dt }

    match platforms |> List.tryFind (overlaps box) with
    | Some floor when player.Vy > 0.0 ->
        { player with
            Box = { box with Y = floor.Y - box.H }
            Vy = 0.0
            Grounded = true
        }
    | Some ceiling ->
        { player with
            Box = { box with Y = ceiling.Y + ceiling.H }
            Vy = 0.0
        }
    | None ->
        { player with
            Box = box
            Grounded = false
        }

let update dt game =
    match game with
    | Won ->
        if isHeld [ "r" ] then
            start
        else
            Won
    | Playing(player, gems) ->
        let direction =
            (if
                 isHeld
                     [
                         "ArrowRight"
                         "d"
                     ]
             then
                 1.0
             else
                 0.0)
            - (if
                   isHeld
                       [
                           "ArrowLeft"
                           "a"
                       ]
               then
                   1.0
               else
                   0.0)

        let jumping =
            isHeld
                [
                    " "
                    "ArrowUp"
                    "w"
                ]

        let pull =
            if player.Vy < 0.0 && not jumping then
                gravity * 2.5
            else
                gravity

        let player =
            { player with
                Vx = direction * runSpeed
                Vy =
                    if jumping && player.Grounded then
                        -jumpSpeed
                    else
                        player.Vy + pull * dt
                FacingLeft =
                    if direction = 0.0 then
                        player.FacingLeft
                    else
                        direction < 0.0
            }

        let player = moveY (moveX player dt) dt
        let gems = gems |> List.filter (overlaps player.Box >> not)

        if player.Box.Y > height || isHeld [ "r" ] then
            start
        elif List.isEmpty gems && overlaps player.Box door then
            Won
        else
            Playing(player, gems)

let canvas = document.createElement HTMLElementTagNameMap.Keys.canvas
canvas.width <- width
canvas.height <- height
let context = canvas.getContext_2d().Value

let fill (colour: string) (r: Rect) =
    context.fillStyle <- !^colour
    context.fillRect (r.X, r.Y, r.W, r.H)

let text (colour: string) (size: int) (value: string) y =
    context.fillStyle <- !^colour
    context.font <- $"bold %i{size}px system-ui, sans-serif"
    context.textAlign <- CanvasTextAlign.center
    context.fillText (value, width / 2.0, y)

let draw game =
    fill "#1e1b4b" (rect 0.0 0.0 width height)

    for platform in platforms do
        fill "#0f766e" platform
        fill "#5eead4" { platform with H = 4.0 }

    match game with
    | Won ->
        text "#fde68a" 40 "You made it!" 170.0
        text "#c7d2fe" 18 "Press R to play again" 205.0
    | Playing(player, gems) ->
        fill
            (if List.isEmpty gems then
                 "#facc15"
             else
                 "#475569")
            door

        for gem in gems do
            fill "#38bdf8" gem

        let box = player.Box
        fill "#f472b6" box

        let eye =
            if player.FacingLeft then
                box.X + 3.0
            else
                box.X + box.W - 9.0

        fill "#1e1b4b" (rect eye (box.Y + 7.0) 6.0 6.0)

        text
            "#c7d2fe"
            14
            $"Gems left: %i{List.length gems}   Arrows or WASD to move, Space to jump, R to restart"
            22.0

    // Keys only reach the preview once it has focus, which a click gives it.
    if not (document.hasFocus ()) then
        fill "rgba(15, 23, 42, 0.7)" (rect 0.0 0.0 width height)
        text "#ffffff" 24 "Click here to play" 180.0

let mutable game = start
let mutable last = 0.0

let rec frame (time: float) =
    // A frame is never treated as longer than 1/30 s, so a stall does not tunnel through floors.
    let dt =
        if last = 0.0 then
            0.0
        else
            min ((time - last) / 1000.0) (1.0 / 30.0)

    last <- time
    game <- update dt game
    draw game
    requestAnimationFrame frame |> ignore

window.addEventListener (
    WindowEventMap.Keys.keydown,
    fun event ->
        held.Add event.key |> ignore

        if event.key.StartsWith "Arrow" || event.key = " " then
            event.preventDefault ()
)

window.addEventListener (
    WindowEventMap.Keys.keyup,
    fun event -> held.Remove event.key |> ignore
)

window.addEventListener (WindowEventMap.Keys.blur, fun _ -> held.Clear())

match document.getElementById "app" with
| Some app -> app.appendChild canvas |> ignore
| None -> console.error "The page has no element with id 'app'."

requestAnimationFrame frame |> ignore
