// Castle Comet hub data and parity fixtures for the Unity port, read straight out of castle-comet.html.
// 1. Writes the castle tables as JSON: materials, ore colors, crops, tiers, rooms, sections, recipes, the hall order,
//    the corridor plans, the room perks.
// 2. Runs the prototype's own minigame code (the "minigames" section: dig, farm, kitchen, cook) and rest() in Node
//    with a small stubbed page, seeded dice (mulberry32 for Math.random), a fake clock for the cooking bar, and
//    seeded player choices. It records every choice and what came of it. Core.Tests/CastleParityTests replays them.
// Usage: node tools/make_castle_data.mjs <castle-comet.html> <out castle.json> <out fixtures dir>
import { readFileSync, writeFileSync, mkdirSync } from 'node:fs';
import { dirname, join } from 'node:path';

const [src, outData, outFix] = process.argv.slice(2);
if (!src || !outData || !outFix) throw new Error('usage: node tools/make_castle_data.mjs <castle-comet.html> <castle.json> <fixtures dir>');
const html = readFileSync(src, 'utf8');
const line = start => { const l = html.split('\n').find(x => x.startsWith(start)); if (!l) throw new Error('line not found: ' + start); return l; };
const upTo = (start, end) => { const i = html.indexOf(start); if (i < 0) throw new Error('not found: ' + start); const j = html.indexOf(end, i); if (j < 0) throw new Error('end not found: ' + end); return html.slice(i, j + end.length); };
const between = (a, b) => { const i = html.indexOf(a), j = html.indexOf(b, i); if (i < 0 || j < 0) throw new Error('markers not found: ' + a); return html.slice(i, j); };
const fnAt = name => { const i = html.indexOf('function ' + name + '('); if (i < 0) throw new Error('fn not found: ' + name); let d = 0, k = html.indexOf('{', i); for (; k < html.length; k++) { if (html[k] === '{') d++; else if (html[k] === '}' && --d === 0) break; } return html.slice(i, k + 1); };

const tables = [
  line('const d20 ='), line('const pick ='), line('const COLORS ='),
  upTo('const CROP = {', '\n};'), line('const MATS ='), line('COLORS.forEach(c => { MATS['),
  upTo('const TIERS = [', '\n];'), line('const tierOf ='), line('const known ='), line('const itemName ='),
  upTo('const START = {', 'salvage: {}, levels: {} };'), line('const lvl ='),
  line('const M = k =>'), line('const C = k =>'),
  upTo('const PERKS = {', '\n};'),
  upTo('const ROOMS = [', '\n];'), line('const room = id =>'), line('const canAfford ='),
  upTo('const SECTIONS = {', '\n};'),
  line('const HALL_ORDER ='), line('const GAME_NAME ='),
  upTo('const CORRIDORS = [', '\n];'),
  upTo('const ROLES = {', '\n};'), upTo('const FORGE = [', '\n];'),
].join('\n');
const games = between('/* ---------- minigames */', '/* ---------- starfield');

