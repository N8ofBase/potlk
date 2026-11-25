// docs/calamities.md: the battle Calamities (a natural 1) and Enhancements (a natural 20) to read and edit.
//   node tools/calamities_doc.mjs export   writes the doc from the prototype (hex-3v3.html)
//   node tools/calamities_doc.mjs check    shows what an import would change, and writes nothing
//   node tools/calamities_doc.mjs import   writes the names and words into every battle prototype (hex-3v3, farluck-battle,
//                                          training-ground), then rebuilds Data/Rules/rules.json and the battle fixtures
// What each one does stays in code (the prototypes' calamity() and enhancement(), and Core/Battle/Bout.cs).
import { readFileSync, writeFileSync } from 'node:fs';
import { join, dirname } from 'node:path';
import { fileURLToPath } from 'node:url';
import { execFileSync } from 'node:child_process';

const ROOT = join(dirname(fileURLToPath(import.meta.url)), '..');
const HTML = join(ROOT, '.claude/skills/path-of-the-light-keeper/prototypes/html');
const PAGES = ['hex-3v3.html', 'farluck-battle.html', 'training-ground.html'].map(f => join(HTML, f));
const DOC = join(ROOT, 'docs/calamities.md');
const FIX = join(ROOT, 'PathOfTheLightKeeper/Assets/_Project/Core.Tests/Fixtures');
const RULES = join(ROOT, 'PathOfTheLightKeeper/Assets/_Project/Data/Rules/rules.json');
const KINDS = [['calamity', 'Calamities', 'a natural 1'], ['enhancement', 'Enhancements', 'a natural 20']];
const ROW = /(\d+): \['((?:[^'\\]|\\.)*)', '((?:[^'\\]|\\.)*)'/g;

function table(page, fn) {
  const at = page.indexOf('function ' + fn + '(u)'), end = page.indexOf('}[n];', at);
  if (at < 0 || end < 0) throw new Error(fn + '() table not found');
  return { at, end, rows: [...page.slice(at, end).matchAll(ROW)].map(m => ({ n: +m[1], name: m[2].replace(/\\'/g, "'"), text: m[3].replace(/\\'/g, "'") })) };
}
const readTables = page => Object.fromEntries(KINDS.map(([fn]) => [fn, table(page, fn).rows]));

function exportDoc(t) {
  const out = ['# Calamities and Enhancements', '',
    'Every battle on Talus uses these. A **natural 1** on an attack or ability roll brings a **Calamity**, and a **natural 20** brings an **Enhancement**. Either way you roll a D12 and read the line below.', '',
    'A natural 1 also ends that Keeper\'s turn, and a natural 20 also deals maximum damage, for your Keepers and rivals alike. Bosses (Rotfang) roll no Calamities or Enhancements.', '',
    '## How to edit', '',
    '- Change a name (after the number in a `###` line) or its words (the line under it). Keep the number.',
    '- The words follow the Keeper\'s name in the Chronicle, so start them in lowercase: "Mira **loses an action on the next turn**." They also go on the scroll that opens on screen.',
    '- Then run `node tools/calamities_doc.mjs import` (or `check` first to preview). It writes every battle prototype and rebuilds the game data.',
    '- What each one *does* (the numbers, how long it lasts) is in code. If you change the words to say it does something new, tell Claude so the rules change to match.', ''];
  for (const [fn, title, when] of KINDS) {
    out.push(`## ${title} · ${when}`, '');
    for (const r of t[fn]) out.push(`### ${r.n} · ${r.name}`, '', r.text, '');
  }
  return out.join('\n');
}

function parseDoc(md) {
  const t = { calamity: [], enhancement: [] }, errs = [];
  let kind = null, row = null;
  for (const [i, raw] of md.split(/\r?\n/).entries()) {
    const line = raw.trim();
    const h2 = line.match(/^## (Calamities|Enhancements)\b/);
    if (h2) { kind = h2[1] === 'Calamities' ? 'calamity' : 'enhancement'; row = null; continue; }
    if (line.startsWith('## ')) { kind = null; row = null; continue; }
    const h3 = line.match(/^### (\d+) · (.+)$/);
    if (h3 && kind) { row = { n: +h3[1], name: h3[2].trim(), text: '' }; t[kind].push(row); continue; }
    if (h3) { errs.push(`line ${i + 1}: "${line}" is outside the Calamities or Enhancements section`); continue; }
    if (row && line && !line.startsWith('#')) row.text = (row.text ? row.text + ' ' : '') + line;
  }
  for (const [fn, title] of KINDS) {
    const rows = t[fn], ns = rows.map(r => r.n).sort((a, b) => a - b).join(',');
    if (ns !== '1,2,3,4,5,6,7,8,9,10,11,12') errs.push(`${title}: need one of each number 1 to 12 (found ${ns || 'none'})`);
    for (const r of rows) {
      if (!r.name) errs.push(`${title} ${r.n}: no name`);
      if (!r.text) errs.push(`${title} ${r.n} (${r.name}): no words under it`);
      if (/[`$]/.test(r.name + r.text)) errs.push(`${title} ${r.n}: please leave out \` and $`);
    }
    const names = rows.map(r => r.name.toLowerCase()), dup = names.find((n, i) => names.indexOf(n) !== i);
    if (dup) errs.push(`${title}: "${dup}" is used twice`);
  }
  for (const r of t.calamity) if (t.enhancement.some(e => e.name.toLowerCase() === r.name.toLowerCase())) errs.push(`"${r.name}" is both a Calamity and an Enhancement`);
  return { t, errs };
}

const esc = s => s.replace(/\\/g, '\\\\').replace(/'/g, "\\'");

/** Writes the new names and words into one page: the table rows, then any other quoted use of a renamed name (badges, log lines). */
function writePage(page, t) {
  const changes = [];
  for (const [fn] of KINDS) {
    const { at, end, rows } = table(page, fn);
    let body = page.slice(at, end);
    for (const r of t[fn].sort((a, b) => a.n - b.n)) {
      const old = rows.find(o => o.n === r.n);
      if (old.name === r.name && old.text === r.text) continue;
      body = body.replace(new RegExp(`(^|\\s)${r.n}: \\['(?:[^'\\\\]|\\\\.)*', '(?:[^'\\\\]|\\\\.)*'`), `$1${r.n}: ['${esc(r.name)}', '${esc(r.text)}'`);
      changes.push({ fn, n: r.n, old, now: r });
    }
    page = page.slice(0, at) + body + page.slice(end);
  }
  for (const c of changes) if (c.old.name !== c.now.name) {
    // elsewhere the names sit right after a quote: bad('Butterfingers'), `Die Curse turns the...`, 'Winded: only 1 action'
    const { at, end } = table(page, c.fn), before = page.slice(0, at), after = page.slice(end);
    const re = new RegExp(`(['"\`])${c.old.name.replace(/[.*+?^${}()|[\]\\]/g, '\\$&')}\\b`, 'g');
    page = before.replace(re, `$1${esc(c.now.name)}`) + page.slice(at, end) + after.replace(re, `$1${esc(c.now.name)}`);
  }
  return { page, changes };
}

const cmd = process.argv[2];
if (cmd === 'export') {
  writeFileSync(DOC, exportDoc(readTables(readFileSync(PAGES[0], 'utf8'))));
  console.log('Wrote ' + DOC);
} else if (cmd === 'check' || cmd === 'import') {
  const { t, errs } = parseDoc(readFileSync(DOC, 'utf8'));
  if (errs.length) { console.error('docs/calamities.md has problems, nothing written:\n  ' + errs.join('\n  ')); process.exit(1); }
  const results = PAGES.map(p => ({ p, ...writePage(readFileSync(p, 'utf8'), JSON.parse(JSON.stringify(t))) }));
  const changes = results[0].changes;
  if (!changes.length) { console.log('No changes.'); process.exit(0); }
  for (const c of changes)
    console.log(`~ ${c.fn === 'calamity' ? 'Calamity' : 'Enhancement'} ${c.n}: ${c.old.name === c.now.name ? c.now.name : `${c.old.name} → ${c.now.name}`}${c.old.text !== c.now.text ? `\n    "${c.old.text}" → "${c.now.text}"` : ''}`);
  if (cmd === 'check') process.exit(0);
  for (const r of results) writeFileSync(r.p, r.page);
  console.log('Wrote ' + PAGES.map(p => p.split(/[\\/]/).pop()).join(', '));
  const run = (...a) => console.log(execFileSync(process.execPath, a, { cwd: ROOT, encoding: 'utf8' }).trim());
  run('tools/make_rules_data.mjs', PAGES[0], RULES);
  run('tools/make_battle_fixtures.mjs', PAGES[0], FIX);
  run('tools/make_farluck_fight_fixtures.mjs', PAGES[1], FIX);
  console.log('Done. Run the tests (CLAUDE.md, Tests) to check the game still plays.');
} else {
  console.log('usage: node tools/calamities_doc.mjs export | check | import');
}
