// Outfit options for the castle folk and townsfolk, for N8 to pick from (docs/art-lab/outfits.html).
// Drawn with the intro prototype's own charSVG (castle-comet.html, unchanged), which takes opt.body (clothing over a
// plain tunic), opt.noFolkWear, opt.noCrest and opt.extra, and its WEAR garments. Round 2 (N8, Nov 17): the figures
// face right, so the new garments here are side-on: aprons hang along the front edge and tie at the back, vests open
// at the front edge, coats flare behind, scarves trail behind.
// Usage: node tools/make_outfit_lab.mjs <castle-comet.html> <out.html>
import fs from 'node:fs'; import path from 'node:path';
const [src, out] = process.argv.slice(2);
if (!src || !out) throw new Error('usage: node tools/make_outfit_lab.mjs <castle-comet.html> <out.html>');
const html = fs.readFileSync(src, 'utf8');
const i = html.indexOf('function shade(c,f)'), j = html.indexOf('/* ---------- classic character art');
if (i < 0 || j < 0) throw new Error('charSVG not found in ' + src);
const draw = html.slice(i, j);
const looks = ['const SKIN =', 'const ROLE_LOOK =', 'const LF_COLORS=', 'const FOLK_CLOTH=', 'const SIZE =', 'const specs', 'const WS']
  .map(k => html.split('\n').find(l => l.startsWith(k)));
if (looks.some(l => !l)) throw new Error('look tables not found');
const wearAt = html.indexOf('const WEAR = {'), wear = html.slice(wearAt, html.indexOf('\n};', wearAt) + 3);
const folkWearAt = html.indexOf('const FOLK_WEAR = {'), folkWear = html.slice(folkWearAt, html.indexOf('\n};', folkWearAt) + 3);
const castAt = html.indexOf('const CAST = {'), castCode = html.slice(castAt, html.indexOf('};', castAt) + 2);
if (wearAt < 0 || castAt < 0) throw new Error('WEAR or CAST not found');

