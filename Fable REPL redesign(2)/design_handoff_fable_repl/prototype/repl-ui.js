// Shared panel renderers for the Fable REPL prototypes.
// Every style below uses only these tokens, which each prototype defines:
// --surface --surface2 --line --ink --ink2 --ink3 --accent --accent-ink --lime --red --amber --com --mono --sans
import { hl } from './repl-data.js';

const mono = "font-family:var(--mono)";

export function editorHtml(source, opts) {
  const o = opts || {};
  const rows = hl(source.lang, source.src);
  const errLine = o.errLine || 0;
  const g = o.gutter || 46;
  const msg = 'The value or constructor &#39;strng&#39; is not defined. Maybe you want the operator &#39;string&#39;?';
  return rows.map((r, i) => {
    const n = i + 1;
    const isErr = n === errLine;
    const row = '<div style="display:flex;min-height:22px;' + (isErr ? 'background:color-mix(in oklab, var(--red) 9%, transparent);' : '') + '">' +
      '<span style="flex:none;width:' + g + 'px;padding-right:14px;text-align:right;color:var(--ink3);user-select:none">' + n + '</span>' +
      '<span style="white-space:pre;padding-right:18px;' + (isErr ? 'text-decoration:underline wavy var(--red);text-underline-offset:4px;cursor:help;' : '') + '">' + (r.html || ' ') + '</span></div>';
    if (!isErr) return row;
    if (o.hoverDiag) {
      // underline only; the message is revealed on hover of the line
      return '<div style="position:relative" onmouseenter="this.lastElementChild.style.display=\'block\'" onmouseleave="this.lastElementChild.style.display=\'none\'">' + row +
        '<div style="display:none;position:absolute;left:' + (g + 14) + 'px;top:100%;z-index:8;max-width:420px;background:var(--surface);border:1px solid color-mix(in oklab, var(--red) 40%, var(--line));border-radius:9px;box-shadow:0 12px 30px -12px rgba(0,0,0,.35);padding:9px 11px">' +
        '<div style="display:flex;gap:8px;align-items:baseline;font-family:var(--sans)">' +
        '<span style="flex:none;' + mono + ';font-size:11px;font-weight:700;color:var(--red)">FS0039</span>' +
        '<span style="font-size:12px;line-height:1.5;color:var(--ink)">' + msg + '</span></div>' +
        '<div style="' + mono + ';font-size:10.5px;color:var(--ink3);margin-top:5px">' + source.name + ':' + errLine + ':22 · hover to inspect, ⌥F8 for next problem</div></div></div>';
    }
    return row + (o.inline === false ? '' :
      '<div style="display:flex;gap:8px;align-items:flex-start;padding:2px 18px 8px ' + (g + 14) + 'px;color:var(--red);font-size:11.5px;line-height:1.5">' +
      '<span style="font-weight:700;' + mono + '">FS0039</span><span>' + msg + '</span></div>');
  }).join('');
}

export function codeHtml(lang, src) {
  return hl(lang === 'Python' ? 'python' : lang === 'Rust' ? 'rust' : 'js', src).map((r, i) =>
    '<div style="display:flex;min-height:20px">' +
    '<span style="flex:none;width:44px;padding-right:12px;text-align:right;color:var(--ink3);user-select:none">' + (i + 1) + '</span>' +
    '<span style="white-space:pre;padding-right:18px">' + (r.html || ' ') + '</span></div>').join('');
}

export function problemsHtml(problems) {
  return problems.map(p => {
    const c = p.sev === 'error' ? 'var(--red)' : 'var(--amber)';
    return '<div onmouseenter="this.style.background=\'var(--surface2)\'" onmouseleave="this.style.background=\'transparent\'" style="display:flex;gap:10px;align-items:baseline;padding:7px 12px;border-bottom:1px solid var(--line);font-size:12px;cursor:pointer">' +
      '<span style="flex:none;width:6px;height:6px;border-radius:50%;background:' + c + ';transform:translateY(-2px)"></span>' +
      '<span style="flex:none;' + mono + ';font-size:11px;font-weight:700;color:' + c + '">' + p.code + '</span>' +
      '<span style="flex:1;min-width:0;color:var(--ink)">' + p.msg + '</span>' +
      '<span style="flex:none;' + mono + ';font-size:10.5px;color:var(--ink3)">' + p.file + ':' + p.at + '</span></div>';
  }).join('');
}

export function consoleHtml(logs) {
  const col = { info: 'var(--ink2)', ok: 'var(--lime)', log: 'var(--ink)', warn: 'var(--amber)', err: 'var(--red)', dim: 'var(--ink3)' };
  return logs.map(l => '<div style="display:flex;gap:12px;align-items:baseline;padding:2px 12px 2px 0">' +
    '<span style="flex:none;width:62px;text-align:right;color:var(--ink3);font-size:10.5px">' + l.t + '</span>' +
    '<span style="color:' + col[l.k] + ';white-space:pre-wrap">' + l.m + '</span></div>').join('');
}

