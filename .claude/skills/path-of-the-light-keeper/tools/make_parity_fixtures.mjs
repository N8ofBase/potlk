// Parity fixtures for the Unity C# port of Path of the Light Keeper.
// 1. Hex math: pulls the map and hex functions out of prototypes/html/hex-3v3.html (between the
//    "map: a mirror-fair" and "state + helpers" markers) and records toCube, dist, neighbors, line,
//    sight and Dijkstra reach for the 15x10 sparring map.
// 2. Dice: the first rolls of the balance sim's seeded RNG (mulberry32, seed 20261110), so a C# port
//    of prototypes/sim can be checked against report-test2.txt.
// Usage (from the skill folder or a copy in the repo):
//   node tools/make_parity_fixtures.mjs <path-to-hex-3v3.html> <out-dir>
import { readFileSync, writeFileSync, mkdirSync } from 'node:fs';

const [src = 'prototypes/html/hex-3v3.html', out = 'parity-fixtures'] = process.argv.slice(2);
const html = readFileSync(src, 'utf8').split('\n');
const a = html.findIndex((l) => l.includes('map: a mirror-fair')), b = html.findIndex((l) => l.includes('state + helpers'));
if (a < 0 || b < 0) throw new Error('markers not found in ' + src);
const code = html.slice(a + 1, b).join('\n');
const H = new Function(code + '\nreturn { MAP, START, COLS, ROWS, TER, ter, toCube, fromCube, dist, neighbors, line, sight };')();
mkdirSync(out, { recursive: true });

const cells = [];
for (let r = 0; r < H.ROWS; r++) for (let c = 0; c < H.COLS; c++) cells.push([c, r]);
const hex = { map: H.MAP, cols: H.COLS, rows: H.ROWS, start: H.START,
  toCube: cells.map(([c, r]) => ({ c, r, cube: H.toCube(c, r) })),
  neighbors: cells.map(([c, r]) => ({ c, r, n: H.neighbors(c, r) })), pairs: [], reach: [] };
// every pair from a spread of sources: distance, line and sight
const sources = cells.filter(([c, r]) => (c * 7 + r * 3) % 5 === 0);
for (const s of sources) for (const t of cells) {
  if (s[0] === t[0] && s[1] === t[1]) continue;
  hex.pairs.push({ a: s, b: t, dist: H.dist(s, t), line: H.line(s, t), sight: H.sight(s, t) });
}
// movement: Dijkstra with terrain costs from each start hex, budgets 3..6, nobody else on the board
for (const s of [...H.START.A, ...H.START.B]) for (const budget of [3, 4, 5, 6]) {
  const best = new Map([[s.join(','), 0]]), q = [[0, ...s]];
  while (q.length) {
    q.sort((x, y) => x[0] - y[0]); const [d, c, r] = q.shift();
    for (const [nc, nr] of H.neighbors(c, r)) {
      const t = H.ter(nc, nr); if (t.block) continue;
      const nd = d + t.cost; if (nd > budget) continue;
      if (nd < (best.get(nc + ',' + nr) ?? 99)) { best.set(nc + ',' + nr, nd); q.push([nd, nc, nr]); }
    }
  }
  best.delete(s.join(','));
  hex.reach.push({ from: s, budget, cost: Object.fromEntries([...best].sort()) });
}
writeFileSync(`${out}/hex.json`, JSON.stringify(hex));

// mulberry32, exactly as prototypes/sim/sim.mjs seed()
function mulberry32(s) { return function () { s |= 0; s = s + 0x6D2B79F5 | 0; let t = Math.imul(s ^ s >>> 15, 1 | s); t = t + Math.imul(t ^ t >>> 7, 61 | t) ^ t; return ((t ^ t >>> 14) >>> 0) / 4294967296; }; }
const g = mulberry32(20261110);
const rngFx = { seed: 20261110, algo: 'mulberry32', d20: Array.from({ length: 100 }, () => 1 + Math.floor(g() * 20)) };
// Fresh streams from the same seed: raw values, mixed die sizes (sim d(n)), and dice-list sums (sim roll / prototype rollDice).
const g2 = mulberry32(20261110); rngFx.raw = Array.from({ length: 20 }, () => g2());
const g3 = mulberry32(20261110), SIDES = [4, 6, 8, 10, 12, 20, 100];
rngFx.mixed = Array.from({ length: 70 }, (_, i) => ({ sides: SIDES[i % 7], v: 1 + Math.floor(g3() * SIDES[i % 7]) }));
const g4 = mulberry32(20261110), LISTS = [[[1, 8]], [[2, 6]], [[2, 8], [1, 6]], [[4, 6]], [[1, 12], [2, 4]]];
rngFx.lists = Array.from({ length: 25 }, (_, i) => { const list = LISTS[i % 5]; return { list, sum: list.reduce((s, [n, d]) => { for (let k = 0; k < n; k++) s += 1 + Math.floor(g4() * d); return s; }, 0) }; });
writeFileSync(`${out}/rng.json`, JSON.stringify(rngFx));
console.log(`hex.json: ${hex.pairs.length} pairs, ${hex.reach.length} reach sets; rng.json: 100 d20`);
