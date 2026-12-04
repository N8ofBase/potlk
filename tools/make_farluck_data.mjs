// Farluck Farm data and parity walks, from the prototype's own page (farluck-adventure.html).
//   1. Data (Data/Farluck/farluck.json): the scenes (name, walk bounds, start, hotspots with their boxes and where you
//      stand), the verbs, idle thoughts by Style and by place, and each Role's weapon and frame color.
//   2. Fixture (Core.Tests/Fixtures/farluck.json): seeded walks through the real page in headless Edge (120 from the
//      start, 264 return trips that start partway through steps 4 to 11, and 196 that start in a chamber of the Creek
//      Caves; the checks' D20 is seeded too). The page sits
//      in a frame (as it does inside the castle), so its mission messages come out. Every step records what the
//      narration said, any dialog box (who, words, answers), toasts, posted messages, and the flags, Pack, Journal and
//      scene after it. FarluckParityTests replays them with LightKeeper.Core.Farluck.FarluckAdventure.
//   3. Art (optional 4th argument, a Resources folder): each scene drawn without your Keeper (farluck-clearing,
//      farluck-clearing-taken once the red thread is gone, farluck-lane, farluck-yard with the gremlins,
//      farluck-yard-cleared), the plague gremlin figure for the shed fight (gremlin.png, feet at the bottom middle),
//      and the dialog faces (face-cecil.png, face-narrator.png).
// Usage: node tools/make_farluck_data.mjs <prototypes/html dir> <out data json> <fixtures dir> [art dir]
//   SKIP_WALKS=1 bakes the data and art only.
import fs from 'node:fs'; import path from 'node:path'; import os from 'node:os'; import http from 'node:http';
import { spawn } from 'node:child_process';
const [dir, outData, outFix, artDir] = process.argv.slice(2);
if (!dir || !outData || !outFix) throw new Error('usage: node tools/make_farluck_data.mjs <prototypes/html dir> <out data json> <fixtures dir>');
const WALKS = 120, STAGED = 264, CAVE_WALKS = 196;
const FEATS = [null, 'Powerful', 'Hardy', 'Brave', 'Lucky', 'Gentle', 'Perceptive', 'Deadeye', 'Agile', 'Mystical', 'Organic', 'Wise', 'Mysterious']; // the starting Features, and none

