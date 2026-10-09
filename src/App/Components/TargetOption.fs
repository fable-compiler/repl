module REPL.Components.TargetOption

open Fable.Ripple
open Fable.Ripple.Dom
open REPL.Targets

type TargetOption =

    static member list(options: DomItem list) =
        Html.div
            [
                attr.className c.``target-list``

                Html.fragment options
            ]

    static member option(target: Target, ?isActive: Signal<bool>, ?onClick) =
        let isActive = defaultArg isActive (Signal.constant false)

        Html.button
            [
                attr.className c.``target-option``
                attr.toggleClass (c.``target-option--active``, isActive)
                attr.role "menuitemradio"

                attr.custom (
                    "aria-checked",
                    isActive
                    |> Signal.map (fun isActive ->
                        if isActive then
                            "true"
                        else
                            "false"
                    )
                )

                onClick
                |> optionally (fun onClick ->
                    on.click (fun _ -> onClick target)
                )

                Html.span
                    [
                        attr.className c.``target-option__short``
                        Html.text target.Short
                    ]

                Html.span
                    [
                        attr.className c.``target-option__text``

                        Html.span
                            [
                                attr.className c.``target-option__name``
                                Html.text target.Name
                            ]

                        Html.span
                            [
                                attr.className c.``target-option__note``
                                Html.text target.Note
                            ]
                    ]

                if target.RunsInBrowser then
                    Html.span [ attr.className c.``target-option__runs-dot`` ]
                else
                    Html.none
            ]
