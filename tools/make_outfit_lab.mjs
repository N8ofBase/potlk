// Outfit options for the castle folk and townsfolk, for N8 to pick from. Drawn with the intro prototype's own charSVG
// (castle-comet.html), copied with three small hooks added: opt.noCrest (a Lizerus with its head crest off, so a hat
// fits), opt.noFolkWear (a plain tunic instead of each Lifeform's default townsfolk wear) and opt.body (clothing drawn
// over the tunic, under the collar, head and arms). Hats and pins still go in opt.extra, after the head.
// Writes docs/art-lab/outfits.html. Usage: node tools/make_outfit_lab.mjs <castle-comet.html> <out.html>
import fs from 'node:fs'; import path from 'node:path';
const [src, out] = process.argv.slice(2);
if (!src || !out) throw new Error('usage: node tools/make_outfit_lab.mjs <castle-comet.html> <out.html>');
const html = fs.readFileSync(src, 'utf8');
const i = html.indexOf('function shade(c,f)'), j = html.indexOf('/* ---------- classic character art');
if (i < 0 || j < 0) throw new Error('charSVG not found in ' + src);
let draw = html.slice(i, j);
const hook = (from, to) => { if (!draw.includes(from)) throw new Error('hook not found: ' + from); draw = draw.replace(from, to); };
// the Lizerus crest is the two paths that start at "M10 -103 Q4 -116" and end with the crest lines "M-6 -103 L-20 -96"
const c0 = draw.indexOf('<path d="M10 -103 Q4 -116'), c1 = draw.indexOf('/>', draw.indexOf('M-6 -103 L-20 -96')) + 2;
if (c0 < 0 || c1 < 2) throw new Error('Lizerus crest not found');
draw = draw.slice(0, c0) + '${opt.noCrest?"":`' + draw.slice(c0, c1) + '`}' + draw.slice(c1);
hook('const folkWear=!folk?"":', 'const folkWear=!folk||opt.noFolkWear?"":');
hook('${torso}${folkWear}${collar}', '${torso}${folkWear}${opt.body||""}${collar}');
const looks = ['const SKIN =', 'const ROLE_LOOK =', 'const LF_COLORS=', 'const FOLK_CLOTH=', 'const SIZE =', 'const crown', 'const specs', 'const strawHat', 'const bandana', 'const apron']
  .map(k => html.split('\n').find(l => l.startsWith(k)));
if (looks.some(l => !l)) throw new Error('look tables not found');
const castAt = html.indexOf('const CAST = {'), castCode = html.slice(castAt, html.indexOf('};', castAt) + 2);

