# REPL front-end plan

Steps to take the redesigned front-end from a static shell to a working REPL.

Each step is scoped to be reviewed on its own. "Review" states what to check once the step
is done.

## Current state

The redesign is integrated. Every panel renders, the theme switcher, sidebar and resize
grips work, settings persist to `localStorage`, and the editor is CodeMirror with F# syntax
colouring, Tab indent and an indent-size setting.

Problems rows, console rows, the preview card, the compilation stats and the examples list
are hardcoded literals in `src/App/Main.fs`. Nothing talks to a compiler.

## Blockers

None.

## Phase 1 - make a compiler reachable

### 1. Port the compiler-asset build - done

`build/CompilerAssets.fs` copies the browser build of Fable and the assemblies it
type-checks against out of `node_modules` and into the assets Vite serves:

| from | to |
| --- | --- |
| `@fable-org/fable-standalone/dist` | `src/App/public/js/repl` |
| `@fable-org/fable-metadata/lib/*.dll` | `src/App/public/metadata/*.dll.txt` |

Nothing is compiled. `src/Standalone` and `src/Fable.Repl.Lib` are not built; the published
package already carries `worker.min.js`, `bundle.min.js` and `fable-library-js`.

The `.dll.txt` suffix is what the worker takes as `refsExtraSuffix`. GitHub Pages compresses
by content type and will not compress a `.dll`.

Versions are read from the two `package.json` files, including fable-standalone's
`fableVersion`, which names the Fable the browser compiler was built from. They are logged
and written to `public/js/repl/.assets`, which is what lets a second run skip the copy.

The package also ships the worker's own F# source. `src/*.fs` is copied into
`src/Standalone`, so the `WorkerRequest` and `WorkerAnswer` types always describe the
`worker.min.js` that was copied beside them.

### 2. `src/App/State/Compiler.fs` - done

Starts the worker from `/js/repl/worker.min.js` and sends `CreateChecker` pointing at
`/metadata/` with `.txt` as the reference suffix and no precompiled info. Exposes
`Compiler.currentStatus` and `Compiler.fableVersion`.

Messages are encoded by hand with `Thoth.Json.Core` and `Thoth.Json.JavaScript` rather than
by compiling the worker's `Shared.fs`: a union is an array holding the case name then its
fields, and an option is the value or `null`.

No UI change. `Compiler.start ()` runs beside `Theme.start ()` in `Main.fs`.

**Review:** `Compiler.currentStatus` reaches `Ready` and `Compiler.fableVersion` holds the
`fableVersion` the package declares.

Errors, generated code and stats move to step 3, where something produces them.

## Phase 2 - make it compile and run

### 3. Run button, Problems panel - done

`CodeEditor.editor` takes a `Var<string>` and writes the document back to it through an
`EditorView.updateListener`, so `Main.fs` holds the code and Run sends it as `CompileCode`
with the current target's `Short` name as the language.

`Compiler` gained `isCompiling`, `diagnostics`, `generated`, `stats`, `errorCount` and
`warningCount`. The Problems panel renders `diagnostics` with `Html.each` and its counts
come from the two count signals.

`Problems.row` takes the code last and optional: the worker reports a message and a range,
never an error number, so the code chip is left out rather than filled with something made
up. The header's Clear filter button is gone with the mock rows - nothing filters yet.

`otherFSharpOptions` is sent empty. The compiler settings map onto it in step 6.

**Review:** broken F# produces real messages and locations, and the counts follow.

### 4. Preview and console capture - done

`State/Preview.fs` builds a page from the compiled output and runs it in a same-origin
iframe through `srcdoc`. Same-origin is what lets the emitted imports resolve against
`/js/repl/fable-library-js`; the compiler is told that URL, so nothing is rewritten
afterwards, unlike the legacy `Generator.fs`.

The page carries a small script that forwards `console.log/info/warn/error`, `error` and
`unhandledrejection` to the host with `postMessage`. `Main.fs` listens and appends to
`Preview.log`, which the Console panel renders.

### 4b. Everything else wired - done

- **Generated JavaScript** is the second bottom tab, showing `Compiler.generated`.
- **Problems filtering**: the error and warning chips toggle, and Clear filter appears only
  while something is hidden.
- **Settings reach the compiler**: `--define:DEBUG`, `--optimize+/-`, `--typedArrays` and the
  per-target `--define:FABLE_COMPILER_*` travel with every request. FCS bakes its options into
  the checker, so the worker rebuilds it when they change.
