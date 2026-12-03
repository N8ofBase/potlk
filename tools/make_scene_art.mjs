// Bakes the prototypes' painted scenes to PNG for Unity, without the player's Keeper (Unity draws that from the baked
// sprites, so every Lifeform, color and Role works). People in the scenes are drawn with castle-comet.html's charSVG,
// so they wear the current outfits (WEAR, FOLK_WEAR).
//   world-intro.html: the 9 opening scenes (wi-0 .. wi-8; wi-8 is the title with the Mandala Crest)
//   create-past.html: the pick screen (cp-pick), each Role's 4 steps (cp-<role>-1..4; 4 is the golden end), the naming (cp-name)
//   castle-comet.html: the room backgrounds without people (room-barracks, room-scrap, room-farm, room-kitchen, room-training, room-yard)
// It writes a bake page next to the prototypes (so art/ paths work), then screenshots each scene with headless Edge.
// Usage: node tools/make_scene_art.mjs <prototypes/html dir> <out dir> [only-prefix]
import os from 'node:os'; import fs from 'node:fs'; import path from 'node:path'; import { execFileSync } from 'node:child_process';
const [dir, out, only] = process.argv.slice(2);
if (!dir || !out) throw new Error('usage: node tools/make_scene_art.mjs <prototypes/html dir> <out dir> [only-prefix]');
const read = f => fs.readFileSync(path.join(dir, f), 'utf8');
const cc = read('castle-comet.html'), wi = read('world-intro.html'), cp = read('create-past.html');
const between = (s, a, b) => { const i = s.indexOf(a), j = s.indexOf(b, i); if (i < 0 || j < 0) throw new Error('not found: ' + a); return s.slice(i, j); };
/** A top-level const block that ends with "\n};" (WEAR, FOLK_WEAR, CAST). */
const block = (s, start) => { const i = s.indexOf(start); if (i < 0) throw new Error('not found: ' + start); return s.slice(i, s.indexOf('\n};', i) + 3); };
const fnAt = (s, name) => { const i = s.indexOf('function ' + name + '('); if (i < 0) throw new Error('fn not found: ' + name); let d = 0, k = s.indexOf('{', i); for (; k < s.length; k++) { if (s[k] === '{') d++; else if (s[k] === '}' && --d === 0) break; } return s.slice(i, k + 1); };
const line = (s, start) => { const l = s.split('\n').find(x => x.startsWith(start)); if (!l) throw new Error('line not found: ' + start); return l; };

