# Markup reference

Skeleton HTML showing where every class goes. Modifiers (`--x`) are always added next to their base class, never on their own.

## App shell — app.css

```html
<div class="repl">
  <div class="repl__hairline"></div>
  <header class="header">…</header>

  <div class="repl__workbench">
    <nav class="rail">…</nav>
    <aside class="side-panel">…</aside>          <!-- only when open -->

    <main class="repl__main">
      <div class="repl__column repl__column--editor">
        <section class="panel editor">…</section>
      </div>
      <div class="repl__grip repl__grip--vertical"></div>
      <div class="repl__column repl__column--output">
        <section class="panel output">…</section>
        <div class="repl__grip repl__grip--horizontal"></div>
        <section class="panel console">…</section>
      </div>
    </main>
  </div>
</div>
```

## Header — header.css, target-menu.css

```html
<header class="header">
  <div class="header__lockup">
    <span class="header__wordmark">Fable</span>
    <span class="header__product">REPL</span>
    <span class="header__version">v4.24.0</span>
  </div>

  <div class="header__group">
    <button class="button button--on-brand-primary">Run <kbd class="button__shortcut">⌘↵</kbd></button>

    <div class="header__target-anchor">
      <button class="header__chip header__chip--open">
        <span class="header__dot header__dot--runnable"></span>
        <span class="header__chip-label">Target</span>
        <span class="header__chip-value">JavaScript</span>
      </button>

      <div class="target-menu__scrim"></div>
      <div class="target-menu">
        <div class="target-menu__heading">Compile to</div>
        <div class="target-menu__list">
          <button class="target-menu__option target-menu__option--active">
            <span class="target-menu__short">JS</span>
            <span class="target-menu__text">
              <span class="target-menu__name">JavaScript</span>
              <span class="target-menu__note">Runs in the browser</span>
            </span>
            <span class="target-menu__runs-dot"></span>
          </button>
        </div>
        <button class="target-menu__footer">More compiler settings</button>
      </div>
    </div>
  </div>

  <div class="header__group header__group--utilities">
    <a class="header__link" href="…">Docs</a>
    <button class="button button--on-brand">Share</button>

    <div class="header__theme" role="radiogroup" aria-label="Theme">
      <button class="header__theme-option header__theme-option--active" role="radio" aria-checked="true" title="Match system">…monitor…</button>
      <button class="header__theme-option" role="radio" aria-checked="false" title="Light">…sun…</button>
      <button class="header__theme-option" role="radio" aria-checked="false" title="Dark">…moon…</button>
    </div>
  </div>
</header>
```

## Rail + side panel — rail.css, side-panel.css

```html
<nav class="rail rail--panel-open">
  <button class="rail__item rail__item--active">…icon…</button>
  <button class="rail__item">…icon…</button>
  <div class="rail__filler"></div>
  <button class="rail__item rail__item--collapse">«</button>
</nav>

<aside class="side-panel">
  <div class="side-panel__header">
    <span class="side-panel__title">Examples</span>
    <button class="side-panel__close">×</button>
  </div>
  <div class="side-panel__body">…examples or settings…</div>
</aside>
```

## Examples — examples.css

```html
<div class="examples__category">
  <button class="examples__toggle" aria-expanded="true">
    <span class="examples__caret">▶</span>
    Getting started
    <span class="examples__count">6</span>
  </button>
  <div class="examples__items">
    <button class="examples__item examples__item--active">
      <span class="examples__item-top">
        <span class="examples__item-name">Counter</span>
        <span class="examples__open-mark">open</span>
        <span class="examples__output-only">output only</span>
      </span>
      <span class="examples__item-blurb">…</span>
    </button>
  </div>
</div>
```

## Settings — settings.css

```html
<div class="settings__group">
  <span class="settings__group-title">Compiler</span>
  <label class="settings__flag">
    <input class="settings__input" type="checkbox">
    <span class="settings__switch"></span>
    <span>
      <span class="settings__flag-label">Optimize</span>
      <span class="settings__flag-help">…</span>
    </span>
  </label>
  <p class="settings__note">…</p>
</div>
```

The input must come directly before `__switch` because `:checked + .settings__switch` depends on it.

## Panel primitive — panel.css

Every docked panel gets `panel` plus its own block class.

```html
<section class="panel repl-…">
  <div class="panel__header">
    <span class="panel__title">Console</span>
    <button class="panel__tab panel__tab--active">
      Problems <span class="panel__badge panel__badge--error">2</span>
    </button>
    <span class="panel__spacer"></span>
    <span class="panel__status panel__status--failed">Failed</span>
    <span class="panel__meta">Ln 12, Col 4</span>
  </div>
  <div class="panel__body">…</div>
</section>
```