- **Target menu** in the navbar, with a scrim and a link into Settings.
- **Share** compresses the code into `#code=` with lz-string and copies the link. **Reset**
  restores the sample and clears the fragment.

### 4c. Superseded

Port `Generator.fs` from the legacy app into a component rendered inside `Output.preview`:
blob URL, import-path rewriting for `fable-library` and `fable-repl-lib`, and the
`postMessage` console shim. Route the forwarded messages into the Console panel.

Preview and console are one step: the console shim lives in the same generated page as the
preview.

**Review:** the Counter sample runs, `+1` increments the value, and `printfn` output appears
in the Console tab.

### 5. Generated JavaScript tab, Compilation panel

Show `Compiler.generated` in the second console tab as a read-only CodeMirror instance. Feed
`Compiler.stats` into the Compilation view, replacing the mock `Phase` list. Both are already
decoded; nothing reads them yet.

**Review:** the tab shows the real output. The stats bars show real milliseconds.

The REPL is functional at the end of this phase.

### 3a. Our own worker - done

`worker.min.js` is no longer used. `src/App/Worker/Main.fs` drives `IFableManager` directly:
it loads `bundle.min.js`, prefetches the assemblies through the package's `getAssemblyReader`,
builds the checker once, and answers `Check` and `Compile`.

`src/App/Worker/Protocol.fs` is the only place the message shape is written. Both sides
compile it, so a change to a case is a compile error rather than a decoder returning nothing.

What the stock worker could not do:

- `Check` is separate from `Compile`, so `Compiler.watch` type-checks as the code settles and
  diagnostics appear without pressing Run.
- Every request carries an id. An answer to anything but the latest is dropped, so a keystroke
  supersedes the check still running for the one before it.
- The host passes the library URL, so the compiler emits imports that already resolve. The
  legacy app rewrote them with a regex afterwards.
- The host passes the compiler URL too, and the file name is `Program.fs` rather than
  upstream's hardcoded `test.fs`.

The bundle is a static asset under `/public`, which Vite refuses to resolve as a module, so
the worker fetches and evaluates it rather than importing it.

`src/Standalone/Interfaces.fs` is compiled into the app for `IFableManager`. It is gitignored
and written by step 1, so `./build.sh` has to run once before a fresh clone compiles.

## Phase 3 - breadth

### 6. Targets drive the language

Pass `Store.target` as the `language` argument. Show `.output__notice`, already styled and
currently unused, for targets that do not run in the browser.

**Review:** selecting Python emits Python and shows the notice instead of a preview.

### 7. Inline diagnostics, remaining editor settings

Render errors as CodeMirror decorations, gated on the `inlineDiagnostics` setting. Apply
`wordWrap` through a compartment, as `indentSize` already is.

**Review:** errors are marked in the editor. Both settings take effect without a reload.

### 8. Examples catalogue

Replace the hardcoded list in `src/App/Views/Examples.fs` with a real manifest, and load the
selected example into the editor.

**Review:** clicking an example loads its code.

### 9. `index.html` and `style.css` tabs

The tabs render but are inert. Back them with state and pass their contents to the preview
generator.

**Review:** editing the HTML or CSS tab changes the preview.

### 10. Share, reset, shortcuts

Compress the code into the URL hash with `lz-string` and restore it on load. Wire Reset.
Then add the shortcuts and a cursor indicator driven by the editor selection.

**Review:** a shared URL reopens the same code. `Cmd+Enter` runs, `Cmd+B` toggles the
sidebar, and the "Ln, Col" indicator tracks the cursor.

## Open decisions

- **`src/Standalone`.** Refreshed from the package by step 1, but nothing compiles it: the
  app encodes the protocol itself. Decide whether to keep it as the reference for what the
  worker accepts, or drop it.
- **`src/Fable.Repl.Lib`.** Not built. Decide when to bring it back as a precompiled
  reference.

- **Examples format.** The legacy app used a JSON manifest decoded with Thoth
  (`Widgets/Samples.fs` on `origin/main`). Keep that shape or define a new one.
- **Gist sharing.** The legacy app posted to GitHub Gists with a token. Carry it over or
  rely on URL-hash sharing alone.
- **Dead components.** `src/App/Components/Code.fs` and `Editor.line`, `Editor.scroll`,
  `Editor.diagnosticAnchor`, `Editor.diagnostic` in `src/App/Components/Editor.fs` are
  unreferenced since CodeMirror replaced the hand-rolled code renderer. Step 7 uses
  decorations, so they stay unreferenced. `src/App/CssModules.fs` is a leftover from the old
  css-modules tool.
