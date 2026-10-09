# Markup reference

Skeleton HTML showing where every class goes. Modifiers (`--x`) are always added next to their base class, never on their own.

## App shell — app.css

```html
<div class="repl">
  <div class="repl__hairline"></div>
  <header class="repl-header">…</header>

  <div class="repl__workbench">
    <nav class="repl-rail">…</nav>
    <aside class="repl-side-panel">…</aside>          <!-- only when open -->

    <main class="repl__main">
      <div class="repl__column repl__column--editor">
        <section class="repl-panel repl-editor">…</section>
      </div>
      <div class="repl__grip repl__grip--vertical"></div>
      <div class="repl__column repl__column--output">
        <section class="repl-panel repl-output">…</section>
        <div class="repl__grip repl__grip--horizontal"></div>
        <section class="repl-panel repl-console">…</section>
      </div>
    </main>
  </div>
</div>
```

## Header — header.css, target-menu.css

```html
<header class="repl-header">
  <div class="repl-header__lockup">
    <span class="repl-header__wordmark">Fable</span>
    <span class="repl-header__product">REPL</span>
    <span class="repl-header__version">v4.24.0</span>
  </div>

  <div class="repl-header__group">
    <button class="repl-button repl-button--on-brand-primary">Run <kbd class="repl-button__shortcut">⌘↵</kbd></button>

    <div class="repl-header__target-anchor">
      <button class="repl-header__chip repl-header__chip--open">
        <span class="repl-header__dot repl-header__dot--runnable"></span>
        <span class="repl-header__chip-label">Target</span>
        <span class="repl-header__chip-value">JavaScript</span>
      </button>

      <div class="repl-target-menu__scrim"></div>
      <div class="repl-target-menu">
        <div class="repl-target-menu__heading">Compile to</div>
        <div class="repl-target-menu__list">
          <button class="repl-target-menu__option repl-target-menu__option--active">
            <span class="repl-target-menu__short">JS</span>
            <span class="repl-target-menu__text">
              <span class="repl-target-menu__name">JavaScript</span>
              <span class="repl-target-menu__note">Runs in the browser</span>
            </span>
            <span class="repl-target-menu__runs-dot"></span>
          </button>
        </div>
        <button class="repl-target-menu__footer">More compiler settings</button>
      </div>
    </div>
  </div>

  <div class="repl-header__group repl-header__group--utilities">
    <a class="repl-header__link" href="…">Docs</a>
    <button class="repl-button repl-button--on-brand">Share</button>
  </div>
</header>
```

## Rail + side panel — rail.css, side-panel.css

```html
<nav class="repl-rail repl-rail--panel-open">
  <button class="repl-rail__item repl-rail__item--active">…icon…</button>
  <button class="repl-rail__item">…icon…</button>
  <div class="repl-rail__filler"></div>
  <button class="repl-rail__item repl-rail__item--collapse">«</button>
</nav>

<aside class="repl-side-panel">
  <div class="repl-side-panel__header">
    <span class="repl-side-panel__title">Examples</span>
    <button class="repl-side-panel__close">×</button>
  </div>
  <div class="repl-side-panel__body">…examples or settings…</div>
</aside>
```

## Examples — examples.css

```html
<div class="repl-examples__category">
  <button class="repl-examples__toggle" aria-expanded="true">
    <span class="repl-examples__caret">▶</span>
    Getting started
    <span class="repl-examples__count">6</span>
  </button>
  <div class="repl-examples__items">
    <button class="repl-examples__item repl-examples__item--active">
      <span class="repl-examples__item-top">
        <span class="repl-examples__item-name">Counter</span>
        <span class="repl-examples__open-mark">open</span>
        <span class="repl-examples__output-only">output only</span>
      </span>
      <span class="repl-examples__item-blurb">…</span>
    </button>
  </div>
</div>
```

## Settings — settings.css

```html
<div class="repl-settings__group">
  <span class="repl-settings__group-title">Compiler</span>
  <label class="repl-settings__flag">
    <input class="repl-settings__input" type="checkbox">
    <span class="repl-settings__switch"></span>
    <span>
      <span class="repl-settings__flag-label">Optimize</span>
      <span class="repl-settings__flag-help">…</span>
    </span>
  </label>
  <p class="repl-settings__note">…</p>
</div>
```

The input must come directly before `__switch` because `:checked + .repl-settings__switch` depends on it.

## Panel primitive — panel.css

Every docked panel gets `repl-panel` plus its own block class.

```html
<section class="repl-panel repl-…">
  <div class="repl-panel__header">
    <span class="repl-panel__title">Console</span>
    <button class="repl-panel__tab repl-panel__tab--active">
      Problems <span class="repl-panel__badge repl-panel__badge--error">2</span>
    </button>
    <span class="repl-panel__spacer"></span>
    <span class="repl-panel__status repl-panel__status--failed">Failed</span>
    <span class="repl-panel__meta">Ln 12, Col 4</span>
  </div>
  <div class="repl-panel__body">…</div>
</section>
```

## Editor — editor.css, code.css

