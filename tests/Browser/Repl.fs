module REPL.Tests.Repl

open Fable.Core.JsInterop
open Glutinum.Playwright
open Scriptorium.Nib.Browser

let url: string =
    emitJsExpr () "process.env.REPL_URL ?? 'http://localhost:4173/repl/'"

let private stale = "data-stale"

let private settled =
    String.concat
        ", "
        [
            $".output:has(.panel__status:text-is('Compiled')):has(.output__frame:not([%s{stale}]))"
            ".panel__status--failed"
        ]

let waitForCompile (page: Page) =
    page
        .locator(settled)
        .first()
        .waitFor (Locator.waitFor.options (timeout = 90_000.))

let markPreviewStale (page: Page) =
    page.locator(".output__frame").mark stale

let start (page: Page) =
    promise {
        do! page.goto url
        do! waitForCompile page
    }

let expectCompiled (page: Page) =
    promise {
        do! assertLocator (page.locator ".panel__status") (haveText "Compiled")

        do!
            assertLocator
                (page.locator ".problems__filter--error")
                (containText "0 errors")
    }
