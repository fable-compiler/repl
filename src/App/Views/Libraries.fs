module REPL.Views.Libraries

open Fable.Ripple
open Fable.Ripple.Dom
open REPL.Components.PresetOption
open REPL.Presets
open REPL.I18n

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
                        attr.aria ("label", Language.t.PackageOnNuget name version)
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
                        Html.text Language.t.LibrariesIntro
                    ]

                Libraries.heading Language.t.LibrarySets

                Html.div
                    [
                        attr.className c.libraries__sets
                        attr.role "group"
                        attr.aria ("label", Language.t.LibrarySets)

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

                Libraries.heading Language.t.Packages

                Html.div
                    [
                        attr.className c.libraries__packages

                        Html.show (
                            packages |> Signal.map Array.isEmpty,
                            fun () ->
                                Html.p
                                    [
                                        attr.className c.libraries__empty
                                        Html.text Language.t.WaitingForCompiler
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
