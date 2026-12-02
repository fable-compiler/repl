namespace REPL.State

open Fable.Ripple
open REPL.I18n

open type Glutinum.Web.Exports

type Theme =
    | System
    | Light
    | Dark

    member this.Icon =
        match this with
        | System -> Icons.computer ()
        | Light -> Icons.sun ()
        | Dark -> Icons.moon ()

    member this.Id =
        match this with
        | System -> "system"
        | Light -> "light"
        | Dark -> "dark"

    member this.Name =
        match this with
        | System -> Language.t.ThemeSystem
        | Light -> Language.t.ThemeLight
        | Dark -> Language.t.ThemeDark

module Theme =

    let all =
        [
            System
            Light
            Dark
        ]

    let ofId id =
        match id with
        | "light" -> Some Light
        | "dark" -> Some Dark
        | "system" -> Some System
        | _ -> None

    let private prefersDark = window.matchMedia "(prefers-color-scheme: dark)"

    let private systemIsDark = Var.create prefersDark.matches

    let private setting = Setting("theme", System, _.Id, ofId)

    let current = setting.Signal

    /// The theme in force, with System already resolved against the media query.
    let isDark: Signal<bool> =
        Signal.map2
            (fun theme systemIsDark ->
                match theme with
                | System -> systemIsDark
                | Light -> false
                | Dark -> true
            )
            current
            systemIsDark

    let set (theme: Theme) = setting.Set theme

    let private apply () =
        document.documentElement.setAttribute (
            "data-theme",
            if isDark.Value then
                "dark"
            else
                "light"
        )

    let start () =
        Signal.autorun apply

        prefersDark.addEventListener (
            "change",
            fun _ -> systemIsDark.Set prefersDark.matches
        )