// The wrapper page: the adventure in a frame, plus the walker (it runs in the wrapper and drives the frame).
const wrapper = `<!doctype html><html><body><iframe id="f" style="width:1280px;height:800px"></iframe><script>
const sleep = ms => new Promise(r => setTimeout(r, ms));
function mulberry32(a) { return function () { a |= 0; a = a + 0x6D2B79F5 | 0; let t = Math.imul(a ^ a >>> 15, 1 | a); t = t + Math.imul(t ^ t >>> 7, 61 | t) ^ t; return ((t ^ t >>> 14) >>> 0) / 4294967296; }; }
let posted = [];
addEventListener('message', e => { if (e.data && /^cq-mission-/.test(e.data.type || '')) posted.push(e.data); });
async function open(cfg) {
  const f = document.getElementById('f');
  f.src = 'about:blank'; await sleep(30);
  await new Promise(r => { f.onload = r; f.src = 'farluck-adventure.html#' + encodeURIComponent(JSON.stringify(cfg)); });
  await sleep(50);
  const F = f.contentWindow;
  // no walking animation, no idle thoughts, and remember toasts
  F.eval('walkTo = (x, y, cb) => { hero.x = hero.tx = x; hero.y = hero.ty = y; placeHero(); if (cb) cb(); }; lastInput = Date.now() + 1e9;' +
    'window.__toasts = []; { const t0 = toast; toast = (a, b) => { window.__toasts.push([a, b]); t0(a, b); }; }');
  return F;
}
function box(F) {
  const D = F.document; if (!D.getElementById('box').classList.contains('on')) return null;
  return { who: D.getElementById('plate').textContent, text: D.getElementById('say').innerHTML,
    opts: [...D.querySelectorAll('#choices button')].map(b => { const s = b.children[1]; const tag = s.querySelector('.tag'); return { t: s.childNodes[0].textContent, s: tag ? tag.textContent : '' }; }) };
}
function state(F) { return F.eval('({ scene: scene.key, flags: { ...flags }, pack: { ...pack }, journal: [...journal], busy })'); }
async function step(F, act) {
  F.__toasts.length = 0; posted = [];
  const before = F.document.getElementById('narr').innerHTML;
  if (act.pick != null) F.document.querySelectorAll('#choices button')[act.pick].click();
  else if (act.battle != null) F.dispatchEvent(new F.MessageEvent('message', { data: { type: 'cq-battle-close', won: act.battle, ...(act.plots ? { plots: act.plots } : {}), ...(act.fear != null ? { fear: act.fear } : {}) } }));
  else if (act.shard) F.eval('goHome("shard")');
  else { F.eval('verb = ' + JSON.stringify(act.verb) + '; setItem(null); act(scene.hot.find(h => h.id === ' + JSON.stringify(act.hot) + '))'); }
  await sleep(5);
  const out = F.document.getElementById('narr').innerHTML;
  return { ...act, out: out === before ? null : out, box: box(F), toasts: [...F.__toasts], posted: posted.map(p => ({ ...p })), after: state(F) };
}
async function walk(seed, cfg, len = 45) {
  const pr = mulberry32(seed);
  const F = await open(cfg);
  F.Math.random = mulberry32(seed * 7919 + 1); // the checks' D20 (FarluckParityTests uses the same Mulberry32)
  const rec = { seed, cfg, start: { out: F.document.getElementById('narr').innerHTML, after: state(F) }, steps: [] };
  const verbs = [['Walk', .32], ['Look', .26], ['Use', .14], ['Talk', .16], ['Take', .12]];
  for (let k = 0; k < len; k++) {
    const b = box(F), st = state(F);
    let act;
    if (b) act = { pick: Math.floor(pr() * b.opts.length) };
    else if (st.busy) { act = { battle: pr() < .8 }; const kind = F.eval('fightKind'); if (act.battle && kind === 'garden') act.plots = [0, 1, 2, 3].map(() => Math.floor(pr() * 4)); if (act.battle && (kind === 'nest' || kind === 'cloaks')) act.fear = Math.floor(pr() * 10); }
    else if (st.pack['Return Shard'] && pr() < .04) act = { shard: true };
    else {
      let r = pr(), verb = 'Walk'; for (const [v, w] of verbs) { if (r < w) { verb = v; break; } r -= w; }
      const hots = F.eval('scene.hot.filter(h => !h.show || h.show()).map(h => h.id)');
      act = { verb, hot: hots[Math.floor(pr() * hots.length)] };
    }
    const s = await step(F, act); rec.steps.push(s);
    if (s.posted.length) break;
  }
  return rec;
}
async function sceneArt(id, flags) { const F = await open({ lf: 'Leyf', role: 'Maverick', style: 'Serious' }); return F.eval('flags = ' + JSON.stringify(flags) + '; SCENES[' + JSON.stringify(id) + '].art()'); }
async function bits() { const F = await open({ lf: 'Leyf', role: 'Maverick', style: 'Serious' }); return F.eval('({ gremlin: gremlinArt(0, 0), cloak: cloakArt(0, 0), cecil: FACE.Cecil, narrator: FACE.Narrator })'); }
function show(html, bg) { let d = document.getElementById('shot'); if (!d) { d = document.createElement('div'); d.id = 'shot'; d.style.cssText = 'position:fixed;left:0;top:0;z-index:9'; document.body.appendChild(d); } document.documentElement.style.background = document.body.style.background = bg; document.body.style.margin = '0'; document.documentElement.style.overflow = document.body.style.overflow = html ? 'hidden' : ''; d.style.background = bg; d.hidden = !html; d.innerHTML = html; document.getElementById('f').style.visibility = html ? 'hidden' : ''; }
async function data() {
  const F = await open({ lf: 'Leyf', role: 'Maverick', style: 'Serious' });
  return F.eval(\`(() => { const scenes = Object.keys(SCENES).map(id => { load(id); const s = SCENES[id];
    return { id, name: s.name, bounds: s.bounds, start: s.start,
      hot: s.hot.map(h => { const c = hotCenter(h); return { id: h.id, name: h.name, rect: [c[2], c[3], c[4], c[5]], stand: h.stand, exit: h.exit || null, clue: !!h.clue, glint: h.glint || null,
        // show: () => !flags.x hides the spot once x is set; !!flags.y shows it only after y is set
        hideIf: h.show ? ((h.show.toString().match(/(?:^|[^!])!flags\\\\.(\\\\w+)/) || [])[1] || null) : null,
        // !flags.x || !!flags.y: hidden once x is set, unless y is set too (Cecil indoors after the soup, out again at dusk)
        unless: h.show && h.show.toString().includes('||') ? ((h.show.toString().split('!!flags.')[1] || '').match(/^[A-Za-z]+/) || [null])[0] : null,
        needs: h.show && !h.show.toString().includes('||') ? [...h.show.toString().matchAll(/!!flags\\\\.(\\\\w+)/g)].map(m => m[1]) : [] }; }) }; });
    return { verbs: VERBS, scenes, thoughts: THOUGHTS, placeThoughts: PLACE_THOUGHTS, roleWeapon: ROLE_WEAPON, roleFrame: ROLE_FRAME, roleStats: ROLE_ST, lifeformStats: LF_ST, statNames: STATN }; })()\`);
}
<\/script></body></html>`;

