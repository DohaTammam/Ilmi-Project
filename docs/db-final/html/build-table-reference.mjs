#!/usr/bin/env node
// Builds ilmi-table-reference.html from ../db-table-reference.md (the single source of truth)
// and cross-checks it against ../db-final-design.md.
//
// Usage (from any folder):
//   node docs/db-final/html/build-table-reference.mjs            build + checks
//   node docs/db-final/html/build-table-reference.mjs --browser  also open the page in headless Chrome/Edge
//                                                                and confirm the script runs without errors
// No dependencies besides Node.js 18+.

import fs from 'node:fs';
import os from 'node:os';
import path from 'node:path';
import { execFileSync } from 'node:child_process';
import { fileURLToPath, pathToFileURL } from 'node:url';

const HERE = path.dirname(fileURLToPath(import.meta.url));
const SRC = path.resolve(HERE, '..', 'db-table-reference.md');
// ILMI_DESIGN_MD / ILMI_HTML_OUT let you point the checks at another copy (used to test the checks themselves)
const DESIGN = process.env.ILMI_DESIGN_MD || path.resolve(HERE, '..', 'db-final-design.md');
const OUT = process.env.ILMI_HTML_OUT || path.resolve(HERE, 'ilmi-table-reference.html');

const MODULE_COLORS = {
  platform: ['#0f766e', '#2dd4bf'],
  users: ['#4338ca', '#a5b4fc'],
  notifications: ['#b45309', '#fbbf24'],
  family: ['#be123c', '#fb7185'],
  cms: ['#15803d', '#4ade80'],
  support: ['#0369a1', '#38bdf8'],
};

// ---------------------------------------------------------------- Markdown parsing

function splitRow(line) {
  let s = line.trim();
  if (s.startsWith('|')) s = s.slice(1);
  if (s.endsWith('|')) s = s.slice(0, -1);
  // split on pipes that are not inside a code span
  const cells = [];
  let cur = '', inCode = false;
  for (const ch of s) {
    if (ch === '`') inCode = !inCode;
    if (ch === '|' && !inCode) { cells.push(cur.trim()); cur = ''; } else cur += ch;
  }
  cells.push(cur.trim());
  return cells;
}

const isSep = (l) => /^\s*\|?\s*:?-{3,}:?\s*(\|\s*:?-{3,}:?\s*)*\|?\s*$/.test(l);

/** Parse markdown into blocks with their source line numbers (1-based). */
function parseBlocks(text) {
  const lines = text.replace(/\r\n?/g, '\n').split('\n');
  const blocks = [];
  let i = 0;
  while (i < lines.length) {
    const line = lines[i];
    if (!line.trim()) { i++; continue; }
    const h = /^(#{1,6})\s+(.*)$/.exec(line);
    if (h) { blocks.push({ type: 'heading', level: h[1].length, text: h[2].trim(), line: i + 1 }); i++; continue; }
    if (/^---\s*$/.test(line)) { blocks.push({ type: 'hr', line: i + 1 }); i++; continue; }
    if (line.trim().startsWith('|') && i + 1 < lines.length && isSep(lines[i + 1])) {
      const start = i;
      const header = splitRow(line);
      i += 2;
      const rows = [];
      while (i < lines.length && lines[i].trim().startsWith('|')) { rows.push(splitRow(lines[i])); i++; }
      blocks.push({ type: 'table', header, rows, line: start + 1 });
      continue;
    }
    if (/^\s*[*-]\s+/.test(line)) {
      const start = i;
      const items = [];
      while (i < lines.length && /^\s*[*-]\s+/.test(lines[i])) { items.push(lines[i].replace(/^\s*[*-]\s+/, '')); i++; }
      blocks.push({ type: 'list', items, line: start + 1 });
      continue;
    }
    const start = i;
    const para = [];
    while (i < lines.length && lines[i].trim() && !/^(#{1,6})\s/.test(lines[i]) && !/^---\s*$/.test(lines[i]) &&
           !/^\s*[*-]\s+/.test(lines[i]) && !(lines[i].trim().startsWith('|') && i + 1 < lines.length && isSep(lines[i + 1]))) {
      para.push(lines[i]); i++;
    }
    blocks.push({ type: 'para', lines: para, line: start + 1 });
  }
  return { blocks, lines };
}

// ---------------------------------------------------------------- inline rendering

const esc = (s) => String(s).replace(/&/g, '&amp;').replace(/</g, '&lt;').replace(/>/g, '&gt;').replace(/"/g, '&quot;');

function fixHref(u) {
  if (/^[a-z]+:/i.test(u) || u.startsWith('#') || u.startsWith('/')) return u;
  return '../' + u; // the page lives one folder below the .md files
}

const unrendered = []; // anything we could not render faithfully

/**
 * opts.badges: wrap PK/FK/UQ/CHECK/IX, "logical →", "computed PERSISTED" in badges
 * opts.identity: turn *(Identity...)* into an Identity badge
 */
function inline(md, opts = {}) {
  const slots = [];
  const put = (html) => `\u0000${slots.push(html) - 1}\u0001`;
  let s = md;
  s = s.replace(/`([^`]+)`/g, (_, c) => put(`<code>${esc(c)}</code>`));
  if (opts.identity) s = s.replace(/\*\((Identity[^)]*)\)\*/g, (_, t) => put(`<span class="badge b-identity" title="Defined and maintained by ASP.NET Core Identity">(${esc(t)})</span>`));
  s = s.replace(/\[([^\]]+)\]\(([^)\s]+)\)/g, (_, t, u) => put(`<a href="${esc(fixHref(u))}">${inline(t)}</a>`));
  s = esc(s);
  if (opts.badges) {
    s = s.replace(/logical →/g, () => put('<span class="badge b-logical" title="Cross-module reference: stores the Id, no foreign key">logical →</span>'));
    s = s.replace(/computed PERSISTED/g, () => put('<span class="badge b-computed" title="Calculated by SQL Server and stored">computed PERSISTED</span>'));
    s = s.replace(/\b(PK|FK|UQ|CHECK|IX)\b/g, (_, k) => put(`<span class="badge b-${k.toLowerCase()}">${k}</span>`));
  }
  s = s.replace(/~~(.+?)~~/g, '<del>$1</del>');
  s = s.replace(/\*\*(.+?)\*\*/g, '<strong>$1</strong>');
  s = s.replace(/(^|[^*\w])\*(?!\s)([^*]+?)\*(?!\w)/g, '$1<em>$2</em>');
  const restore = (x) => x.replace(/\u0000(\d+)\u0001/g, (_, n) => restore(slots[+n]));
  s = restore(s);
  if (/[*_]{2}|(^|\s)\*\S/.test(s.replace(/<code>[\s\S]*?<\/code>/g, ''))) unrendered.push(md);
  return s;
}

// ---------------------------------------------------------------- block rendering

function renderPara(b) {
  return `<p>${b.lines.map((l) => {
    const m = /^\*\*(Purpose|Relationships|Indexes|Index|What this is|What this is not|Scope|Constraint [^:*]+):\*\*/.exec(l);
    const cls = m ? ` class="lead-${m[1].split(' ')[0].toLowerCase()}"` : '';
    return `<span${cls}>${inline(l)}</span>`;
  }).join('<br>')}</p>`;
}

function renderList(b) {
  return `<ul>${b.items.map((it) => `<li>${inline(it)}</li>`).join('')}</ul>`;
}

const isColumnTable = (t) => /^column$/i.test(t.header[0]);

function genericTable(t, { badgeFirstCol = false } = {}) {
  const head = t.header.map((h) => `<th>${inline(h)}</th>`).join('');
  const body = t.rows.map((r) => `<tr>${r.map((c, i) => `<td>${inline(c, { badges: badgeFirstCol && i === 0 })}</td>`).join('')}</tr>`).join('');
  return `<div class="scroll"><table class="grid"><thead><tr>${head}</tr></thead><tbody>${body}</tbody></table></div>`;
}

function columnNames(cell) {
  const names = [...cell.matchAll(/`([a-z_][a-z0-9_]*)`/g)].map((m) => m[1]);
  return names.length ? names : [cell.replace(/[`*]/g, '').trim()];
}

