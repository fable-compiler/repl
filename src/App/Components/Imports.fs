module REPL.Components.Imports

open Fable.Core.JsInterop
open Fable.Ripple
open Fable.Ripple.Dom
open REPL.Components.Panel
open REPL.State
open REPL.I18n

type Imports =

    static member view(children: DomItem list) =
        Html.div
            [
                attr.className c.imports__view
                Html.fragment children
            ]

    static member tab
        (
            file: ImportedFile,
            isActive: Signal<bool>,
            isAmbiguous: Signal<bool>,
            onClick: unit -> unit,
            onClose: unit -> unit
        )
        =
        Html.div
            [
                attr.className c.imports__tab
                attr.title $"%s{file.Package} / %s{file.Path}"

                attr.onMount (fun el ->
                    Signal.autorun (fun () ->
                        if isActive.Value then
                            el?scrollIntoView
                                {|
                                    block = "nearest"
                                    ``inline`` = "nearest"
                                |}
                            |> ignore
                    )
                )

                Panel.tab (
                    [
                        Html.text file.FileName
                        Html.show (
                            isAmbiguous,
                            fun () ->
                                Html.span
                                    [
                                        attr.className c.``imports__tab-package``
                                        Html.text (file.Package.Split(' ')[0])
                                    ]
                        )
                    ],
                    isActive = isActive,
                    onClick = fun _ -> onClick ()
                )

                Html.button
                    [
                        attr.className c.imports__close
                        attr.aria ("label", Language.t.CloseFile file.FileName)
                        on.click (fun _ -> onClose ())
                        Icons.cross ()
                    ]
            ]

    static member button
        (count: Signal<int>, menuId: string, isOpen: Signal<bool>, onClick)
        =
        Html.button
            [
                attr.className c.imports__button
                attr.aria ("haspopup", "menu")
                attr.aria ("controls", menuId)
                attr.aria ("expanded", isOpen)
                on.click onClick

                Html.text Language.t.Imports

                Html.span
                    [
                        attr.className c.imports__count
                        Html.text (count |> Signal.map string)
                    ]

                Icons.chevronDown ()
            ]

    static member group(package: string, items: DomItem list) =
        Html.div
            [
                attr.className c.imports__group

                Html.div
                    [
                        attr.className c.imports__package
                        Html.text package
                    ]

                Html.fragment items
            ]

    static member item(file: ImportedFile, isActive: bool, onClick: unit -> unit) =
        Html.button
            [
                attr.classes
                    [
                        c.imports__item
                        if isActive then
                            c.``imports__item--active``
                    ]
                attr.role "menuitem"
                on.click (fun _ -> onClick ())

                Html.span
                    [
                        attr.className c.imports__file
                        Html.text file.Path
                    ]

                Html.span
                    [
                        attr.className c.imports__names
                        Html.text (String.concat ", " file.Names)
                    ]
            ]

    static member path(file: ImportedFile, onReveal: string -> unit) =
        Html.div
            [
                attr.className c.imports__path

                Html.span
                    [
                        Html.text $"%s{file.Package} / "

                        Html.span
                            [
                                attr.className c.imports__file
                                Html.text file.Path
                            ]
                    ]

                if not file.Names.IsEmpty then
                    Html.div
                        [
                            attr.className c.imports__used

                            Html.text Language.t.UsedByYourCode

                            for name in file.Names do
                                Html.button
                                    [
                                        attr.className c.imports__name
                                        on.click (fun _ -> onReveal name)
                                        Html.text name
                                    ]
                        ]
            ]

    static member message(text: string) =
        Html.div
            [
                attr.className c.imports__message
                attr.role "status"
                Html.text text
            ]
