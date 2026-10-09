# Handoff: Fable REPL redesign

## Overview
A redesign of the Fable REPL, the browser playground where F# is written, compiled by Fable to JavaScript (or TypeScript, Python, Rust, Dart, PHP), and run. It serves three audiences: newcomers learning F#, experienced developers debugging snippets, and people sharing a reproducible issue.

## About the design files
Everything in `prototype/` is a **design reference built in HTML**: it shows the intended look and behaviour, but it is not production code. The task is to recreate it in the REPL's real codebase using that codebase's existing patterns (for example Fable + Feliz/Elmish). If no environment exists yet, choose the most suitable one.

`css/` is different: it is a **production-ready stylesheet set** written for this design (plain global CSS, BEM). Use it as-is or port it. `css/MARKUP.md` shows which class goes on which element.

To view the prototype, serve the `prototype/` folder over HTTP (for example `npx serve prototype`) and open `Fable REPL.dc.html`. It does not work from `file://`.

## Fidelity
**High fidelity.** Colours, type, spacing, states and interactions are final. Recreate them pixel-accurately. All values are in `css/tokens.css`.

## Layout

```
┌──────────────────────────────────────────────────────────────┐
│ 3px pink hairline                                            │
│ Header (brand blue): lockup · Run · target chip · links · theme │
├────┬─────────────────────────┬─┬────────────────────────────┤
│Rail│ Editor panel            │║│ Live preview (top)         │
│50px│ tabs: Counter.fs        │║│────────── grip ═══════════ │
│    │       index.html        │║│ Console / Generated / Problems │
│    │       style.css         │║│ (bottom)                   │
└────┴─────────────────────────┴─┴────────────────────────────┘
```

- **Shell (`.repl`)**: exactly `100vh`, column flex, never scrolls at page level. Every region scrolls internally.
- **Main area (`.repl__main`)**: 10px padding, 10px gap. Two columns, editor `flex: 0.52` and output `flex: 0.48` by default.
- **Grips**: a 7px vertical grip between the columns and a 7px horizontal grip between output and console. They're transparent at rest and `--line` on hover. Dragging writes `--split-left`/`--split-right` and `--output-basis` (see `css/README.md`).
- **Panels**: every panel is a card (`.panel`) with a white surface, 1px `--line` border, 10px radius and `--shadow-panel`.

## Screens / components

### Header (`.header`)
- Background `--brand` `#1570cc`, white text (passes AA). Padding 9px 14px, gaps 8px/18px, wraps on narrow widths.
- **Lockup**: "Fable" wordmark 19px/700, "REPL" 15px/500, a version pill (mono 10px on `rgba(255,255,255,.22)`, radius 6px).
- **Run**: white button with `--brand-deep` text, 600 weight, 32px tall, radius 8px, shortcut `⌘↵` at 60% opacity. Hover is 88% white.
- **Target chip**: 30px tall with a 1px `rgba(255,255,255,.5)` border. It shows a status dot, "Target" and the target name in 600 weight. The dot is 8px with a 2px white ring, green (`--success`) when the target runs in the browser and amber (`--warning`) when it doesn't. Clicking it opens the target menu.
- **Links**: "Report an issue" and similar. 30px tall, hover `rgba(255,255,255,.16)`, pressed `.3`.
- **Theme switcher**: a three-way System / Light / Dark segmented control. Each option is 30px wide; the selected one is a white tile with `--brand-deep` icon. System is the default and follows `prefers-color-scheme`, updating live when the OS setting changes.

### Target menu (`.target-menu`)
A 300px popover anchored below the chip (right-aligned) with radius 10px and `--shadow-popover`. Heading "Compile to" in 11px/700 uppercase. Each option has a mono short code (JS, TS, PY…), a name, a one-line note, and a green dot if it runs in the browser. The selected option has a `--surface-2` fill and an accent-coloured short code. The footer links to compiler settings. A transparent full-screen scrim closes the menu.

