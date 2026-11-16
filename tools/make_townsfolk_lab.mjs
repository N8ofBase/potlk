// Builds docs/art-lab/townsfolk-prototype.html: one generic townsfolk per Lifeform, drawn with the prototype's own
// heroSVG (copied unchanged from hex-3v3.html). A townsfolk is heroSVG with role "Folk" (no Role prop, bare hands)
// and an everyday cloak color. Usage: node tools/make_townsfolk_lab.mjs <hex-3v3.html> <out.html>
import fs from 'node:fs'; import path from 'node:path';
const [src, out] = process.argv.slice(2);
const html = fs.readFileSync(src, 'utf8');
const a = html.indexOf('const SKIN='), b = html.indexOf('function cecilArt');
if (a < 0 || b < 0) throw new Error('heroSVG block not found');
const page = `<!doctype html><html><head><meta charset="utf-8"><title>Talus Townsfolk</title>
<meta name="viewport" content="width=device-width,initial-scale=1">
<style>
body{margin:0;background:#2b2418;color:#f1e6cc;font:15px Georgia,serif;padding:16px}
h1{font-size:1.4rem;margin:.2em 0}.sub{color:#cbb98f;margin:0 0 14px}
.row{display:grid;grid-template-columns:repeat(5,1fr);gap:10px;margin-bottom:10px}
.cell{background:radial-gradient(ellipse at 50% 85%,#b3b166 0,#8f9450 55%,#55602e 100%);border-radius:10px;text-align:center;padding:4px 0 6px}
.cell svg{width:100%;height:auto;max-height:240px}.small svg{max-height:70px}.name{font-size:.85rem;color:#2b2418;font-weight:bold}
</style></head><body>
<h1>Talus Townsfolk</h1><p class="sub">The prototype's Keeper drawing (heroSVG) in everyday clothes. Top: full size. Bottom: board size.</p>
<div id="grid"></div>
<script>
${html.slice(a, b)}
// Everyday cloak colors for folk (earthy, not the Role colors).
const FOLK = [["Leyf", "#6a7a3a"], ["Sapien", "#7a5a3a"], ["Lizerus", "#8a3a2a"], ["Melkin", "#4f6a7a"], ["Dimoneesh", "#5a4a6a"]];
const folkLook = (lf, cloak) => ({ lf, role: "Folk", skin: SKIN[lf], cloak, size: lf === "Melkin" ? .62 : lf === "Dimoneesh" ? .9 : 1 });
const cell = (lf, cloak, cls) => '<div class="cell ' + cls + '"><svg viewBox="-55 -128 110 138">' + heroSVG(folkLook(lf, cloak)) + '</svg><div class="name">' + lf + '</div></div>';
document.getElementById("grid").innerHTML =
  '<div class="row">' + FOLK.map(([lf, c]) => cell(lf, c, "")).join("") + '</div>' +
  '<div class="row">' + FOLK.map(([lf, c]) => cell(lf, c, "small")).join("") + '</div>';
</script></body></html>`;
fs.mkdirSync(path.dirname(out), { recursive: true }); fs.writeFileSync(out, page);
console.log('wrote', out);
