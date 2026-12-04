// Draws the item icons the castle and Farluck Farm need that the prototypes have no art for: weapons, armor, dishes
// (Nutrient Paste too) and the Pack's story things. Flat shapes with a dark outline, like the prototype's other art.
// Writes <out dir>/items.png (8 icons a row, 96px each, clear background) and items.json (the names in order),
// screenshotting one SVG page with headless Edge.
//   node tools/make_item_icons.mjs PathOfTheLightKeeper/Assets/_Project/Art/Items/Resources/Items
import fs from 'node:fs'; import os from 'node:os'; import path from 'node:path'; import { execFileSync } from 'node:child_process';

const out = process.argv[2] && path.resolve(process.argv[2]);
if (!out) { console.error('usage: node tools/make_item_icons.mjs <out dir>'); process.exit(1); }
const O = '#1d140c';
const C = { wood: '#9a6534', woodD: '#6e4422', metal: '#cdd2dc', metalD: '#8a92a4', bone: '#efe6cf', leather: '#7a4a26', gold: '#f0c04f',
  cloth: '#6f9a5e', frost: '#82cbd9', red: '#c8463c', clay: '#c98a5a', paste: '#a9b39a', cream: '#e8d6a6', paper: '#f3e6c8' };
const p = (d, fill, w = 3) => `<path d="${d}" fill="${fill}" stroke="${O}" stroke-width="${w}" stroke-linejoin="round" stroke-linecap="round"/>`;
const r = (x, y, w, h, fill, rx = 2) => `<rect x="${x}" y="${y}" width="${w}" height="${h}" rx="${rx}" fill="${fill}" stroke="${O}" stroke-width="3" stroke-linejoin="round"/>`;
const c = (x, y, rr, fill) => `<circle cx="${x}" cy="${y}" r="${rr}" fill="${fill}" stroke="${O}" stroke-width="3"/>`;
const e = (x, y, rx, ry, fill) => `<ellipse cx="${x}" cy="${y}" rx="${rx}" ry="${ry}" fill="${fill}" stroke="${O}" stroke-width="3"/>`;
const line = (d, color, w) => `<path d="${d}" fill="none" stroke="${color}" stroke-width="${w}" stroke-linecap="round" stroke-linejoin="round"/>`;
const cord = (d, color, w = 5) => line(d, O, w + 4) + line(d, color, w);   // an outlined line
const tilt = (deg, s) => `<g transform="rotate(${deg} 48 48)">${s}</g>`;

// a blade pointing up from (48, top) to y = 58, with a guard, a grip and a pommel; tilted like it's lying in the chest
const blade = (top, wide, color, grip = 18, jag = false) => {
  const half = wide / 2, tip = top, base = 58;
  const edge = jag ? `L${48 + half} ${tip + 14} L${48 + half - 3} ${tip + 22} L${48 + half} ${tip + 30} L${48 + half - 3} ${tip + 38} L${48 + half} ${base}` : `L${48 + half} ${tip + 12} L${48 + half} ${base}`;
  return p(`M48 ${tip} ${edge} L${48 - half} ${base} L${48 - half} ${tip + 12} Z`, color)
    + line(`M48 ${tip + 8} L48 ${base - 3}`, 'rgba(0,0,0,.18)', 2)
    + r(32, base, 32, 7, C.gold, 3) + r(44, base + 7, 8, grip, C.leather, 2) + c(48, base + 10 + grip, 5, C.gold);
};
const handle = (len = 70) => r(44, 88 - len, 8, len, C.wood, 3);
const bowl = (fill, extra = '') => p('M14 46 Q48 96 82 46 Z', C.clay) + e(48, 46, 34, 9, fill) + extra + line('M24 66 Q48 80 72 66', 'rgba(0,0,0,.15)', 3);
const tunic = (fill, extra = '') => p('M30 14 L40 18 Q48 24 56 18 L66 14 L84 30 L74 42 L68 38 L68 84 L28 84 L28 38 L22 42 L12 30 Z', fill) + extra;

