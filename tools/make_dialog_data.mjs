// Dialog data and parity fixtures for the Unity port, read straight out of the prototype.
// 1. Pulls every talk tree (TALK and its later additions), PEOPLE and the Lifeform lines out of castle-comet.html
//    and writes them as JSON in the shared dialog format (see references/world/castle-comet.md).
// 2. Runs the prototype's own dialog engine ("dialog engine" section: openTalk, pickAnswer, route...) in Node with
//    a stubbed page, seeded dice (mulberry32 for Math.random) and seeded answer picks, and records what it shows
//    at every step. Core.Tests/DialogParityTests plays the same walks with DialogRunner and compares.
// Usage: node tools/make_dialog_data.mjs <castle-comet.html> <out dialog json> <out fixtures dir>
import { readFileSync, writeFileSync, mkdirSync } from 'node:fs';
import { dirname, join } from 'node:path';

const [src, outData, outFix] = process.argv.slice(2);
if (!src || !outData || !outFix) throw new Error('usage: node tools/make_dialog_data.mjs <castle-comet.html> <dialog.json> <fixtures dir>');
const html = readFileSync(src, 'utf8');

// ---------------------------------------------------------------- pulling code out of the page
/** The statement starting at i, up to the ';' at bracket depth 0 (skips strings, template literals, comments). */
function statementAt(s, i) {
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
    else if (ch === ';' && depth === 0) return s.slice(i, k + 1);
  }
  throw new Error('unterminated statement at ' + i);
}
function all(re) { const out = []; for (const m of html.matchAll(re)) out.push(statementAt(html, m.index)); return out; }
function between(a, b) {
  const i = html.indexOf(a), j = html.indexOf(b, i);
  if (i < 0 || j < 0) throw new Error(`markers not found: ${a} / ${b}`);
  return html.slice(i, j);
}