// castle-comet: the figure drawing, outfits, cast, and room scenes
const ccCode = [
  between(cc, 'function shade(c,f)', '/* ---------- classic character art'),
  ...['const SKIN =', 'const ROLE_LOOK =', 'const LF_COLORS=', 'const FOLK_CLOTH=', 'const SIZE =', 'const specs', 'const WS'].map(k => line(cc, k)),
  block(cc, 'const WEAR = {'), block(cc, 'const FOLK_WEAR = {'), block(cc, 'const CAST = {'),
  line(cc, 'const lvl ='), line(cc, 'const OLs ='), block(cc, 'const SBC = {'),
  fnAt(cc, 'artRnd'), fnAt(cc, 'artStars'), line(cc, 'const ART_OL ='), line(cc, 'const artArch ='),
  fnAt(cc, 'sceneWall'), line(cc, 'const floorBand'), fnAt(cc, 'torchAt'), line(cc, 'const hot ='), fnAt(cc, 'sceneSVG'),
  block(cc, 'const PEOPLE = {'), ...cc.split('\n').filter(l => /^PEOPLE\.\w+ = \{.*\};$/.test(l)),
  line(cc, 'const ICON ='), line(cc, 'const HALL_ORDER ='), line(cc, 'const HALL_GAP ='), fnAt(cc, 'hallSpot'), fnAt(cc, 'figure'), fnAt(cc, 'hallDoor'), fnAt(cc, 'sbArchFrame'), fnAt(cc, 'doorArt'), fnAt(cc, 'hallWall'),
].join('\n');
// the hall: castle-comet's hallWall() (rock, portholes, lanterns, floor) and the Courtyard arch; the doors and people are drawn by Unity
const hallCode = `function hallSvg() { return hallWall(HALL_W) + hallDoor("yard"); }
const HALL_W = HALL_START * 2 + (HALL_ORDER.length - 1) * HALL_GAP;`;
// Where the clickable things are in each room scene: boxes for the drawn ones (measured in the page), spots for the people.
const sceneSrc = fnAt(cc, 'sceneSVG');
const figureSpots = {};
for (const part of sceneSrc.split('id === "').slice(1)) {
  const id = part.slice(0, part.indexOf('"'));
  figureSpots[id] = [...part.matchAll(/hot\("(\w+)", "([^"]*)", charAt\("(\w+)", (\d+), (\d+), ([\d.]+)(, true)?\)\)/g)].map(m => ({ btn: m[1], label: m[2], who: m[3], x: +m[4], y: +m[5], s: +m[6], flip: !!m[7] }));
}
// world-intro: helpers and the scene list (its own heroSVG is replaced by castle-comet's charSVG)
const wiCode = [fnAt(wi, 'rnd'), fnAt(wi, 'stars'), block(wi, 'const SBO = {'), fnAt(wi, 'hillsP'), line(wi, 'const L=(lf,role)'), fnAt(wi, 'redCloak'), fnAt(wi, 'castleOnRock'), fnAt(wi, 'dragon'), between(wi, 'const SC=[', 'let at=-1')].join('\n')
  .replace('const L=(lf,role)=>', 'const L=(lf,role)=>');
const wiTitle = /\$\{s\.title\?`([\s\S]*?)`:""\}/.exec(wi)[1];
const wiCss = between(wi, '<style>', '</style>').replace('<style>', '');
const fonts = /<link href="(https:\/\/fonts\.googleapis\.com[^"]*)"/.exec(wi)[1];
// create-past: scenery and the Role art
const cpCode = ['sky', 'tree', 'redWall', 'shack', 'fearWave', 'geev', 'woolly', 'vole', 'lantern', 'building', 'bunting', 'crowd', 'goldEnd', 'npc'].map(n => fnAt(cp, n))
  .concat([block(cp, 'const SBP = {'), line(cp, 'const look=(lf,role,skin)'), line(cp, 'const INTRO_TITLE='), between(cp, 'const ART={', '/* ---------- state */')]).join('\n');

