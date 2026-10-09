module REPL.Components.Button

open Fable.Core.JsInterop
open Fable.Ripple
open Fable.Ripple.Dom

/// One keycap of a shortcut. The named ones are drawn, because their glyphs render badly in
/// the text fonts and are unreadable at the size a keycap is set in.
type Key =
    | Mod
    | Shift
    | Enter
    | Tab
    | Named of string

type Shortcut =

    /// Mac draws its modifiers; everywhere else they have a name and no glyph. The flag
    /// says which, because only spelled-out keycaps need joining to what follows them.
    static member private keycap(key: Key) =
        match key with
        | Mod ->
            if Platform.isMac then
                Icons.command (), true
            else
                Html.text "Ctrl", false
        | Shift ->
            if Platform.isMac then
                Icons.shift (), true
            else
                Html.text "Shift", false
        | Enter -> Icons.enter (), true
        | Tab -> Icons.tab (), true
        | Named name -> Html.text name, false

    static member keys(keys: Key list) =
        let keycaps = keys |> List.map Shortcut.keycap

        keycaps
        |> List.mapi (fun index (keycap, _) ->
            match List.tryItem (index - 1) keycaps with
            | Some(_, false) ->
                [
                    Html.text "+"
                    keycap
                ]
            | _ -> [ keycap ]
        )
        |> List.concat

    static member modEnter =
        Shortcut.keys
            [
                Mod
                Enter
            ]

type Button =

    static member button(text: string, onClick, ?extraClasses: string list) =
        let extraClasses = defaultArg extraClasses []

        Html.button
            [
                attr.classes
                    [
                        c.button
                        yield! extraClasses
                    ]

                on.click onClick

                Html.text text
            ]

    static member secondary(text: string, onClick) =
        Button.button (
            text,
            onClick,
            extraClasses = [ c.``button--secondary`` ]
        )

    static member primary(text: string, onClick) =
        Button.button (text, onClick, extraClasses = [ c.``button--primary`` ])

    static member onBrand(text: string, onClick) =
        Html.button
            [
                attr.classes
                    [
                        c.button
                        c.``button--on-brand``
                    ]

                on.click onClick

                Html.text text
            ]

    static member onBrandPrimary
        (
            text: Signal<string>,
            onClick,
            ?shortcut: DomItem list,
            ?icon: DomItem,
            ?isBusy: Signal<bool>
        )
        =
        let isBusy = defaultArg isBusy (Signal.constant false)

        Html.button
            [
                attr.classes
                    [
                        c.button
                        c.``button--on-brand-primary``
                    ]

                attr.toggleClass (c.``button--busy``, isBusy)
                attr.disabled isBusy

                on.click onClick

                Html.span [ attr.className c.button__spinner ]

                icon |> Option.defaultValue Html.none

                Html.text text

                shortcut
                |> optionally (fun shortcut ->
                    Html.kbd
                        [
                            attr.className c.button__shortcut
                            Html.fragment shortcut
                        ]
                )
            ]

    static member icon
        (icon: DomItem, onClick, label: string, ?extraClasses: string list)
        =
        let extraClasses = defaultArg extraClasses []

        Html.button
            [
                attr.classes
                    [
                        c.button
                        c.``button--icon``
                        yield! extraClasses
                    ]

                attr.title label
                attr.aria ("label", label)

                on.click onClick

                icon
            ]

    static member iconOnBrand(icon: DomItem, onClick, label: string) =
        Button.icon (
            icon,
            onClick,
            label,
            extraClasses = [ c.``button--on-brand`` ]
        )

    static member ghost(text: string, onClick) =
        Button.button (text, onClick, extraClasses = [ c.``button--ghost`` ])