// a tiny static server for the prototypes folder, with the wrapper at /__walk.html
const types = { '.html': 'text/html', '.js': 'text/javascript', '.jpg': 'image/jpeg', '.png': 'image/png', '.webp': 'image/webp', '.svg': 'image/svg+xml', '.json': 'application/json' };
const server = http.createServer((req, res) => {
  const p = decodeURIComponent(req.url.split('?')[0].split('#')[0]);
  if (p === '/__walk.html') { res.writeHead(200, { 'content-type': 'text/html' }); return res.end(wrapper); }
  const file = path.join(path.resolve(dir), p);
  if (!file.startsWith(path.resolve(dir)) || !fs.existsSync(file) || fs.statSync(file).isDirectory()) { res.writeHead(404); return res.end(); }
  res.writeHead(200, { 'content-type': types[path.extname(file)] || 'application/octet-stream' }); fs.createReadStream(file).pipe(res);
});
await new Promise(r => server.listen(0, '127.0.0.1', r));
const port = server.address().port;

const edge = 'C:/Program Files (x86)/Microsoft/Edge/Application/msedge.exe', dbg = 9335;
const prof = path.join(os.tmpdir(), 'lk-farluck-walk-profile');
const proc = spawn(edge, ['--headless=new', '--disable-gpu', '--autoplay-policy=no-user-gesture-required', `--remote-debugging-port=${dbg}`, `--user-data-dir=${prof}`, `http://127.0.0.1:${port}/__walk.html`], { stdio: 'ignore' });
const sleep = ms => new Promise(r => setTimeout(r, ms));
let target = null;
for (let t = 0; t < 100 && !target; t++) { await sleep(200); try { target = (await (await fetch(`http://127.0.0.1:${dbg}/json`)).json()).find(x => x.type === 'page' && x.url.includes('__walk')); } catch {} }
if (!target) { proc.kill(); server.close(); throw new Error('Edge did not open the walk page'); }
const ws = new WebSocket(target.webSocketDebuggerUrl); await new Promise((ok, bad) => { ws.onopen = ok; ws.onerror = bad; });
let nextId = 1; const waiting = new Map();
ws.onmessage = e => { const d = JSON.parse(e.data); if (waiting.has(d.id)) { waiting.get(d.id)(d); waiting.delete(d.id); } };
const send = (method, params = {}) => new Promise(ok => { const id = nextId++; waiting.set(id, d => ok(d.result)); ws.send(JSON.stringify({ id, method, params })); });
const evaluate = expression => new Promise((ok, bad) => { const id = nextId++; waiting.set(id, d => d.result && d.result.exceptionDetails ? bad(new Error(JSON.stringify(d.result.exceptionDetails).slice(0, 800))) : ok(d.result && d.result.result.value)); ws.send(JSON.stringify({ id, method: 'Runtime.evaluate', params: { expression, awaitPromise: true, returnByValue: true } })); });
try {
  for (let t = 0; t < 100 && await evaluate('typeof data') !== 'function'; t++) await sleep(100); // the page may still be loading
  const d = await evaluate('data()');
  fs.mkdirSync(path.dirname(outData), { recursive: true });
  fs.writeFileSync(outData, JSON.stringify({ source: 'farluck-adventure.html', ...d }, null, 1));
  console.log(`${outData}: ${d.scenes.length} scenes, ${d.scenes.reduce((n, s) => n + s.hot.length, 0)} hotspots, ${Object.keys(d.thoughts).length} Styles of thoughts`);
  if (artDir) {
    fs.mkdirSync(artDir, { recursive: true });
    const shot = async (name, html, w, h, transparent) => {
      await send('Emulation.setDeviceMetricsOverride', { width: w, height: h, deviceScaleFactor: 1, mobile: false });
      await send('Emulation.setDefaultBackgroundColorOverride', transparent ? { color: { r: 0, g: 0, b: 0, a: 0 } } : {});
      await evaluate(`show(${JSON.stringify(html)}, ${JSON.stringify(transparent ? 'transparent' : '#000')})`);
      await sleep(150);
      const r = await send('Page.captureScreenshot', { format: 'png', clip: { x: 0, y: 0, width: w, height: h, scale: 1 } });
      fs.writeFileSync(path.join(artDir, name + '.png'), Buffer.from(r.data, 'base64')); console.log('baked ' + name);
    };
    const scenes = [['farluck-clearing', 'clearing', {}], ['farluck-clearing-taken', 'clearing', { thread: 1 }], ['farluck-lane', 'lane', {}], ['farluck-yard', 'yard', {}], ['farluck-yard-cleared', 'yard', { met: 1, cleared: 1 }], ['farluck-yard-cleared-in', 'yard', { met: 1, cleared: 1, ankle: 1, indoors: 1 }]];   // -in: Cecil is indoors (after his ankle talk, before dusk)
    // -night: the same places at dusk (N8, Dec 3: one time of day for every outdoor screen; Cecil is out in the yard at dusk)
    for (const [name, id, fl] of scenes.filter(s => !/yard$|-in$/.test(s[0]))) scenes.push([name + '-night', id, { ...fl, ...(id === 'yard' ? { dusk: 1 } : {}), night: 1 }]);
    // steps 4 to 11: every mix of the flags a scene's drawing changes with, named farluck-<scene>-<flag>-<flag>
    // (FarluckView.PaintFlags lists the same flags in the same order)
    const PAINT = { orchard: ['bucketA', 'maple', 'night'], spring: ['bucketB', 'rotfang', 'night'], kitchen: ['souped', 'dusk', 'night'], garden: ['garden', 'night'], creek: ['thread2', 'rotfang', 'night'], cavemouth: ['night'],
      'cave-gap': [], 'cave-fork': [], 'cave-drip': [], 'cave-nest': ['nestWon'], 'cave-twinA': [], 'cave-twinB': [], 'cave-rockfall': ['rockMoved'], 'cave-ledge': [], 'cave-ash': [],
      'cave-grotto': [], 'cave-squeeze': [], 'cave-sigil': ['sigilOut'], 'cave-hollow': ['trey'], 'cave-seal': ['cloaksWon'] };
    for (const [id, fl] of Object.entries(PAINT))
      for (let m = 0; m < 1 << fl.length; m++) { const on = fl.filter((_, i) => m >> i & 1); scenes.push(['farluck-' + id + on.map(f => '-' + f).join(''), id, { ...Object.fromEntries(on.map(f => [f, 1])), ...(id.startsWith('cave-') ? { lantern: 1 } : {}) }]); }
    for (const [name, id, flags] of scenes) {
      const svg = await evaluate(`sceneArt(${JSON.stringify(id)}, ${JSON.stringify({ night: 0, ...flags })})`);   // night is set for every bake, so it never falls back to the story flags
      await shot(name, `<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 960 540" width="1920" height="1080" style="display:block">${svg}</svg>`, 1920, 1080, false);
    }
    const b = await evaluate('bits()');
    await shot('gremlin', `<svg xmlns="http://www.w3.org/2000/svg" viewBox="-24 -34 48 40" width="480" height="400" style="display:block">${b.gremlin}</svg>`, 480, 400, true);
    await shot('cloak', `<svg xmlns="http://www.w3.org/2000/svg" viewBox="-30 -100 60 104" width="300" height="520" style="display:block">${b.cloak}</svg>`, 300, 520, true); // feet 4 units up from the bottom
    for (const [n, svg] of [['face-cecil', b.cecil], ['face-narrator', b.narrator]]) await shot(n, svg.replace('<svg ', '<svg width="280" height="280" style="display:block" '), 280, 280, false);
    await evaluate(`show('', '#fff')`);
    await send('Emulation.clearDeviceMetricsOverride'); await send('Emulation.setDefaultBackgroundColorOverride', {});
  }
  if (process.env.SKIP_WALKS) throw Object.assign(new Error('walks skipped'), { skip: true });
  const styles = ['Serious', 'Silly', 'Shy', 'Smug'], lfs = ['Leyf', 'Sapien', 'Lizerus', 'Melkin', 'Dimoneesh'], roles = ['Maverick', 'Brawler', 'Champion', 'Soul Seer', 'Whisper'];
  const walks = [];
  for (let w = 0; w < WALKS; w++) {
    const cfg = { lf: lfs[w % 5], role: roles[(w >> 1) % 5], style: styles[w % 4], name: 'Tamsin', ...(FEATS[w % FEATS.length] ? { feature: FEATS[w % FEATS.length] } : {}), returnShards: w % 7 === 3 ? 0 : 1 + (w % 3 === 0 ? 1 : 0) };
    if (w % 6 === 5) Object.assign(cfg, { start: 'farluck-hearth', anchors: ['farluck-hearth'] });
    walks.push(await evaluate(`walk(${w + 1}, ${JSON.stringify(cfg)})`));
  }
  // steps 4 to 11: return trips that start partway through Cecil's story (flags and the kept story things ride along)
  const base = { met: 1, cleared: 1, gifts: 1, hearth: 1, thread: 1 }, two = { Bucket: 2 }, herbs = { Mapleweed: 1, 'Snarp Root': 1 };
  const caveStart = []; // the Creek Caves: return trips that start in a chamber (HERO.start "cave-<chamber>")
  const stages = [
    {}, { ankle: 1 },
    { ankle: 1, bucketA: 1, maple: 1, snarp: 1, kept: { Bucket: 1, ...herbs } },
    { ankle: 1, bucketA: 1, bucketB: 1, wellWon: 1, kept: { ...two } },
    { ankle: 1, bucketA: 1, bucketB: 1, wellWon: 1, hauled: 1, maple: 1, snarp: 1, kept: { ...two, ...herbs } },
    { ankle: 1, bucketA: 1, bucketB: 1, wellWon: 1, hauled: 1, carried: 1, water: 2, maple: 1, snarp: 1, kept: { ...two, ...herbs } },
    { ankle: 1, bucketA: 1, bucketB: 1, wellWon: 1, hauled: 1, carried: 1, water: 1, souped: 1, maple: 1, snarp: 1, kept: { ...two, 'Snarp Root Salve': 1 } },
    { ankle: 1, bucketA: 1, bucketB: 1, wellWon: 1, hauled: 1, carried: 1, water: 2, souped: 1, salved: 1, maple: 1, snarp: 1, kept: { ...two } },
    { ankle: 1, bucketA: 1, bucketB: 1, wellWon: 1, hauled: 1, carried: 1, water: 2, souped: 1, salved: 1, maple: 1, snarp: 1, story: 1, dusk: 1 },
    { ankle: 1, bucketA: 1, bucketB: 1, wellWon: 1, hauled: 1, carried: 1, water: 2, souped: 1, salved: 1, maple: 1, snarp: 1, story: 1, dusk: 1, garden: 1 },
    { ankle: 1, bucketA: 1, bucketB: 1, wellWon: 1, hauled: 1, carried: 1, water: 2, souped: 1, salved: 1, maple: 1, snarp: 1, story: 1, dusk: 1, garden: 1, creekSeen: 1, thread2: 1, rotfang: 1, level: 2 },
    { ankle: 1, bucketA: 1, bucketB: 1, wellWon: 1, hauled: 1, carried: 1, water: 2, souped: 1, salved: 1, maple: 1, snarp: 1, story: 1, dusk: 1, garden: 1, creekSeen: 1, thread2: 1, rotfang: 1, level: 2, yardBack: 1, done: 1 },
  ];
  for (let w = 0; w < STAGED; w++) {
    const st = stages[w % stages.length], hearth = w % 5 !== 2 && !(st.hauled && !st.carried); // the carry check at the hearth would roll before the dice are seeded
    const cfg = { lf: lfs[w % 5], role: roles[(w >> 2) % 5], style: styles[(w >> 1) % 4], name: 'Tamsin', ...(FEATS[w % FEATS.length] ? { feature: FEATS[w % FEATS.length] } : {}), returnShards: 1, flags: hearth ? st : { ...base, ...st } };
    if (hearth) Object.assign(cfg, { start: 'farluck-hearth', anchors: ['farluck-hearth'] });
    walks.push(await evaluate(`walk(${1001 + w}, ${JSON.stringify(cfg)}, 60)`));
  }
  const chambers = ['gap', 'fork', 'drip', 'nest', 'twinA', 'twinB', 'rockfall', 'ledge', 'ash', 'grotto', 'squeeze', 'sigil', 'hollow', 'seal'];
  const doneStage = { ...base, ...stages[stages.length - 1], level: 2 };
  for (let w = 0; w < CAVE_WALKS; w++) {
    const id = chambers[w % chambers.length], k = Math.floor(w / chambers.length);
    const cave = { ...(k % 4 === 1 ? { lantern: 1, trey: 1 } : {}), ...(k % 3 === 0 ? { rockMoved: 1, ashOk: 1 } : {}), ...(k % 5 === 2 ? { sigilOut: 1, squeezeOk: 1 } : {}), ...(k % 6 === 4 ? { nestWon: 1, vineSeen: 1 } : {}) };
    const kept = { ...(cave.lantern ? { "Trey's lantern": 1, "Trey's note": 1 } : {}) };
    const cfg = { lf: lfs[w % 5], role: roles[(w >> 1) % 5], style: styles[(w >> 2) % 4], name: 'Tamsin', ...(FEATS[w % FEATS.length] ? { feature: FEATS[w % FEATS.length] } : {}), returnShards: w % 4 === 3 ? 0 : 1, start: 'cave-' + id, flags: { ...doneStage, ...cave, kept } };
    walks.push(await evaluate(`walk(${3001 + w}, ${JSON.stringify(cfg)}, 70)`));
  }
  fs.mkdirSync(outFix, { recursive: true });
  fs.writeFileSync(path.join(outFix, 'farluck.json'), JSON.stringify({ source: 'farluck-adventure.html walks', walks }));
  const all = walks.flatMap(x => x.steps), posts = all.flatMap(s => s.posted.map(p => p.type));
  const count = t => posts.filter(p => p === t).length;
  console.log(`${path.join(outFix, 'farluck.json')}: ${walks.length} walks, ${all.length} steps; done ${count('cq-mission-done')}, home early ${count('cq-mission-close')}, knocked out ${count('cq-mission-ko')}`);
} catch (e) { if (!e.skip) throw e; } finally {
  try { const v = await (await fetch(`http://127.0.0.1:${dbg}/json/version`)).json(); const b = new WebSocket(v.webSocketDebuggerUrl); await new Promise(r => { b.onopen = () => { b.send(JSON.stringify({ id: 1, method: 'Browser.close' })); setTimeout(r, 300); }; b.onerror = r; }); } catch {}
  ws.close(); server.close(); proc.kill();
}