## Editor — editor.css, code.css

```html
<section class="panel editor">
  <div class="panel__header panel__tabs">
    <button class="panel__tab panel__tab--active">
      <span class="editor__file-dot"></span> App.fs
    </button>
  </div>

  <div class="editor__surface">
    <div class="editor__scroll">
      <div class="editor__line">
        <span class="editor__gutter">1</span>
        <span class="editor__source">
          <span class="code__token--keyword">let</span> x = <span class="code__token--number">1</span>
        </span>
      </div>

      <div class="editor__diagnostic-anchor">
        <div class="editor__line editor__line--error">
          <span class="editor__gutter">2</span>
          <span class="editor__source">…</span>
        </div>
        <div class="editor__diagnostic">          <!-- shown on hover -->
          <div class="editor__diagnostic-row">
            <span class="editor__diagnostic-code">FS0001</span>
            <span class="editor__diagnostic-text">…</span>
          </div>
          <div class="editor__diagnostic-meta">App.fs:2:5</div>
        </div>
      </div>
    </div>

    <div class="editor__tooltip">
      <div class="editor__tooltip-signature">…</div>
      <div class="editor__tooltip-doc">…</div>
      <div class="editor__hint-row">…</div>
    </div>

    <div class="editor__completion">
      <div class="editor__completion-item editor__completion-item--selected">
        <span class="editor__completion-kind editor__completion-kind--value">val</span>
        <span class="editor__completion-name">map</span>
        <span class="editor__completion-signature">…</span>
      </div>
    </div>
  </div>
</section>
```

## Output — output.css, code.css

```html
<section class="panel output">
  <div class="panel__header">
    <span class="output__title">Live preview</span>
    <span class="panel__status">Compiled</span>
  </div>

  <!-- A. runnable -->
  <div class="output__preview">
    <div class="output__preview-card">
      <span class="output__preview-value">3</span>
      <button class="button button--secondary">+1</button>
    </div>
  </div>

  <!-- B. output-only target -->
  <div class="output__notice">
    <span class="output__notice-label">Python</span>
    <span class="output__notice-text">…</span>
  </div>
  <div class="output__generated code">
    <div class="code__line">
      <span class="code__number">1</span>
      <span class="code__source">…</span>
    </div>
  </div>

  <!-- C. compile failed -->
  <div class="output__failure">
    <div class="output__failure-card">
      <div class="output__failure-title">Compilation failed</div>
      <span class="output__failure-timing">…</span>
      <div class="output__failure-actions">
        <button class="button button--primary">Go to error</button>
      </div>
    </div>
  </div>
</section>
```

## Console + problems — console.css, problems.css

```html
<section class="panel console">
  <div class="panel__header">…</div>
  <div class="console__body">
    <div class="console__row console__row--error">
      <span class="console__time">12:04:31</span>
      <span class="console__message">…</span>
    </div>
  </div>

  <div class="problems__header">
    <span class="problems__title">Problems</span>
    <button class="problems__filter problems__filter--error problems__filter--active">2 errors</button>
    <button class="problems__filter problems__filter--warning">1 warning</button>
    <button class="problems__clear">Clear filter</button>
  </div>
  <div class="problems__body">
    <div class="problems__row problems__row--warning">
      <span class="problems__dot"></span>
      <span class="problems__code">FS0064</span>
      <span class="problems__message">…</span>
      <span class="problems__location">App.fs:8:3</span>
    </div>
  </div>
</section>
```

## Dialogs — dialog.css

```html
<div class="dialog__scrim">
  <div class="dialog dialog--wide">
    <div class="dialog__header">
      <span class="dialog__title">Keyboard shortcuts</span>
      <button class="dialog__close">×</button>
    </div>

    <!-- share -->
    <div class="dialog__body">
      <div class="dialog__share-url">https://fable.io/repl/#?code=…</div>
    </div>

    <!-- shortcuts -->
    <div class="dialog__shortcut-grid">
      <div class="dialog__shortcut-group">
        <div class="dialog__shortcut-row">
          <span class="dialog__shortcut-what">Run</span>
          <kbd class="dialog__keys">⌘ ↵</kbd>
        </div>
      </div>
    </div>

    <div class="dialog__footnote">…</div>
  </div>
</div>
```

## Buttons — button.css

Base `button`, plus one variant: `--primary`, `--secondary`, `--ghost`, `--on-brand`, `--on-brand-primary`. You can add a size modifier (`--small`, `--icon`) on top.
