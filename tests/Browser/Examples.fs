module REPL.Tests.Examples

open System.Text.RegularExpressions
open Fable.Core
open Glutinum.Playwright
open Scriptorium.Quill
open Scriptorium.Nib.Assertion
open Scriptorium.Nib.Browser
open REPL.Tests.Repl

open type Glutinum.Playwright.Exports
open type Scriptorium.Quill.Test
open type Scriptorium.Nib.Browser.BrowserTest
open type Scriptorium.Nib.Browser.UserEvents

type Example =
    {
        Category: string
        CategoryIndex: int
        Name: string
        Index: int
    }

let private text (locator: Locator) =
    locator.textContent () |> Promise.map (Option.defaultValue "")

let private expand (toggle: Locator) =
    promise {
        match! toggle.getAttribute "aria-expanded" with
        | Some "true" -> ()
        | _ -> do! click toggle
    }

let private titleOf (toggle: Locator) =
    promise {
        let! full = text toggle
        let! caret = text (toggle.locator ".examples__caret")
        let! count = text (toggle.locator ".examples__count")
        return full.Substring(caret.Length, full.Length - caret.Length - count.Length).Trim()
    }

let discover () =
    promise {
        let! browser = chromium.launch ()
        let! page = browser.newPage ()
        do! start page

        let categories = page.locator ".examples__category"
        let! count = categories.count ()
        let examples = ResizeArray()

        for index in 0 .. int count - 1 do
            let category = categories.nth (float index)
            let toggle = category.locator ".examples__toggle"
            do! expand toggle
            let! title = titleOf toggle
            let! names = category.locator(".examples__item-name").allTextContents ()

            names
            |> Seq.iteri (fun position name ->
                examples.Add
                    {
                        Category = title
                        CategoryIndex = index
                        Name = name.Trim()
                        Index = position
                    }
            )

        do! browser.close ()
        return List.ofSeq examples
    }

let private importPattern =
    Regex """\b(?:from|import)\s*\(?\s*["']([^"']+)["']"""

[<Emit("fetch($0).then(r => r.ok && (r.headers.get('content-type') ?? '').includes('javascript'))")>]
let private servesJavaScript (url: string) : JS.Promise<bool> = jsNative

let private origin = url.Substring(0, url.IndexOf('/', "https://".Length))

let private brokenImports (page: Page) =
    promise {
        let! html = page.locator(".output__frame").getAttribute "srcdoc"

        let specifiers =
            importPattern.Matches(Option.defaultValue "" html)
            |> Seq.map _.Groups[1].Value
            |> Seq.filter (fun specifier -> specifier.StartsWith "/" || specifier.StartsWith ".")
            |> Seq.distinct
            |> List.ofSeq

        let broken = ResizeArray()

        for specifier in specifiers do
            let! isServed =
                if specifier.StartsWith "/" then
                    servesJavaScript (origin + specifier)
                else
                    Promise.lift false

            if not isServed then
                broken.Add specifier

        return List.ofSeq broken
    }

let private expectOutput (page: Page) =
    let visible = Locator.waitFor.options (timeout = 15_000.)

    promise {
        try
            do!
                Promise.any
                    [
                        page.locator(".output__frame").inFrame("body *:visible").first().waitFor visible
                        page.locator(".console__row").first().waitFor visible
                    ]
        with _ ->
            failwith "The preview shows nothing and the console is empty"
    }

let private openExample (page: Page) (example: Example) =
    promise {
        let category = page.locator(".examples__category").nth (float example.CategoryIndex)
        do! expand (category.locator ".examples__toggle")

        let item = category.locator(".examples__item").nth (float example.Index)
        let! classes = item.getAttribute "class"

        let isLoaded =
            classes
            |> Option.exists (fun classes -> classes.Contains "examples__item--active")

        if not isLoaded then
            do! markPreviewStale page
            do! click item
            do! waitForCompile page
    }

let private test (example: Example) =
    testPage (
        example.Name,
        timeout 180_000,
        fun page ->
            promise {
                do! start page
                do! openExample page example
                do! expectCompiled page

                let! broken = brokenImports page
                assertThat broken (isEqualTo [])

                do! expectOutput page

                do! assertLocator (page.locator ".console__row--error") (haveCount 0)
            }
    )

let tests (examples: Example list) =
    examples
    |> List.groupBy _.CategoryIndex
    |> List.map (fun (_, examples) -> testList (examples.Head.Category, List.map test examples))
    |> fun categories -> testList ("Examples", categories)