export function examplesHtml(cats, open, current) {
  return cats.map(c => {
    const isOpen = open.indexOf(c.name) > -1;
    return '<div style="border-bottom:1px solid var(--line)">' +
      '<button data-cat="' + c.name + '" onmouseenter="this.style.background=\'var(--surface2)\'" onmouseleave="this.style.background=\'transparent\'" style="width:100%;display:flex;align-items:center;gap:8px;padding:9px 10px;border:0;background:transparent;color:var(--ink);font-family:var(--sans);font-size:12.5px;font-weight:600;cursor:pointer;text-align:left">' +
      '<span style="flex:none;width:9px;color:var(--ink3);font-size:9px;transform:rotate(' + (isOpen ? '90deg' : '0deg') + ');transition:transform .12s">▶</span>' +
      '<span style="flex:1;min-width:0">' + c.name + '</span>' +
      '<span style="flex:none;' + mono + ';font-size:10px;color:var(--ink3)">' + c.items.length + '</span></button>' +
      (isOpen ? '<div style="padding:0 6px 8px 10px;display:grid;gap:1px">' + c.items.map(e =>
        '<button data-example="' + e.title + '" onmouseenter="this.style.background=\'var(--surface2)\';this.style.borderColor=\'var(--line)\'" onmouseleave="this.style.background=this.dataset.bg;this.style.borderColor=this.dataset.bd" data-bg="' + (e.title === current ? 'color-mix(in oklab, var(--accent) 9%, transparent)' : 'transparent') + '" data-bd="' + (e.title === current ? 'color-mix(in oklab, var(--accent) 45%, var(--line))' : 'transparent') + '" style="display:grid;gap:2px;width:100%;text-align:left;padding:7px 9px;border:1px solid ' +
        (e.title === current ? 'color-mix(in oklab, var(--accent) 45%, var(--line))' : 'transparent') + ';border-radius:8px;cursor:pointer;font-family:var(--sans);background:' +
        (e.title === current ? 'color-mix(in oklab, var(--accent) 9%, transparent)' : 'transparent') + '">' +
        '<span style="display:flex;align-items:center;gap:7px">' +
        '<span style="font-size:12.5px;font-weight:' + (e.title === current ? '600' : '500') + ';color:var(--' + (e.title === current ? 'accent' : 'ink') + ')">' + e.title + '</span>' +
        (e.title === current ? '<span style="' + mono + ';font-size:9px;letter-spacing:.05em;text-transform:uppercase;color:var(--accent)">open</span>' : '') +
        (e.runnable ? '' : '<span title="No live preview — output only" style="' + mono + ';font-size:9px;letter-spacing:.04em;text-transform:uppercase;color:var(--ink3);border:1px solid var(--line);border-radius:4px;padding:0 4px">output only</span>') +
        '</span><span style="font-size:11px;color:var(--ink2)">' + e.blurb + '</span></button>').join('') + '</div>' : '') +
      '</div>';
  }).join('');
}

export function settingsHtml(groups, flags, langs, lang) {
  const target =
    '<div style="padding:10px 10px 14px;border-bottom:1px solid var(--line)">' +
    '<div style="font-size:11px;font-weight:700;letter-spacing:.06em;text-transform:uppercase;color:var(--ink3);margin-bottom:8px">Compilation target</div>' +
    '<div style="display:grid;gap:1px">' + langs.map(l =>
      '<button data-lang="' + l.id + '" style="display:flex;align-items:center;gap:9px;width:100%;text-align:left;padding:8px 9px;border:0;border-radius:7px;cursor:pointer;font-family:var(--sans);background:' +
      (l.id === lang ? 'var(--surface2)' : 'transparent') + '">' +
      '<span style="flex:none;width:34px;' + mono + ';font-size:10.5px;font-weight:700;color:var(--' + (l.id === lang ? 'accent' : 'ink3') + ')">' + l.short + '</span>' +
      '<span style="flex:1;min-width:0"><span style="display:block;font-size:12.5px;font-weight:' + (l.id === lang ? '600' : '500') + ';color:var(--ink)">' + l.id + '</span>' +
      '<span style="display:block;font-size:11px;color:var(--ink2);margin-top:1px">' + l.note + '</span></span>' +
      (l.runs ? '<span style="flex:none;width:6px;height:6px;border-radius:50%;background:var(--lime)"></span>' : '') +
      '</button>').join('') + '</div>' +
    '<p style="margin:10px 0 0;font-size:11px;line-height:1.5;color:var(--ink2)">Switching target recompiles. Only JavaScript runs in the browser.</p></div>';

  return target + groups.map(g =>
    '<div style="padding:10px;border-bottom:1px solid var(--line)">' +
    '<div style="font-size:11px;font-weight:700;letter-spacing:.06em;text-transform:uppercase;color:var(--ink3);margin-bottom:6px">' + g.group + '</div>' +
    g.items.map(s => {
      const on = !!flags[s.id];
      return '<label data-flag="' + s.id + '" onmouseenter="this.style.background=\'var(--surface2)\'" onmouseleave="this.style.background=\'transparent\'" style="display:grid;grid-template-columns:32px 1fr;gap:10px;padding:7px 6px;border-radius:8px;cursor:pointer">' +
        '<span style="margin-top:2px;width:28px;height:17px;border-radius:9px;background:' + (on ? 'var(--accent)' : 'var(--line)') + ';position:relative;display:block;transition:background .15s">' +
        '<span style="position:absolute;top:2px;left:' + (on ? '13px' : '2px') + ';width:13px;height:13px;border-radius:50%;background:var(--surface);transition:left .15s"></span></span>' +
        '<span><span style="display:block;font-size:12.5px;font-weight:600;color:var(--ink)">' + s.label + '</span>' +
        '<span style="display:block;font-size:11px;color:var(--ink2);line-height:1.45;margin-top:1px">' + s.help + '</span></span></label>';
    }).join('') + '</div>').join('');
}

