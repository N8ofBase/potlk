// Builds docs/art-lab/townsfolk-prototype.html: every Keeper and townsfolk look, drawn with the intro prototype's own
// charSVG (castle-comet.html, copied unchanged; the same drawing as hex-3v3.html's heroSVG for Keepers).
// One row per Lifeform and Create Your Past skin color (LF_COLORS); columns are the five Roles in their battle cloaks
// (ROLE_LOOK) and the townsfolk in FOLK_CLOTH. These are the looks baked into Unity by tools/make_keeper_sprites.mjs.
// Usage: node tools/make_townsfolk_lab.mjs <castle-comet.html> <out.html>
import fs from 'node:fs'; import path from 'node:path';
const [src, out] = process.argv.slice(2);
if (!src || !out) throw new Error('usage: node tools/make_townsfolk_lab.mjs <castle-comet.html> <out.html>');
const html = fs.readFileSync(src, 'utf8');
const i = html.indexOf('function shade(c,f)'), j = html.indexOf('/* ---------- classic character art');
if (i < 0 || j < 0) throw new Error('charSVG not found in ' + src);
const looks = ['const SKIN =', 'const ROLE_LOOK =', 'const LF_COLORS=', 'const FOLK_CLOTH=', 'const SIZE ='].map(k => html.split('\n').find(l => l.startsWith(k)));
if (looks.some(l => !l)) throw new Error('look tables not found');
const page = `<!doctype html><html><head><meta charset="utf-8"><title>Keepers and Folk</title>
<meta name="viewport" content="width=device-width,initial-scale=1">
<style>
body{margin:0;background:#2b2418;color:#f1e6cc;font:15px Georgia,serif;padding:16px}
h1{font-size:1.4rem;margin:.2em 0}.sub{color:#cbb98f;margin:0 0 14px;max-width:70ch}
h2{font-size:1.1rem;margin:18px 0 6px;color:#e8c260}
.row{display:grid;grid-template-columns:70px repeat(6,1fr);gap:8px;align-items:center;margin-bottom:6px}
.sw{display:flex;align-items:center;gap:6px;font-size:.8rem;color:#cbb98f}.sw i{width:22px;height:22px;border-radius:50%;border:2px solid #8a6a3a;display:inline-block}
.cell{background:radial-gradient(ellipse at 50% 85%,#b3b166 0,#8f9450 55%,#55602e 100%);border-radius:10px;text-align:center;padding:2px 0 4px}
.cell svg{width:100%;height:auto;max-height:150px}.head{font-size:.8rem;color:#cbb98f;text-align:center}
</style></head><body>
<h1>Keepers and Folk</h1><p class="sub">The prototype's own drawings. Each row is one of the four Create Your Past colors for that Lifeform (the first is the default). The last column is the everyday townsfolk.</p>
<div id="grid"></div>
<script>
${html.slice(i, j)}
${looks.join('\n')}
const roles = Object.keys(ROLE_LOOK);
const cell = L => '<div class="cell"><svg viewBox="-55 -128 110 138">' + charSVG(L) + '</svg></div>';
let h = '';
for (const lf of Object.keys(SKIN)) {
  h += '<h2>' + lf + '</h2><div class="row"><div></div>' + roles.map(r => '<div class="head">' + r + '</div>').join('') + '<div class="head">Townsfolk</div></div>';
  LF_COLORS[lf].forEach((skin, k) => {
    h += '<div class="row"><div class="sw"><i style="background:' + skin + '"></i>' + (k + 1) + '</div>'
      + roles.map(role => cell({ lf, role, skin, cloak: ROLE_LOOK[role], size: SIZE(lf) })).join('')
      + cell({ lf, role: 'Folk', skin, cloak: FOLK_CLOTH[lf], size: SIZE(lf) }) + '</div>';
  });
}
document.getElementById('grid').innerHTML = h;
</script></body></html>`;
fs.mkdirSync(path.dirname(out), { recursive: true }); fs.writeFileSync(out, page);
console.log('wrote', out);