const ICONS = {
  axe: tilt(35, handle(74) + p('M52 18 Q80 10 82 38 Q70 44 52 40 Z', C.metal) + p('M44 22 L34 25 L34 34 L44 36 Z', C.metalD)),
  axe2: tilt(35, handle(78) + p('M52 14 Q84 6 86 40 Q72 46 52 42 Z', C.metal) + p('M44 14 Q12 6 10 40 Q24 46 44 42 Z', C.metal)),
  bonedagger: `<g transform="translate(48 50) scale(1.22) translate(-48 -48)">${tilt(-30, `<g transform="translate(-5 0)">${blade(18, 12, C.bone, 16, true)}</g>`) + tilt(30, `<g transform="translate(5 0)">${blade(18, 12, C.bone, 16, true)}</g>`)}</g>`,   // a pair, crossed
  boneblade: tilt(35, blade(6, 13, C.bone, 16, true)),
  bow: tilt(20, line('M34 10 L34 86', C.bone, 2) + cord('M34 10 Q84 48 34 86', C.wood, 5) + r(52, 42, 8, 12, C.leather, 2)),
  dagger: tilt(35, blade(20, 12, C.metal, 16)),
  gauntlets: p('M26 86 L26 52 Q26 40 34 40 L34 26 Q34 20 39 20 Q44 20 44 26 L44 22 Q44 16 49 16 Q54 16 54 22 L54 24 Q54 18 59 18 Q64 18 64 24 L64 30 Q64 25 69 25 Q74 25 74 31 L74 60 Q74 72 64 78 L64 86 Z', C.metal)
    + line('M34 40 L34 52 M44 26 L44 50 M54 24 L54 50 M64 30 L64 52', C.metalD, 2) + r(24, 78, 42, 10, C.leather, 3),
  hammer: tilt(35, handle(70) + r(30, 14, 36, 20, C.metal, 3) + line('M38 14 L38 34', C.metalD, 2)),
  hammer2: tilt(35, handle(78) + r(22, 8, 52, 28, C.metal, 4) + line('M32 8 L32 36 M64 8 L64 36', C.metalD, 2)),
  sling: cord('M20 18 Q30 50 42 62', C.leather, 3) + cord('M76 18 Q66 50 54 62', C.leather, 3) + p('M36 58 Q48 80 60 58 Q48 66 36 58 Z', C.leather) + c(48, 64, 6, C.metalD) + c(20, 16, 5, C.leather) + c(76, 16, 5, C.leather),
  knives: tilt(-25, `<g transform="translate(-14 4) scale(.8)">${blade(18, 10, C.metal, 12)}</g>`) + tilt(0, `<g transform="translate(9.6 6) scale(.8)">${blade(18, 10, C.metal, 12)}</g>`) + tilt(25, `<g transform="translate(34 4) scale(.8)">${blade(18, 10, C.metal, 12)}</g>`),
  staff: tilt(30, r(44, 22, 8, 70, C.wood, 3) + p('M48 4 L58 16 L48 28 L38 16 Z', C.frost) + p('M40 22 Q48 30 56 22', 'none') + cord('M40 30 L56 34', C.leather, 3)),
  sword: tilt(35, blade(4, 12, C.metal, 18)),
  swordshield: `<g transform="translate(48 48) scale(1.1) translate(-48 -48)">${tilt(-40, `<g transform="translate(-4 -2)">${blade(2, 12, C.metal, 18)}</g>`)}</g>` + `<g transform="translate(30 30) scale(.66)">${p('M48 8 L80 18 Q82 58 48 88 Q14 58 16 18 Z', C.metal) + p('M48 18 L70 25 Q72 56 48 78 Q24 56 26 25 Z', C.wood) + line('M48 18 L48 78 M27 42 L69 42', C.woodD, 3) + c(48, 42, 7, C.gold)}</g>`,
  sword2: tilt(35, `<g transform="translate(0 -6)">${blade(0, 16, C.metal, 26)}</g>`),
  flute: tilt(-40, r(42, 4, 12, 88, C.wood, 6) + [18, 30, 42, 54, 66].map(y => `<circle cx="48" cy="${y}" r="2.6" fill="${O}"/>`).join('') + line('M42 12 L54 12 M42 80 L54 80', C.woodD, 3)),
  lute: tilt(30, r(43, 4, 10, 46, C.woodD, 3) + r(40, 2, 16, 10, C.wood, 3) + e(48, 66, 24, 26, C.wood) + c(48, 62, 7, C.woodD) + line('M46 10 L46 84 M50 10 L50 84', C.bone, 1.2) + r(40, 80, 16, 5, C.woodD, 2)),
  ocarina: p('M14 52 Q14 26 46 24 Q80 22 84 48 Q86 74 52 76 Q20 78 14 52 Z', C.clay) + r(70, 34, 18, 10, C.clay, 4) + [[34, 44], [46, 40], [58, 42], [40, 58], [54, 58]].map(([x, y]) => `<circle cx="${x}" cy="${y}" r="3.4" fill="${O}"/>`).join(''),
  violin: tilt(30, r(44, 2, 8, 34, C.woodD, 3) + c(48, 6, 5, C.woodD) + p('M48 34 Q30 32 30 46 Q30 54 36 56 Q28 60 28 72 Q28 90 48 90 Q68 90 68 72 Q68 60 60 56 Q66 54 66 46 Q66 32 48 34 Z', C.wood)
    + line('M40 60 q-3 6 0 10 M56 60 q3 6 0 10', O, 2) + line('M46 8 L46 84 M50 8 L50 84', C.bone, 1.2) + r(42, 80, 12, 5, C.woodD, 2)),

  bonearmor: tunic(C.leather, [34, 44, 54, 64].map(y => line(`M32 ${y} Q48 ${y + 6} 64 ${y}`, O, 7) + line(`M32 ${y} Q48 ${y + 6} 64 ${y}`, C.bone, 4)).join('')),
  clotharmor: tunic(C.cloth, line('M40 18 Q48 34 56 18', O, 3) + line('M28 70 L68 70', O, 3) + r(44, 66, 8, 8, C.gold, 2)),
  metalarmor: p('M26 16 L40 20 Q48 26 56 20 L70 16 L80 30 L70 40 L70 76 Q48 90 26 76 L26 40 L16 30 Z', C.metal) + line('M48 28 L48 82', C.metalD, 3) + line('M30 46 Q48 54 66 46', C.metalD, 3) + c(48, 36, 4, C.gold),
  woodarmor: tunic(C.wood, [40, 52, 64, 76].map(y => line(`M28 ${y} L68 ${y}`, C.woodD, 3)).join('') + c(34, 46, 2, O) + c(62, 46, 2, O)),
  shield: p('M48 8 L80 18 Q82 58 48 88 Q14 58 16 18 Z', C.metal) + p('M48 18 L70 25 Q72 56 48 78 Q24 56 26 25 Z', C.wood) + line('M48 18 L48 78 M27 42 L69 42', C.woodD, 3) + c(48, 42, 6, C.gold),

  paste: r(22, 30, 52, 52, C.metalD, 8) + e(48, 30, 26, 8, C.metal) + p('M30 30 Q36 18 48 22 Q60 14 66 30 Z', C.paste) + line('M28 52 L68 52', C.metal, 3) + cord('M62 24 L80 8', C.metal, 3),
  porridge: bowl(C.cream, `<circle cx="38" cy="45" r="2.4" fill="${C.woodD}"/><circle cx="52" cy="43" r="2.4" fill="${C.woodD}"/><circle cx="60" cy="48" r="2.4" fill="${C.woodD}"/>`) + cord('M58 40 L80 14', C.wood, 4),
  soup: bowl('#9a4a2e', `<ellipse cx="38" cy="46" rx="5" ry="3" fill="#5a1e1a"/><ellipse cx="55" cy="44" rx="5" ry="3" fill="#5a1e1a"/><ellipse cx="60" cy="49" rx="4" ry="2.6" fill="#5a1e1a"/>`)
    + line('M36 30 q-4 -8 0 -14 M48 28 q-4 -8 0 -14 M60 30 q-4 -8 0 -14', 'rgba(255,255,255,.55)', 3),
  tart: e(48, 62, 38, 16, C.cream) + p('M10 56 Q48 78 86 56 L86 62 Q48 86 10 62 Z', '#d6a85a') + e(48, 54, 32, 11, '#b8325a') + c(38, 52, 3, '#e86a8a') + c(54, 50, 3, '#e86a8a') + c(60, 57, 3, '#e86a8a'),
  cooler: p('M26 18 L70 18 L64 86 L32 86 Z', 'rgba(220,240,255,.55)') + p('M29 40 L67 40 L64 84 L32 84 Z', '#8fd0a0', 0) + line('M29 40 L67 40', O, 2) + c(40, 30, 7, '#e86a8a') + cord('M54 10 L60 60', C.red, 3) + p('M26 18 L70 18 L64 86 L32 86 Z', 'none'),
  stew: r(16, 34, 64, 46, '#3a3a44', 10) + e(48, 34, 32, 9, '#8a5a2e') + c(36, 33, 4, '#e3a03a') + c(52, 31, 4, '#b8325a') + c(60, 36, 3.5, '#6f9a5e') + r(8, 40, 10, 8, '#3a3a44', 3) + r(78, 40, 10, 8, '#3a3a44', 3)
    + line('M34 24 q-4 -8 0 -14 M48 22 q-4 -8 0 -14 M62 24 q-4 -8 0 -14', 'rgba(255,255,255,.55)', 3),

  shard: p('M48 6 L66 34 L56 90 L40 90 L30 34 Z', C.frost) + line('M48 6 L48 90 M30 34 L48 44 L66 34', 'rgba(255,255,255,.6)', 2) + p('M48 6 L66 34 L56 90 L40 90 L30 34 Z', 'none'),
  charm: line('M26 10 Q48 40 70 10', O, 4) + line('M26 10 Q48 40 70 10', C.leather, 2) + p('M48 34 L64 52 L48 84 L32 52 Z', C.gold) + c(48, 56, 7, C.red),
  lantern: cord('M38 18 Q48 2 58 18', C.metalD, 3) + r(32, 18, 32, 8, C.metalD, 3) + r(30, 26, 36, 50, 'rgba(240,192,79,.85)', 6) + line('M40 26 L40 76 M56 26 L56 76', C.metalD, 3) + p('M44 60 Q48 40 52 60 Q48 66 44 60 Z', '#fff3c4') + r(28, 76, 40, 8, C.metalD, 3),
  note: p('M20 18 L66 14 L78 26 L76 82 L22 84 Z', C.paper) + p('M66 14 L66 26 L78 26', C.cream) + [36, 48, 60, 72].map(y => line(`M30 ${y} L66 ${y - 1}`, '#8a7a5a', 2)).join(''),
  recipe: r(22, 16, 52, 62, C.paper, 3) + e(48, 16, 30, 7, C.cream) + e(48, 80, 30, 7, C.cream) + [32, 42, 52, 62].map(y => line(`M32 ${y} L64 ${y}`, '#8a7a5a', 2)).join('') + c(64, 64, 6, C.red),
  bucket: p('M20 34 L76 34 L68 86 L28 86 Z', C.wood) + e(48, 34, 28, 7, '#3f7fa6') + line('M24 52 L72 52 M27 72 L69 72', C.metalD, 4) + line('M20 34 Q48 0 76 34', O, 3),
  herbs: [[-30, '#5f8f4a'], [-10, '#7fb060'], [12, '#5f8f4a'], [30, '#8fc274']].map(([a, col]) => tilt(a, p('M48 70 Q30 40 48 10 Q66 40 48 70 Z', col) + line('M48 66 L48 16', 'rgba(0,0,0,.25)', 2))).join('') + r(38, 66, 20, 10, C.leather, 3) + cord('M48 76 L48 90', '#5f8f4a', 3),
  salve: e(48, 66, 34, 14, C.metalD) + r(14, 44, 68, 22, C.metal, 3) + e(48, 44, 34, 12, '#d8e8c8') + c(48, 44, 5, '#8fc274'),
  thread: line('M14 70 Q28 30 48 50 T82 30', O, 8) + line('M14 70 Q28 30 48 50 T82 30', '#8a1e22', 4) + c(80, 30, 4, '#8a1e22'),
  stone: e(34, 70, 22, 12, '#a8a496') + e(62, 72, 20, 11, '#8e8a7c') + e(48, 52, 22, 12, '#b8b4a6') + line('M38 50 Q48 46 58 50', 'rgba(255,255,255,.35)', 3),   // flat creek stones (N8, Dec 3)
  wood: tilt(-12, r(14, 54, 68, 14, C.wood, 7) + e(82, 61, 5, 7, '#c8935a')) + tilt(10, r(14, 36, 68, 14, C.woodD, 7) + e(82, 43, 5, 7, '#c8935a')) + cord('M44 30 L44 74', C.leather, 3),   // a bundle of dry branches
  seeds: p('M24 40 Q20 86 48 86 Q76 86 72 40 Q60 30 48 34 Q36 30 24 40 Z', '#b89a6a') + cord('M34 36 Q48 44 62 36', C.leather, 3) + `<g>${[[40, 58], [50, 64], [58, 54], [46, 72]].map(([x, y]) => e(x, y, 4, 3, C.woodD)).join('')}</g>`,
};

