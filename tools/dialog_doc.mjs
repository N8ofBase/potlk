// The editable words: docs/dialog.md (every Castle Comet talk) and docs/story.md (the opening and Create Your Past, from tools/story_doc.mjs).
//   node tools/dialog_doc.mjs export   writes both docs from the prototypes
//   node tools/dialog_doc.mjs import   reads both docs, writes the TALK block into castle-comet.html (and the intros' copy in
//                                      create-past.html) and the story words into every prototype that has them,
//                                      then reruns make_story_data.mjs and make_dialog_data.mjs so Unity's data matches
//   node tools/dialog_doc.mjs check    import into memory only: shows what would change, writes nothing
//
// The first import gathers every TALK piece (the later TALK.x = ... and Object.assign(TALK.x, ...) additions)
// into one block between the TALK:BEGIN and TALK:END markers. The one bit of code in the trees (Treywind's
// pre() that thanks you once after the Creek Caves) is kept as it is; the doc shows it but can't change it.
import { readFileSync, writeFileSync } from 'node:fs';
import { execFileSync } from 'node:child_process';
import { join, dirname } from 'node:path';
import { fileURLToPath } from 'node:url';
import { storyDoc } from './story_doc.mjs';

const ROOT = join(dirname(fileURLToPath(import.meta.url)), '..');
const HTML = join(ROOT, '.claude/skills/path-of-the-light-keeper/prototypes/html/castle-comet.html');
const DOC = join(ROOT, 'docs/dialog.md');
const DATA = join(ROOT, 'PathOfTheLightKeeper/Assets/_Project/Data/Dialog/castle-comet.json');
const FIX = join(ROOT, 'PathOfTheLightKeeper/Assets/_Project/Core.Tests/Fixtures');
const STORY = join(ROOT, 'PathOfTheLightKeeper/Assets/_Project/Data/Story/story.json');
const STYLES = ['Serious', 'Silly', 'Shy', 'Smug'];
const BEGIN = '/* TALK:BEGIN (made from docs/dialog.md by tools/dialog_doc.mjs: edit the doc, then run "node tools/dialog_doc.mjs import") */';
const END = '/* TALK:END */';

