// Battle parity fixtures for the Unity port. Runs the prototype's OWN combat code (hex-3v3.html sections
// "rules data" .. "setup screen" and "dice, Calamities" .. "your turn") headless in Node with seeded dice
// (mulberry32 in place of Math.random), plays whole bouts with a simple fixed policy, and records every log line.
// The C# Bout plays the same bouts with the same policy (Core.Tests/BattleParityTests.cs) and must write the same lines.
// It also records buildUnit() for every Keeper build, and (cpu.json) bouts where both teams are played by the
// prototype's own CPU ("the computer" section: optionsHere, bestMove, spotVal, aiTurn), replayed by CpuParityTests.
// Usage: node tools/make_battle_fixtures.mjs <hex-3v3.html> <out-dir>
import { readFileSync, writeFileSync, mkdirSync } from 'node:fs';

const [src, out] = process.argv.slice(2);
if (!src || !out) throw new Error('usage: node tools/make_battle_fixtures.mjs <hex-3v3.html> <out-dir>');
const lines = readFileSync(src, 'utf8').split('\n');
const at = s => { const i = lines.findIndex(l => l.includes('// ====') && l.includes(s)); if (i < 0) throw new Error('marker not found: ' + s); return i; };
const code = lines.slice(at('rules data') + 1, at('setup screen')).join('\n') + '\n' + lines.slice(at('dice, Calamities'), at('your turn')).join('\n');
// sleep is a const in the prototype; the harness swaps it for an instant one.
// rollList lives with the dice drawing code; take just that one line.
const rollList = lines.find(l => l.startsWith('function rollList('));
if (!rollList) throw new Error('rollList not found');
const codeH = code.replace('const sleep =', 'let sleep =') + '\n' + rollList;
// the prototype's CPU: riderVal, evStrike, buffVal, evAbility, spotVal, at, bestMove, optionsHere, describeMove, aiTurn
const cpuCode = lines.slice(at('the computer'), at('tooltips')).join('\n');

