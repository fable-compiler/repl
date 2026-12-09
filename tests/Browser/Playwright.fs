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

    [<Emit("$0.keyboard.down($1)")>]
    member _.keyDown(key: string) : JS.Promise<unit> = jsNative

    [<Emit("$0.keyboard.up($1)")>]
    member _.keyUp(key: string) : JS.Promise<unit> = jsNative

type Locator with

    [<Emit("$0.click({ button: 'right' })")>]
    member _.rightClick() : JS.Promise<unit> = jsNative

    [<Emit("$0.contentFrame().locator($1)")>]
    member _.inFrame(selector: string) : Locator = jsNative

    [<Emit("$0.evaluate((element, attribute) => element.setAttribute(attribute, ''), $1)")>]
    member _.mark(attribute: string) : JS.Promise<unit> = jsNative

    [<Emit("$0.filter({ hasText: $1 }).first()")>]
    member _.filterText(text: string) : Locator = jsNative

    /// A line of CodeMirror does not give every word an element of its own.
    [<Emit("$0.evaluate((line, text) => { const walker = document.createTreeWalker(line, NodeFilter.SHOW_TEXT); while (walker.nextNode()) { const index = walker.currentNode.data.indexOf(text); if (index >= 0) { const range = document.createRange(); range.setStart(walker.currentNode, index); range.setEnd(walker.currentNode, index + text.length); const word = range.getBoundingClientRect(); const box = line.getBoundingClientRect(); return { x: word.x - box.x + word.width / 2, y: word.y - box.y + word.height / 2 }; } } }, $1).then(position => $0.click({ position, modifiers: ['Control'] }))")>]
    member _.ctrlClickText(text: string) : JS.Promise<unit> = jsNative

    [<Emit("$0.evaluate((line, text) => { const walker = document.createTreeWalker(line, NodeFilter.SHOW_TEXT); while (walker.nextNode()) { const index = walker.currentNode.data.indexOf(text); if (index >= 0) { const range = document.createRange(); range.setStart(walker.currentNode, index); range.setEnd(walker.currentNode, index + text.length); const word = range.getBoundingClientRect(); const box = line.getBoundingClientRect(); return { x: word.x - box.x + word.width / 2, y: word.y - box.y + word.height / 2 }; } } }, $1).then(position => $0.hover({ position }))")>]
    member _.hoverText(text: string) : JS.Promise<unit> = jsNative
