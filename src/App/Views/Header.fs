module REPL.Views.Header

open Fable.Core.JsInterop
open Fable.Ripple
open Fable.Ripple.Dom
open Glutinum.Web
open type Glutinum.Web.Exports
open REPL.Components.Button
open REPL.Components.Navbar
open REPL.Components.PresetOption
open REPL.Components.TargetMenu
open REPL.Components.TargetOption
open REPL.Targets
open REPL.State
open REPL.State.Session
open REPL.I18n

module Store = REPL.State.Settings

type private Menu =
    {
        Popover: Popover
        IsOpen: Var<bool>
    }

let private targetMenu =
    {
        Popover =
            {
                Id = "target-menu"
                Anchor = "target-anchor"
                Label = Language.t.CompilationTarget
                RowClass = c.``target-option``
                ActiveClass = c.``target-option--active``
            }
        IsOpen = Var.create false
    }

let private presetMenu =
    {
        Popover =
            {
                Id = "preset-menu"
                Anchor = "preset-anchor"
                Label = Language.t.Libraries
                RowClass = c.``preset-option``
                ActiveClass = c.``preset-option--active``
            }
        IsOpen = Var.create false
    }

let private close (menu: Menu) () =
    menu.IsOpen.Set false

    document.querySelector<HTMLElement> $"#{menu.Popover.Anchor} .{c.navbar__chip}"
    |> Option.iter (fun chip -> chip.focus (FocusOptions.Create(preventScroll = true)))

let private toggle (menu: Menu) _ = menu.IsOpen.Set(not menu.IsOpen.Value)

let private popoverAnchor
    (menu: Menu)
    (chip: DomItem)
    (items: unit -> DomItem list)
    =
    Navbar.targetAnchor (
        menu.Popover.Anchor,
        [
            chip

            Html.show (
                menu.IsOpen,
                fun () -> TargetMenu.scrim (fun _ -> close menu ())
            )

            Html.show (
                menu.IsOpen,
                fun () -> TargetMenu.menu (close menu, items (), menu.Popover)
            )
        ]
    )

let private targetItems () =
    [
        TargetMenu.heading Language.t.CompilesTo

        TargetMenu.list (
            Target.all
            |> List.map (fun target ->
                let isActive =
                    Store.target.Signal
                    |> Signal.map (fun current -> current = target)

                TargetOption.option (
                    target,
                    isActive = isActive,
                    onClick =
                        fun target ->
                            Store.target.Set target
                            close targetMenu ()
                )
            )
        )

        TargetMenu.footer (
            Language.t.MoreInSettings,
            fun _ ->
                close targetMenu ()
                Layout.select SettingsPanel
        )
    ]

let private presetItems () =
    [
        TargetMenu.heading Language.t.Libraries

        Html.each (
            Compiler.presets |> Signal.map Array.ofList,
            _.Name,
            fun preset ->
                let isActive =
                    Compiler.currentPreset
                    |> Signal.map (fun current -> current = Some preset)

                PresetOption.option (
                    preset,
                    isActive,
                    fun preset ->
                        switchTo preset
                        close presetMenu ()
                )
        )
        |> List.singleton
        |> TargetMenu.list
    ]

let private isLoading = Compiler.currentStatus |> Signal.map _.IsLoading

let private version () =
    Navbar.version (
        Signal.map2
            (fun (status: CompilerStatus) version ->
                match status with
                | Starting _ -> Language.t.Loading
                | Switching(_, wanted) -> Language.t.LoadingSet wanted.Name
                | Failed _ -> Language.t.Unavailable
                | Ready _ ->
                    if version = "" then
                        ""
                    else
                        $"v%s{version}"
            )
            Compiler.currentStatus
            Compiler.fableVersion,
        isLoading = isLoading,
        hasFailed =
            (Compiler.currentStatus
             |> Signal.map (fun status ->
                 match status with
                 | Failed _ -> true
                 | _ -> false
             ))
    )

let private themeOption (theme: Theme) =
    let isActive = Theme.current |> Signal.map (fun current -> theme = current)

    Navbar.themeOption (theme.Icon, isActive, fun () -> Theme.set theme)

let private themeToggle () =
    Html.dynamic (fun () ->
        let current = Theme.current.Value

        let next =
            Theme.all
            |> List.findIndex ((=) current)
            |> fun index -> Theme.all[(index + 1) % Theme.all.Length]

        Navbar.themeToggle (
            current.Icon,
            Language.t.ThemeToggle current.Name next.Name,
            fun () -> Theme.set next
        )
    )

let view () =
    Navbar.navbar
        [
            Navbar.brand
                [
                    Navbar.wordmark "Fable"
                    Navbar.product "REPL"
                    version ()
                ]

            Navbar.start
                [
                    Button.onBrandPrimary (
                        Store.target.Signal
                        |> Signal.map (fun target ->
                            if target.RunsInBrowser then
                                Language.t.Run
                            else
                                Language.t.Compile
                        ),
                        run,
                        isBusy = Compiler.isBusy,
                        shortcut = Shortcut.modEnter,
                        icon = Icons.play ()
                    )

                    Html.dynamic (fun () -> Button.onBrand (shareLabel.Value, share))

                    Button.onBrand (Language.t.Reset, reset)
                ]

            Navbar.tail
                [
                    popoverAnchor
                        presetMenu
                        (Navbar.chip (
                            Language.t.Libraries,
                            Compiler.currentPreset
                            |> Signal.map (
                                Option.map _.Name
                                >> Option.defaultValue Language.t.NoLibrarySet
                            ),
                            presetMenu.Popover.Id,
                            isLoading = isLoading,
                            isOpen = presetMenu.IsOpen,
                            onClick = toggle presetMenu
                        ))
                        presetItems

                    popoverAnchor
                        targetMenu
                        (Navbar.chip (
                            Language.t.CompilesTo,
                            Store.target.Signal |> Signal.map _.Name,
                            targetMenu.Popover.Id,
                            isRunnable =
                                (Store.target.Signal |> Signal.map _.RunsInBrowser),
                            isOpen = targetMenu.IsOpen,
                            onClick = toggle targetMenu
                        ))
                        targetItems

                    Navbar.link (
                        Language.t.ReportAnIssue,
                        "https://github.com/fable-compiler/repl/issues",
                        Icons.issue ()
                    )

                    Button.iconOnBrand (
                        Icons.keyboard (),
                        (fun _ -> REPL.Keyboard.openShortcuts ()),
                        Language.t.KeyboardShortcuts
                    )

                    Navbar.theme [ yield! Theme.all |> List.map themeOption ]

                    themeToggle ()
                ]
        ]
