# Fable REPL — CSS (BEM)

Plain global stylesheets, BEM naming, no CSS Modules and no `composes`.
Import `index.css` once; it pulls in `base.css` (which imports `tokens.css`) and every block.

    css-bem/
      tokens.css        design tokens, light + dark themes
      base.css          reset, element defaults, global button press feedback
      index.css         single entry point
      app.css           .repl              shell, columns, resize grips
      button.css        .repl-button       all button variants
      code.css          .repl-code         code lines + syntax tokens
      panel.css         .repl-panel        shared surface: header, title, body, meta, tab, badge, status
      header.css        .repl-header       brand bar, target chip
      target-menu.css   .repl-target-menu  compilation-target popover
      rail.css          .repl-rail         icon rail
      side-panel.css    .repl-side-panel   expanded sidebar card
      examples.css      .repl-examples     categories + example rows
      settings.css      .repl-settings     groups, toggles
      editor.css        .repl-editor       gutter, diagnostics, tooltips, completion
      output.css        .repl-output       preview, failure card, generated code
      console.css       .repl-console      transcript rows
      problems.css      .repl-problems     severity filters + rows
      dialog.css        .repl-dialog       shortcuts + share dialogs

## Naming

`block__element--modifier`, all lowercase, words joined with a single hyphen
(`.repl-side-panel__close`). Modifiers are always applied alongside the base
class, never alone:

    <button class="repl-button repl-button--primary">Run</button>
    <div class="repl-panel__tab repl-panel__tab--active">Console</div>

State modifiers replace the old `.isActive` pattern: `--active`, `--open`,
`--running`, `--failed`, `--error`, `--warning`, `--selected`, `--runnable`.

## Shared surfaces are mixes, not `composes`

CSS Modules `composes` is gone. Where a feature panel used to compose
`Panel.module.css`, mix the two blocks in the markup:

    <section class="repl-panel repl-console">
      <div class="repl-panel__header">
        <button class="repl-panel__tab repl-panel__tab--active">Console</button>
        <span class="repl-panel__meta">42 entries</span>
      </div>
      <div class="repl-console__body">…</div>
    </section>

The same applies to `.repl-panel repl-editor` and `.repl-panel repl-output`.

## Runtime custom properties

Set on elements by the drag handlers; defaults live in the rules.

| Property | Set on | Default |
| --- | --- | --- |
| `--split-left` / `--split-right` | `.repl__column--editor` / `--output` | 0.52 / 0.48 |
| `--output-basis` | `.repl-output` | 420px |
| `--problems-height` | `.repl-problems__body` | 118px |

## Button press feedback

`base.css` gives every `<button>` a pressed state (1px down, 98.5% scale,
brightness shift — inverted under `[data-theme='dark']`). Blocks that sit on the
brand bar or on tinted surfaces add their own `:active` background on top,
because a brightness shift alone reads weakly on transparent fills.
