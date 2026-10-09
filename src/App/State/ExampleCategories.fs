namespace REPL.State

open Fable.Ripple

module ExampleCategories =

    let private slug (title: string) =
        title.ToLowerInvariant()
        |> String.collect (fun character ->
            if System.Char.IsLetterOrDigit character then
                string character
            else
                "-"
        )

    /// The category holding the example that loads first, so the panel opens on something
    /// rather than on a list of closed headers.
    let private holdsFirstExample (category: REPL.Examples.Category) =
        category.Items
        |> List.exists (fun example ->
            REPL.Examples.key category.Title example = REPL.Examples.firstKey
        )

    let private settings =
        REPL.Examples.all
        |> List.map (fun category ->
            category.Title,
            Setting.bool
                $"examples-{slug category.Title}"
                (holdsFirstExample category)
        )
        |> Map.ofList

    let private settingFor (title: string) = settings[title]

    let isOpen (title: string) : Signal<bool> = (settingFor title).Signal

    let toggle (title: string) = Setting.toggle (settingFor title)

    let private setAll value =
        settings |> Map.iter (fun _ setting -> setting.Set value)

    let expandAll () = setAll true
    let collapseAll () = setAll false
