# Fable REPL — CSS (BEM)

Plain global stylesheets, BEM naming, no CSS Modules and no `composes`.
Import `index.css` once; it pulls in `base.css` (which imports `tokens.css`) and every block.

    css-bem/
      tokens.css        design tokens, light + dark themes
      base.css          reset, element defaults, global button press feedback
      index.css         single entry point
      app.css           .repl              shell, columns, resize grips
      button.css        .button       all button variants
      code.css          .code         code lines + syntax tokens
      panel.css         .panel        shared surface: header, title, body, meta, tab, badge, status
      header.css        .header       brand bar, target chip
      target-menu.css   .target-menu  compilation-target popover
      rail.css          .rail         icon rail
      side-panel.css    .side-panel   expanded sidebar card
      examples.css      .examples     categories + example rows
      settings.css      .settings     groups, toggles
      editor.css        .editor       gutter, diagnostics, tooltips, completion
      output.css        .output       preview, failure card, generated code
      console.css       .console      transcript rows
      problems.css      .problems     severity filters + rows
      dialog.css        .dialog       shortcuts + share dialogs

See `MARKUP.md` for skeleton HTML showing where every class goes.

## Naming

`block__element--modifier`, all lowercase, words joined with a single hyphen
(`.side-panel__close`). Modifiers are always applied alongside the base
class, never alone:

    <button class="button button--primary">Run</button>
    <div class="panel__tab panel__tab--active">Console</div>

State modifiers replace the old `.isActive` pattern: `--active`, `--open`,
`--running`, `--failed`, `--error`, `--warning`, `--selected`, `--runnable`.

## Shared surfaces are mixes, not `composes`

CSS Modules `composes` is gone. Where a feature panel used to compose
`Panel.module.css`, mix the two blocks in the markup:

    <section class="panel console">
      <div class="panel__header">
        <button class="panel__tab panel__tab--active">Console</button>
        <span class="panel__meta">42 entries</span>
      </div>
      <div class="console__body">…</div>
    </section>

The same applies to `.panel editor` and `.panel output`.

## Runtime custom properties

Set on elements by the drag handlers; defaults live in the rules.

| Property | Set on | Default |
| --- | --- | --- |
| `--split-left` / `--split-right` | `.repl__column--editor` / `--output` | 0.52 / 0.48 |
| `--output-basis` | `.output` | 420px |
| `--problems-height` | `.problems__body` | 118px |

## Button press feedback

`base.css` gives every `<button>` a pressed state (1px down, 98.5% scale,
brightness shift — inverted under `[data-theme='dark']`). Blocks that sit on the
brand bar or on tinted surfaces add their own `:active` background on top,
because a brightness shift alone reads weakly on transparent fills.
