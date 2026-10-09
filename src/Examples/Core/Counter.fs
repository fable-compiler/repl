module Counter

open Glutinum.Web
open type Glutinum.Web.Exports

// The browser's own DOM API, which Fable binds directly. No UI library is involved, so this
// one runs whichever library set is loaded.

let mutable count = 0

let element (tag: string) (className: string) =
    let node = document.createElement tag
    node.className <- className
    node

let value = element "p" "counter__value"

// Nothing watches `count` for you: every change has to put the new value back on the page.
let show () = value.textContent <- string count

let button (label: string) (step: int) =
    let node = element "button" "counter__button"
    node.textContent <- label

    node.addEventListener (
        "click",
        fun _ ->
            count <- count + step
            show ()
    )

    node

let actions = element "div" "counter__actions"
let counter = element "div" "counter"

show ()

actions.appendChild (button "-1" (-1)) |> ignore
actions.appendChild (button "+1" 1) |> ignore

counter.appendChild value |> ignore
counter.appendChild actions |> ignore

// The page is the HTML tab, which holds a single <div id="app">. Looking an element up gives
// an option, because the id may match nothing.
match document.getElementById "app" with
| Some app -> app.appendChild counter |> ignore
| None -> console.error "The page has no element with id 'app'."