// --- the harness: DOM stubs, then the prototype code, then either the fixed policy or the prototype's own CPU
const harness = cpu => `
const el = () => ({ innerHTML: '', className: '', hidden: false, textContent: '', insertAdjacentHTML() {}, appendChild() {}, prepend() {}, remove() {}, focus() {}, classList: { add() {}, remove() {} } });
const document = { getElementById: el, createElement: el, querySelectorAll: () => [], addEventListener() {}, title: 'Hex 3v3' };
const matchMedia = () => ({ matches: true });
${codeH}
${cpu ? cpuCode : ''}
// ---- stubs for drawing and timing
draw = () => {}; floatOn = () => {}; clearTrays = () => {}; banner = () => {}; say = () => {};
showRoll = async () => {}; sleep = async () => {}; beat = async () => {};
walk = async (u, path) => { for (const [c, r] of path) { u.c = c; u.r = r; } };
const OUT = [];
log = (u, ls) => { for (const l of ls) OUT.push({ u: u ? u.name : null, t: strip(l) }); };
const canFreeMove = u => u.freeMove && moveRange(u) > 0;
// a bout that never ends would recurse forever: fail loudly instead
const nextRound0 = nextRound; nextRound = async () => { if (G.round >= 200) throw new Error('bout did not end'); return nextRound0(); };
${cpu ? '' : `// Fade Strike's spot score: the cover, high ground and distance parts of the CPU's spotVal (as Bout.DefaultSpotValue).
at = (u, c, r, f) => { const o = [u.c, u.r]; u.c = c; u.r = r; const v = f(); [u.c, u.r] = o; return v; };
spotVal = u => { const t = ter(u.c, u.r), E = enemiesOf(u); return (t.cover ? 1.2 : 0) + (t.high ? 0.8 : 0) - (E.length ? 0.35 * Math.min(...E.map(e => dist(pos(u), pos(e)))) : 0); };
// ---- the fixed policy (mirrored in BattleParityTests.Policy)
// like the prototype's finish(): log, pay the action, then check whether the bout is over
const fin = (u, L, cost) => { log(u, L); u.actions -= cost; checkEnd(); return true; };
const nearest = (u, h) => Math.min(...enemiesOf(u).map(e => dist(h, pos(e))));
async function step(u) {
  if (u.actions > 0) {
    for (const K of comboList(u)) { const T = comboTargets(u, K); if (T.length) return fin(u, await performCombo(u, K, T[0]), 1); }
    for (let i = 0; i < 2; i++) {
      const a = u.abs[i]; if (u.abUsed || u.cd[i]) continue;
      if (a.kind === 'fly') { const H = flyHexes(u, a.fly); if (H.length) return fin(u, await perform(u, a, H[0]), 1); continue; }
      const T = abTargets(u, a); if (T.length) return fin(u, await perform(u, a, T[0]), 1);
    }
    const W = weaponTargets(u); if (W.length) return fin(u, (await strike(u, W[0], weaponSpec(u))).lines, 1);
  }
  if (canFreeMove(u)) {
    const R = reachable(u, moveRange(u)); let best = null, bv = nearest(u, pos(u));
    for (let r = 0; r < ROWS; r++) for (let c = 0; c < COLS; c++) if (R.best.has(key(c, r))) { const v = nearest(u, [c, r]); if (v < bv) { bv = v; best = [c, r]; } }
    if (best) { const n = pathTo(R, u, ...best).length; [u.c, u.r] = best; u.freeMove = false; return fin(u, ['Free move: ' + n + ' hex' + (n > 1 ? 'es' : '') + terrainNote(...best) + '.'], 0); }
  }
  if (u.actions > 0) { u.fx.guard = 1; return fin(u, ['<b>Defend</b>: the next hit on ' + u.name + ' does 1 less damage.'], 1); }
  return false;
}
aiTurn = async u => {
  for (let s = 0; s < 12; s++) {
    if (!u.alive || G.over || (u.actions <= 0 && !canFreeMove(u))) return;
    if (!(await step(u))) break;
  }
  if (u.alive && !G.over && !(u.actions <= 0 && !canFreeMove(u))) log(u, ['Ends the turn.']);
};`}
function mulberry32(s) { return function () { s |= 0; s = s + 0x6D2B79F5 | 0; let t = Math.imul(s ^ s >>> 15, 1 | s); t = t + Math.imul(t ^ t >>> 7, 61 | t) ^ t; return ((t ^ t >>> 14) >>> 0) / 4294967296; }; }
return {
  units() {
    const outU = [];
    for (const lf of Object.keys(LIFEFORMS)) for (const role of Object.keys(ROLES)) for (const branch of ROLES[role].branches)
      for (const a1 of [0, 1]) for (const a3 of [0, 1]) for (const l2 of ['P', 'E', 'S', 'C']) {
        const u = buildUnit({ lf, role, branch, a1, a3, l2 }, 'A', 0);
        outU.push({ lf, role, branch, a1, a3, l2, life: u.life, def: u.def, st: u.st, main: u.main, wRange: u.wRange, roleDmg: u.roleDmg, abs: u.abs.map(a => a.name) });
      }
    return outU;
  },
  async bout(seed) {
    Math.random = mulberry32(seed);
    const A = randomRivals(), B = randomRivals();
    Math.random = mulberry32(seed + 1);
    const UA = A.map((sp, i) => buildUnit(sp, 'A', i)), UB = B.map((sp, i) => buildUnit(sp, 'B', i));
    nameTeam(UA, 'Your'); nameTeam(UB, 'Rival');
    G.units = [...UA, ...UB]; G.round = 0; G.over = false; G.autoA = true; G.turn = 0; G.order = [];
    OUT.length = 0;
    await nextRound();
    const alive = t => G.units.filter(u => u.team === t && u.alive).length;
    return { seed, A, B, rounds: G.round, winner: alive('A') ? 'A' : alive('B') ? 'B' : null, log: [...OUT],
      end: G.units.map(u => ({ name: u.name, life: u.life, c: u.c, r: u.r, alive: u.alive })) };
  },
};`;
const H = new Function(harness(false))(), CPU = new Function(harness(true))();
mkdirSync(out, { recursive: true });
const units = H.units();
writeFileSync(`${out}/units.json`, JSON.stringify(units));
const bouts = [];
for (let k = 0; k < 100; k++) bouts.push(await H.bout(20261110 + k * 101));
writeFileSync(`${out}/battle.json`, JSON.stringify({ policy: 'make_battle_fixtures.mjs step()', bouts }));
const cpuBouts = [];
for (let k = 0; k < 100; k++) cpuBouts.push(await CPU.bout(20261117 + k * 101));
writeFileSync(`${out}/cpu.json`, JSON.stringify({ policy: 'hex-3v3.html aiTurn (both teams)', bouts: cpuBouts }));
const cl = cpuBouts.map(b => b.log.length);
console.log(`cpu.json: ${cpuBouts.length} bouts, ${cl.reduce((a, b) => a + b, 0)} log lines, rounds ${Math.min(...cpuBouts.map(b => b.rounds))}-${Math.max(...cpuBouts.map(b => b.rounds))}, winners A ${cpuBouts.filter(b => b.winner === 'A').length} / B ${cpuBouts.filter(b => b.winner === 'B').length}`);
const lens = bouts.map(b => b.log.length);
console.log(`units.json: ${units.length} builds; battle.json: ${bouts.length} bouts, ${lens.reduce((a, b) => a + b, 0)} log lines, rounds ${Math.min(...bouts.map(b => b.rounds))}-${Math.max(...bouts.map(b => b.rounds))}`);