// ---------------------------------------------------------------- a tiny page
function mulberry32(a) { return function () { a |= 0; a = a + 0x6D2B79F5 | 0; let t = Math.imul(a ^ a >>> 15, 1 | a); t = t + Math.imul(t ^ t >>> 7, 61 | t) ^ t; return ((t ^ t >>> 14) >>> 0) / 4294967296; }; }
let clock = 0, frames = [];
const page = { els: new Map() };
function mk(key, dataset = {}) {
  const e = {
    key, dataset, _gen: 0, style: {}, disabled: false, hidden: false, onclick: null, _l: {}, _kids: {}, cls: new Set(), textContent: '', _html: '',
    get innerHTML() { return this._html; },
    set innerHTML(v) { // a new screen: every element inside it is new too
      if (key === '#view') for (const k of [...page.els.keys()]) if (k !== '#view' && k !== '#dlgBack') page.els.delete(k);
      if (key === '#res') { page.els.delete('#out'); page.els.delete('#die'); }
      this._html = v; this._gen++; if (key === '#view') found.clear();
    },
    classList: null, setAttribute() {}, focus() {}, getComputedTextLength: () => 10,
    addEventListener(t, f) { (this._l[t] ||= []).push(f); },
    querySelector(sel) { return this._kids[sel] ||= mk(this.key + ' ' + sel); },
    querySelectorAll(sel) { return findAll(this, sel); },
  };
  e.classList = { add: c => e.cls.add(c), contains: c => e.cls.has(c), remove: c => e.cls.delete(c) };
  return e;
}
// Elements found inside an element's HTML stay the same objects (with their listeners) until that HTML changes.
const found = new Map();
function findAll(el, sel) {
  const attr = sel === 'button' ? 'k' : /data-(\w+)/.exec(sel)[1];
  const hosts = sel === 'button' ? [el] : [...page.els.values()];
  const out = [];
  for (const host of hosts) for (const m of host.innerHTML.matchAll(new RegExp(`<(\\w+)([^>]*?)data-${attr}="([^"]*)"([^>]*)>`, 'g'))) {
    const tag = m[1], attrs = m[2] + m[4], key = host.key + '@' + host._gen + '|' + sel + '|' + m[3] + '|' + attrs;
    if (sel.startsWith('g') && tag !== 'g') continue;
    if (!found.has(key)) { const ds = { [attr]: m[3] }; for (const a of attrs.matchAll(/data-(\w+)="([^"]*)"/g)) ds[a[1]] = a[2]; found.set(key, mk(key, ds)); }
    out.push(found.get(key));
  }
  return out;
}
const $ = s => s === '#hubOn' ? null : (page.els.get(s) || (page.els.set(s, mk(s)), page.els.get(s)));
$('#dlgBack').hidden = true;
const click = el => { if (el.onclick) el.onclick({ preventDefault() {} }); (el._l.click || []).forEach(f => f({ preventDefault() {} })); };
const fire = (el, t) => (el._l[t] || []).forEach(f => f({ preventDefault() {} }));
const env = {
  $, document: { onkeydown: null, onkeyup: null }, performance: { now: () => clock },
  requestAnimationFrame: f => { frames.push(f); return frames.length; }, cancelAnimationFrame: () => { frames = []; },
  setInterval: () => 0, clearInterval: () => {},
};
const harness = new Function(...Object.keys(env), `
  const reduce = true;
  ${tables}
  let S = structuredClone(START);
  const SECTIONS_ = SECTIONS;
  function save() {} function toast() {} function portrait() { return ""; } function diceCSS() { return ""; } const iconOf = () => "";
  function showHub() {} function showRoom() {}
  ${fnAt('rest')}
  ${games}
  return { get S() { return S; }, set S(v) { S = v; }, FORGE, START, COLORS, CROP, MATS, TIERS, PERKS, ROOMS, SECTIONS, HALL_ORDER, GAME_NAME, CORRIDORS, RECIPES, COOK_SECONDS, FARM_LAYOUT, FARM_UPGRADES, SCRAP_UPGRADES, KITCHEN_UPGRADES, COOK_LEVELS, SPICES, CHOP_MS, SPICE_SHOW_MS, SPICE_WAIT_MS, get cookNow() { return cookNow; }, DIG_POOL, DIG_LAYERS, DIG_TOOLS, SALVAGE_SETS, get digNow() { return digNow; }, known, dig, farm, kitchen, rest };
`)(...Object.values(env));

// ---------------------------------------------------------------- 1. the data
const H = harness;
const data = {
  source: 'prototypes/html/castle-comet.html',
  colors: H.COLORS,
  mats: H.MATS,
  crops: H.CROP,
  tiers: H.TIERS,
  start: H.START,
  perks: H.PERKS,
  rooms: H.ROOMS,
  sections: H.SECTIONS,
  recipes: H.RECIPES,
  cookSeconds: H.COOK_SECONDS,
  kitchen: { upgrades: H.KITCHEN_UPGRADES, levels: H.COOK_LEVELS.slice(1), spices: H.SPICES, chopMs: H.CHOP_MS, spiceShowMs: H.SPICE_SHOW_MS, spiceWaitMs: H.SPICE_WAIT_MS },
  scrap: { upgrades: H.SCRAP_UPGRADES, pool: H.DIG_POOL, layers: H.DIG_LAYERS, tools: H.DIG_TOOLS, salvage: H.SALVAGE_SETS },
  hallOrder: H.HALL_ORDER,
  gameNames: H.GAME_NAME,
  forge: H.FORGE,
  corridors: H.CORRIDORS.map(([name, who, text]) => ({ name, who, text })),
  farm: { cells: H.FARM_LAYOUT.cells.map(c => c.water ? 'water' : c.stream ? 'stream' : 'dry'), levels: H.FARM_LAYOUT.cells.map(c => c.level), upgrades: H.FARM_UPGRADES,
    x: H.FARM_LAYOUT.cells.map(c => +c.x.toFixed(2)), y: H.FARM_LAYOUT.cells.map(c => +c.y.toFixed(2)), size: H.FARM_LAYOUT.size, w: +H.FARM_LAYOUT.W.toFixed(2), h: +H.FARM_LAYOUT.H.toFixed(2) },
};
mkdirSync(dirname(outData), { recursive: true });
writeFileSync(outData, JSON.stringify(data, null, 1));
console.log(`${outData}: ${Object.keys(data.crops).length} crops, ${Object.keys(data.mats).length} materials, ${data.rooms.length} rooms, ${Object.keys(data.sections).length} sections, ${data.recipes.length} recipes`);

// ---------------------------------------------------------------- 2. seeded walks
const nz = o => Object.fromEntries(Object.entries(o).filter(([, v]) => v));
const snap = () => { const S = H.S; return { day: S.day, buckets: S.buckets, coins: S.coins, shards: S.shards, mats: nz(S.mats), seeds: nz(S.seeds), crops: nz(S.crops), dishes: [...S.dishes], firstMeal: !!S.met.firstMeal,
  levels: { ...S.levels }, salvage: nz(S.salvage || {}),
  plots: S.plots.map(p => ({ plowed: p.plowed, crop: p.crop, nights: p.nights, dry: p.dry, watered: !!p.watered, stream: !!p.stream, ready: !!p.ready, age: p.age, wilted: !!p.wilted })) }; };
const text = el => el.innerHTML.replace(/<[^>]*>/g, '').replace(/\s+/g, ' ').trim();
const said = () => [text($('#res')), text($('#out'))].filter(Boolean).join(' / ');
const cube = (c, r) => { const q = c - (r - (r & 1)) / 2; return [q, r, -q - r]; };
const hexDist = (a, b) => { const A = cube(...a), B = cube(...b); return Math.max(Math.abs(A[0] - B[0]), Math.abs(A[1] - B[1]), Math.abs(A[2] - B[2])); };

function digOnce(pr, smart) {
  H.dig();
  const cells = $('#yard').querySelectorAll('g[data-c]');
  const all = cells.map(g => [+g.dataset.c, +g.dataset.r]);
  let cand = all.slice();
  const picks = [], heard = [];
  for (let k = 0; k < 10; k++) {
    if ($('#res').innerHTML) break;
    const open = cand.filter(([c, r]) => !picks.some(p => p[0] === c && p[1] === r));
    const pool = smart && open.length ? open : all.filter(([c, r]) => !picks.some(p => p[0] === c && p[1] === r));
    const at = pool[Math.floor(pr() * pool.length)];
    picks.push(at);
    const g = cells.find(x => +x.dataset.c === at[0] && +x.dataset.r === at[1]);
    click(g);
    const t = g.querySelector('text').textContent; heard.push(t);
    const d = t === '★' ? 0 : t === '!!!' ? 1 : t === '?' ? 2 : 3;
    cand = cand.filter(p => d === 3 ? hexDist(p, at) >= 3 : hexDist(p, at) === d);
  }
  return { game: 'dig', picks, heard, out: said(), after: snap() };
}

// From Scrap Yard level 2 a dig goes down through layers. The walker picks a tool, uses the rod and the lantern now and
// then, finishes cracked boulders, and digs a star it peeks at (digNow) about 22% of the time, otherwise a random patch.
function digDownOnce(pr) {
  H.dig();
  const acts = [], outs = [], rec = a => { acts.push(a); outs.push(said()); };
  const tools = $('#view').querySelectorAll('[data-tool]');
  if (tools.length && pr() < .8) { const t = tools[Math.floor(pr() * tools.length)]; click(t); rec({ tool: t.dataset.tool }); }
  const tapAt = (c, r) => { const g = $('#yard').querySelectorAll('g[data-c]').find(x => +x.dataset.c === c && +x.dataset.r === r); click(g); rec({ c, r }); };
  for (let k = 0; k < 80 && !H.digNow.over; k++) {
    const st = H.digNow, b = st.board, L = b.L;
    if (st.started && st.tool === 'rod' && !b.rodUsed && pr() < .3) { click($('#rod')); rec({ rod: true }); continue; }
    const undug = []; for (let r = 0; r < L.rows; r++) for (let c = 0; c < L.cols; c++) if (!b.dug[c + ',' + r]) undug.push([c, r]);
    if (st.started && st.tool === 'lantern' && !b.lanternUsed && pr() < .3) { click($('#lantern')); rec({ lantern: true }); const [c, r] = undug[Math.floor(pr() * undug.length)]; tapAt(c, r); continue; }
    const stars = b.stars.filter(p => !b.found.some(q => q[0] === p[0] && q[1] === p[1]));
    let at;
    if (b.cracked.length && pr() < .7) at = b.cracked.find(p => !b.dug[p[0] + ',' + p[1]]);
    if (!at && stars.length && pr() < .22) at = stars[Math.floor(pr() * stars.length)];
    if (!at) at = undug[Math.floor(pr() * undug.length)];
    tapAt(at[0], at[1]);
  }
  return { game: 'digDown', acts, outs, after: snap() };
}
// The upgrade button on the dig screen (any level).
function scrapUpOnce() { H.dig(); const b = $('#upBtn'); click(b); return { game: 'scrapUp', out: said(), after: snap() }; }

function farmSession(pr) {
  const steps = [];
  H.farm();
  const plotsN = H.FARM_LAYOUT.cells.filter(c => !c.water).length;
  const seedBtn = k => $('#seeds').querySelectorAll('button').find(b => b.dataset.k === k);
  const tap = i => { const g = $('#field').querySelectorAll('g[data-i]').find(x => +x.dataset.i === i); if (g) click(g); };
  // a lazy farmer plants and rests but never tends or harvests (so crops wilt); others tend as they go
  const lazy = pr() < .3, n = (lazy ? 8 : 3) + Math.floor(pr() * 10);
  const open = i => H.FARM_LAYOUT.cells.filter(c => !c.water)[i].level <= (H.S.levels.farm || 1);
  for (let s = 0; s < n; s++) {
    const kind = lazy ? (pr() < .5 ? .3 : .9) : pr();
    $('#res').innerHTML = '';
    if (kind < .06) { // try the upgrade button, if there is one
      const b = $('#upBtn'); if (!b.onclick) continue;
      click(b); steps.push({ upgrade: true, out: said(), after: snap() });
    } else if (kind < .5) { // plow or plant (maybe switching seed first) // plant (maybe switching seed first)
      const owned = Object.keys(H.CROP).filter(k => H.S.seeds[k] > 0);
      const k = owned.length && pr() < .6 ? owned[Math.floor(pr() * owned.length)] : null;
      if (k) click(seedBtn(k));
      const ready = H.S.plots.map((p, i) => p.plowed && !p.crop && open(i) ? i : -1).filter(i => i >= 0);
      const i = ready.length && pr() < .7 ? ready[Math.floor(pr() * ready.length)] : Math.floor(pr() * plotsN); tap(i);
      steps.push({ seed: k, tap: i, out: said(), after: snap() });
    } else if (kind < .6) { // water everything planted, one tap each (runs out of buckets)
      H.S.plots.forEach((p, i) => { if (p.crop && open(i)) { $('#res').innerHTML = ''; tap(i); steps.push({ seed: null, tap: i, out: said(), after: snap() }); } });
    } else if (kind < .8) { // tap a planted plot: water, grow note, harvest or clear a wilted one
      const planted = H.S.plots.map((p, i) => p.crop ? i : -1).filter(i => i >= 0);
      const i = planted.length ? planted[Math.floor(pr() * planted.length)] : Math.floor(pr() * plotsN);
      tap(i); steps.push({ seed: null, tap: i, out: said(), after: snap() });
    } else { click($('#restBtn')); steps.push({ rest: true, after: snap() }); }
  }
  // harvest everything that's ready, and clear what wilted
  H.S.plots.forEach((p, i) => { if ((p.ready || p.wilted) && open(i)) { $('#res').innerHTML = ''; tap(i); steps.push({ seed: null, tap: i, out: said(), after: snap() }); } });
  return { game: 'farm', steps };
}

function cookOnce(pr, recipe) {
  H.kitchen();
  const btn = $('#view').querySelectorAll('[data-r]').find(b => b.dataset.r === recipe);
  const start = clock;
  click(btn);
  const pots = H.COOK_LEVELS[H.RECIPES.find(r => r.id === recipe).level || 1].pots;
  const skill = pr(), react = 3 + Math.floor(pr() * 70), lazy = pr() * .6, wobble = 10 + pr() * 60, memory = pr();
  let hold = '', hold2 = '', stirFrames = [], chopFrames = [], spiceTaps = [], f = 0, chopK = -1;
  const pct = s => parseFloat(s);
  const holdFor = n => { const heat = pct($('#mk' + n).style.left || '20'), zl = pct($('#zone' + n).style.left || '39'), zw = pct($('#zone' + n).style.width || '22'); return heat < zl + zw / 2 + (skill - .5) * 30 + (pr() - .5) * wobble; };
  while (frames.length) {
    clock += 16;
    const stage = H.cookNow.stage;
    const h = stage === 'simmer' && holdFor(''), h2 = stage === 'simmer' && pots === 2 && holdFor('2');
    fire($('#bellows'), h ? 'pointerdown' : 'pointerup'); fire($('#bellows2'), h2 ? 'pointerdown' : 'pointerup');
    hold += h ? '1' : '0'; hold2 += h2 ? '1' : '0';
    if (stage === 'simmer' && $('#cue').innerHTML === '<b>Stir!</b>' && pr() < (1 - lazy) / react * 3) { click($('#stir')); stirFrames.push(f); }
    if (stage === 'chop') { // tap once per ingredient, near the knife if skilled; now and then a wild tap
      const x = pct($('#chopItem').style.left || '0'), k = Math.floor((clock - start) / H.CHOP_MS);
      if ((k !== chopK && x >= 38 + (1 - skill) * 10 && pr() < .2 + skill * .3) || pr() < .004) { click($('#chop')); chopFrames.push(f); chopK = k; }
    }
    if (stage === 'season' && $('#spiceCall').innerHTML.startsWith('Your') && pr() < .08) {
      const want = H.SPICES.indexOf(H.cookNow.seq[H.cookNow.got]), i = pr() < .55 + memory * .45 ? want : Math.floor(pr() * 4);
      const sb = $('#view').querySelectorAll('[data-sp]').find(b => +b.dataset.sp === i); click(sb); spiceTaps.push([f, i]);
    }
    const cb = frames.shift(); cb(clock); f++;
  }
  return { game: 'cook', recipe, start, hold, hold2, stirFrames, chopFrames, spiceTaps, out: said(), after: snap() };
}
// The Kitchen's upgrade button.
function kitchenUpOnce() { H.kitchen(); click($('#upBtn')); return { game: 'kitchenUp', out: said(), after: snap() }; }

const walks = [];
for (let w = 0; w < 80; w++) {
  Math.random = mulberry32(w + 1);
  const pr = mulberry32((w + 1) ^ 0x5bd1e995);
  const S = structuredClone(H.START);
  S.tier = w % 6; S.day = 1 + (w % 4);
  if (w % 3 === 0) S.warm = { shnee: true, faux: true };
  S.seeds = { gorgrain: 4 + w % 3, charbean: 3 }; if (S.tier >= 1) { S.seeds.jeewa = 3; S.seeds.pinclover = 1; } if (S.tier >= 2) S.seeds.meloon = 2;
  if (w % 5 === 2) S.buckets = 1;
  S.crops = { gorgrain: w % 4 + 1, charbean: w % 5 }; if (S.tier >= 1) { S.crops.jeewa = 2; S.crops.pinclover = 1; } if (S.tier >= 2) { S.crops.meloon = 1 + w % 2; S.crops.pinclover = 2; } if (S.tier >= 3) Object.assign(S.crops, { quobulb: 2, snarproot: 2, halowart: 2, charbean: 4 });
  S.recipes = w % 2 ? ['soup'] : [];
  if (w % 7 === 3) S.met.firstMeal = true;
  S.levels = { farm: 1 + w % 3, scrap: 1 + (w >> 1) % 4, kitchen: 1 + (w >> 2) % 3 }; if (w % 9 === 4) S.salvage = { gear: 2, map: 1 }; S.farluckDone = w % 2 === 0; if (w % 4 === 1) S.mats = { stone: 14, wood: 10, taroil: 5 };
  H.S = S;
  const setup = { tier: S.tier, day: S.day, warm: Object.keys(S.warm), seeds: { ...S.seeds }, crops: { ...S.crops }, recipes: [...S.recipes], firstMeal: !!S.met.firstMeal, levels: { ...S.levels }, salvage: { ...S.salvage }, farluckDone: S.farluckDone, mats: { ...S.mats }, buckets: S.buckets };
  const games = [];
  const plays = 2 + Math.floor(pr() * 3);
  for (let p = 0; p < plays; p++) {
    const k = pr();
    if (k > .94 && H.KITCHEN_UPGRADES.some(u => u.level === (H.S.levels.kitchen || 1) + 1)) games.push(kitchenUpOnce());
    else if (k < .1 && H.SCRAP_UPGRADES.some(u => u.level === (H.S.levels.scrap || 1) + 1)) games.push(scrapUpOnce());
    else if (k < .4) games.push((H.S.levels.scrap || 1) >= 2 ? digDownOnce(pr) : digOnce(pr, pr() < .7));
    else if (k < .75) games.push(farmSession(pr));
    else {
      const can = H.RECIPES.filter(r => (r.level || 1) <= (H.S.levels.kitchen || 1) && (!r.cecil || (H.S.recipes || []).includes(r.id)) && Object.keys(r.needs).every(H.known) && Object.entries(r.needs).every(([c, v]) => (H.S.crops[c] || 0) >= v));
      if (can.length) { const top = can.reduce((a, r) => (r.level || 1) > (a.level || 1) ? r : a); games.push(cookOnce(pr, pr() < .5 ? top.id : can[Math.floor(pr() * can.length)].id)); } else games.push((H.S.levels.scrap || 1) >= 2 ? digDownOnce(pr) : digOnce(pr, true));
    }
  }
  walks.push({ seed: w + 1, setup, games });
}
mkdirSync(outFix, { recursive: true });
writeFileSync(join(outFix, 'castle.json'), JSON.stringify({ source: 'castle-comet.html dig/farm/kitchen/cook/rest', walks }));
const count = g => walks.flatMap(w => w.games).filter(x => x.game === g).length;
console.log(`${join(outFix, 'castle.json')}: ${walks.length} walks, ${count("dig")} digs, ${count("digDown")} dig-downs, ${count("scrapUp")} Scrap Yard upgrades, ${count("kitchenUp")} Kitchen upgrades, ${count('farm')} farm sessions, ${count('cook')} cooks`);
