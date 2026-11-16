// Builds docs/art-lab/keeper-look.html: the prototype's heroSVG (copied unchanged from hex-3v3.html)
// next to a "polished" pass done purely in code (auto gradients, bold silhouette, rim light, idle breathing).
// Usage: node tools/make_keeper_lab.mjs <hex-3v3.html> <out.html>
import fs from 'node:fs'; import path from 'node:path';
const [src, out] = process.argv.slice(2);
const html = fs.readFileSync(src, 'utf8');
const a = html.indexOf('const SKIN='), b = html.indexOf('function cecilArt');
if (a < 0 || b < 0) throw new Error('heroSVG block not found');
const heroCode = html.slice(a, b);
const page = `<!doctype html><html><head><meta charset="utf-8"><title>Keeper Look Lab</title>
<meta name="viewport" content="width=device-width,initial-scale=1">
<style>
body{margin:0;background:#2b2418;color:#f1e6cc;font:15px Georgia,serif;padding:16px}
h1{font-size:1.4rem;margin:.2em 0}.sub{color:#cbb98f;margin:0 0 14px}
.row{display:grid;grid-template-columns:90px repeat(5,1fr);gap:10px;align-items:center;margin-bottom:10px}
.lab{font-weight:bold;color:#e8c260}.cell{background:radial-gradient(ellipse at 50% 85%,#b3b166 0,#8f9450 55%,#55602e 100%);border-radius:10px;text-align:center;padding:4px 0 6px}
.cell svg{width:100%;height:auto;max-height:230px}.name{font-size:.85rem;color:#2b2418;font-weight:bold}
.breathe{transform-box:fill-box;transform-origin:50% 100%;animation:br 3.2s ease-in-out infinite}
@keyframes br{0%,100%{transform:scale(1,1)}50%{transform:scale(1.012,1.022)}}
@media (prefers-reduced-motion:reduce){.breathe{animation:none}}
</style></head><body>
<h1>Keeper Look Lab</h1><p class="sub">Top: the prototype's drawing. Bottom: the same parts, polished in code (shading and a bold outline, all vector, so it stays sharp). Maverick gets a wrapped bow grip.</p>
<div id="grid"></div>
<script>
${heroCode}
// ---------- polish pass ----------
const PICKS=[["Leyf","Maverick"],["Sapien","Brawler"],["Lizerus","Champion"],["Melkin","Whisper"],["Dimoneesh","Soul Seer"]];
const look=(lf,role)=>({lf,role,skin:SKIN[lf],cloak:ROLE_LOOK[role],size:lf==="Melkin"?.62:lf==="Dimoneesh"?.9:1});
let gid=0;
function fixParts(svg){
  // Maverick's bow grip was a flat block sticking off the bow; wrap it along the curve instead.
  return svg.replace('<path d="M28 -52 h6" stroke="#5a3a1e" stroke-width="4"/>',
    '<path d="M28.9 -55 Q29.3 -50 28.9 -45" stroke="#1d140c" stroke-width="5.6" stroke-linecap="round" fill="none"/><path d="M28.9 -55 Q29.3 -50 28.9 -45" stroke="#6a4426" stroke-width="3.8" stroke-linecap="round" fill="none"/><path d="M27.2 -53 l3.4 1.2 M27.2 -50.3 l3.4 1.2 M27.2 -47.6 l3.4 1.2" stroke="#a8804a" stroke-width=".8"/>');
}
function polish(svg,id){
  svg=fixParts(svg);
  const grads=new Map();
  // 1) Flat fills become a gentle light-to-shadow gradient (light from upper left). Gradients stay sharp at any size.
  const shaded=svg.replace(/fill="(#[0-9a-fA-F]{6})"/g,(m,c)=>{ c=c.toLowerCase(); if(!grads.has(c)) grads.set(c,id+'g'+grads.size); return 'fill="url(#'+grads.get(c)+')"'; })
    .replace(/stroke="#1d140c" stroke-width="1.6"/g,'stroke="#2a1d12" stroke-width="1.1"')
    .replace('<ellipse cx="0" cy="0" rx="24" ry="6.5" fill="rgba(0,0,0,.35)"/>','');
  // 2) Bold silhouette: the same shapes again, behind, all dark and stroked wider. Pure vector, no blur.
  const sil=svg.replace('<ellipse cx="0" cy="0" rx="24" ry="6.5" fill="rgba(0,0,0,.35)"/>','')
    .replace(/fill="(?!none)[^"]*"/g,'fill="#1d140c"').replace(/stroke="(?!none)[^"]*"/g,'stroke="#1d140c"')
    .replace(/stroke-width="([\d.]+)"/g,(m,w)=>'stroke-width="'+(+w+3.2)+'"').replace(/<[^<>]*opacity="[^"]*"[^<>]*\\/>/g,''); // see-through bits (glows, highlights) get no outline
  const defs=[...grads].map(([c,g])=>'<linearGradient id="'+g+'" x1=".2" y1="0" x2=".8" y2="1"><stop offset="0" stop-color="'+shade(c,1.14)+'"/><stop offset=".55" stop-color="'+c+'"/><stop offset="1" stop-color="'+shade(c,.8)+'"/></linearGradient>').join('');
  return '<defs>'+defs+'</defs><ellipse cx="0" cy="0" rx="25" ry="6.5" fill="rgba(20,12,4,.35)"/><ellipse cx="0" cy="0" rx="16" ry="4" fill="rgba(20,12,4,.25)"/>'
    +'<g class="breathe"><g stroke="#1d140c" stroke-width="3.2" stroke-linejoin="round" stroke-linecap="round">'+sil+'</g>'+shaded+'</g>';
}
const cell=(inner,name)=>'<div class="cell"><svg viewBox="-55 -128 110 138">'+inner+'</svg><div class="name">'+name+'</div></div>';
let h='<div class="row"><div class="lab">Before</div>'+PICKS.map(([lf,r])=>cell(heroSVG(look(lf,r)),lf+" · "+r)).join("")+'</div>';
h+='<div class="row"><div class="lab">Crisp</div>'+PICKS.map(([lf,r])=>cell(polish(heroSVG(look(lf,r)),"k"+(gid++)),lf+" · "+r)).join("")+'</div>';
document.getElementById("grid").innerHTML=h;
</script></body></html>`;
fs.mkdirSync(path.dirname(out), { recursive: true }); fs.writeFileSync(out, page);
console.log('wrote', out);