```html
<section class="repl-panel repl-editor">
  <div class="repl-panel__header repl-editor__tab-row">
    <button class="repl-panel__tab repl-panel__tab--active">
      <span class="repl-editor__file-dot"></span> App.fs
    </button>
  </div>

  <div class="repl-editor__surface">
    <div class="repl-editor__scroll">
      <div class="repl-editor__line">
        <span class="repl-editor__gutter">1</span>
        <span class="repl-editor__source">
          <span class="repl-code__token--keyword">let</span> x = <span class="repl-code__token--number">1</span>
        </span>
      </div>

      <div class="repl-editor__diagnostic-anchor">
        <div class="repl-editor__line repl-editor__line--error">
          <span class="repl-editor__gutter">2</span>
          <span class="repl-editor__source">…</span>
        </div>
        <div class="repl-editor__diagnostic">          <!-- shown on hover -->
          <div class="repl-editor__diagnostic-row">
            <span class="repl-editor__diagnostic-code">FS0001</span>
            <span class="repl-editor__diagnostic-text">…</span>
          </div>
          <div class="repl-editor__diagnostic-meta">App.fs:2:5</div>
        </div>
      </div>
    </div>

    <div class="repl-editor__tooltip">
      <div class="repl-editor__tooltip-signature">…</div>
      <div class="repl-editor__tooltip-doc">…</div>
      <div class="repl-editor__hint-row">…</div>
    </div>

    <div class="repl-editor__completion">
      <div class="repl-editor__completion-item repl-editor__completion-item--selected">
        <span class="repl-editor__completion-kind repl-editor__completion-kind--value">val</span>
        <span class="repl-editor__completion-name">map</span>
        <span class="repl-editor__completion-signature">…</span>
      </div>
    </div>
  </div>
</section>
```

## Output — output.css, code.css

```html
<section class="repl-panel repl-output">
  <div class="repl-panel__header">
    <span class="repl-output__title">Live preview</span>
    <span class="repl-panel__status">Compiled</span>
  </div>

  <!-- A. runnable -->
  <div class="repl-output__preview">
    <div class="repl-output__preview-card">
      <span class="repl-output__preview-value">3</span>
      <button class="repl-button repl-button--secondary">+1</button>
    </div>
  </div>

  <!-- B. output-only target -->
  <div class="repl-output__notice">
    <span class="repl-output__notice-label">Python</span>
    <span class="repl-output__notice-text">…</span>
  </div>
  <div class="repl-output__generated repl-code">
    <div class="repl-code__line">
      <span class="repl-code__number">1</span>
      <span class="repl-code__source">…</span>
    </div>
  </div>

  <!-- C. compile failed -->
  <div class="repl-output__failure">
    <div class="repl-output__failure-card">
      <div class="repl-output__failure-title">Compilation failed</div>
      <span class="repl-output__failure-timing">…</span>
      <div class="repl-output__failure-actions">
        <button class="repl-button repl-button--primary">Go to error</button>
      </div>
    </div>
  </div>
</section>
```

## Console + problems — console.css, problems.css

```html
<section class="repl-panel repl-console">
  <div class="repl-panel__header">…</div>
  <div class="repl-console__body">
    <div class="repl-console__row repl-console__row--error">
      <span class="repl-console__time">12:04:31</span>
      <span class="repl-console__message">…</span>
    </div>
  </div>

  <div class="repl-problems__header">
    <span class="repl-problems__title">Problems</span>
    <button class="repl-problems__filter repl-problems__filter--error repl-problems__filter--active">2 errors</button>
    <button class="repl-problems__filter repl-problems__filter--warning">1 warning</button>
    <button class="repl-problems__clear">Clear filter</button>
  </div>
  <div class="repl-problems__body">
    <div class="repl-problems__row repl-problems__row--warning">
      <span class="repl-problems__dot"></span>
      <span class="repl-problems__code">FS0064</span>
      <span class="repl-problems__message">…</span>
      <span class="repl-problems__location">App.fs:8:3</span>
    </div>
  </div>
</section>
```

## Dialogs — dialog.css

```html
<div class="repl-dialog__scrim">
  <div class="repl-dialog repl-dialog--wide">
    <div class="repl-dialog__header">
      <span class="repl-dialog__title">Keyboard shortcuts</span>
      <button class="repl-dialog__close">×</button>
    </div>

    <!-- share -->
    <div class="repl-dialog__body">
      <div class="repl-dialog__share-url">https://fable.io/repl/#?code=…</div>
    </div>

    <!-- shortcuts -->
    <div class="repl-dialog__shortcut-grid">
      <div class="repl-dialog__shortcut-group">
        <div class="repl-dialog__shortcut-row">
          <span class="repl-dialog__shortcut-what">Run</span>
          <kbd class="repl-dialog__keys">⌘ ↵</kbd>
        </div>
      </div>
    </div>

    <div class="repl-dialog__footnote">…</div>
  </div>
</div>
```

## Buttons — button.css

Base `repl-button`, plus one variant: `--primary`, `--secondary`, `--ghost`, `--on-brand`, `--on-brand-primary`. You can add a size modifier (`--small`, `--icon`) on top.
