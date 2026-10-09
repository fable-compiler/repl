module Signals

open Fable.Ripple

let width = Var.create 3.0
let height = Var.create 4.0

let area = Signal.map2 (fun w h -> w * h) width height

Signal.autorun (fun () -> printfn "area is %.1f" area.Value)

width.Set 10.0
height.Set 2.5