function columnTable(header, rows, { allIdentity = false } = {}) {
  const idx = (re) => header.findIndex((h) => re.test(h));
  const keyI = idx(/key/i), typeI = idx(/^type/i), nullI = idx(/null/i), whyI = header.length - 1;
  const head = header.map((h, i) => `<th class="${i === 0 ? 'c-name' : i === whyI ? 'c-why' : ''}">${inline(h)}</th>`).join('');
  const body = rows.map((r) => {
    const key = r[keyI] ?? '', why = r[whyI] ?? '';
    const identity = allIdentity || /\*\(Identity/.test(why);
    const logical = /logical →/.test(key);
    const computed = /computed PERSISTED/.test(key) || /computed PERSISTED/.test(r[typeI] ?? '');
    const kind = identity ? 'identity' : logical ? 'logical' : 'custom';
    const cells = r.map((c, i) => {
      let html;
      if (i === nullI) html = `<span class="null null-${/^yes$/i.test(c) ? 'yes' : /^no$/i.test(c) ? 'no' : 'other'}">${inline(c)}</span>`;
      else html = inline(c, { badges: i === keyI || i === typeI, identity: i === whyI });
      const lbl = esc(header[i].replace(/[`*]/g, ''));
      return `<td data-label="${lbl}"${i === 0 ? ' class="c-name"' : ''}>${html}</td>`;
    }).join('');
    const kindBadge = identity && allIdentity ? '<span class="badge b-identity sm" title="This table is created by ASP.NET Core Identity">Identity table</span>' : '';
    return `<tr class="col-row k-${kind}${computed ? ' k-computed' : ''}">${cells.replace('</td>', kindBadge + '</td>')}</tr>`;
  }).join('');
  return `<div class="scroll"><table class="grid cols"><thead><tr>${head}</tr></thead><tbody>${body}</tbody></table></div>`;
}

function renderBlocks(list, ctx = {}) {
  return list.map((b) => {
    if (b.type === 'para') return renderPara(b);
    if (b.type === 'list') return renderList(b);
    if (b.type === 'table') return isColumnTable(b) ? columnTable(b.header, b.rows) : genericTable(b, ctx);
    if (b.type === 'hr') return '';
    if (b.type === 'heading') return `<h4>${inline(b.text)}</h4>`;
    unrendered.push(JSON.stringify(b));
    return '';
  }).join('\n');
}

// ---------------------------------------------------------------- structure

const src = fs.readFileSync(SRC, 'utf8');
const { blocks } = parseBlocks(src);

const doc = { title: '', intro: [], sections: [] };
let sec = null, sub = null;
for (const b of blocks) {
  if (b.type === 'heading' && b.level === 1) { doc.title = b.text; continue; }
  if (b.type === 'heading' && b.level === 2) { sec = { heading: b.text, line: b.line, intro: [], subs: [] }; doc.sections.push(sec); sub = null; continue; }
  if (b.type === 'heading' && b.level === 3) { sub = { heading: b.text, line: b.line, blocks: [] }; sec.subs.push(sub); continue; }
  if (b.type === 'hr') continue;
  if (sub) sub.blocks.push(b); else if (sec) sec.intro.push(b); else doc.intro.push(b);
}

function moduleInfo(heading) {
  const m = /^(\d+)\.\s+Module\s+(.+?)\s+\(schema `([a-z_]+)`\),\s*(\d+)\s+tables?/.exec(heading);
  return m ? { order: +m[1], name: m[2], schema: m[3], stated: +m[4] } : null;
}

const cards = []; // every table card, for checks and overview

function tableCard(sub, mod) {
  const nameM = /`([a-z_]+\.[a-z_]+)`/.exec(sub.heading);
  const full = nameM[1];
  const removed = /~~/.test(sub.heading) || /\bremoved\b/i.test(sub.heading);
  const tentative = /\(tentative\)/i.test(sub.heading);
  const conditional = /\(conditional\)/i.test(sub.heading);
  const num = (/^(\d+\.\d+)/.exec(sub.heading) || [])[1] || '';
  const suffix = sub.heading.replace(/^\d+\.\d+\s+/, '').replace(/~~`[^`]+`~~|`[^`]+`/, '').trim();
  const firstPara = sub.blocks.find((b) => b.type === 'para');
  const identityBased = !removed && (/ASP\.NET Core Identity/.test(sub.heading) || (firstPara && /ASP\.NET Core Identity/.test(firstPara.lines.join(' '))));
  const colTable = sub.blocks.find((b) => b.type === 'table' && isColumnTable(b));
  const anyTable = colTable || sub.blocks.find((b) => b.type === 'table');
  const card = {
    id: 't-' + full.replace('.', '-'), full, num, mod, removed, tentative, conditional, identityBased,
    srcRows: countSourceRows(anyTable), kindOfRows: colTable ? 'columns' : 'mapping rows',
    nCols: colTable ? colTable.rows.reduce((n, r) => n + columnNames(r[0]).length, 0) : 0,
  };
  cards.push(card);
  const badges = [
    removed && '<span class="badge b-removed">Removed in revision 2</span>',
    tentative && '<span class="badge b-tentative">Tentative</span>',
    conditional && '<span class="badge b-conditional">Conditional</span>',
    identityBased && '<span class="badge b-identity">ASP.NET Core Identity</span>',
  ].filter(Boolean).join('');
  const count = colTable ? `${card.nCols} column${card.nCols === 1 ? '' : 's'}` : 'no columns (mapping only)';
  return `<!--card:${card.id}-->
<details class="card table-card searchable${removed ? ' is-removed' : ''}" id="${card.id}" open>
<summary><span class="num">${esc(num)}</span><span class="tname">${removed ? '<del>' : ''}<span class="schema">${esc(full.split('.')[0])}.</span>${esc(full.split('.')[1])}${removed ? '</del>' : ''}</span>${suffix ? `<span class="suffix">${inline(suffix)}</span>` : ''}<span class="meta"><span class="modchip">${esc(mod.name)}</span>${badges}<span class="count">${count}</span></span></summary>
<div class="card-body">
${renderBlocks(sub.blocks)}
</div>
</details>
<!--/card:${card.id}-->`;
}

function countSourceRows(tableBlock) {
  return tableBlock ? tableBlock.rows.length : 0;
}

// 2.17: one markdown table that describes several tables -> one card per table
function identityGroupCards(sub, mod) {
  const t = sub.blocks.find((b) => b.type === 'table');
  const groups = [];
  for (const r of t.rows) {
    if (r[0]) groups.push({ label: r[0], rows: [] });
    groups.at(-1).rows.push(r.slice(1));
  }
  const header = t.header.slice(1);
  const intro = sub.blocks.filter((b) => b !== t);
  const num = (/^(\d+\.\d+)/.exec(sub.heading) || [])[1];
  let html = `<div class="subsection searchable" id="s-${num.replace('.', '-')}"><h3><span class="num">${esc(num)}</span> ${inline(sub.heading.replace(/^\d+\.\d+\s+/, ''))}</h3>${renderBlocks(intro)}
<p class="note">The source describes these ${groups.length} tables in one Markdown table (section ${esc(num)}); each one is shown as its own card below, with its rows unchanged.</p></div>`;
  for (const g of groups) {
    const full = /`([a-z_]+\.[a-z_]+)`/.exec(g.label)[1];
    const origin = (/\(`([^`]+)`\)/.exec(g.label) || [])[1] || '';
    const card = { id: 't-' + full.replace('.', '-'), full, num, mod, removed: false, identityBased: true, srcRows: g.rows.length, kindOfRows: 'columns', nCols: g.rows.length, group: true };
    cards.push(card);
    html += `
<!--card:${card.id}-->
<details class="card table-card searchable" id="${card.id}" open>
<summary><span class="num">${esc(num)}</span><span class="tname"><span class="schema">${esc(full.split('.')[0])}.</span>${esc(full.split('.')[1])}</span>${origin ? `<span class="suffix">(<code>${esc(origin)}</code>)</span>` : ''}<span class="meta"><span class="modchip">${esc(mod.name)}</span><span class="badge b-identity">ASP.NET Core Identity</span><span class="badge b-empty">Empty in Phase 1</span><span class="count">${g.rows.length} columns</span></span></summary>
<div class="card-body">
<p><span class="lead-purpose"><strong>Source row label:</strong> ${inline(g.label)}</span></p>
${columnTable(header, g.rows, { allIdentity: true })}
</div>
</details>
<!--/card:${card.id}-->`;
  }
  return html;
}

function plainSubsection(sub, id, ctx = {}) {
  return `<details class="card guide-card searchable" id="${id}" open><summary><span class="tname plain">${inline(sub.heading)}</span></summary><div class="card-body">${renderBlocks(sub.blocks, ctx)}</div></details>`;
}

const modules = [];
let mainHtml = '';
let navHtml = '';

for (const s of doc.sections) {
  const mod = moduleInfo(s.heading);
  if (mod) {
    modules.push(mod);
    const [light, dark] = MODULE_COLORS[mod.schema] || ['#475569', '#cbd5e1'];
    const secId = 'm-' + mod.schema;
    let inner = '';
    for (const sub of s.subs) {
      if (/`[a-z_]+\.[a-z_]+`/.test(sub.heading) && !/^\d+\.\d+\s+Identity tables/.test(sub.heading)) inner += tableCard(sub, mod);
      else if (sub.blocks.some((b) => b.type === 'table' && b.header[0] === 'Table')) inner += identityGroupCards(sub, mod);
      else inner += plainSubsection(sub, 's-' + sub.heading.split(' ')[0].replace('.', '-'));
    }
    mod.rendered = cards.filter((c) => c.mod === mod && !c.removed).length;
    mod.removed = cards.filter((c) => c.mod === mod && c.removed).length;
    mainHtml += `
<section class="module" id="${secId}" style="--acc-l:${light};--acc-d:${dark}">
<div class="module-head searchable"><h2><span class="order">${mod.order}</span>${esc(mod.name)} <span class="schema-tag">schema <code>${esc(mod.schema)}</code></span></h2>
<p class="module-sub">${inline(s.heading)}</p>${renderBlocks(s.intro)}</div>
${inner}
</section>`;
    navHtml += `<a href="#${secId}" style="--acc-l:${light};--acc-d:${dark}">${esc(mod.name)}</a>`;
  } else {
    const id = /^0\./.test(s.heading) ? 'how-to-read' : /^7\./.test(s.heading) ? 'cross-module' : 's-' + s.heading.split('.')[0];
    let inner = renderBlocks(s.intro);
    for (const sub of s.subs) inner += plainSubsection(sub, 's-' + sub.heading.split(' ')[0].replace('.', '-'), { badgeFirstCol: /^0\.1/.test(sub.heading) });
    const wrap = s.subs.length ? inner : `<div class="card guide-card searchable static"><div class="card-body">${inner}</div></div>`;
    mainHtml += `<section class="plain-section" id="${id}"><h2>${inline(s.heading)}</h2>${wrap}</section>`;
  }
}

// ---------------------------------------------------------------- overview

const totalActive = cards.filter((c) => !c.removed).length;
const totalRemoved = cards.filter((c) => c.removed).length;
const overview = `
<section id="overview" class="plain-section">
<h2>Modules</h2>
<p class="muted">Build order, schema and number of tables. ${totalActive} tables in ${modules.length} modules${totalRemoved ? `, plus ${totalRemoved} removed table shown struck through` : ''}.</p>
<div class="mod-grid">
${modules.map((m) => {
  const [l, d] = MODULE_COLORS[m.schema] || ['#475569', '#cbd5e1'];
  const list = cards.filter((c) => c.mod === m).map((c) => `<a href="#${c.id}" class="${c.removed ? 'rm' : ''}">${esc(c.full.split('.')[1])}</a>`).join('');
  return `<div class="mod-card" style="--acc-l:${l};--acc-d:${d}"><a class="mod-link" href="#m-${m.schema}"><span class="order">${m.order}</span><span class="mname">${esc(m.name)}</span></a>
<div class="mod-facts"><span>schema <code>${esc(m.schema)}</code></span><span><strong>${m.rendered}</strong> table${m.rendered === 1 ? '' : 's'}${m.removed ? ` + ${m.removed} removed` : ''}</span></div>
<details class="mod-tables"><summary>Tables</summary><div class="tlist">${list}</div></details></div>`;
}).join('\n')}
</div>
<div class="legend">
<span class="legend-title">Legend</span>
<span><span class="swatch sw-identity"></span>Column from ASP.NET Core Identity</span>
<span><span class="swatch sw-custom"></span>Custom column</span>
<span><span class="swatch sw-logical"></span>Logical cross-module reference (no FK)</span>
<span class="badge b-pk">PK</span><span class="badge b-fk">FK</span><span class="badge b-uq">UQ</span><span class="badge b-check">CHECK</span><span class="badge b-ix">IX</span><span class="badge b-logical">logical →</span><span class="badge b-computed">computed PERSISTED</span><span class="badge b-identity">(Identity)</span><span class="badge b-removed">Removed</span><span class="badge b-tentative">Tentative</span><span class="badge b-conditional">Conditional</span>
</div>
</section>`;

// ---------------------------------------------------------------- page

const css = `
:root{--bg:#f7f7f5;--surface:#fff;--surface-2:#f1f1ee;--text:#1c1c1a;--muted:#5d5d58;--border:#dcdcd6;--code-bg:#efeee9;
--pk:#92400e;--pk-bg:#fdecc8;--fk:#1d4ed8;--fk-bg:#dbe6fe;--uq:#0f766e;--uq-bg:#ccf2ea;--check:#4b5563;--check-bg:#e5e7eb;--ix:#475569;--ix-bg:#e2e8f0;
--logical:#c2410c;--logical-bg:#ffe3d1;--computed:#0e7490;--computed-bg:#cff4fb;--identity:#6d28d9;--identity-bg:#ede4fe;--identity-row:#f6f1ff;
--removed:#b91c1c;--removed-bg:#fde2e2;--tentative:#a16207;--tentative-bg:#fdf1c7;--conditional:#7c5c00;--conditional-bg:#f4ead0;--empty:#475569;--empty-bg:#e9edf2;
--hit:#fff4b8;--acc:var(--acc-l,#475569);--shadow:0 1px 2px rgba(0,0,0,.06)}
@media (prefers-color-scheme:dark){:root{--bg:#141414;--surface:#1d1d1c;--surface-2:#262624;--text:#ececea;--muted:#a3a39d;--border:#363633;--code-bg:#2b2b29;
--pk:#fcd38d;--pk-bg:#4a3410;--fk:#a9c2ff;--fk-bg:#1d2d55;--uq:#7ee6d4;--uq-bg:#123d37;--check:#d1d5db;--check-bg:#374151;--ix:#cbd5e1;--ix-bg:#334155;
--logical:#ffb38a;--logical-bg:#4d2511;--computed:#8ae6f7;--computed-bg:#113d47;--identity:#c9b1ff;--identity-bg:#35245a;--identity-row:#231d31;
--removed:#fca5a5;--removed-bg:#4c1a1a;--tentative:#fcd96b;--tentative-bg:#45380f;--conditional:#ead08a;--conditional-bg:#3d3418;--empty:#cbd5e1;--empty-bg:#2d3540;
--hit:#4a4214;--acc:var(--acc-d,#cbd5e1);--shadow:none}}
*{box-sizing:border-box}
html{scroll-padding-top:var(--hdr,140px)}
body{margin:0;background:var(--bg);color:var(--text);font:15px/1.55 system-ui,-apple-system,"Segoe UI",Roboto,Helvetica,Arial,sans-serif}
code{font-family:ui-monospace,SFMono-Regular,Consolas,"Liberation Mono",monospace;font-size:.88em;background:var(--code-bg);padding:.05em .35em;border-radius:4px;overflow-wrap:anywhere}
a{color:inherit;text-decoration-color:color-mix(in srgb,currentColor 40%,transparent);text-underline-offset:2px}
a:hover{text-decoration-color:currentColor}
header.top{position:sticky;top:0;z-index:20;background:color-mix(in srgb,var(--bg) 92%,transparent);backdrop-filter:blur(8px);border-bottom:1px solid var(--border)}
.top-inner{max-width:1200px;margin:0 auto;padding:10px 16px;display:flex;flex-wrap:wrap;gap:8px 16px;align-items:center}
.brand{font-weight:650;font-size:15px;white-space:nowrap}
.brand small{font-weight:400;color:var(--muted);margin-left:6px}
nav.mods{display:flex;gap:4px;overflow-x:auto;flex:1 1 100%;order:3;scrollbar-width:thin;padding-bottom:2px}
nav.mods a{white-space:nowrap;text-decoration:none;font-size:13px;padding:3px 10px;border-radius:999px;border:1px solid var(--border);background:var(--surface)}
nav.mods a.mod{border-color:color-mix(in srgb,var(--acc) 55%,var(--border));color:var(--acc);font-weight:600}
.tools{display:flex;gap:6px;align-items:center;flex:1 1 360px}
.tools input{flex:1;min-width:0;font:inherit;font-size:14px;padding:6px 10px;border:1px solid var(--border);border-radius:8px;background:var(--surface);color:var(--text)}
.tools button{font:inherit;font-size:13px;padding:6px 10px;border:1px solid var(--border);border-radius:8px;background:var(--surface);color:var(--text);cursor:pointer;white-space:nowrap}
.tools button:hover{background:var(--surface-2)}
.status{font-size:12.5px;color:var(--muted);min-width:7em}
main{max-width:1200px;margin:0 auto;padding:16px 16px 64px}
h1{font-size:26px;line-height:1.25;margin:12px 0 8px}
h2{font-size:20px;margin:36px 0 10px}
.intro p{margin:6px 0;color:var(--text)}
.muted{color:var(--muted)}
.mod-grid{display:grid;grid-template-columns:repeat(auto-fill,minmax(240px,1fr));gap:10px}
.mod-card{background:var(--surface);border:1px solid var(--border);border-top:3px solid var(--acc);border-radius:10px;padding:10px 12px;box-shadow:var(--shadow)}
.mod-link{display:flex;align-items:center;gap:8px;text-decoration:none;font-weight:650;font-size:16px}
.order{display:inline-grid;place-items:center;width:24px;height:24px;border-radius:50%;background:var(--acc);color:var(--bg);font-size:13px;font-weight:700;flex:none}
.mod-facts{display:flex;justify-content:space-between;gap:8px;font-size:13px;color:var(--muted);margin-top:6px}
.mod-facts strong{color:var(--text)}
.mod-tables summary{font-size:12.5px;color:var(--muted);cursor:pointer;margin-top:4px}
.tlist{display:flex;flex-wrap:wrap;gap:4px;margin-top:6px}
.tlist a{font-size:12px;font-family:ui-monospace,Consolas,monospace;padding:1px 6px;border-radius:5px;background:var(--surface-2);text-decoration:none}
.tlist a.rm{text-decoration:line-through;color:var(--muted)}
.legend{display:flex;flex-wrap:wrap;gap:6px 12px;align-items:center;margin-top:12px;font-size:12.5px;color:var(--muted);background:var(--surface);border:1px solid var(--border);border-radius:10px;padding:8px 12px}
.legend-title{font-weight:650;color:var(--text)}
.swatch{display:inline-block;width:12px;height:12px;border-radius:3px;vertical-align:-1px;margin-right:5px;border:1px solid var(--border)}
.sw-identity{background:var(--identity-row);border-left:4px solid var(--identity)}
.sw-custom{background:var(--surface)}
.sw-logical{background:var(--surface);border:2px dashed var(--logical)}
.badge{display:inline-block;font-size:11px;line-height:1.5;font-weight:650;letter-spacing:.02em;padding:0 6px;border-radius:5px;white-space:nowrap;vertical-align:1px;font-style:normal}
.badge.sm{font-size:10px;margin-left:6px}
.b-pk{color:var(--pk);background:var(--pk-bg)}.b-fk{color:var(--fk);background:var(--fk-bg)}.b-uq{color:var(--uq);background:var(--uq-bg)}
.b-check{color:var(--check);background:var(--check-bg)}.b-ix{color:var(--ix);background:var(--ix-bg)}.b-logical{color:var(--logical);background:var(--logical-bg)}
.b-computed{color:var(--computed);background:var(--computed-bg)}.b-identity{color:var(--identity);background:var(--identity-bg)}
.b-removed{color:var(--removed);background:var(--removed-bg)}.b-tentative{color:var(--tentative);background:var(--tentative-bg)}
.b-conditional{color:var(--conditional);background:var(--conditional-bg)}.b-empty{color:var(--empty);background:var(--empty-bg)}
.module{margin-top:28px}
.module-head h2{display:flex;align-items:center;gap:10px;flex-wrap:wrap;margin-bottom:2px;color:var(--acc)}
.module-head h2 .order{width:28px;height:28px;font-size:14px}
.schema-tag{font-size:13px;font-weight:500;color:var(--muted)}
.module-sub{margin:0 0 6px;font-size:13px;color:var(--muted)}
.card{background:var(--surface);border:1px solid var(--border);border-radius:10px;margin:12px 0;box-shadow:var(--shadow)}
.module .card{border-left:4px solid var(--acc)}
.card>summary{cursor:pointer;list-style:none;padding:10px 14px;display:flex;flex-wrap:wrap;align-items:baseline;gap:4px 10px}
.card>summary::-webkit-details-marker{display:none}
.card>summary::before{content:"▸";color:var(--muted);transition:transform .15s;display:inline-block;width:10px}
.card[open]>summary::before{transform:rotate(90deg)}
.card>summary .num{color:var(--muted);font-size:13px;font-variant-numeric:tabular-nums}
.tname{font-family:ui-monospace,SFMono-Regular,Consolas,monospace;font-weight:700;font-size:16px;overflow-wrap:anywhere}
.tname.plain{font-family:inherit;font-weight:650;font-size:15.5px}
.tname .schema{color:var(--muted);font-weight:500}
.suffix{font-size:13px;color:var(--muted)}
.meta{display:flex;flex-wrap:wrap;gap:6px;align-items:center;margin-left:auto}
.modchip{font-size:11.5px;color:var(--acc);border:1px solid color-mix(in srgb,var(--acc) 45%,transparent);border-radius:999px;padding:0 8px}
.count{font-size:12px;color:var(--muted)}
.card-body{padding:0 14px 12px}
.card-body p{margin:8px 0}
.lead-purpose strong,.lead-relationships strong,.lead-indexes strong,.lead-index strong{color:var(--acc)}
.is-removed{opacity:.85;border-style:dashed}
.is-removed .tname{color:var(--removed)}
.note{font-size:13px;color:var(--muted);font-style:italic}
.subsection{margin:18px 0 6px}
.subsection h3{font-size:16px;margin:0 0 4px}
.scroll{overflow-x:auto;-webkit-overflow-scrolling:touch;border:1px solid var(--border);border-radius:8px;margin:8px 0}
table.grid{border-collapse:collapse;width:100%;font-size:13.5px;min-width:640px}
table.grid th{position:sticky;top:0;background:var(--surface-2);text-align:left;font-weight:650;font-size:12.5px;padding:7px 10px;border-bottom:1px solid var(--border);white-space:nowrap}
table.grid td{padding:7px 10px;border-top:1px solid var(--border);vertical-align:top}
table.grid td code{overflow-wrap:normal;word-break:keep-all}
table.grid tr:first-child td{border-top:none}
table.cols td.c-name{white-space:nowrap;font-weight:600}
table.cols td.c-name code{background:none;padding:0;font-size:.92em}
table.cols th.c-why{min-width:300px}
tr.k-identity td{background:var(--identity-row)}
tr.k-identity td:first-child{box-shadow:inset 4px 0 0 var(--identity)}
tr.k-logical td:first-child{box-shadow:inset 4px 0 0 var(--logical)}
tr.k-logical td{background-image:linear-gradient(var(--logical-bg),var(--logical-bg));background-size:100% 0}
tr.k-logical td.c-name code{border-bottom:2px dashed var(--logical)}
tr.hit td{background:var(--hit)!important}
.null{font-size:12px;padding:0 6px;border-radius:5px}
.null-yes{color:var(--muted);border:1px dashed var(--border)}
.null-no{color:var(--text)}
ul{margin:6px 0;padding-left:22px}
li{margin:3px 0}
del{text-decoration-thickness:2px}
.hidden{display:none!important}
footer{max-width:1200px;margin:0 auto;padding:20px 16px 40px;color:var(--muted);font-size:12.5px;border-top:1px solid var(--border)}
@media (max-width:640px){body{font-size:14.5px}h1{font-size:21px}.meta{margin-left:0}.tools{flex-basis:100%;flex-wrap:wrap}.tools input{flex-basis:100%}.status{min-width:0;margin-left:auto}.brand small{display:none}}
`;

const js = `
(function(){
  var errors=[];
  window.addEventListener('error',function(e){errors.push(String(e.message));document.documentElement.setAttribute('data-js-errors',JSON.stringify(errors));});
  var q=document.getElementById('q'), status=document.getElementById('status');
  var items=[].slice.call(document.querySelectorAll('.searchable'));
  var cards=[].slice.call(document.querySelectorAll('.table-card'));
  var modules=[].slice.call(document.querySelectorAll('section.module, section.plain-section'));
  var cache=new Map();
  function text(el){if(!cache.has(el))cache.set(el,el.textContent.toLowerCase().replace(/\\s+/g,' '));return cache.get(el);}
  var openState=null;
  function apply(){
    var term=q.value.trim().toLowerCase().replace(/\\s+/g,' ');
    var hits=0;
    if(term && openState===null){openState=cards.map(function(c){return c.open;});}
    items.forEach(function(el){
      var match=!term||text(el).indexOf(term)!==-1;
      el.classList.toggle('hidden',!match);
      if(el.classList.contains('table-card')){
        if(match)hits++;
        if(term&&match)el.open=true;
        el.querySelectorAll('tr.col-row, tbody tr').forEach(function(tr){tr.classList.toggle('hit',!!term&&tr.textContent.toLowerCase().replace(/\\s+/g,' ').indexOf(term)!==-1);});
      }
    });
    modules.forEach(function(sec){
      if(sec.id==='overview'){sec.classList.toggle('hidden',!!term);return;}
      var visible=sec.querySelector('.searchable:not(.hidden)');
      sec.classList.toggle('hidden',!!term&&!visible);
    });
    if(!term&&openState){cards.forEach(function(c,i){c.open=openState[i];});openState=null;}
    status.textContent=term?(hits+' of '+cards.length+' tables match'):(cards.length+' tables');
    return hits;
  }
  var t;
  q.addEventListener('input',function(){clearTimeout(t);t=setTimeout(apply,80);});
  q.addEventListener('keydown',function(e){if(e.key==='Escape'){q.value='';apply();}});
  document.addEventListener('keydown',function(e){if(e.key==='/'&&document.activeElement!==q){e.preventDefault();q.focus();}});
  function setAll(open){document.querySelectorAll('main details.card').forEach(function(d){d.open=open;});}
  document.getElementById('expand').addEventListener('click',function(){setAll(true);});
  document.getElementById('collapse').addEventListener('click',function(){setAll(false);});
  function hdr(){document.documentElement.style.setProperty('--hdr',(document.querySelector('header.top').offsetHeight+12)+'px');}
  window.addEventListener('resize',hdr);hdr();
  apply();
  if(location.hash==='#selftest'){
    var r={cards:cards.length};
    q.value='mobile_e164';r.searchMobile=apply();
    q.value='zzzz-no-such-text';r.searchNone=apply();
    q.value='';r.afterClear=apply();
    setAll(false);r.closedAfterCollapse=document.querySelectorAll('main details.card:not([open])').length;
    setAll(true);r.openAfterExpand=document.querySelectorAll('main details.card[open]').length;
    r.errors=errors;
    document.documentElement.setAttribute('data-selftest',JSON.stringify(r));
  }
  document.documentElement.setAttribute('data-js-ok','1');
})();
`;

// syntax-check the inline script before writing anything
new Function(js);

const generated = new Date().toISOString().slice(0, 10);
const html = `<!doctype html>
<html lang="en" dir="ltr">
<head>
<meta charset="utf-8">
<meta name="viewport" content="width=device-width, initial-scale=1">
<meta name="color-scheme" content="light dark">
<meta name="generator" content="build-table-reference.mjs from db-table-reference.md">
<title>ilmi table reference</title>
<style>${css}</style>
</head>
<body>
<header class="top"><div class="top-inner">
<div class="brand">ilmi database<small>table and column reference</small></div>
<nav class="mods" aria-label="Sections"><a href="#overview">Overview</a><a href="#how-to-read">How to read</a>${navHtml.replace(/<a /g, '<a class="mod" ')}<a href="#cross-module">Cross-module refs</a></nav>
<div class="tools"><input id="q" type="search" placeholder="Search tables, columns, explanations…  ( / )" aria-label="Search tables, columns and explanations"><button id="expand" type="button">Expand all</button><button id="collapse" type="button">Collapse all</button><span id="status" class="status" aria-live="polite"></span></div>
</div></header>
<main>
<h1>${inline(doc.title)}</h1>
<div class="intro">${renderBlocks(doc.intro)}</div>
${overview}
${mainHtml}
</main>
<footer>Generated ${generated} from <a href="../db-table-reference.md">db-table-reference.md</a> by <code>html/build-table-reference.mjs</code>. Do not edit this file by hand; edit the Markdown and run <code>node docs/db-final/html/build-table-reference.mjs</code>.</footer>
<script>${js}</script>
</body>
</html>
`;

fs.writeFileSync(OUT, html, 'utf8');

// ================================================================ checks

let problems = 0;
const out = [];
const log = (s = '') => out.push(s);

// 1. table counts vs db-final-design.md
const design = fs.readFileSync(DESIGN, 'utf8').replace(/\r\n?/g, '\n');
const totalM = /\*\*(\d+) tables\*\*/.exec(design);
const designTotal = totalM ? +totalM[1] : NaN;
const designMods = {};
for (const m of design.matchAll(/^\|\s*\d+\s*\|\s*([^|]+?)\s*\|\s*`([a-z_]+)`\s*\|[^|]*\|\s*(\d+)/gm)) designMods[m[2]] = +m[3];

log('1. Table count');
log(`   db-final-design.md states ${designTotal} tables; rendered ${totalActive} active table cards + ${totalRemoved} removed (struck through).`);
if (totalActive !== designTotal) { problems++; log(`   MISMATCH: ${totalActive} rendered vs ${designTotal} in the design.`); }
for (const m of modules) {
  const d = designMods[m.schema];
  const okD = d === m.rendered, okS = m.stated === m.rendered;
  if (!okD || !okS) problems++;
  log(`   ${okD && okS ? 'ok ' : 'MISMATCH'} ${m.name.padEnd(18)} rendered ${String(m.rendered).padStart(2)} | reference heading ${String(m.stated).padStart(2)} | design ${d ?? '?'}${m.removed ? ` | +${m.removed} removed` : ''}`);
}

// 2. rows per card: rendered HTML vs raw markdown lines (counted independently of the parser)
log('');
log('2. Rows per table (rendered <tr> vs rows in the source Markdown table)');
const rawLines = src.replace(/\r\n?/g, '\n').split('\n');
function rawCountFor(card) {
  // find the card's heading (or group row) in the raw text and count table lines that follow
  if (card.group) {
    const start = rawLines.findIndex((l) => l.startsWith('| `' + card.full + '`'));
    let n = 1, i = start + 1;
    while (i < rawLines.length && /^\|\s*\|/.test(rawLines[i])) { n++; i++; }
    return n;
  }
  let i = rawLines.findIndex((l) => /^###\s/.test(l) && l.includes('`' + card.full + '`'));
  i++;
  while (i < rawLines.length && !rawLines[i].startsWith('|') && !/^#/.test(rawLines[i])) i++;
  let n = 0;
  i += 2; // header + separator
  while (i < rawLines.length && rawLines[i].startsWith('|')) { n++; i++; }
  return n;
}
let rowIssues = 0;
for (const c of cards) {
  const seg = new RegExp(`<!--card:${c.id}-->([\\s\\S]*?)<!--/card:${c.id}-->`).exec(html)[1];
  const body = /<tbody>([\s\S]*?)<\/tbody>/.exec(seg);
  const rendered = body ? (body[1].match(/<tr[ >]/g) || []).length : 0;
  const raw = rawCountFor(c);
  if (rendered !== raw) { rowIssues++; problems++; log(`   MISMATCH ${c.full}: rendered ${rendered}, source ${raw}`); }
}
log(rowIssues ? '' : `   ok: all ${cards.length} cards render exactly as many rows as their source table.`);
const compound = cards.filter((c) => c.kindOfRows === 'columns' && c.nCols !== c.srcRows);
if (compound.length) log(`   note: ${compound.map((c) => `${c.full} (${c.srcRows} rows = ${c.nCols} columns)`).join('; ')}: one source row lists the 5 shared Cms cache columns together; it is rendered as one row, as in the source.`);

// 3. things the renderer could not handle
log('');
log('3. Markdown not rendered faithfully');
if (unrendered.length) { problems++; [...new Set(unrendered)].forEach((u) => log('   ' + u)); } else log('   none (no leftover Markdown markers in the output).');

// 4. reference vs design: column names, types and nullability
log('');
log('4. db-table-reference.md vs db-final-design.md (column names, types, nullability)');
const norm = (t) => (t || '').replace(/[`*]/g, '').toLowerCase().replace(/collation.*$/, '').replace(/\s+bin2$/, '').replace(/,$/, '').trim();
const typeOf = (t) => { const m = /^([a-z0-9]+(\([a-z0-9]+\))?( identity)?)/.exec(norm(t)); return m ? m[1] : ''; };

const refCols = {};
for (const s of doc.sections) for (const sub of s.subs) {
  const nm = /`([a-z_]+\.[a-z_]+)`/.exec(sub.heading);
  const t = sub.blocks.find((b) => b.type === 'table');
  if (!t) continue;
  if (nm && isColumnTable(t) && !/~~/.test(sub.heading)) {
    const cols = refCols[nm[1]] = {};
    const ti = t.header.findIndex((h) => /^type/i.test(h)), ni = t.header.findIndex((h) => /null/i.test(h));
    for (const r of t.rows) for (const n of columnNames(r[0])) cols[n] = { type: /not fixed|see 5\.0/.test(r[ti]) ? '' : typeOf(r[ti]), nul: /^(yes|no)$/.test(r[ni]) ? r[ni] : '' };
  } else if (t.header[0] === 'Table') {
    let cur;
    for (const r of t.rows) {
      if (r[0]) cur = refCols[/`([a-z_]+\.[a-z_]+)`/.exec(r[0])[1]] = {};
      cur[columnNames(r[1])[0]] = { type: typeOf(r[2]), nul: r[3] };
    }
  }
}

const desCols = {};
const dLines = design.split('\n');
const CACHE = ['source_id', 'source_hash', 'is_published', 'source_updated_at', 'fetched_at'];
function tokens(cell) {
  const res = [];
  for (const m of cell.matchAll(/`([^`]+)`/g)) {
    const parts = m[1].trim().split(/\s+/);
    if (!/^[a-z_][a-z0-9_/]*$/.test(parts[0])) continue;
    let rest = parts.slice(1).join(' ');
    const nul = /\bNULL\b/.test(rest) ? 'yes' : '';
    rest = rest.replace(/\bNULL\b|\bPK\b|\bUQ\b/g, '').trim();
    const names = parts[0].includes('/') ? (() => { const [a, b] = parts[0].split('/'); const base = a.replace(/_[a-z]+$/, '_'); return [a, base + b]; })() : [parts[0]];
    for (const n of names) res.push({ n, type: typeOf(rest), nul });
  }
  return res;
}
for (let i = 0; i < dLines.length; i++) {
  const h = /^#{3,4}\s+([a-z_]+\.[a-z_]+)\b/.exec(dLines[i]);
  if (h) {
    const name = h[1];
    let j = i + 1;
    while (j < dLines.length && !/^#/.test(dLines[j]) && !dLines[j].startsWith('|') && !dLines[j].startsWith('`')) j++;
    const cols = desCols[name] = {};
    if (dLines[j]?.startsWith('`')) { for (const t of tokens(dLines[j])) cols[t.n] = { type: t.type, nul: t.nul }; continue; }
    if (!dLines[j]?.startsWith('|')) continue;
    const head = splitRow(dLines[j]);
    const ti = head.findIndex((x) => /^type/i.test(x)), ni = head.findIndex((x) => /^null/i.test(x));
    for (j += 2; j < dLines.length && dLines[j].startsWith('|'); j++) {
      const r = splitRow(dLines[j]);
      for (const n of r[0].split(',').map((x) => x.trim().replace(/`/g, '')).filter(Boolean)) cols[n] = { type: typeOf(r[ti]), nul: r[ni] };
    }
  }
  const row = /^\|\s*\*\*([a-z_]+)\*\*/.exec(dLines[i]);
  if (row && /## 8\. Module 5: Cms/.test(dLines.slice(0, i).reverse().find((l) => /^## /.test(l)) || '')) {
    const r = splitRow(dLines[i]);
    const cols = desCols['cms.' + row[1]] = {};
    for (const t of tokens(r[1])) cols[t.n] = { type: t.type, nul: t.nul };
    for (const c of CACHE) if (!(row[1] === 'content_pages' && c === 'source_id') && !/translations$/.test(row[1]) && row[1] !== 'onboarding_completions') cols[c] ??= { type: '', nul: '' };
  }
  const idRow = /^\|\s*(users\.[a-z_]+)\s*\|\s*`AspNet/.exec(dLines[i]);
  if (idRow) { const cols = desCols[idRow[1]] = {}; for (const t of tokens(splitRow(dLines[i])[2])) cols[t.n] = { type: t.type, nul: t.nul || 'no?' }; }
}

let diffs = 0;
for (const name of Object.keys(refCols)) {
  const r = refCols[name], d = desCols[name];
  if (!d) { diffs++; log(`   ${name}: not found as a column list in db-final-design.md`); continue; }
  const onlyR = Object.keys(r).filter((k) => !(k in d)), onlyD = Object.keys(d).filter((k) => !(k in r));
  const tdiff = Object.keys(r).filter((k) => k in d && r[k].type && d[k].type && r[k].type !== d[k].type).map((k) => `${k}: ${r[k].type} vs ${d[k].type}`);
  const ndiff = Object.keys(r).filter((k) => k in d && /^(yes|no)$/.test(r[k].nul) && /^(yes|no)$/.test(d[k].nul) && r[k].nul !== d[k].nul).map((k) => `${k}: null ${r[k].nul} vs ${d[k].nul}`);
  if (onlyR.length || onlyD.length || tdiff.length || ndiff.length) {
    diffs++;
    log(`   ${name}:`);
    if (onlyR.length) log(`      only in reference: ${onlyR.join(', ')}`);
    if (onlyD.length) log(`      only in design:    ${onlyD.join(', ')}`);
    if (tdiff.length) log(`      type (reference vs design): ${tdiff.join('; ')}`);
    if (ndiff.length) log(`      nullability (reference vs design): ${ndiff.join('; ')}`);
  }
}
for (const name of Object.keys(desCols)) if (!refCols[name] && !/user_credentials|external_logins/.test(name)) { diffs++; log(`   ${name}: in the design but has no column table in the reference`); }
const comparedCols = Object.keys(refCols).filter((n) => desCols[n]).reduce((s, n) => s + Object.keys(refCols[n]).length, 0);
const typed = Object.keys(refCols).filter((n) => desCols[n]).reduce((s, n) => s + Object.keys(refCols[n]).filter((k) => desCols[n][k]?.type && refCols[n][k].type).length, 0);
log(`   compared ${Object.keys(refCols).filter((n) => desCols[n]).length} tables, ${comparedCols} column names, ${typed} types (where both documents give one).`);
if (!diffs) log('   no differences found.');
log('   (informational: differences here do not fail the build)');

// 5. optional headless browser run
if (process.argv.includes('--browser')) {
  log('');
  log('5. Headless browser check');
  const candidates = process.platform === 'win32'
    ? ['C:/Program Files/Google/Chrome/Application/chrome.exe', 'C:/Program Files (x86)/Google/Chrome/Application/chrome.exe',
       'C:/Program Files (x86)/Microsoft/Edge/Application/msedge.exe', 'C:/Program Files/Microsoft/Edge/Application/msedge.exe']
    : process.platform === 'darwin'
      ? ['/Applications/Google Chrome.app/Contents/MacOS/Google Chrome', '/Applications/Microsoft Edge.app/Contents/MacOS/Microsoft Edge']
      : ['/usr/bin/google-chrome', '/usr/bin/chromium', '/usr/bin/chromium-browser', '/usr/bin/microsoft-edge'];
  const exe = candidates.find((p) => fs.existsSync(p));
  if (!exe) log('   skipped: no Chrome/Edge found.');
  else {
    const profile = fs.mkdtempSync(path.join(os.tmpdir(), 'ilmi-html-check-'));
    try {
      const dom = execFileSync(exe, ['--headless=new', '--disable-gpu', '--no-first-run', `--user-data-dir=${profile}`,
        '--virtual-time-budget=5000', '--dump-dom', pathToFileURL(OUT).href + '#selftest'], { encoding: 'utf8', timeout: 60000, stdio: ['ignore', 'pipe', 'ignore'] });
      const ok = /data-js-ok="1"/.test(dom);
      const err = /data-js-errors="([^"]*)"/.exec(dom);
      const st = /data-selftest="([^"]*)"/.exec(dom);
      const self = st ? JSON.parse(st[1].replace(/&quot;/g, '"')) : null;
      log(`   browser: ${path.basename(exe)}`);
      log(`   script finished: ${ok ? 'yes' : 'NO'}; JavaScript errors: ${err ? err[1].replace(/&quot;/g, '"') : 'none'}`);
      if (self) log(`   self-test: ${JSON.stringify(self)}`);
      const cardsInDom = (dom.match(/class="card table-card/g) || []).length;
      log(`   table cards in the rendered DOM: ${cardsInDom}`);
      if (!ok || err || !self || self.searchNone !== 0 || self.afterClear !== self.cards || self.openAfterExpand < self.cards) problems++;
    } catch (e) { problems++; log('   FAILED to run the browser: ' + e.message.split('\n')[0]); }
    finally { try { fs.rmSync(profile, { recursive: true, force: true }); } catch { /* Chrome may still hold files */ } }
  }
}

console.log(`Wrote ${path.relative(process.cwd(), OUT)} (${(Buffer.byteLength(html) / 1024).toFixed(0)} KB)\n`);
console.log(out.join('\n'));
console.log(`\n${problems ? `${problems} problem(s) found.` : 'All checks passed.'}`);
process.exitCode = problems ? 1 : 0;