// ---------------------------------------------------------------- reading the page
/** The statement starting at i, up to the ';' at bracket depth 0 (skips strings, template literals, comments). */
function statementEnd(s, i) {
  let depth = 0;
  for (let k = i; k < s.length; k++) {
    const ch = s[k];
    if (ch === '"' || ch === "'" || ch === '`') {
      const q = ch; k++;
      while (k < s.length && s[k] !== q) { if (s[k] === '\\') k++; else if (q === '`' && s[k] === '$' && s[k + 1] === '{') { let d = 1; k += 2; while (d && k < s.length) { if (s[k] === '{') d++; else if (s[k] === '}') d--; k++; } k--; } k++; }
      continue;
    }
    if (ch === '/' && s[k + 1] === '/') { while (k < s.length && s[k] !== '\n') k++; continue; }
    if (ch === '/' && s[k + 1] === '*') { k = s.indexOf('*/', k + 2) + 1; continue; }
    if ('({['.includes(ch)) depth++;
    else if (')}]'.includes(ch)) depth--;
    else if (ch === ';' && depth === 0) return k + 1;
  }
  throw new Error('unterminated statement at ' + i);
}
/** Every TALK statement in the page: [start, end) ranges, in page order. */
function talkPieces(html) {
  const res = [/^const TALK = \{/gm, /^const V = /gm, /^TALK\.\w+ = /gm, /^Object\.assign\(TALK\.\w+,/gm];
  const out = [];
  for (const re of res) for (const m of html.matchAll(re)) out.push([m.index, statementEnd(html, m.index)]);
  return out.sort((a, b) => a[0] - b[0]);
}
function readPage(html) {
  const pieces = talkPieces(html);
  if (!pieces.length) throw new Error('no TALK in ' + HTML);
  const talk = pieces.map(([a, b]) => html.slice(a, b)).join('\n');
  const people = [];
  for (const m of html.matchAll(/^(const PEOPLE = \{|PEOPLE\.\w+ = )/gm)) people.push(html.slice(m.index, statementEnd(html, m.index)));
  return new Function(`let S = { met: {} };\n${people.join('\n')}\n${talk}\nreturn { TALK, PEOPLE };`)();
}

// ---------------------------------------------------------------- page -> doc
const NODE_KEYS = ['t', 'c', 'next', 'face', 'clue', 'styles', 'pre'];
const ANSWER_KEYS = ['t', 's', 'vote', 'check', 'fail', 'go', 'works', 'clue'];
const toDoc = s => s.replace(/<em>/g, '*').replace(/<\/em>/g, '*');
const fromDoc = s => { let n = 0; return s.replace(/\*/g, () => (n++ % 2 ? '</em>' : '<em>')); };
const code = k => '`' + k + '`';

function treeTitle(who, PEOPLE) {
  const p = PEOPLE[who] || {};
  const names = { narrator: 'The three questions (narrator)', past: 'Create Your Past: the Role intros', kitchen: 'Bruxanna in the Kitchen', you: 'The Barracks' };
  return names[who] || p.name || who;
}
function preText(fn) {
  const m = /S\.(\w+) && !S\.met\.(\w+) \? \(S\.met\.\2 = true, "(\w+)"\)/.exec(fn.toString());
  return m ? `the first time after ${m[1] === 'caveDone' ? 'the Creek Caves' : m[1]}, it opens ${code(m[3])} instead` : 'set in code';
}

function exportDoc() {
  const { TALK, PEOPLE } = readPage(readFileSync(HTML, 'utf8'));
  const L = [];
  L.push('# Castle Comet dialog', '');
  L.push('Every talk in Castle Comet, from waking up to the section rooms. **This file is the one to edit.** When you are done, run this from the repo root:', '');
  L.push('```powershell', 'node tools/dialog_doc.mjs import', '```', '');
  L.push('That writes your changes into the prototype (`castle-comet.html`) and rebuilds the game\'s dialog data. Then run the tests (CLAUDE.md, Tests). `node tools/dialog_doc.mjs check` shows what would change without writing anything.', '');
  L.push('## How to read it', '');
  L.push('- `## Name · who` starts a person\'s talks. `### node` is one thing they say. The text under it is their line.');
  L.push('- `*(She coughs.)*` is an action, shown in italics.');
  L.push('- `{NAME}` and `{ROLE}` become your Keeper\'s name and Role.');
  L.push('- Each `- ` line is an answer you can pick: `- Words → node`. The arrow says where it goes.');
  L.push('- `**Serious:**` in front of an answer means only a Keeper with that Style sees it (Serious, Silly, Shy or Smug).');
  L.push('- After the arrow, `·` adds extras:');
  L.push('  - `warms bruxanna` makes that person like you more (the Journal shows it).');
  L.push('  - `Charm 12, miss → notesNo` rolls d20 + Charm against 12. A miss goes to the second node. It never blocks.');
  L.push('  - `counts for Serious` is a vote for that Style (the opening questions and the Role intros).');
  L.push('  - `clue: words` adds a Journal clue.');
  L.push('- Lines under a node, after its text:');
  L.push('  - `Next → node` moves on by itself when there are no answers.');
  L.push('  - `Face: wexler` shows that person\'s portrait for this line.');
  L.push('  - `Clue: words` adds a Journal clue when the line shows.');
  L.push('  - `Style picker` shows the four Styles to choose from.');
  L.push('  - `When:` is set in code. You can\'t change it here.');
  L.push('- `(no line)` means the node has no words of its own (the game draws a screen instead).', '');
  L.push('**Arrows that leave the talk** do something in the game: `close` ends it, `play:dig` starts a minigame, `room:scrap` walks to a room, `talk:wexler` or `talk:wexler:mission` opens someone else\'s talk, and words like `rest`, `chest`, `mirror`, `avatar`, `openchest`, `trip`, `redo`, `battle`, `future` are game actions. Keep those as they are.', '');
  L.push('**Safe to change:** any words, which answers a Style sees, who warms up, Charm numbers, clues, and where answers go. You can add answers and new nodes. **Careful:** the game opens some nodes by name (`start`, `q1`, `change`, `wake1`, `mission1`, `salvage1`, `mission`, `coins`, `rack`, `done`, `teach`, `wake`, `chest`, `mirror`, and the intro nodes `Brawler1` to `WhisperEnd`), so don\'t rename those.', '');
  L.push('Farluck Farm\'s talk (Cecil and the farm) is not in this file. It lives in `farluck-adventure.html`.', '');

  for (const [who, nodes] of Object.entries(TALK)) {
    L.push('---', '', `## ${treeTitle(who, PEOPLE)} · ${code(who)}`, '');
    for (const [key, nd] of Object.entries(nodes)) {
      for (const k of Object.keys(nd)) if (!NODE_KEYS.includes(k)) throw new Error(`${who}.${key}: the doc doesn't know "${k}" yet`);
      L.push(`### ${code(key)}`, '');
      L.push(nd.t ? toDoc(nd.t) : '(no line)');
      const extras = [];
      if (nd.pre) extras.push(`When: ${preText(nd.pre)}`);
      if (nd.face) extras.push(`Face: ${nd.face}`);
      if (nd.clue) extras.push(`Clue: ${toDoc(nd.clue)}`);
      if (nd.styles) extras.push('Style picker');
      if (nd.next) extras.push(`Next → ${code(nd.next)}`);
      if (extras.length) L.push('', ...extras);
      if (nd.c && nd.c.length) {
        L.push('');
        for (const a of nd.c) {
          for (const k of Object.keys(a)) if (!ANSWER_KEYS.includes(k)) throw new Error(`${who}.${key}: the doc doesn't know answer field "${k}" yet`);
          let s = '- ' + (a.s ? `**${a.s}:** ` : '') + toDoc(a.t);
          if (a.go) s += ` → ${code(a.go)}`;
          if (a.works) s += ` · warms ${a.works.join(', ')}`;
          if (a.check) s += ` · Charm ${a.check}` + (a.fail ? `, miss → ${code(a.fail)}` : '');
          if (a.vote) s += ` · counts for ${a.vote}`;
          if (a.clue) s += ` · clue: ${toDoc(a.clue)}`;
          L.push(s);
        }
      } else if (Array.isArray(nd.c)) L.push('', '(no answers)');
      L.push('');
    }
  }
  writeFileSync(DOC, L.join('\n').replace(/\n{3,}/g, '\n\n'));
  const n = Object.values(TALK).reduce((s, t) => s + Object.keys(t).length, 0);
  console.log(`${DOC}: ${Object.keys(TALK).length} talks, ${n} nodes`);
}

// ---------------------------------------------------------------- doc -> trees
const unTick = s => s.trim().replace(/^`|`$/g, '').trim();
function parseDoc(text) {
  const trees = {}, problems = [];
  let who = null, key = null, nd = null, lineNo = 0;
  const bad = msg => problems.push(`docs/dialog.md line ${lineNo}: ${msg}`);
  const lines = text.split(/\r?\n/);
  let inFence = false;
  for (const raw of lines) {
    lineNo++;
    const line = raw.trim();
    if (line.startsWith('```')) { inFence = !inFence; continue; }
    if (inFence) continue;
    let m;
    if ((m = /^## .*·\s*`?([\w ]+?)`?\s*$/.exec(line))) { who = m[1]; trees[who] = trees[who] || {}; key = nd = null; continue; }
    if (line.startsWith('## ')) { who = key = nd = null; continue; }   // a heading of the guide, not a talk
    if (!who) continue;
    if ((m = /^### (.+)$/.exec(line))) {
      key = unTick(m[1]);
      if (trees[who][key]) bad(`${who} has two nodes called ${key}`);
      nd = trees[who][key] = { _t: [] };
      continue;
    }
    if (!nd || !line || line === '---') continue;
    if (line === '(no line)') { nd._empty = true; continue; }
    if (line === '(no answers)') { nd.c = nd.c || []; continue; }
    if (line.startsWith('- ')) { const a = parseAnswer(line.slice(2), bad); if (a) (nd.c = nd.c || []).push(a); continue; }
    if ((m = /^Next\s*→\s*(.+)$/i.exec(line))) { nd.next = unTick(m[1]); continue; }
    if ((m = /^Face:\s*(.+)$/i.exec(line))) { nd.face = unTick(m[1]); continue; }
    if ((m = /^Clue:\s*(.+)$/i.exec(line))) { nd.clue = fromDoc(m[1].trim()); continue; }
    if (/^Style picker$/i.test(line)) { nd.styles = true; continue; }
    if (/^When:/i.test(line)) { nd._pre = true; continue; }
    if (nd.c || nd.next || nd.face || nd.clue || nd.styles) { bad(`I can't tell what this is: "${line}"`); continue; }
    nd._t.push(line);
  }
  // tidy: text, field order
  for (const [w, nodes] of Object.entries(trees)) for (const [k, n] of Object.entries(nodes)) {
    const out = {};
    if (n._t.length) out.t = fromDoc(n._t.join(' '));
    else if (n._empty) out.t = '';
    else problems.push(`${w}.${k} has no line (write "(no line)" if that's on purpose)`);
    if (out.t && (out.t.match(/<em>/g) || []).length !== (out.t.match(/<\/em>/g) || []).length) problems.push(`${w}.${k}: an action's * is missing its pair`);
    for (const f of ['face', 'clue', 'styles', 'next']) if (n[f] !== undefined) out[f] = n[f];
    if (n.c) out.c = n.c;
    if (n._pre) out._pre = true;
    nodes[k] = out;
  }
  return { trees, problems };
}
function parseAnswer(s, bad) {
  const a = {};
  let m = /^\*\*(\w+):\*\*\s*/.exec(s);
  if (m) {
    if (!STYLES.includes(m[1])) bad(`"${m[1]}" isn't a Style (${STYLES.join(', ')})`);
    a.s = m[1]; s = s.slice(m[0].length);
  }
  const arrow = s.indexOf(' → ');
  const text = arrow < 0 ? s : s.slice(0, arrow);
  a.t = fromDoc(text.trim());
  if (!a.t) { bad('an answer with no words'); return null; }
  if (arrow >= 0) {
    const [target, ...extras] = s.slice(arrow + 3).split(' · ');
    a.go = unTick(target);
    for (let i = 0; i < extras.length; i++) {
      const e = extras[i].trim();
      if ((m = /^warms\s+(.+)$/i.exec(e))) a.works = m[1].split(',').map(x => x.trim()).filter(Boolean);
      else if ((m = /^Charm\s+(\d+)(?:\s*,\s*miss\s*→\s*(.+))?$/i.exec(e))) { a.check = +m[1]; if (m[2]) a.fail = unTick(m[2]); }
      else if ((m = /^counts for\s+(\w+)$/i.exec(e))) { if (!STYLES.includes(m[1])) bad(`"${m[1]}" isn't a Style`); a.vote = m[1]; }
      else if ((m = /^clue:\s*(.+)$/i.exec(e))) { a.clue = fromDoc([m[1], ...extras.slice(i + 1)].join(' · ').trim()); break; }
      else bad(`I don't know "${e}" (after an answer: warms ..., Charm N, counts for Style, clue: ...)`);
    }
  }
  // the page's field order
  const out = {};
  for (const k of ANSWER_KEYS) if (a[k] !== undefined) out[k] = a[k];
  return out;
}

// ---------------------------------------------------------------- trees -> page
const ident = k => /^[A-Za-z_$][\w$]*$/.test(k) ? k : JSON.stringify(k);
const lit = v => typeof v === 'string' ? JSON.stringify(v).replace(/[\u0080-￿]/g, c => '\\u' + c.charCodeAt(0).toString(16).padStart(4, '0')) : Array.isArray(v) ? '[' + v.map(lit).join(', ') + ']' : String(v);
function obj(o, skip = []) { return '{ ' + Object.entries(o).filter(([k]) => !skip.includes(k)).map(([k, v]) => `${ident(k)}: ${lit(v)}`).join(', ') + ' }'; }
/** One tree's nodes as page lines, indented by ind. */
function treeLines(who, nodes, oldTalk, ind) {
  const keys = Object.keys(nodes);
  return keys.map((key, ki) => {
    const n = nodes[key];
    const head = [];
    if (n._pre) {
      const fn = oldTalk[who]?.[key]?.pre;
      if (!fn) throw new Error(`${who}.${key} has a "When:" line, but the page has no code for it`);
      head.push(`pre: ${fn.toString()}`);
    }
    const fields = Object.entries(n).filter(([k]) => k !== 'c' && k !== '_pre').map(([k, v]) => `${ident(k)}: ${lit(v)}`);
    let s = `${ind}${ident(key)}: { ${head.concat(fields).join(', ')}`;
    if (n.c) {
      if (!n.c.length) s += ', c: []';
      else s += ', c: [\n' + n.c.map((a, i) => `${ind}  ${obj(a)}${i < n.c.length - 1 ? ',' : ''}`).join('\n') + ' ]';
    }
    return s + ' }' + (ki < keys.length - 1 ? ',' : '');
  });
}
function writeTalk(trees, oldTalk) {
  const L = [BEGIN, 'const TALK = {'];
  const whos = Object.keys(trees);
  whos.forEach((who, wi) => {
    L.push(`  ${ident(who)}: {`, ...treeLines(who, trees[who], oldTalk, '    '), '  }' + (wi < whos.length - 1 ? ',' : ''));
  });
  L.push('};', END);
  return L.join('\n');
}
/** create-past.html keeps its own copy of the Role intros (const PAST); rewrite it from the doc's past tree. */
function syncPast(cp, past) {
  const i = cp.search(/^const PAST ?= ?\{/m);
  if (i < 0) throw new Error('const PAST not found in create-past.html');
  const block = ['const PAST = {', ...treeLines('past', past, {}, '  '), '};'].join('\n');
  const out = cp.slice(0, i) + block + cp.slice(statementEnd(cp, i));
  const back = new Function(out.slice(i, i + block.length) + '\nreturn PAST;')();
  if (JSON.stringify(sortKeys(back)) !== JSON.stringify(sortKeys(cleanNew(past)))) throw new Error('create-past.html PAST did not read back the same; nothing written');
  return out;
}
function checkLinks(trees, oldTrees) {
  const problems = [];
  // game actions: targets the page uses today that are not nodes, plus anything with a colon
  const actions = new Set(['close', 'redo']);
  for (const [w, nodes] of Object.entries(oldTrees)) for (const n of Object.values(nodes)) {
    const tg = [n.next, ...(n.c || []).flatMap(a => [a.go, a.fail])].filter(Boolean);
    for (const g of tg) if (!nodes[g] && !g.includes(':')) actions.add(g);
  }
  const known = new Set(Object.keys(oldTrees).concat(Object.keys(trees)));
  for (const [w, nodes] of Object.entries(trees)) for (const [k, n] of Object.entries(nodes)) {
    const go = [['Next', n.next], ...(n.c || []).flatMap(a => [[`"${a.t.slice(0, 30)}"`, a.go], [`"${a.t.slice(0, 30)}" miss`, a.fail]])];
    for (const [what, g] of go) {
      if (!g) continue;
      if (nodes[g] || actions.has(g)) continue;
      if (/^(play|room|build):\w+$/.test(g)) continue;
      const t = /^talk:([\w ]+)(?::(\w+))?$/.exec(g);
      if (t && trees[t[1]] && (!t[2] || trees[t[1]][t[2]])) continue;
      problems.push(`${w}.${k}: ${what} → ${g}, and there is no node or game action called that`);
    }
    for (const a of n.c || []) for (const p of a.works || []) if (!known.has(p)) problems.push(`${w}.${k}: "warms ${p}", but nobody is called ${p}`);
    if (n.face && !known.has(n.face)) problems.push(`${w}.${k}: Face: ${n.face}, but nobody is called that`);
  }
  return problems;
}
function strip(trees) { return JSON.parse(JSON.stringify(trees, (k, v) => (k === 'pre' && typeof v === 'function') ? '(code)' : v)); }
function cleanNew(trees) { return JSON.parse(JSON.stringify(trees, (k, v) => k === '_pre' ? undefined : v)); }
function diff(oldT, newT) {
  const out = [];
  const o = strip(oldT), n = cleanNew(newT);
  for (const w of new Set([...Object.keys(o), ...Object.keys(n)])) {
    if (!n[w]) { out.push(`- removed talk ${w}`); continue; }
    if (!o[w]) { out.push(`+ new talk ${w}`); continue; }
    for (const k of new Set([...Object.keys(o[w]), ...Object.keys(n[w])])) {
      const a = o[w][k], b = n[w][k];
      if (a) delete a.pre;
      if (!b) out.push(`- removed ${w}.${k}`);
      else if (!a) out.push(`+ new ${w}.${k}`);
      else if (JSON.stringify(sortKeys(a)) !== JSON.stringify(sortKeys(b))) out.push(`~ changed ${w}.${k}`);
    }
  }
  return out;
}
function sortKeys(v) { return Array.isArray(v) ? v.map(sortKeys) : v && typeof v === 'object' ? Object.fromEntries(Object.keys(v).sort().map(k => [k, sortKeys(v[k])])) : v; }

function importDoc(write) {
  const story = storyDoc(ROOT);
  const sres = story.apply();   // docs/story.md, in memory
  const html = sres.files.cc;
  const { TALK } = readPage(html);
  const { trees, problems } = parseDoc(readFileSync(DOC, 'utf8'));
  problems.push(...checkLinks(trees, TALK));
  if (!Object.keys(trees).length) problems.push('no talks found in the doc');
  if (!trees.past) problems.push('docs/dialog.md has no `past` talk (the Role intros)');
  if (problems.length || sres.problems.length) {
    console.error('Nothing written. Please fix these:\n  ' + problems.concat(sres.problems).join('\n  '));
    process.exit(1);
  }
  const changes = diff(TALK, trees);
  console.log('docs/story.md: ' + (sres.changes.length ? '\n' + sres.changes.join('\n') : 'no changes'));
  console.log('docs/dialog.md: ' + (changes.length ? '\n' + changes.join('\n') : 'no changes'));
  const block = writeTalk(trees, TALK);
  // swap every TALK piece for the one block, where the first piece was
  const pieces = talkPieces(html);
  let out = '', at = 0;
  pieces.forEach(([a, b], i) => {
    let start = a, end = b;
    if (i === 0) {   // reuse the markers around it if they are there
      const before = html.lastIndexOf(BEGIN, a);
      if (before >= 0 && html.slice(before + BEGIN.length, a).trim() === '') start = before;
      if (html.startsWith('\n' + END, end)) end += END.length + 1;
      out += html.slice(at, start) + block;
    } else {
      out += html.slice(at, start).replace(/\n+$/, '\n');
      if (html[end] === '\n') end++;
    }
    at = end;
  });
  out += html.slice(at);
  // the new page must read back to exactly the doc's trees
  const back = strip(readPage(out).TALK);
  const want = cleanNew(trees);
  for (const [w, nodes] of Object.entries(back)) for (const n of Object.values(nodes)) delete n.pre;
  if (JSON.stringify(sortKeys(back)) !== JSON.stringify(sortKeys(want))) throw new Error('the written page did not read back the same; nothing written');
  sres.files.cc = out;
  sres.files.cp = syncPast(sres.files.cp, trees.past);
  const touched = Object.keys(sres.files).filter(k => sres.files[k] !== sres.orig[k]);
  if (!write) { console.log(touched.length ? 'check only: nothing written.' : 'The prototypes would not change.'); return; }
  if (!touched.length) console.log('The prototypes already match the docs.');
  else story.write(sres);
  execFileSync(process.execPath, [join(ROOT, 'tools/make_story_data.mjs'), dirname(HTML), STORY, FIX], { stdio: 'inherit' });
  execFileSync(process.execPath, [join(ROOT, 'tools/make_dialog_data.mjs'), HTML, DATA, FIX], { stdio: 'inherit' });
  console.log('Done. Run the tests (CLAUDE.md, Tests) to check the game still plays.');
}

const cmd = process.argv[2];
if (cmd === 'export') { exportDoc(); storyDoc(ROOT).exportDoc(); }
else if (cmd === 'import') importDoc(true);
else if (cmd === 'check') importDoc(false);
else { console.error('usage: node tools/dialog_doc.mjs export | import | check'); process.exit(1); }
