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
<h1>Keeper Look Lab</h1><p class="sub">Top: the prototype's drawing. Bottom: the same parts, polished in code. No new art.</p>
<div id="grid"></div>
<script>
${heroCode}
// ---------- polish pass ----------
const PICKS=[["Leyf","Maverick"],["Sapien","Brawler"],["Lizerus","Champion"],["Melkin","Whisper"],["Dimoneesh","Soul Seer"]];
const look=(lf,role)=>({lf,role,skin:SKIN[lf],cloak:ROLE_LOOK[role],size:lf==="Melkin"?.62:lf==="Dimoneesh"?.9:1});
let gid=0;
function polish(svg,id){
  const grads=new Map();
  // 1) Every flat fill becomes a soft light-to-shadow gradient (light from upper left).
  svg=svg.replace(/fill="(#[0-9a-fA-F]{6})"/g,(m,c)=>{ c=c.toLowerCase(); if(!grads.has(c)) grads.set(c,id+"g"+grads.size); return 'fill="url(#'+grads.get(c)+')"'; });
  // 2) Thinner inner lines; the bold line goes on the silhouette only (filter below).
  svg=svg.replace(/stroke="#1d140c" stroke-width="1.6"/g,'stroke="#2a1d12" stroke-width="1.05"');
  // 3) Ground shadow drawn outside the filter so it doesn't get an outline.
  svg=svg.replace('<ellipse cx="0" cy="0" rx="24" ry="6.5" fill="rgba(0,0,0,.35)"/>','');
  const defs=[...grads].map(([c,g])=>'<linearGradient id="'+g+'" x1=".15" y1="0" x2=".85" y2="1"><stop offset="0" stop-color="'+shade(c,1.22)+'"/><stop offset=".5" stop-color="'+c+'"/><stop offset="1" stop-color="'+shade(c,.68)+'"/></linearGradient>').join("");
  const f=id+"f";
  const filter='<filter id="'+f+'" x="-30%" y="-20%" width="160%" height="140%" color-interpolation-filters="sRGB">'
   +'<feMorphology in="SourceAlpha" operator="dilate" radius="1.7" result="fat"/><feFlood flood-color="#1d140c"/><feComposite in2="fat" operator="in" result="outline"/>'
   +'<feOffset in="SourceAlpha" dx="2.4" dy="2.4" result="o1"/><feComposite in="SourceAlpha" in2="o1" operator="out" result="rimA"/><feGaussianBlur in="rimA" stdDeviation=".7" result="rimB"/>'
   +'<feFlood flood-color="#fff1c4" flood-opacity=".55"/><feComposite in2="rimB" operator="in" result="rim"/>'
   +'<feOffset in="SourceAlpha" dx="-3" dy="-3" result="o2"/><feComposite in="SourceAlpha" in2="o2" operator="out" result="shA"/><feGaussianBlur in="shA" stdDeviation="1.6" result="shB"/>'
   +'<feFlood flood-color="#24163a" flood-opacity=".32"/><feComposite in2="shB" operator="in" result="shadeIn"/>'
   +'<feTurbulence type="fractalNoise" baseFrequency=".85" numOctaves="2" seed="7" result="n"/><feColorMatrix in="n" type="matrix" values="0 0 0 0 .5  0 0 0 0 .45  0 0 0 0 .35  0 0 0 .14 0" result="n2"/><feComposite in="n2" in2="SourceAlpha" operator="in" result="grain"/>'
   +'<feMerge><feMergeNode in="outline"/><feMergeNode in="SourceGraphic"/><feMergeNode in="shadeIn"/><feMergeNode in="grain"/><feMergeNode in="rim"/></feMerge></filter>'
   +'<filter id="'+id+'s" x="-50%" y="-200%" width="200%" height="500%"><feGaussianBlur stdDeviation="2.2"/></filter>';
  return '<defs>'+defs+filter+'</defs><ellipse cx="0" cy="1" rx="25" ry="6.5" fill="rgba(20,12,4,.45)" filter="url(#'+id+'s)"/><g class="breathe" filter="url(#'+f+')">'+svg+'</g>';
}
const cell=(inner,name)=>'<div class="cell"><svg viewBox="-55 -128 110 138">'+inner+'</svg><div class="name">'+name+'</div></div>';
let h='<div class="row"><div class="lab">Before</div>'+PICKS.map(([lf,r])=>cell(heroSVG(look(lf,r)),lf+" · "+r)).join("")+'</div>';
h+='<div class="row"><div class="lab">After</div>'+PICKS.map(([lf,r])=>cell(polish(heroSVG(look(lf,r)),"k"+(gid++)),lf+" · "+r)).join("")+'</div>';
document.getElementById("grid").innerHTML=h;
</script></body></html>`;
fs.mkdirSync(path.dirname(out), { recursive: true }); fs.writeFileSync(out, page);
console.log('wrote', out);