const page = `<!doctype html><html><head><meta charset="utf-8"><link href="${fonts}" rel="stylesheet">
<style>${wiCss}
html,body{margin:0;width:100%;height:100%;background:#000;overflow:hidden}
*{animation:none!important;transition:none!important}
#art{position:fixed;inset:0;width:100%;height:100%;display:block}
.title{position:fixed;inset:0}
.crystal{fill:#82cbd9;opacity:.9}
</style></head><body><svg id="art" viewBox="0 0 960 540" preserveAspectRatio="xMidYMid slice"></svg><div id="over"></div>
<script>
const $ = id => document.getElementById(id);
let S = null; // the save: only the Farm level matters here (room-farm-stream draws the dug channel)
${ccCode}
const heroSVG = L => charSVG(L);
const charAt = () => "", ROOMS = [];
let DOORSTATE = "built";
const room = id => ({ id, name: id }), plotState = () => DOORSTATE;
${hallCode}
${wiCode}
${cpCode}
let step = 0, LK = { lf: "Sapien", role: "Brawler" };
const hero = () => "";
const k = decodeURIComponent(location.hash.slice(1));
let svg = "", vb = "0 0 960 540";
if (k.startsWith("wi-")) { const i = +k.slice(3); svg = SC[i].art(); if (SC[i].title) $("over").innerHTML = \`<div class="title">${wiTitle.replace(/`/g, '\\`')}</div>\`; }
else if (k === "cp-pick") svg = sky("s","#2a2440","#7a4a5a","#c06a4a") + stars(5,90,200) + '<g><path d="' + hillsP(300,60,3) + '" fill="#4a3a48"/><path d="M0 380 Q480 350 960 380 V540 H0Z" fill="#3a2e34"/></g>';
// create-past shows its story scenes shifted up 80 (show(): translate(0 -80)); the paintings carry on below, so view y 80..620 instead of leaving an empty strip.
else if (k === "cp-name") { vb = "0 80 960 540"; svg = sky("nm","#3a2a4a","#c98a5a","#ffe6a0") + '<rect y="540" width="960" height="80" fill="#ffe6a0"/>' + stars(5,90,201) + goldEnd() + '<rect y="540" width="960" height="80" fill="#ffe6a0" opacity=".6"/>'; }
else if (k.startsWith("cp-")) { const [, role, s] = k.match(/^cp-(.+)-(\\d)$/); step = +s; LK = { lf: "Sapien", role }; vb = "0 80 960 540"; svg = ART[role](step === 4 ? 3 : step) + (step === 4 ? goldEnd() + '<rect y="540" width="960" height="80" fill="#f2d48a" opacity=".55"/>' : ""); }
else if (k === "room-farm-stream") { vb = "0 0 800 300"; S = { levels: { farm: 3 } }; svg = sceneSVG("farm").replace(/^<svg[^>]*>/, "").replace(/<\\/svg>$/, ""); }
else if (k.startsWith("room-")) { vb = "0 0 800 300"; svg = sceneSVG(k.slice(5)).replace(/^<svg[^>]*>/, "").replace(/<\\/svg>$/, ""); }
else if (k === "hall") { vb = "0 0 " + HALL_W + " 400"; svg = hallSvg(); }
const clear = () => { document.documentElement.style.background = document.body.style.background = "transparent"; };
if (k.startsWith("door-")) { clear(); DOORSTATE = k.slice(5); const x = hallSpot("farm"); vb = (x - 66) + " 96 132 238"; svg = hallDoor("farm"); }
if (k === "icons") { clear(); vb = "0 0 768 480"; svg = Object.keys(ICON).map((n, i) => '<image href="' + ICON[n] + '" x="' + (i % 8) * 96 + '" y="' + Math.floor(i / 8) * 96 + '" width="96" height="96"/>').join(""); }
$("art").setAttribute("viewBox", vb); $("art").innerHTML = svg;
if (k === "hots") {
  const out = { icons: Object.keys(ICON), rooms: {} };
  for (const id of ["barracks", "scrap", "farm", "kitchen", "training", "yard"]) {
    $("art").setAttribute("viewBox", "0 0 800 300"); $("art").innerHTML = sceneSVG(id).replace(/^<svg[^>]*>/, "").replace(/<\\/svg>$/, "");
    out.rooms[id] = [...document.querySelectorAll("#art .hot")].map(g => { const b = g.getBBox(); return { btn: g.dataset.btn, label: g.getAttribute("aria-label"), x: b.x, y: b.y, w: b.width, h: b.height }; }).filter(h => h.w > 0);
  }
  const pre = document.createElement("pre"); pre.id = "hotsOut"; pre.textContent = JSON.stringify(out); document.body.appendChild(pre);
}
document.title = "ready";
</script></body></html>`;
const bakePath = path.join(dir, '_scene-bake.html');
fs.writeFileSync(bakePath, page);

const roles = ['Brawler', 'Champion', 'Maverick', 'Soul Seer', 'Whisper'];
const jobs = [...Array(9).keys()].map(i => ['wi-' + i, 1920, 1080])
  .concat([['cp-pick', 1920, 1080], ['cp-name', 1920, 1080]])
  .concat(roles.flatMap(r => [1, 2, 3, 4].map(s => [`cp-${r}-${s}`, 1920, 1080])))
  .concat(['barracks', 'scrap', 'farm', 'farm-stream', 'kitchen', 'training', 'yard', 'georgia', 'tata', 'meya', 'sloan', 'bruxanna'].map(r => ['room-' + r, 1600, 600]))
  .concat([['hall', 4020, 600], ['door-built', 528, 952], ['door-buildable', 528, 952], ['door-open', 528, 952], ['icons', 768, 480]])
  .filter(([k]) => !only || k.startsWith(only));
