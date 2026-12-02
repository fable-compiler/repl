module REPL.State.Draft

open Fable.Core
open Fable.Core.JsInterop
open type Glutinum.Web.Exports

/// The previous REPL stored `{ code, html, css }` under the same key.
[<Literal>]
let private Key = "fable-repl"

type Draft =
    {
        Code: string
        Html: string option
        Css: string
        Example: string option
        Libs: string option
    }

let private text (value: obj) =
    if jsTypeof value = "string" && unbox<string> value <> "" then
        Some(unbox<string> value)
    else
        None

let read () : Draft option =
    try
        window.localStorage.getItem Key
        |> Option.bind (fun saved ->
            let data: obj = JS.JSON.parse saved

            text data?code
            |> Option.map (fun code ->
                {
                    Code = code
                    Html = text data?html
                    Css = text data?css |> Option.defaultValue ""
                    Example = text data?example
                    Libs = text data?libs
                }
            )
        )
    // Storage can be blocked, and an older entry may not be JSON.
    with _ ->
        None

let save (draft: Draft) =
    try
        window.localStorage.setItem (
            Key,
            JS.JSON.stringify (
                createObj
                    [
                        "code" ==> draft.Code
                        "html" ==> Option.toObj draft.Html
                        "css" ==> draft.Css
                        "example" ==> Option.toObj draft.Example
                        "libs" ==> Option.toObj draft.Libs
                    ]
            )
        )
    with _ ->
        ()