### Rail and side panel (`.rail`, `.side-panel`)
- **Rail**: a 50px card with 34px icon buttons: Examples, Settings, About, Stats, Share, then a collapse button at the bottom. Icons are `--ink-3`, and hover gives an accent tint with accent icon. The selected icon gets a `--surface-2` fill with `--brand` icon.
- **Side panel**: 272px wide, it opens beside the rail and merges with it into one card. The rail loses its right-hand corner rounding (`--panel-open`) and the panel loses its left border. Header shows the title in 11px/700 uppercase plus a × close button.
- **Examples**: collapsible categories (Getting started, Language tour, Interop, UI libraries, Other targets), each with a mono count. A row shows the name (12.5px/500), a one-line blurb, an "open" mark on the current example, and an "output only" tag for examples that can't run in the browser. The current example has an accent tint and accent border.
- **Settings**: grouped toggles (28×17 switch, accent when on) with a label and help text, plus the compilation target.

### Editor panel (`.panel.editor`)
- **Tab row** (`.panel__tabs`), classic style: a 38px grey band (`--surface-2`). Each tab has a 7px file dot (F# accent, HTML amber, CSS purple) and a 1px `--line` separator on its right. Unselected tabs are `--ink-2` 500 weight; hover gives a fill of 60% `--surface` / 40% `--surface-2`. The selected tab is white, 600 weight, has side borders, and covers the band's bottom line so it merges into the code. Cursor position ("Ln 19, Col 5", mono 10px) is right-aligned.
- **Code area**: mono 12.5px, line-height 1.7, 46px gutter. Syntax colours are in `tokens.css`.
- **Diagnostics**: always visible as a tinted line (`--tint-danger`) with a wavy `--danger` underline. The message (code, text, `file:line:col`) appears **only on hover or focus**, as a popover below the line.
- Autocomplete list and signature tooltip are specified in `editor.css`. The prototype shows them as static mocks only.

### Output panel, top right (`.panel.output`)
Header title "Live preview" with a status pill on the right: green "Compiled", amber "Running", red "Failed".
- **Runnable (JS target)**: the live preview on a dotted `--surface-2` background.
- **Target can't run in the browser**: the panel collapses to a single row with an amber tint, warning icon, and the text "<Target> output doesn't run in the browser. Its generated code is in the panel below." plus a "Switch to JavaScript" button. The horizontal grip is hidden, and the bottom panel takes the freed height.
- **Compile failed**: a card titled "Compilation failed", 420px max, with a `--border-danger` border. It shows timing and the actions "Go to error" (primary) and "Copy error". It scrolls from the top and never clips its actions.

### Bottom panel, right (`.panel.console`)
Tabs in the same classic style: **Console**, **Generated <Target>**, and **Problems**.
- **Generated code always lives here**, whatever the target. For JS this lets you see the preview and the compiled code at the same time. When the target can't run, this tab opens automatically.
- **Console**: rows of mono 11px with a right-aligned time column (62px). Colour shows severity: info `--ink-2`, success `--success`, warning `--warning`, error `--danger`, trace `--ink-3`. On a failure it carries the compiler transcript.
- **Problems**: a header with error and warning count buttons that double as filters, plus "Clear filter". The list body has a fixed height (`--problems-height`, 118px) so filtering doesn't resize the panel. Each row shows a severity dot, mono code, message and location. Clicking a row jumps to that line.

### Dialogs (`.dialog`)
520px wide (620px with `--wide`), radius 14px, `--shadow-dialog`, over a `--scrim` backdrop. There are two: **Keyboard shortcuts** (an auto-fit grid of groups with `kbd` keys) and **Share**. The Share dialog is only a shell in the prototype: it shows the URL in a mono field and has no logic yet.

## Interactions and behaviour
- **Run is explicit.** There is no auto-compile. Run triggers compilation; ⌘/Ctrl+Enter does the same.
- **Target is a session setting**, set from the header chip or from Settings. Only JavaScript runs in the browser; every other target produces generated code only.
- **Selecting an example** loads its sources and sets whether it can run. Examples that can't run behave like a non-JS target.
- **Failure state**: the status pill turns red, the top panel shows the failure card, Problems lists diagnostics by severity, and the console carries the compiler transcript.
- **Resizing**: drag the grips. Constraints: the output panel is at least 140px and at most 64% of the column height.
- **Docking**: the intended design lets panels be dragged to reorder. The prototype has resizing only.
- **Press feedback**: every button moves 1px down, scales to 98.5% and changes brightness on `:active` (`base.css`). Buttons on the brand bar or on transparent backgrounds also get their own `:active` background, because the brightness change alone is too faint there.
- **Transitions**: 120ms `cubic-bezier(.2,0,.2,1)` for background and colour. They are disabled when the user prefers reduced motion.
- **Focus**: 2px `--accent` outline with a 2px offset (`:focus-visible`).

## State
- `target` (js | ts | py | rs | dart | php), persisted per session
- `themePref` (system | light | dark), persisted. `data-theme` on `<html>` is derived from it and from `prefers-color-scheme`
- `example`, `runnable`, `openCategories[]`
- `editorTab` (fs | html | css), `bottomTab` (console | generated | problems). When the "can preview" state changes, `bottomTab` switches automatically: to `generated` when preview becomes unavailable, back to `console` when it becomes available.
- `status` (idle | running | compiled | failed), `diagnostics[]`, `consoleEntries[]`, `problemFilter` (none | error | warning)
- `sidePanel` (null | examples | settings | about | stats | share), `targetMenuOpen`, `dialog`
- Layout: `splitLeft`, `outputBasis`, `problemsHeight`. Persisting these is recommended.

## Design tokens
All tokens, including the full dark theme, are in `css/tokens.css`. Key light-theme values:
- **Brand**: `--brand #1570cc` (header), `--brand-deep #0f5aa8`, `--brand-vivid #2e9bff` (official Fable blue, **not for text**: use it only for the logo mark and decoration), `--brand-pink #f7b2c2`
- **Surfaces**: bg `#f2f6fb`, surface `#ffffff`, surface-2 `#eaf1fa`, line `#d6e2f0`
- **Text**: ink `#101b28`, ink-2 `#4f6070`, ink-3 `#8695a9`
- **Semantic**: accent `#0f66c2`, success `#197a46`, danger `#c4342a`, warning `#8f6208`
- **Type**: Public Sans for UI, JetBrains Mono for code. Sizes are 10, 11, 12.5 (UI default), 13, 15, 19 and 42px.
- **Spacing**: 2, 4, 6, 8, 10, 14, 18, 24px
- **Radius**: 6, 8, 10, 14, 20 (pill)
- **Shadows**: panel, popover and dialog values are in `tokens.css`

## Assets
- Fonts: Public Sans and JetBrains Mono, both from Google Fonts.
- Icons are simple inline 16×16 stroke SVGs drawn for the prototype (sun, moon, monitor, book, gear, …). Replace them with the codebase's icon set if it has one.
- There are no raster images.

## Remove before shipping
The prototype has scaffolding that is not part of the design:
- The "hover" and "complete" chips in the editor tab row, which force tooltip and completion states for review
- The Tweaks options for tab style and theme switcher. The final choices are the **classic** tabs and the **segmented** theme switcher.

## Open items (not yet designed)
- First-run / onboarding state
- Real autocomplete and tooltip content (static mocks today)
- Share dialog behaviour
- Panel drag-to-reorder (docking)
- Detailed narrow-viewport behaviour. The header wraps today, but panel stacking below about 900px is undefined.

## Files
- `prototype/Fable REPL.dc.html`: the high-fidelity prototype, with `repl-ui.js` (interaction helpers, split dragging, code rendering), `repl-data.js` (examples, targets, sample sources, sample errors) and `support.js` (prototype runtime only)
- `css/`: production stylesheets. Start with `index.css` → `base.css` → `tokens.css`, followed by one file per BEM block.
- `css/README.md`: naming rules, block mixes, runtime custom properties
- `css/MARKUP.md`: skeleton HTML for every component
