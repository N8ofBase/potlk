// Farluck Farm fight fixtures for the Unity port. Runs farluck-battle.html's OWN code headless in Node: the shared
// combat code ("rules data" .. "setup screen", "dice, Calamities" .. "your turn"), the prototype's CPU ("the computer"),
// and the "Farluck Farm battle mode" section that turns the 3v3 field into each fight (cfg.fight: shed, well, garden,
// rotfang). Dice are seeded (mulberry32 in place of Math.random) and the computer plays your level 1 Keeper too
// (G.autoA), so every bout is a fixed list of log lines. The cave fights (nest, cloaks) run at level 2 with the cave's Fear. FarluckFightParityTests plays the same bouts with
// LightKeeper.Core.Battle.FarluckFight and CpuAi, and must write the same lines.
// Usage: node tools/make_farluck_fight_fixtures.mjs <farluck-battle.html> <out-dir>
import { readFileSync, writeFileSync, mkdirSync } from 'node:fs';

const [src, out] = process.argv.slice(2);
if (!src || !out) throw new Error('usage: node tools/make_farluck_fight_fixtures.mjs <farluck-battle.html> <out-dir>');
const lines = readFileSync(src, 'utf8').split('\n');
const at = s => { const i = lines.findIndex(l => l.includes('// ====') && l.includes(s)); if (i < 0) throw new Error('marker not found: ' + s); return i; };
const end = lines.findIndex((l, i) => i > at('Farluck Farm battle mode') && l.startsWith('</script>'));
const code = lines.slice(at('rules data') + 1, at('setup screen')).join('\n') + '\n' + lines.slice(at('dice, Calamities'), at('your turn')).join('\n');
const rollList = lines.find(l => l.startsWith('function rollList('));
const cpu = lines.slice(at('the computer'), at('tooltips')).join('\n');
const farluck = lines.slice(at('Farluck Farm battle mode'), end).join('\n');

const harness = `
const style = { setProperty() {} };
const el = () => ({ innerHTML: '', className: '', hidden: false, textContent: '', style, onclick: null, insertAdjacentHTML() {}, appendChild() {}, prepend() {}, remove() {}, focus() {}, classList: { add() {}, remove() {} } });
const document = { getElementById: el, createElement: el, querySelector: el, querySelectorAll: () => [], addEventListener() {}, title: 'Hex 3v3', body: el() };
const matchMedia = () => ({ matches: true });
const parent = { postMessage() {} }, window = {};
const location = { hash: '#' + encodeURIComponent(JSON.stringify(CFG)) };
// drawing-only names the Farluck section touches
const hexPts = () => '', lift = () => 0, ROLE_FRAME = {}, cornerSVG = () => '', DICE_LOOK = { A: {} };
${code.replace('const sleep =', 'let sleep =')}
${rollList}
${cpu}
draw = () => {}; floatOn = () => {}; clearTrays = () => {}; banner = () => {}; say = () => {};
showRoll = async () => {}; sleep = async () => {}; beat = async () => {};
walk = async (u, path) => { for (const [c, r] of path) { u.c = c; u.r = r; } };
const OUT = [];
const canFreeMove = u => u.freeMove && moveRange(u) > 0; // from the "your turn" section
log = (u, ls) => { for (const l of ls) OUT.push({ u: u ? u.name : null, t: strip(l) }); };
const nextRound0 = nextRound; nextRound = async () => { if (G.round >= 200) throw new Error('bout did not end'); return nextRound0(); };
G.autoA = true; G.pace = 'sim';
${farluck}
return { G, OUT, MAP };`;

function mulberry32(s) { return function () { s |= 0; s = s + 0x6D2B79F5 | 0; let t = Math.imul(s ^ s >>> 15, 1 | s); t = t + Math.imul(t ^ t >>> 7, 61 | t) ^ t; return ((t ^ t >>> 14) >>> 0) / 4294967296; }; }
const ROLES = ['Brawler', 'Champion', 'Maverick', 'Soul Seer', 'Whisper'], LFS = ['Lizerus', 'Sapien', 'Leyf', 'Dimoneesh', 'Melkin'];
const bouts = []; let map = null;
const FEATS = [null, 'Powerful', 'Hardy', 'Brave', 'Lucky', 'Gentle', 'Perceptive', 'Deadeye', 'Agile', 'Mystical', 'Organic', 'Wise', 'Mysterious'];
for (const fight of ['shed', 'well', 'garden', 'rotfang', 'nest', 'cloaks'])
  for (let k = 0; k < 25; k++) {
    const role = ROLES[k % 5], lf = LFS[(k * 3 + 1) % 5], seed = 20261118 + bouts.length * 97;
    const cave = fight === 'nest' || fight === 'cloaks';
    // the caves: level 2, a Fear meter from 0 to 9, and now and then the Fear sigil's curse
    const feature = FEATS[(k + bouts.length) % FEATS.length]; // the 12 starting Features, and none
    const CFG = { lf, role, fight, ab: (k >> 2) & 1, ...(feature ? { feature } : {}), ...(cave ? { level: 2, fear: (k * 3) % 10, curse: k % 4 === 0 } : {}) };
    Math.random = mulberry32(seed);
    // the plots are inside the Farluck section's closure: read them back off the log ("N left in the garden")
    const H = new Function('CFG', harness.replace('const PLOTS = [', 'const PLOTS = globalThis.__PLOTS = ['))(CFG);
    for (let t = 0; t < 1000 && !H.G.over; t++) await new Promise(r => setTimeout(r, 0));
    if (!H.G.over) throw new Error(`bout ${fight} ${seed} did not end`);
    map = map || H.MAP;
    const won = H.G.units.some(u => u.team === 'A' && u.alive);
    bouts.push({ seed, cfg: CFG, rounds: H.G.round, won, plots: fight === 'garden' ? globalThis.__PLOTS.map(p => p.left) : null, fear: H.G.units.find(u => u.team === 'A').fear || 0, /* your Keeper's Fear, in every fight now (N8, Dec 3) */ map: fight === 'cloaks' ? [...H.MAP] : null, log: [...H.OUT],
      end: H.G.units.map(u => ({ name: u.name, life: u.life, c: u.c, r: u.r, alive: u.alive })) });
  }
mkdirSync(out, { recursive: true });
writeFileSync(`${out}/farluck-fights.json`, JSON.stringify({ source: 'farluck-battle.html (Farluck Farm battle mode), CPU on both teams', map, bouts }));
for (const f of ['shed', 'well', 'garden', 'rotfang', 'nest', 'cloaks']) {
  const b = bouts.filter(x => x.cfg.fight === f);
  console.log(`${f}: ${b.length} bouts, won ${b.filter(x => x.won).length}, ${b.reduce((s, x) => s + x.log.length, 0)} log lines, rounds ${Math.min(...b.map(x => x.rounds))}-${Math.max(...b.map(x => x.rounds))}`);
}