fs.mkdirSync(out, { recursive: true });
const edge = 'C:/Program Files (x86)/Microsoft/Edge/Application/msedge.exe';
const prof = path.join(os.tmpdir(), "lk-scene-bake-profile");
const slug = s => s.toLowerCase().replace(/\s+/g, '-');
for (const [k, w, h] of jobs) {
  const file = path.join(path.resolve(out), slug(k) + '.png');
  const url = 'file:///' + path.resolve(bakePath).replace(/\\/g, '/') + '#' + encodeURIComponent(k);
  if (fs.existsSync(file)) fs.unlinkSync(file); // so the wait below can't mistake the old picture for the new one
  execFileSync(edge, ['--headless=new', '--disable-gpu', '--hide-scrollbars', `--window-size=${w},${h}`, '--default-background-color=00000000',
    '--virtual-time-budget=15000', '--run-all-compositor-stages-before-draw', `--user-data-dir=${prof}-${slug(k)}`, `--screenshot=${file}`, url], { stdio: process.env.KEEP_BAKE ? 'inherit' : 'ignore' });
  // Edge's launcher can return before the screenshot is written: wait for the file, up to 40 seconds.
  const nap = new Int32Array(new SharedArrayBuffer(4));
  for (let t = 0; t < 400 && !(fs.existsSync(file) && fs.statSync(file).size > 0); t++) Atomics.wait(nap, 0, 0, 100);
  Atomics.wait(nap, 0, 0, 400);
  console.log(fs.existsSync(file) ? 'baked ' + slug(k) : 'MISSING ' + slug(k));
}
// Where to click in each room (hotspots.json): the drawn things measured in the page, the people from sceneSVG's charAt spots.
if (!only || 'hots'.startsWith(only)) {
  const url = 'file:///' + path.resolve(bakePath).replace(/\\/g, '/') + '#hots';
  // Edge's launcher doesn't hand back --dump-dom output, so read the page over the DevTools protocol.
  const { spawn } = await import('node:child_process');
  const port = 9333;
  spawn(edge, ['--headless=new', '--disable-gpu', `--remote-debugging-port=${port}`, `--user-data-dir=${prof}-hots`, url], { detached: true, stdio: 'ignore' }).unref();
  const sleep = ms => new Promise(r => setTimeout(r, ms));
  let target = null;
  for (let t = 0; t < 100 && !target; t++) { await sleep(200); try { target = (await (await fetch(`http://127.0.0.1:${port}/json`)).json()).find(x => x.type === 'page' && x.url.includes('_scene-bake')); } catch {} }
  if (!target) throw new Error('Edge did not open the bake page');
  const call = (wsUrl, method, params = {}) => new Promise((ok, bad) => { const ws = new WebSocket(wsUrl); ws.onopen = () => ws.send(JSON.stringify({ id: 1, method, params })); ws.onmessage = e => { const d = JSON.parse(e.data); if (d.id === 1) { ws.close(); ok(d.result); } }; ws.onerror = bad; });
  let text = null;
  for (let t = 0; t < 50 && !text; t++) { const r = await call(target.webSocketDebuggerUrl, 'Runtime.evaluate', { expression: 'document.getElementById("hotsOut") && document.getElementById("hotsOut").textContent', returnByValue: true }); text = r.result.value; if (!text) await sleep(200); }
  try { await call((await (await fetch(`http://127.0.0.1:${port}/json/version`)).json()).webSocketDebuggerUrl, 'Browser.close'); } catch {}
  if (!text) throw new Error('hotspots not found in the page');
  const hots = JSON.parse(text);
  hots.figures = figureSpots;
  fs.writeFileSync(path.join(path.resolve(out), 'hotspots.json'), JSON.stringify(hots, null, 1));
  console.log('wrote hotspots.json: ' + Object.entries(hots.rooms).map(([k, v]) => k + ' ' + v.length).join(', '));
}
if (!process.env.KEEP_BAKE) fs.unlinkSync(bakePath);
