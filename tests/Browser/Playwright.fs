[<AutoOpen>]
module REPL.Tests.Playwright

open Fable.Core
open Glutinum.Playwright

type Page with

    [<Emit("$0.goto($1)")>]
    member _.goto(url: string) : JS.Promise<unit> = jsNative

    [<Emit("$0.keyboard.press($1)")>]
    member _.pressKey(key: string) : JS.Promise<unit> = jsNative

    [<Emit("$0.keyboard.type($1)")>]
    member _.typeText(text: string) : JS.Promise<unit> = jsNative

    [<Emit("$0.keyboard.insertText($1)")>]
    member _.insertText(text: string) : JS.Promise<unit> = jsNative

    [<Emit("$0.addInitScript(([key, value]) => localStorage.setItem(key, value), [$1, $2])")>]
    member _.store(key: string, value: string) : JS.Promise<unit> = jsNative

type Locator with

    [<Emit("$0.click({ button: 'right' })")>]
    member _.rightClick() : JS.Promise<unit> = jsNative

    [<Emit("$0.contentFrame().locator($1)")>]
    member _.inFrame(selector: string) : Locator = jsNative

    [<Emit("$0.evaluate((element, attribute) => element.setAttribute(attribute, ''), $1)")>]
    member _.mark(attribute: string) : JS.Promise<unit> = jsNative
