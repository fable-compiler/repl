module REPL.Tests.Editor

open Glutinum.Playwright
open Scriptorium.Quill
open Scriptorium.Nib.Browser
open REPL.Tests.Repl

open type Scriptorium.Quill.Test
open type Scriptorium.Nib.Browser.BrowserTest
open type Scriptorium.Nib.Browser.UserEvents

let private slow = timeout 120_000

let private greeting =
    String.concat
        "\n"
        [
            "module Program"
            ""
            "let greet (name: string) = \"Hello \" + name"
            ""
            "let message = greet \"world\""
            ""
            "printfn \"%s\" message"
        ]

let private editor (page: Page) =
    page.locator ".editor__file:not(.editor__file--hidden) .cm-content"

let private write (page: Page) (code: string) =
    promise {
        do! click (editor page)
        do! page.pressKey "Control+a"
        do! page.insertText code
    }

let private symbol (page: Page) (name: string) =
    (editor page).locator $".cm-semantic-function:text-is('%s{name}')"

let private waitFor (locator: Locator) =
    locator.waitFor (Locator.waitFor.options (timeout = 30_000.))

let private errors (page: Page) = page.locator ".problems__filter--error"

let tests =
    testList (
        "Editor",
        [
            testPage (
                "completion lists the members after a dot",
                slow,
                fun page ->
                    promise {
                        do! start page
                        do! write page "module Program\n\nlet numbers = [ 1; 2; 3 ]\n\nlet doubled = numbers"
                        do! waitFor ((editor page).locator(".cm-semantic-value:text-is('numbers')").first ())
                        do! page.typeText " |> List.ma"

                        do! waitFor (page.locator(".cm-tooltip-autocomplete li:has-text('map')").first ())

                        do! page.pressKey "Enter"
                        do! assertLocator (editor page) (containText "List.map")
                    }
            )

            testPage (
                "hovering a symbol shows its signature",
                slow,
                fun page ->
                    promise {
                        do! start page
                        do! write page greeting

                        let usage = (symbol page "greet").last ()
                        do! waitFor usage
                        do! hover usage

                        do!
                            assertLocator
                                (page.locator ".cm-tooltip-hover .editor__tooltip-signature")
                                (containText "greet" >>. containText "string")
                    }
            )

            testPage (
                "F2 renames every occurrence",
                slow,
                fun page ->
                    promise {
                        do! start page
                        do! write page greeting

                        let usage = (symbol page "greet").last ()
                        do! waitFor usage
                        do! click usage
                        do! page.pressKey "F2"

                        do! assertLocator (page.locator ".cm-selectionBackground") (haveCount 2)

                        do! page.typeText "welcome"

                        do!
                            assertLocator
                                (editor page)
                                (containText "let welcome (name"
                                 >>. containText "let message = welcome \"world\"")

                        do! assertLocator (errors page) (containText "0 errors")
                    }
            )

            testPage (
                "F12 moves to the definition",
                slow,
                fun page ->
                    promise {
                        do! start page
                        do! write page greeting

                        let usage = (symbol page "greet").last ()
                        do! waitFor usage
                        do! click usage
                        do! page.pressKey "F12"

                        do! assertLocator ((editor page).locator ".cm-activeLine") (containText "let greet (name")
                    }
            )

            testPage (
                "holding Ctrl underlines a symbol declared in the file",
                slow,
                fun page ->
                    promise {
                        let underlined = (editor page).locator ".cm-definition-link"

                        do! start page
                        do! write page greeting
                        do! waitFor ((symbol page "greet").last ())

                        let usage = (editor page).locator ".cm-line:has-text('let message')"
                        do! usage.hoverText "greet"
                        do! page.keyDown "Control"

                        do! assertLocator underlined (haveText "greet" >>. haveCSS "cursor" "pointer")

                        do! (editor page).locator(".cm-line:has-text('printfn')").hoverText "printfn"
                        do! assertLocator underlined (haveCount 0)

                        do! usage.hoverText "greet"
                        do! assertLocator underlined (haveCount 1)

                        do! page.keyUp "Control"
                        do! assertLocator underlined (haveCount 0)
                    }
            )

            testPage (
                "a type error is reported in the editor and in Problems",
                slow,
                fun page ->
                    promise {
                        do! start page
                        do! write page "module Program\n\nlet count: int = \"three\""

                        do! assertLocator (errors page) (containText "1 error")
                        do! assertLocator (page.locator ".cm-lintRange-error") (haveCount 1)
                    }
            )
        ]
    )