const people = all(/^const PEOPLE = \{/gm).concat(all(/^PEOPLE\.\w+ = /gm));
const lifeforms = all(/^const LIFEFORMS = \{/gm);
const perks = all(/^const PERKS = \{/gm);
const talk = [between('/* ---------- dialog trees', '/* ---------- dialog engine')]
  .concat(all(/^const V = /gm), all(/^TALK\.\w+ = /gm), all(/^Object\.assign\(TALK\.\w+,/gm));
const engine = between('/* ---------- dialog engine', '$("#dlgBox").addEventListener');
const styleFn = (() => { const i = html.search(/^function styleFromVotes\(/m); let d = 0, k = html.indexOf('{', i); for (; k < html.length; k++) { if (html[k] === '{') d++; else if (html[k] === '}' && --d === 0) break; } return html.slice(i, k + 1); })();
if (people.length < 2 || !lifeforms.length || !talk[0].includes("const TALK")) throw new Error('could not find the dialog code in ' + src);

// ---------------------------------------------------------------- 1. the data
const data = new Function(`let S = { met: {} };\n${people.join('\n')}\n${lifeforms.join('\n')}\n${talk.join('\n')}\n${perks.join('\n')}\nreturn { TALK, PEOPLE, LIFEFORMS, PERKS };`)();
const trees = {};
for (const [who, nodes] of Object.entries(data.TALK)) {
  trees[who] = {};
  for (const [key, nd] of Object.entries(nodes)) {
    const n = { ...nd };
    if (typeof nd.pre === 'function') {
      // The one conditional node: Treywind thanks you once, after the Creek Caves. Kept as data.
      const m = /S\.(\w+) && !S\.met\.(\w+) \? \(S\.met\.\2 = true, "(\w+)"\)/.exec(nd.pre.toString());
      if (!m) throw new Error(`unknown pre() in ${who}.${key}: ${nd.pre}`);
      n.pre = { flag: m[1], once: m[2], go: m[3] };
    }
    trees[who][key] = n;
  }
}
// Who the castle folk are (CAST), for portraits: Lifeform and Role. The cloaks and hats are baked into cast-<id> sprites.
const castBlock = (() => { const i = html.indexOf('const CAST = {'); return i < 0 ? '' : html.slice(i, html.indexOf('};', i)); })();
const cast = Object.fromEntries([...castBlock.matchAll(/(\w+):\s*\{ lf: "(\w+)", role: "([\w ]+)"/g)].map(m => [m[1], { lf: m[2], role: m[3] }]));
if (Object.keys(cast).length < 5) throw new Error('CAST not found');
const lifeformLines = Object.fromEntries(Object.entries(data.LIFEFORMS).map(([k, v]) => [k, v.line]));
const STYLES = ['Serious', 'Silly', 'Shy', 'Smug'];
const blurbs = /const blurb = (\{[^}]*\})/.exec(engine);
const out = {
  source: 'prototypes/html/castle-comet.html',
  format: 'node: t (line), c (answers), next, face, clue, styles, pre. answer: t, go, s (Style), works, check (Charm DC) + fail, clue, vote.',
  styles: STYLES,
  styleBlurbs: blurbs ? new Function('return ' + blurbs[1])() : {},
  people: data.PEOPLE,
  cast,
  perks: data.PERKS,
  lifeformLines,
  trees,
};
mkdirSync(dirname(outData), { recursive: true });
writeFileSync(outData, JSON.stringify(out, null, 1));
const nNodes = Object.values(trees).reduce((a, t) => a + Object.keys(t).length, 0);
console.log(`${outData}: ${Object.keys(trees).length} talk trees, ${nNodes} nodes, ${Object.keys(data.PEOPLE).length} people`);

// ---------------------------------------------------------------- 2. the prototype's engine, run on seeded walks
function mulberry32(a) { return function () { a |= 0; a = a + 0x6D2B79F5 | 0; let t = Math.imul(a ^ a >>> 15, 1 | a); t = t + Math.imul(t ^ t >>> 7, 61 | t) ^ t; return ((t ^ t >>> 14) >>> 0) / 4294967296; }; }

const harness = `
${people.join('\n')}
${perks.join('\n')}
${lifeforms.join('\n')}
${talk.join('\n')}
const reduce = true;
const setTimeout = f => f(), setInterval = () => 0, clearInterval = () => {};
const d20 = () => 1 + Math.floor(Math.random() * 20);
function mkEl() {
  const e = { _html: '', textContent: '', hidden: false, className: '', children: [], onclick: null,
    appendChild(c) { this.children.push(c); }, querySelector() { return this.children[0] ? this.children[0].children[0] : null; }, focus() {} };
  Object.defineProperty(e, 'innerHTML', { get() { return this._html; }, set(v) { this._html = v; if (v === '') this.children = []; } });
  return e;
}
const els = {};
const $ = sel => sel === '#hubOn' ? null : (els[sel] = els[sel] || mkEl());
const document = { createElement: () => mkEl() };
let rolls = [];
{ const r = $("#dlgRoll"); let tc = ""; Object.defineProperty(r, "textContent", { get() { return tc; }, set(v) { tc = v; if (v) rolls.push(v); } }); }
const CAST = {}, SHARED_FACES = {}, faceSVG = () => '', portrait = () => '';
let exits = [], toasts = [];
const toast = t => toasts.push(t), save = () => {}, addM = () => {}, stopGame = () => {};
const exit = x => exits.push(x);
const rest = () => exit('rest'), showFuture = () => { exit('future'); S.style = styleFromVotes(); }, showAvatar = () => exit('avatar'),
  showRack = () => exit('weapons'), showTeach = () => exit('learn'), battle = () => exit('battle'), showCourtyard = () => exit('yard'), showTrip = () => exit('trip'), showFarluck = () => exit('trip'), farluckAgain = () => exit('redo'),
  startGame = g => exit('play:' + g), showRoom = r => exit('room:' + r), showHub = () => {}, showBarracks = v => exit(v === 'chest' ? 'openchest' : 'room:barracks');
const heroCharm = () => HERO_CHARM;
let S, HERO_CHARM = 2;
${engine}
${styleFn}
return {
  reset(state, charm) { S = state; HERO_CHARM = charm; votes = []; afterStyle = null; node = null; nodeWho = null; $('#dlgBack').hidden = true; },
  open: (who, key) => openTalk(who, key),
  isOpen: () => !$('#dlgBack').hidden,
  view() { return { who: nodeWho, text: full, more: !$('#dlgMore').hidden, styles: !!node.styles, keep: node.keep || null,
    choices: node.styles ? shown.map(o => ({ style: o.st })) : shown.map(c => ({ t: c.t, s: c.s || null, check: c.check || 0 })) }; },
  pick(i) { const li = $('#dlgChoices').children[i]; li.children[0].onclick(); },
  tap: () => advance(),
  flush() { const r = { exits, toasts, rolls }; exits = []; toasts = []; rolls = []; return r; },
  state: () => S, votes: () => votes.slice(),
};`;

const starts = [];
for (const [who, nodes] of Object.entries(trees)) for (const key of Object.keys(nodes))
  if (key === 'start' || /^[A-Z][\w ]*1$/.test(key) || ['wake1', 'mission1', 'salvage1', 'mission', 'q1', 'change', 'mirror', 'chest'].includes(key)) starts.push([who, key]);
const roles = ['Brawler', 'Champion', 'Maverick', 'Soul Seer', 'Whisper'], lfs = Object.keys(lifeformLines);

const walks = [];
for (let w = 0; w < 300; w++) {
  const seed = 20261117 + w * 37;
  Math.random = mulberry32(seed);
  const pickRng = mulberry32(seed ^ 0x5bd1e995);
  const pickN = n => Math.floor(pickRng() * n);
  const E = new Function(harness)();
  const state = {
    style: w % 4 === 0 ? null : STYLES[pickN(4)], hero: { name: ['Ash', 'Robin', 'Tam'][pickN(3)], role: roles[pickN(5)], lf: lfs[pickN(5)] },
    farluckDone: pickN(2) === 1, caveDone: pickN(2) === 1, dishes: pickN(2) ? ['Char Bean Soup'] : [], warm: {}, clues: [], met: {},
  };
  const charm = pickN(6) - 1;
  const initial = JSON.parse(JSON.stringify(state));
  E.reset(state, charm);
  const segs = [];
  for (let s = 0; s < 3; s++) {
    const [who, key] = starts[pickN(starts.length)];
    const seg = { open: [who, key], steps: [] };
    E.open(who, key);
    seg.after = E.flush();
    for (let k = 0; k < 40 && E.isOpen(); k++) {
      const v = E.view();
      const step = { view: v };
      if (v.choices.length) { step.pick = pickN(v.choices.length); E.pick(step.pick); }
      else { step.tap = true; E.tap(); }
      step.after = E.flush();
      seg.steps.push(step);
    }
    segs.push(seg);
  }
  const S = E.state();
  walks.push({ seed, charm, state: initial, segs, end: { style: S.style, warm: Object.keys(S.warm).sort(), clues: S.clues, met: Object.keys(S.met).sort(), votes: E.votes() } });
}
mkdirSync(outFix, { recursive: true });
writeFileSync(join(outFix, 'dialog.json'), JSON.stringify({ source: 'prototypes/html/castle-comet.html', walks }));
const nSteps = walks.reduce((a, w) => a + w.segs.reduce((b, s) => b + s.steps.length, 0), 0);
const rolls = walks.reduce((a, w) => a + w.segs.reduce((b, s) => b + s.steps.filter(x => x.after.rolls.length).length, 0), 0);
console.log(`${join(outFix, 'dialog.json')}: ${walks.length} walks, ${nSteps} steps, ${rolls} Charm checks`);