const page = `<!doctype html><html><head><meta charset="utf-8"><title>Outfit Options</title>
<meta name="viewport" content="width=device-width,initial-scale=1">
<style>
body{margin:0;background:#2b2418;color:#f1e6cc;font:15px Georgia,serif;padding:16px}
h1{font-size:1.5rem;margin:.2em 0}.sub{color:#cbb98f;margin:0 0 14px;max-width:80ch}
h2{font-size:1.15rem;margin:22px 0 4px;color:#e8c260}.who{color:#cbb98f;font-size:.85rem;margin:0 0 8px}
.row{display:grid;grid-template-columns:repeat(auto-fill,minmax(128px,1fr));gap:8px;max-width:1180px}
.cell{background:radial-gradient(ellipse at 50% 85%,#5a5040 0,#3a3226 60%,#241d16 100%);border-radius:10px;text-align:center;padding:4px 2px 6px;border:1px solid #4a3e2c}
.cell.now{border:1px dashed #8a7a5a;opacity:.85}.cell.pick{border:2px solid #c99a3c}
.cell svg{width:100%;height:auto;max-height:170px;display:block}
.tag{font-size:.82rem;color:#f1e6cc}.tag b{color:#e8c260;margin-right:4px}
</style></head><body>
<h1>Outfit options, round 2</h1>
<p class="sub">Side-on clothes to match the figures, who face right: aprons hang along the front and tie at the back, vests open at the front edge, coats flare behind, scarves trail behind. The Sapien wrist squiggles are gone everywhere. Your castle picks are at the top, as they now look in the game. Each townsfolk "Now" is your pick for that Lifeform.
<div id="picks"></div><div id="tata"></div><div id="folk"></div>
<script>
${draw}
${looks.join('\n')}
${wear}
${folkWear}
${castCode}
const dark = (c, f = .7) => shade(c, f);
// ---------------------------------------------------------------- side-on garments (torso x -13 back to 15 front)
const S = {
  apron: (c = "#efe0b8", t = "#8a5a2a") => '<path d="M8 -70 Q4 -78 -2 -78" stroke="' + c + '" stroke-width="2.2" fill="none"/><path d="M7 -70 Q14 -72 16 -66 Q19 -40 19 -12 L9 -12 Q10 -40 7 -70Z" fill="' + c + '" ' + WS + '/><path d="M10 -40 h7" stroke="' + dark(c, .8) + '" stroke-width="1.4"/><path d="M-14 -37 L16 -37" stroke="#1d140c" stroke-width="3.6"/><path d="M-14 -37 L16 -37" stroke="' + t + '" stroke-width="2"/><path d="M-14 -37 l-6 -4 l0 7z M-14 -37 l-5 7 l3 1z" fill="' + t + '" ' + WS + '/>',
  vest: (c) => '<path d="M-13 -77 L11 -77 Q14 -60 13 -40 L-14 -40 Q-15 -58 -13 -77Z" fill="' + c + '" ' + WS + '/><path d="M10 -76 Q13 -60 12 -41" stroke="' + shade(c, 1.4) + '" stroke-width="1.5" fill="none"/>' + [-69, -61, -53, -45].map(y => '<circle cx="11.4" cy="' + y + '" r="1.3" fill="#d8b04a"/>').join("") + '<path d="M-10 -50 h6" stroke="' + dark(c) + '" stroke-width="1.4"/>',
  overalls: (c) => '<path d="M-10 -38 h24 l-1 27 h-8 l-2 -16 l-2 16 h-11z" fill="' + c + '" ' + WS + '/><path d="M5 -64 L13 -64 Q15 -50 14 -38 L5 -38Z" fill="' + c + '" ' + WS + '/><path d="M7 -63 L-2 -77 L-10 -76 L-12 -58" stroke="#1d140c" stroke-width="5" fill="none" stroke-linejoin="round"/><path d="M7 -63 L-2 -77 L-10 -76 L-12 -58" stroke="' + c + '" stroke-width="3" fill="none" stroke-linejoin="round"/><circle cx="7" cy="-62" r="1.5" fill="#d8b04a"/><path d="M-6 -24 h6" stroke="' + dark(c) + '" stroke-width="1.4"/>',
  coat: (c) => '<path d="M-13 -78 L13 -78 Q17 -56 15 -38 L17 -16 Q8 -13 2 -14 L-4 -12 Q-14 -10 -22 -12 Q-17 -40 -13 -78Z" fill="' + c + '" ' + WS + '/><path d="M13 -77 Q16 -56 14 -38 L16 -17" stroke="' + shade(c, 1.35) + '" stroke-width="1.5" fill="none"/>' + [-66, -56, -46].map(y => '<circle cx="13.6" cy="' + y + '" r="1.4" fill="#d8b04a"/>').join("") + '<path d="M-14 -38 L15 -38" stroke="' + dark(c, .6) + '" stroke-width="2"/><path d="M-6 -36 L-9 -13" stroke="' + dark(c) + '" stroke-width="1.6"/>',
  capelet: (c) => '<path d="M-15 -80 Q2 -88 16 -79 Q18 -70 12 -64 Q0 -60 -12 -62 Q-18 -66 -15 -80Z" fill="' + c + '" ' + WS + '/><path d="M-8 -78 Q-10 -70 -9 -63 M2 -80 Q1 -72 2 -62" stroke="' + dark(c) + '" stroke-width="1.4" fill="none"/><circle cx="13" cy="-76" r="2.4" fill="#d8b04a" ' + WS + '/>',
  kilt: (c) => '<path d="M-14 -38 L16 -38 L19 -18 Q2 -15 -17 -18Z" fill="' + c + '" ' + WS + '/><path d="M-8 -36 L-10 -19 M0 -36 L-1 -17 M8 -36 L10 -18" stroke="' + dark(c) + '" stroke-width="1.4"/>',
  jerkin: (c) => '<path d="M-13 -77 L13 -77 Q16 -56 14 -34 L-14 -34 Q-15 -56 -13 -77Z" fill="' + c + '" ' + WS + '/><path d="M10 -72 L13 -68 L10 -64 L13 -60 L10 -56 L13 -52 L10 -48 L13 -44" stroke="#e8d8a8" stroke-width="1.2" fill="none"/><path d="M-14 -36 L14 -36" stroke="' + dark(c, .6) + '" stroke-width="2.4"/>',
  scarf: (c) => '<path d="M-11 -76 Q-20 -70 -24 -58 L-19 -56 Q-16 -66 -9 -72Z" fill="' + c + '" ' + WS + '/><path d="M-12 -80 Q0 -72 14 -80 L14 -73 Q0 -65 -12 -73Z" fill="' + c + '" ' + WS + '/><path d="M-22 -60 l4 1" stroke="' + dark(c) + '" stroke-width="1.2"/>',
  pouch: (c = "#8a5a2a") => '<rect x="-20" y="-38" width="9" height="11" rx="2" fill="' + c + '" ' + WS + '/><path d="M-20 -34 h9" stroke="' + dark(c) + '" stroke-width="1.4"/><circle cx="-15.5" cy="-31" r="1.1" fill="#d8b04a"/>',
};
const cell = (L, opt, tag, cls = '') => '<div class="cell ' + cls + '"><svg viewBox="-55 -128 110 138">' + charSVG(L, opt) + '</svg><div class="tag">' + tag + '</div></div>';
const base = id => { const c = CAST[id]; return { lf: c.lf, role: c.role, skin: SKIN[c.lf], cloak: c.cloak, size: SIZE(c.lf) }; };
const castOpt = c => ({ extra: c.extra, noProp: c.noProp, body: c.body, noFolkWear: c.noFolkWear, noCrest: c.noCrest });
const names = { bruxanna: "Bruxanna F", wexler: "Wexler B", shnee: "Shnee C", faux: "Faux F", treywind: "Treywind C", georgia: "Georgia C", tata: "Tata B", meya: "Meya E", sloan: "Sloan A" };

let h = '<h2 style="font-size:1.3rem">Your castle picks</h2><div class="row">';
for (const id of Object.keys(CAST)) h += cell(base(id), castOpt(CAST[id]), '<b>' + names[id] + '</b>', "pick");
document.getElementById('picks').innerHTML = h + '</div>';

// Tata: Sapien, brews and the stage
const T = "#b24a5a", tataBase = { lf: "Sapien", role: "Folk", skin: SKIN.Sapien, cloak: T, size: 1 };
const tata = [
  ["A", "Apron and scarf", S.apron() + S.scarf("#e8c260")],
  ["B", "Vest and sash", S.vest("#5a2a3a") + WEAR.sash("#e8c260")],
  ["C", "Coat and scarf", S.coat("#7a2a3a") + S.scarf("#e8c260")],
  ["D", "Capelet and pouch", S.capelet("#e8c260") + S.pouch()],
  ["E", "Jerkin and kilt", S.kilt("#5a2a3a") + S.jerkin("#7a2a3a")],
  ["F", "Vest and apron", S.vest("#5a2a3a") + S.apron("#efe0b8", "#5a2a3a")],
];
let t = '<h2>Tata</h2><p class="who">Brews and the stage. Sapien.</p><div class="row">' + cell(base('tata'), castOpt(CAST.tata), '<b>Now</b>', 'now');
for (const [k, label, body] of tata) t += cell(tataBase, { noFolkWear: true, noProp: true, body }, '<b>' + k + '</b>' + label);
document.getElementById('tata').innerHTML = t + '</div>';

// Townsfolk: each Lifeform, side-on outfits
const sets = [
  ["Now", null],
  ["Apron", c => S.apron()], ["Vest", c => S.vest(dark(c, .7))], ["Overalls", c => S.overalls("#5a6a8a")], ["Coat", c => S.coat(dark(c, .75))],
  ["Capelet", c => S.capelet("#c99a3c")], ["Jerkin and kilt", c => S.kilt(dark(c, .7)) + S.jerkin(c)], ["Scarf and pouch", c => S.scarf("#e8c260") + S.pouch()],
  ["Sash", c => WEAR.sash("#b24a2a")], ["Smock and tools", c => WEAR.smock(shade(c, 1.1)) + WEAR.tools()], ["Robe and rope", c => WEAR.robe(c) + WEAR.rope()],
];
let f = '<h2 style="font-size:1.3rem;margin-top:30px">Townsfolk</h2>';
for (const lf of Object.keys(SKIN)) {
  const cl = FOLK_CLOTH[lf];
  f += '<h2>' + lf + '</h2><div class="row">';
  sets.forEach(([label, body], n) => {
    const L = { lf, role: "Folk", skin: LF_COLORS[lf][0], cloak: cl, size: SIZE(lf) };
    f += body ? cell(L, { noFolkWear: true, body: body(cl) }, '<b>' + n + '</b>' + label) : cell(L, {}, '<b>Now</b>', 'now');
  });
  f += '</div>';
}
document.getElementById('folk').innerHTML = f;
</script></body></html>`;
fs.mkdirSync(path.dirname(out), { recursive: true }); fs.writeFileSync(out, page);
console.log('wrote', out);