export function statsHtml(stats) {
  return '<div style="padding:12px 10px">' +
    '<div style="display:grid;gap:8px;margin-bottom:14px">' + stats.phases.map((p, i) => {
      const last = i === stats.phases.length - 1;
      return '<div style="display:flex;align-items:center;gap:10px;font-size:12px' + (last ? ';font-weight:700;padding-top:8px;border-top:1px solid var(--line)' : '') + '">' +
        '<span style="flex:none;width:92px;color:var(--ink2)">' + p[0] + '</span>' +
        '<span style="flex:1;height:6px;border-radius:3px;background:var(--surface2);overflow:hidden"><span style="display:block;height:100%;width:' + p[2] + '%;background:' + (last ? 'var(--accent)' : 'var(--lime)') + '"></span></span>' +
        '<span style="flex:none;' + mono + ';font-size:11.5px;color:var(--ink)">' + p[1] + '</span></div>';
    }).join('') + '</div>' +
    '<div style="display:grid;grid-template-columns:1fr 1fr;gap:8px">' + stats.facts.map(f =>
      '<div style="border:1px solid var(--line);border-radius:8px;padding:9px 10px"><div style="font-size:11px;color:var(--ink2)">' + f[0] + '</div>' +
      '<div style="' + mono + ';font-size:16px;font-weight:700;margin-top:2px;color:var(--ink)">' + f[1] + '</div></div>').join('') + '</div></div>';
}

export function aboutHtml(rows) {
  return '<div style="padding:12px 10px;display:grid;gap:12px">' +
    '<p style="margin:0;font-size:12.5px;line-height:1.6;color:var(--ink2)">The REPL compiles F# to JavaScript entirely in your browser. Nothing leaves the page unless you share a snippet.</p>' +
    '<div style="display:grid;gap:5px">' + rows.map(r =>
      '<div style="display:flex;justify-content:space-between;gap:12px;font-size:12px;padding:5px 0;border-bottom:1px solid var(--line)">' +
      '<span style="color:var(--ink2)">' + r[0] + '</span><span style="' + mono + ';font-size:11.5px;color:var(--ink)">' + r[1] + '</span></div>').join('') + '</div>' +
    '<div style="display:grid;gap:6px;font-size:12.5px"><a href="https://fable.io/docs/">Documentation</a>' +
    '<a href="https://github.com/fable-compiler/Fable">Source on GitHub</a>' +
    '<a href="https://github.com/fable-compiler/Fable/issues/new">Report an issue</a></div></div>';
}

export const ICONS = {
  book: '<svg width="20" height="20" viewBox="0 0 20 20" fill="none"><path d="M3.5 4.2c2.2-1 4.3-1 6.5.6 2.2-1.6 4.3-1.6 6.5-.6v10.4c-2.2-1-4.3-1-6.5.6-2.2-1.6-4.3-1.6-6.5-.6z" stroke="currentColor" stroke-width="1.4" stroke-linejoin="round"/><path d="M10 4.8v10.4" stroke="currentColor" stroke-width="1.3"/></svg>',
  sliders: '<svg width="20" height="20" viewBox="0 0 20 20" fill="none"><path d="M4 6h12M4 10h12M4 14h12" stroke="currentColor" stroke-width="1.4" stroke-linecap="round"/><circle cx="8" cy="6" r="2.1" fill="var(--surface)" stroke="currentColor" stroke-width="1.4"/><circle cx="13" cy="10" r="2.1" fill="var(--surface)" stroke="currentColor" stroke-width="1.4"/><circle cx="7" cy="14" r="2.1" fill="var(--surface)" stroke="currentColor" stroke-width="1.4"/></svg>',
  stats: '<svg width="20" height="20" viewBox="0 0 20 20" fill="none"><path d="M4 16V9M8.7 16V4M13.3 16v-5M17 16H3" stroke="currentColor" stroke-width="1.5" stroke-linecap="round"/></svg>',
  info: '<svg width="20" height="20" viewBox="0 0 20 20" fill="none"><circle cx="10" cy="10" r="7" stroke="currentColor" stroke-width="1.4"/><path d="M10 9v4.5M10 6.6v.9" stroke="currentColor" stroke-width="1.6" stroke-linecap="round"/></svg>',
  play: '<svg width="11" height="11" viewBox="0 0 12 12"><path d="M2 1.5 10.5 6 2 10.5z" fill="currentColor"/></svg>'
};
