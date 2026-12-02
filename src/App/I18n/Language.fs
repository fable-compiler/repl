module REPL.I18n.Language

open Glutinum.Web
open type Glutinum.Web.Exports
open REPL.State

type Language =
    | English
    | French
    | Ukrainian
    | Russian
    | Kazakh

    member this.Code =
        match this with
        | English -> "en"
        | French -> "fr"
        | Ukrainian -> "uk"
        | Russian -> "ru"
        | Kazakh -> "kk"

    member this.NativeName =
        match this with
        | English -> "English"
        | French -> "Français"
        | Ukrainian -> "Українська"
        | Russian -> "Русский"
        | Kazakh -> "Қазақша"

    member this.Strings: Strings =
        match this with
        | English -> REPL.I18n.English.strings
        | French -> REPL.I18n.French.strings
        | Ukrainian -> REPL.I18n.Ukrainian.strings
        | Russian -> REPL.I18n.Russian.strings
        | Kazakh -> REPL.I18n.Kazakh.strings

let all =
    [
        English
        French
        Ukrainian
        Russian
        Kazakh
    ]

/// The previous REPL wrote "kz" for Kazakh, and some browsers report it too.
let private ofCode (code: string) =
    let code =
        match code.ToLowerInvariant() with
        | "kz" -> "kk"
        | code -> code

    all |> List.tryFind (fun language -> language.Code = code)

let private ofTag (tag: string) =
    if tag.Length >= 2 then
        ofCode (tag.Substring(0, 2))
    else
        None

/// The previous REPL stored its choice under this key.
let private legacyKey = "fable_repl_language"

let private detected =
    window.localStorage.getItem legacyKey
    |> Option.bind ofCode
    |> Option.orElse (navigator.languages |> Seq.tryPick ofTag)
    |> Option.defaultValue English

let private setting = Setting("language", detected, _.Code, ofCode)

let current = setting.Value

let t = current.Strings

let change (language: Language) =
    if language <> current then
        setting.Set language
        window.location.reload ()
