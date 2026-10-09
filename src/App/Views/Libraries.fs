module REPL.Views.Libraries

open Fable.Ripple
open Fable.Ripple.Dom
open REPL.Components.PresetOption
open REPL.Presets

type Libraries =

    static member private package(name: string, version: string) =
        Html.div
            [
                attr.className c.libraries__package

                Html.span
                    [
                        attr.className c.libraries__id
                        Html.text name
                    ]

                Html.a
                    [
                        attr.className c.libraries__version
                        attr.href
                            $"https://www.nuget.org/packages/%s{name}/%s{version}"
                        attr.target "_blank"
                        attr.rel "noreferrer"
                        attr.custom (
                            "aria-label",
                            $"%s{name} %s{version} on nuget.org, opens in a new tab"
                        )
                        Html.text version
                    ]
            ]

    static member private heading(text: string) =
        Html.h2
            [
                attr.className c.libraries__heading
                Html.text text
            ]

    static member view
        (
            presets: Signal<Preset list>,
            current: Signal<Preset option>,
            packages: Signal<(string * string)[]>,
            onPick: Preset -> unit
        )
        =
        Html.div
            [
                attr.className c.libraries

                Html.p
                    [
                        attr.className c.libraries__intro
                        Html.text
                            "One set is loaded at a time. Switching takes a few seconds, keeps your code, and checks it again."
                    ]

                Libraries.heading "Library sets"

                Html.div
                    [
                        attr.className c.libraries__sets
                        attr.role "group"
                        attr.custom ("aria-label", "Library sets")

                        Html.each (
                            presets |> Signal.map Array.ofList,
                            _.Name,
                            fun preset ->
                                PresetOption.pressable (
                                    preset,
                                    current
                                    |> Signal.map (fun value ->
                                        value = Some preset
                                    ),
                                    onPick
                                )
                        )
                    ]

                Libraries.heading "Packages"

                Html.div
                    [
                        attr.className c.libraries__packages

                        Html.show (
                            packages |> Signal.map Array.isEmpty,
                            fun () ->
                                Html.p
                                    [
                                        attr.className c.libraries__empty
                                        Html.text "Waiting for the compiler."
                                    ]
                        )

                        Html.each (
                            packages,
                            fst,
                            fun (name, version) ->
                                Libraries.package (name, version)
                        )
                    ]
            ]
