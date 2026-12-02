module RippleSignals

open Fable.Ripple

// A Var is a value you set. Whatever reads it is told when it changes.
let width = Var.create 3.0
let height = Var.create 4.0

// A derived signal: it recomputes from width and height, and is never set by hand.
let area = Signal.map2 (fun w h -> w * h) width height

// autorun runs once now, then again each time a signal it read changes.
Signal.autorun (fun () -> printfn "area is %.1f" area.Value)

width.Set 10.0
height.Set 2.5
