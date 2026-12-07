module REPL.Tests.Workspace

open Glutinum.Playwright
open Scriptorium.Quill
open Scriptorium.Nib.Browser
open REPL.Tests.Repl

open type Scriptorium.Quill.Test
open type Scriptorium.Nib.Browser.BrowserTest
open type Scriptorium.Nib.Browser.UserEvents

let private slow = timeout 120_000

let private chip (page: Page) (label: string) =
    page.locator $".navbar__chip:has-text('%s{label}')"

let private menu (label: string) (row: string) =
    testPage (
        $"the %s{label} menu focuses the selected row",
        slow,
        fun page ->
            promise {
                do! start page
                let chip = chip page label

                do! click chip
                do! assertLocator chip (haveAttribute "aria-expanded" "true")

                do!
                    assertLocator
                        (page.locator $"%s{row}[aria-checked='true']")
                        beFocused

                do! page.pressKey "Escape"
                do! assertLocator chip (haveAttribute "aria-expanded" "false")
            }
    )

let tests =
    testList (
        "Workspace",
        [
            testPage (
                "double-clicking the resize handle restores the default split",
                slow,
                fun page ->
                    promise {
                        do! page.store ("fable-repl-editor-split", "0.3")
                        do! page.goto url
                        let main = page.locator ".app__main"

                        do! assertLocator main (haveCSS "--split-left" "0.3000")

                        do! page.locator(".app__grip--vertical").dblclick ()

                        do! assertLocator main (haveCSS "--split-left" "0.5000")
                        do! assertLocator main (haveCSS "--split-right" "0.5000")
                    }
            )

            testPage (
                "Run reloads the preview when the output is unchanged",
                slow,
                fun page ->
                    promise {
                        do! start page
                        do! markPreviewStale page
                        do! click (page.locator "button:has-text('Run')")
                        do! waitForCompile page
                        do! expectCompiled page
                    }
            )

            menu "Compiles to" "[role='menuitemradio']"
            menu "Libraries" "[role='menuitemradio']"

            testPage (
                "the shortcuts dialog focuses its close button",
                slow,
                fun page ->
                    promise {
                        do! start page
                        do! page.pressKey "Control+Shift+Slash"

                        do! assertLocator (page.locator ".dialog__close") beFocused

                        do! page.pressKey "Escape"
                        do! assertLocator (page.locator ".dialog") (haveCount 0)
                    }
            )

            testPage (
                "the editor context menu focuses its first action",
                slow,
                fun page ->
                    promise {
                        do! start page
                        do! page.locator(".cm-content").first().rightClick ()

                        do!
                            assertLocator
                                (page.locator(".context-menu__item:not([disabled])").first ())
                                beFocused
                    }
            )
        ]
    )
