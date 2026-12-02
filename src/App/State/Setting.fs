namespace REPL.State

open Fable.Ripple

open type Glutinum.Web.Exports

type Setting<'T>
    (key: string, initial: 'T, encode: 'T -> string, decode: string -> 'T option)
    =
    let key = $"fable-repl-{key}"

    let current =

        window.localStorage.getItem key
        |> Option.bind decode
        |> Option.defaultValue initial
        |> Var.create

    do
        Signal.autorun (fun () ->
            window.localStorage.setItem (key, encode current.Value)
        )

    member _.Signal: Signal<'T> = current
    member _.Value = current.Peek()
    member _.Set(value: 'T) = current.Set value
    member _.Reset() = current.Set initial

module Setting =

    let private encodeBool value =
        if value then
            "true"
        else
            "false"

    let private decodeBool text =
        match text with
        | "true" -> Some true
        | "false" -> Some false
        | _ -> None

    let bool (key: string) (initial: bool) =
        Setting(key, initial, encodeBool, decodeBool)

    let toggle (setting: Setting<bool>) = setting.Set(not setting.Value)

    let int (key: string) (initial: int) =
        Setting(
            key,
            initial,
            string,
            fun text ->
                match System.Int32.TryParse text with
                | true, value -> Some value
                | _ -> None
        )

    let float (key: string) (initial: float) =
        Setting(
            key,
            initial,
            string,
            fun text ->
                match System.Double.TryParse text with
                | true, value -> Some value
                | _ -> None
        )