const page = `<!doctype html><html><head><meta charset="utf-8"><title>Outfit Options</title>
<meta name="viewport" content="width=device-width,initial-scale=1">
<style>
body{margin:0;background:#2b2418;color:#f1e6cc;font:15px Georgia,serif;padding:16px}
h1{font-size:1.5rem;margin:.2em 0}.sub{color:#cbb98f;margin:0 0 14px;max-width:80ch}
h2{font-size:1.15rem;margin:22px 0 4px;color:#e8c260}.who{color:#cbb98f;font-size:.85rem;margin:0 0 8px}
.row{display:grid;grid-template-columns:repeat(auto-fill,minmax(128px,1fr));gap:8px;max-width:1180px}
.cell{background:radial-gradient(ellipse at 50% 85%,#5a5040 0,#3a3226 60%,#241d16 100%);border-radius:10px;text-align:center;padding:4px 2px 6px;border:1px solid #4a3e2c}
.cell.now{border:1px dashed #8a7a5a;opacity:.85}
.cell svg{width:100%;height:auto;max-height:170px;display:block}
.tag{font-size:.82rem;color:#f1e6cc}.tag b{color:#e8c260;margin-right:4px}
</style></head><body>
<h1>Outfit options</h1>
<p class="sub">Drawn with the prototype's own figure code. Each castle person has their look now (dashed), then lettered options. Pick by name and letter, for example "Bruxanna B, Shnee C, Faux A". The Lizerus crest comes off only under a hat. Townsfolk below: each Lifeform in everyday outfits, numbered.</p>
<div id="cast"></div><div id="folk"></div>
<script>
${draw}
${looks.join('\n')}
${castCode}
const OL2 = "#1d140c";
const sw = 'stroke="#1d140c" stroke-width="1.6" stroke-linejoin="round"';
const dark = (c, f = .7) => shade(c, f);
// ---------------------------------------------------------------- clothing (drawing units: torso x -13..15, y -77..-26)
const W = {
  apron: (c = "#efe0b8", t = "#c99a3c") => '<path d="M-6 -66 Q2 -76 9 -66" stroke="' + c + '" stroke-width="2" fill="none"/><path d="M-9 -66 h20 l3 54 h-26z" fill="' + c + '" ' + sw + '/><path d="M-9 -60 h20" stroke="' + t + '" stroke-width="1.5"/><rect x="-4" y="-46" width="10" height="8" rx="1.5" fill="' + dark(c, .88) + '" ' + sw + '/>',
  leather: (c = "#6a4426") => '<path d="M-6 -68 Q2 -78 9 -68" stroke="' + dark(c) + '" stroke-width="2.4" fill="none"/><path d="M-10 -68 h22 l3 56 h-28z" fill="' + c + '" ' + sw + '/><path d="M-8 -64 h18" stroke="' + shade(c, 1.35) + '" stroke-width="1.2"/>' + [[-6, -62], [8, -62], [-8, -16], [10, -16]].map(([x, y]) => '<circle cx="' + x + '" cy="' + y + '" r="1.3" fill="#d8b04a"/>').join(""),
  vest: (c) => '<path d="M-13 -77 L-3 -75 L-1 -35 L-14 -35 Q-15 -56 -13 -77Z" fill="' + c + '" ' + sw + '/><path d="M5 -75 L13 -77 Q16 -56 14 -35 L3 -35Z" fill="' + c + '" ' + sw + '/>' + [-67, -58, -49].map(y => '<circle cx="5.5" cy="' + y + '" r="1.5" fill="#d8b04a" ' + sw.replace('1.6', '.8') + '/>').join(""),
  sash: (c) => '<path d="M-13 -77 L-6 -78 L16 -41 L13 -33Z" fill="' + c + '" ' + sw + '/><circle cx="13" cy="-37" r="3.4" fill="' + dark(c, .85) + '" ' + sw + '/><path d="M12 -34 l1 11 l3 -1 l-1 -10 M15 -35 l4 9 l2 -2 l-3 -8" fill="' + c + '" ' + sw + '/>',
  coat: (c) => '<path d="M-13 -78 L-2 -77 L0 -12 Q-8 -10 -17 -12 Q-16 -44 -13 -78Z" fill="' + c + '" ' + sw + '/><path d="M6 -77 L14 -78 Q17 -44 19 -12 Q12 -10 6 -12Z" fill="' + c + '" ' + sw + '/><path d="M-2 -77 L3 -66 L1 -77Z M6 -77 L4 -66 L8 -77Z" fill="' + shade(c, 1.3) + '" ' + sw + '/>' + [-58, -48, -38].map(y => '<circle cx="8" cy="' + y + '" r="1.5" fill="#d8b04a"/>').join("") + '<path d="M-10 -40 Q-12 -24 -13 -14" stroke="' + dark(c) + '" stroke-width="2" fill="none"/>',
  overalls: (c) => '<path d="M-10 -38 h23 l0 27 h-9 l-1.6 -17 l-1.6 17 h-11z" fill="' + c + '" ' + sw + '/><path d="M-8 -63 h18 v27 h-18z" fill="' + c + '" ' + sw + '/><path d="M-8 -62 L-11 -77 M10 -62 L12 -77" stroke="#1d140c" stroke-width="5"/><path d="M-8 -62 L-11 -77 M10 -62 L12 -77" stroke="' + c + '" stroke-width="3"/><rect x="-3" y="-56" width="8" height="7" rx="1" fill="' + dark(c, .85) + '" ' + sw + '/>' + [[-7, -61], [9, -61]].map(([x, y]) => '<circle cx="' + x + '" cy="' + y + '" r="1.5" fill="#d8b04a"/>').join(""),
  smock: (c, p = "#c9a36b") => '<path d="M-13 -74 L14 -74 Q17 -50 17 -22 Q0 -18 -15 -22 Q-15 -50 -13 -74Z" fill="' + c + '" ' + sw + '/><path d="M-10 -32 Q1 -29 15 -32" stroke="' + dark(c) + '" stroke-width="1.6" fill="none"/><rect x="4" y="-50" width="7" height="7" fill="' + p + '" ' + sw + ' transform="rotate(8 7 -46)"/><rect x="-9" y="-30" width="7" height="6" fill="' + shade(p, .8) + '" ' + sw + ' transform="rotate(-6 -6 -27)"/>',
  tools: () => '<rect x="-14" y="-39" width="30" height="7" fill="#5a3a1e" ' + sw + '/><rect x="-2" y="-40" width="7" height="9" rx="1" fill="#d8b04a" ' + sw + '/><path d="M12 -33 L13 -18" stroke="#1d140c" stroke-width="4"/><path d="M12 -33 L13 -18" stroke="#8a5a2a" stroke-width="2.2"/><rect x="9" y="-21" width="9" height="5" rx="1" fill="#9aa0aa" ' + sw + '/><path d="M-10 -32 l-2 9 h5 z" fill="#7a5a3a" ' + sw + '/>',
  shawl: (c) => '<path d="M-16 -80 Q0 -66 17 -80 L16 -67 Q6 -57 -3 -59 Q-12 -61 -16 -69Z" fill="' + c + '" ' + sw + '/>' + [-12, -8, -4, 0, 4, 8, 12].map((x, k) => '<path d="M' + x + ' ' + (-62 + Math.abs(k - 3) * -1.5) + ' l0 4" stroke="' + dark(c) + '" stroke-width="1.2"/>').join("") + '<path d="M-14 -76 Q0 -68 15 -76" stroke="' + shade(c, 1.3) + '" stroke-width="1.6" fill="none"/>',
  scarf: (c) => '<path d="M-12 -80 Q0 -72 14 -80 L14 -73 Q0 -65 -12 -73Z" fill="' + c + '" ' + sw + '/><path d="M-6 -72 L-10 -48 L-4 -48 L-1 -70Z" fill="' + c + '" ' + sw + '/><path d="M-9 -52 h4" stroke="' + dark(c) + '" stroke-width="1.4"/>',
  tabard: (c, e = "#e8c260") => '<path d="M-8 -77 h18 v52 l-9 5 l-9 -5z" fill="' + c + '" ' + sw + '/><path d="M-6 -75 v48 M8 -75 v48" stroke="' + e + '" stroke-width="1.2" opacity=".8"/><circle cx="3" cy="-57" r="4.2" fill="' + e + '" ' + sw + '/><path d="M0 -54 L-5 -45 M2 -53 L-1 -44" stroke="' + e + '" stroke-width="2" stroke-linecap="round"/>',
  robe: (c) => '<path d="M-12 -76 L14 -76 Q18 -40 20 -6 Q2 0 -16 -6 Q-16 -40 -12 -76Z" fill="' + c + '" ' + sw + '/><path d="M2 -74 L4 -6" stroke="' + shade(c, 1.3) + '" stroke-width="2.5"/><path d="M-6 -60 Q-8 -30 -10 -8" stroke="' + dark(c) + '" stroke-width="2" fill="none"/>',
  rope: () => '<path d="M-14 -40 Q2 -35 17 -40" stroke="#1d140c" stroke-width="4" fill="none"/><path d="M-14 -40 Q2 -35 17 -40" stroke="#d8b878" stroke-width="2.4" fill="none"/><path d="M4 -37 l-2 14 M6 -37 l1 13" stroke="#d8b878" stroke-width="2"/><circle cx="2" cy="-22" r="1.8" fill="#d8b878"/><circle cx="7" cy="-23" r="1.8" fill="#d8b878"/>',
  satchel: (c = "#8a5a2a") => '<path d="M12 -78 L-12 -42" stroke="#1d140c" stroke-width="4"/><path d="M12 -78 L-12 -42" stroke="' + shade(c, 1.15) + '" stroke-width="2.4"/><rect x="-21" y="-46" width="13" height="12" rx="2" fill="' + c + '" ' + sw + '/><path d="M-21 -42 h13" stroke="' + dark(c) + '" stroke-width="1.4"/>',
  flowerPin: (c = "#e88aa8") => [0, 72, 144, 216, 288].map(a => '<circle cx="' + (9 + Math.cos(a * Math.PI / 180) * 2.4).toFixed(1) + '" cy="' + (-70 + Math.sin(a * Math.PI / 180) * 2.4).toFixed(1) + '" r="2" fill="' + c + '" ' + sw.replace('1.6', '.7') + '/>').join("") + '<circle cx="9" cy="-70" r="1.4" fill="#f2d23a"/>',
};
// heads (in opt.extra, drawn after the head)
const H = {
  strawHat: strawHat,
  gardenHat: '<path d="M-22 -101 Q4 -110 30 -101 Q4 -96 -22 -101Z" fill="#c9b07a" stroke="#1d140c" stroke-width="1.4"/><path d="M-8 -103 q2 -13 12 -13 q11 0 12 13z" fill="#d8c08a" stroke="#1d140c" stroke-width="1.4"/><path d="M-8 -104 h24" stroke="#4f7a3a" stroke-width="2.5"/><circle cx="16" cy="-106" r="2.6" fill="#e88aa8" stroke="#1d140c" stroke-width=".8"/>',
  sprig: '<path d="M-14 -106 q-6 -8 -2 -14 M-14 -106 q4 -9 10 -10" stroke="#4f7a2a" stroke-width="1.6" fill="none"/><path d="M-16 -118 q-5 -2 -4 -6 q4 1 4 6Z M-6 -116 q4 -4 7 -2 q-3 4 -7 2Z" fill="#7aaa3a" stroke="#1d140c" stroke-width=".9"/>',
  earFlower: '<circle cx="-12" cy="-104" r="2.4" fill="#f2d23a" stroke="#1d140c" stroke-width=".8"/>' + [0, 90, 180, 270].map(a => '<circle cx="' + (-12 + Math.cos(a * Math.PI / 180) * 3.4).toFixed(1) + '" cy="' + (-104 + Math.sin(a * Math.PI / 180) * 3.4).toFixed(1) + '" r="2.4" fill="#f4f0e8" stroke="#1d140c" stroke-width=".8"/>').join(""),
  specs: specs,
};
// ---------------------------------------------------------------- the castle folk: now, then options
const K = (id, label, body, o = {}) => ({ id, label, body, o });
const castPeople = {
  bruxanna: { who: "Welcoming committee, Kitchen, Barracks Boutique. Melkin.", c: "#6a3d8f", opts: [
    K("A", "Robe and apron", W.robe("#6a3d8f") + W.apron(), { role: "Soul Seer" }),
    K("B", "Tunic, apron, flower", W.apron(), { extra: H.earFlower }),
    K("C", "Vest and scarf", W.vest("#d88a5a") + W.scarf("#e8c260")),
    K("D", "Shawl and apron", W.apron("#efe0b8", "#6a3d8f") + W.shawl("#e8c260")),
    K("E", "Comet tabard", W.tabard("#4a2a6a")),
    K("F", "Long coat and sash", W.coat("#4a2a6a") + W.sash("#e8c260")) ] },
  wexler: { who: "Perfector of Wisdom, runs the Teleportation Station. Dimoneesh. Keeps his specs.", c: "#2f5d6e", opts: [
    K("A", "Robe and staff (no change)", "", { role: "Soul Seer", keepProp: true }),
    K("B", "Robe, rope belt, satchel", W.robe("#2f5d6e") + W.rope() + W.satchel()),
    K("C", "Long coat and satchel", W.coat("#2f5d6e") + W.satchel()),
    K("D", "Vest and scarf", W.vest("#6a4a2a") + W.scarf("#c99a3c")),
    K("E", "Comet tabard", W.robe("#2f5d6e") + W.tabard("#1f3f4e")),
    K("F", "Robe and shawl", W.robe("#2f5d6e") + W.shawl("#c99a3c")) ], extra: H.specs },
  shnee: { who: "Scrap Yard digger. Leyf.", c: "#6a5a3a", opts: [
    K("A", "Brawler, no bandana", "", { role: "Brawler", keepProp: true }),
    K("B", "Overalls", W.overalls("#5a6a8a")),
    K("C", "Work smock and tool belt", W.smock("#8a7a5a") + W.tools()),
    K("D", "Leather apron and tools", W.leather() + W.tools()),
    K("E", "Vest and dust scarf", W.vest("#6a5a3a") + W.scarf("#b24a2a")),
    K("F", "Overalls and satchel", W.overalls("#6a5a3a") + W.satchel("#5a3a1e")) ] },
  faux: { who: "Keeper of the seed vault, the Farm. Lizerus. The crest comes off under a hat.", c: "#4f6b3a", opts: [
    K("A", "Straw hat (crest off), overalls", W.overalls("#5a6a8a"), { extra: H.strawHat, noCrest: true }),
    K("B", "Crest on, overalls, sprig", W.overalls("#5a6a8a"), { extra: H.sprig }),
    K("C", "Garden hat (crest off), smock", W.smock("#7a8a5a"), { extra: H.gardenHat, noCrest: true }),
    K("D", "Vest and flower pin", W.vest("#7a5634") + W.flowerPin()),
    K("E", "Straw hat (crest off), apron", W.apron("#e6d8b8", "#4f6b3a"), { extra: H.strawHat, noCrest: true }),
    K("F", "Smock and seed bag", W.smock("#4f6b3a", "#c9a36b") + W.satchel("#a8763a")) ] },
  treywind: { who: "Training Ground. Sapien.", c: "#7a3a22", opts: [
    K("A", "Brawler (no change)", "", { role: "Brawler", keepProp: true }),
    K("B", "Vest and sash", W.vest("#3a2a1a") + W.sash("#c99a3c")),
    K("C", "Tunic and sash", W.sash("#e8c260")),
    K("D", "Long coat", W.coat("#4a2a1a")),
    K("E", "Comet tabard", W.tabard("#7a3a22")) ] },
  georgia: { who: "The Georgia Forge. Lizerus.", c: "#8a4a2a", opts: [
    K("A", "Leather apron and tools", W.leather() + W.tools()),
    K("B", "Vest and leather apron", W.vest("#3a2a1a") + W.leather("#7a5232")),
    K("C", "Work smock and tools", W.smock("#5a4a3a", "#8a6a3a") + W.tools()),
    K("D", "Overalls", W.overalls("#4a3a2a")),
    K("E", "Champion, apron (no change)", "", { role: "Champion", extraNow: true }) ] },
  tata: { who: "Brews and the stage. Sapien.", c: "#b24a5a", opts: [
    K("A", "Vest and scarf", W.vest("#b24a5a") + W.scarf("#e8c260")),
    K("B", "Apron and sash", W.apron("#efe0b8", "#b24a5a") + W.sash("#b24a5a")),
    K("C", "Long coat and sash", W.coat("#7a2a3a") + W.sash("#e8c260")),
    K("D", "Tunic and flower", W.flowerPin("#e8c260")),
    K("E", "Shawl", W.shawl("#b24a5a")) ] },
  meya: { who: "Mystic, makes swords glow. Dimoneesh.", c: "#4a3a7a", opts: [
    K("A", "Robe and staff (no change)", "", { role: "Soul Seer", keepProp: true }),
    K("B", "Robe and shawl", W.robe("#4a3a7a") + W.shawl("#c99a3c")),
    K("C", "Robe, rope belt, satchel", W.robe("#4a3a7a") + W.rope() + W.satchel("#3a2a5a")),
    K("D", "Long coat", W.coat("#3a2a5a")),
    K("E", "Comet tabard", W.robe("#4a3a7a") + W.tabard("#2a1a4a", "#bfe4ff")) ] },
  sloan: { who: "Spiritual guide: breathing, healing symbols, incense. Leyf.", c: "#3f6f8f", opts: [
    K("A", "Robe and rope belt", W.robe("#3f6f8f") + W.rope()),
    K("B", "Robe and shawl", W.robe("#3f6f8f") + W.shawl("#e8e0c8")),
    K("C", "Tunic and sash", W.sash("#e8e0c8")),
    K("D", "Smock and flower pin", W.smock("#3f6f8f", "#e8e0c8") + W.flowerPin("#f4f0e8")),
    K("E", "Vest and scarf", W.vest("#2f4f6f") + W.scarf("#e8c260")) ] },
};
const cell = (L, opt, tag, now) => '<div class="cell' + (now ? ' now' : '') + '"><svg viewBox="-55 -128 110 138">' + charSVG(L, opt) + '</svg><div class="tag">' + tag + '</div></div>';
const names = { bruxanna: "Bruxanna", wexler: "Wexler", shnee: "Shnee", faux: "Faux", treywind: "Treywind", georgia: "Georgia", tata: "Tata", meya: "Meya", sloan: "Sloan" };
let h = '<h2 style="font-size:1.3rem">Castle folk</h2>';
for (const [id, p] of Object.entries(castPeople)) {
  const c = CAST[id], base = { lf: c.lf, skin: SKIN[c.lf], size: SIZE(c.lf) };
  h += '<h2>' + names[id] + '</h2><p class="who">' + p.who + '</p><div class="row">';
  h += cell({ ...base, role: c.role, cloak: c.cloak }, { extra: c.extra, noProp: c.noProp }, '<b>Now</b>', true);
  for (const o of p.opts) {
    const role = o.o.role || "Folk";
    const opt = { noFolkWear: true, noProp: !o.o.keepProp, body: o.body, noCrest: o.o.noCrest, extra: (o.o.extra || "") + (p.extra || "") };
    if (o.o.extraNow) { opt.extra = c.extra; opt.noProp = c.noProp; opt.noFolkWear = false; }
    h += cell({ ...base, role, cloak: role === "Folk" ? p.c : c.cloak }, opt, '<b>' + o.id + '</b>' + o.label);
  }
  h += '</div>';
}
document.getElementById('cast').innerHTML = h;
// ---------------------------------------------------------------- townsfolk: each Lifeform in everyday outfits
const folkSets = [
  ["Now", null], ["Plain tunic", () => ""], ["Vest", c => W.vest(dark(c, .7))], ["Apron", () => W.apron()], ["Overalls", () => W.overalls("#5a6a8a")],
  ["Smock and tools", c => W.smock(shade(c, 1.1)) + W.tools()], ["Long coat", c => W.coat(dark(c, .75))], ["Shawl", () => W.shawl("#c99a3c")],
  ["Sash", () => W.sash("#b24a2a")], ["Robe and rope", c => W.robe(c) + W.rope()], ["Scarf and satchel", () => W.scarf("#e8c260") + W.satchel()],
];
let f = '<h2 style="font-size:1.3rem;margin-top:30px">Townsfolk</h2>';
for (const lf of Object.keys(SKIN)) {
  const cl = FOLK_CLOTH[lf];
  f += '<h2>' + lf + '</h2><div class="row">';
  folkSets.forEach(([label, body], n) => {
    const L = { lf, role: "Folk", skin: LF_COLORS[lf][n % 4 === 0 ? 0 : 0], cloak: cl, size: SIZE(lf) };
    f += body ? cell(L, { noFolkWear: true, body: body(cl) }, '<b>' + n + '</b>' + label) : cell(L, {}, '<b>Now</b>', true);
  });
  f += '</div>';
}
document.getElementById('folk').innerHTML = f;
</script></body></html>`;
fs.mkdirSync(path.dirname(out), { recursive: true }); fs.writeFileSync(out, page);
console.log('wrote', out);
