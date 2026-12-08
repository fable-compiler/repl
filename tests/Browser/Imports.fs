module REPL.Tests.Imports

open Glutinum.Playwright
open Scriptorium.Quill
open Scriptorium.Nib.Browser
open REPL.Tests.Repl

open type Scriptorium.Quill.Test
open type Scriptorium.Nib.Browser.BrowserTest
open type Scriptorium.Nib.Browser.UserEvents

let private slow = timeout 120_000

let private tab (page: Page) (name: string) =
    page.locator $".console .panel__tab:has-text('%s{name}')"

let private link (page: Page) (text: string) =
    page.locator(".console .cm-import-link").filterText text

let private activeLine (page: Page) =
    page.locator ".console .cm-line.cm-activeLine"

let private showGenerated (page: Page) =
    promise {
        do! start page
        do! click (tab page "Generated")
    }

let private openExample (page: Page) (category: string) (name: string) =
    promise {
        let toggle = page.locator $".examples__toggle:has-text('%s{category}')"
        do! click toggle
        do! markPreviewStale page
        do! click (page.locator $".examples__item:has(.examples__item-name:text-is('%s{name}'))")
    }

let tests =
    testList (
        "Imports",
        [
            testPage (
                "clicking an import path opens the file, and closing it returns to the generated code",
                slow,
                fun page ->
                    promise {
                        do! showGenerated page
                        do! click (link page "Util.js")

                        do! assertLocator (tab page "Util.js") (containClass "panel__tab--active")

                        do! assertLocator (page.locator ".console .cm-content") (containText "DateTimeKind")

                        do! click (page.locator ".imports__close")

                        do! assertLocator (page.locator ".imports__tab") (haveCount 0)
                        do! assertLocator (tab page "Generated") (containClass "panel__tab--active")
                    }
            )

            testPage (
                "clicking an imported name shows its declaration",
                slow,
                fun page ->
                    promise {
                        do! showGenerated page
                        do! click (link page "createAtom")

                        do! assertLocator (activeLine page) (containText "function createAtom")

                        do! click (page.locator ".imports__name:text-is('int32ToString')")

                        do! assertLocator (activeLine page) (containText "function int32ToString")
                    }
            )

            testPage (
                "Ctrl+click on a use shows its declaration",
                slow,
                fun page ->
                    promise {
                        do! showGenerated page

                        do!
                            page
                                .locator(".console .cm-line:has-text('createAtom(0)')")
                                .ctrlClickText "createAtom"

                        do! assertLocator (activeLine page) (containText "function createAtom")
                    }
            )

            testPage (
                "holding Ctrl underlines the name under the mouse when it has a declaration",
                slow,
                fun page ->
                    promise {
                        let underlined = page.locator ".console .cm-definition-link"
                        let line = page.locator ".console .cm-line:has-text('createAtom(0)')"

                        do! showGenerated page
                        do! line.hoverText "createAtom"
                        do! assertLocator underlined (haveCount 0)

                        do! page.keyDown "Control"
                        do! assertLocator underlined (haveText "createAtom" >>. haveCSS "cursor" "pointer")

                        do! line.hoverText "export"
                        do! assertLocator underlined (haveCount 0)

                        do! line.hoverText "createAtom"
                        do! assertLocator underlined (haveCount 1)

                        do! page.keyUp "Control"
                        do! assertLocator underlined (haveCount 0)
                    }
            )

            testPage (
                "the Imports menu opens files of a library set",
                slow,
                fun page ->
                    promise {
                        do! start page
                        do! openExample page "Fable.Ripple" "Todo list"
                        do! waitForCompile page

                        do! click (page.locator ".imports__button")
                        do! assertLocator (page.locator(".imports__item").first ()) beFocused

                        do! click (page.locator ".imports__item:has-text('Html.fs.js')")

                        do! assertLocator (tab page "Html.fs.js") (containClass "panel__tab--active")
                        do! assertLocator (page.locator ".imports__path") (containText "Fable.Ripple.Dom")

                        do! click (link page "Base.fs.js")
                        do! assertLocator (tab page "Base.fs.js") (containClass "panel__tab--active")
                    }
            )

            testPage (
                "opening an example closes the imported files",
                slow,
                fun page ->
                    promise {
                        do! showGenerated page
                        do! click (link page "Util.js")
                        do! assertLocator (page.locator ".imports__tab") (haveCount 1)

                        do! click (page.locator ".examples__item:has-text('Hello world')")

                        do! assertLocator (page.locator ".imports__tab") (haveCount 0)
                    }
            )

            testPage (
                "a target the browser cannot run has no imports",
                slow,
                fun page ->
                    promise {
                        do! showGenerated page
                        do! click (link page "Util.js")

                        do! click (page.locator ".navbar__chip:has-text('Compiles to')")
                        do! click (page.locator ".target-option:has-text('TypeScript')")

                        do! assertLocator (page.locator ".imports__button") (haveCount 0)
                        do! assertLocator (page.locator ".imports__tab") (haveCount 0)
                        do! assertLocator (page.locator ".cm-import-link") (haveCount 0)
                    }
            )
        ]
    )
