[<AutoOpen>]
module Prelude

open Fable.Core
open Fable.Core.JsInterop
open Fable.Ripple.Dom
open Glutinum.Web
open type Glutinum.Web.Exports

[<RequireQualifiedAccess>]
module Platform =

    // navigator.platform is deprecated but still the only thing every browser agrees on.
    let isMac = navigator.platform.StartsWith "Mac"

    let inline isMod (event: ^Event) =
        if isMac then
            (^Event: (member metaKey: bool) event)
        else
            (^Event: (member ctrlKey: bool) event)

/// A file under public/, prefixed with Vite's `base`, which is /repl/ once deployed.
let served (path: string) : string =
    emitJsExpr path "import.meta.env.BASE_URL + $0"

let optionally (render: 'a -> DomItem) (value: 'a option) =
    match value with
    | Some value -> render value
    | None -> Html.none

[<RequireQualifiedAccess>]
module LZString =

    let decompressFromEncodedURIComponent: string -> string =
        import "decompressFromEncodedURIComponent" "lz-string"
