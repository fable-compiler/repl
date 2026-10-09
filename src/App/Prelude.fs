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

let optionally (render: 'a -> DomItem) (value: 'a option) =
    match value with
    | Some value -> render value
    | None -> Html.none

let plural (count: int) (noun: string) =
    if count = 1 then
        $"%i{count} %s{noun}"
    else
        $"%i{count} %s{noun}s"

[<RequireQualifiedAccess>]
module LZString =

    let compressToEncodedURIComponent: string -> string =
        import "compressToEncodedURIComponent" "lz-string"

    let decompressFromEncodedURIComponent: string -> string =
        import "decompressFromEncodedURIComponent" "lz-string"