const names = Object.keys(ICONS), cols = 8, rows = Math.ceil(names.length / cols), W = cols * 96, H = rows * 96;
const svg = `<svg xmlns="http://www.w3.org/2000/svg" width="${W}" height="${H}" viewBox="0 0 ${W} ${H}">`
  + names.map((n, i) => `<g transform="translate(${(i % cols) * 96} ${Math.floor(i / cols) * 96}) translate(48 48) scale(.92) translate(-48 -48)">${ICONS[n]}</g>`).join('') + '</svg>';
const tmp = fs.mkdtempSync(path.join(os.tmpdir(), 'lk-items-'));
const page = path.join(tmp, 'items.html');
fs.writeFileSync(page, `<!doctype html><html><head><style>html,body{margin:0;background:transparent;overflow:hidden}</style></head><body>${svg}</body></html>`);
fs.mkdirSync(out, { recursive: true });
if (fs.existsSync(path.join(out, 'items.png'))) fs.unlinkSync(path.join(out, 'items.png'));   // so the wait below can't mistake the old picture for the new one
const edge = 'C:/Program Files (x86)/Microsoft/Edge/Application/msedge.exe';
execFileSync(edge, ['--headless=new', '--disable-gpu', '--hide-scrollbars', `--window-size=${W},${H}`, '--default-background-color=00000000', '--force-device-scale-factor=1', '--virtual-time-budget=5000', '--run-all-compositor-stages-before-draw',
  `--user-data-dir=${path.join(tmp, 'prof')}`, `--screenshot=${path.join(out, 'items.png')}`, 'file:///' + page.replace(/\\/g, '/')], { stdio: 'ignore' });
// Edge's launcher can return before the screenshot is written: wait for it, up to 40 seconds.
const png = path.join(out, 'items.png'), until = Date.now() + 40000;
while (!fs.existsSync(png) && Date.now() < until) execFileSync(process.execPath, ['-e', 'setTimeout(()=>{}, 300)']);
if (!fs.existsSync(png)) { console.error('Edge did not write ' + png); process.exit(1); }
fs.writeFileSync(path.join(out, 'items.json'), JSON.stringify({ cols, cell: 96, names }, null, 1));
console.log(`${names.length} icons -> ${path.join(out, 'items.png')}`);
