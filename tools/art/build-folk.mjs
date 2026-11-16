// Our own townsfolk art, drawn in code. Style: the ICYN heroes (front three-quarter stance, real proportions, earthy
// gear with straps and buckles) drawn lofi like the HTML Keepers: flat color, one cel shade band per shape, soft
// colored outlines. Writes art-src/folk/<lifeform>.svg and docs/art-lab/townsfolk.html.
// Usage (from the repo root): node tools/art/build-folk.mjs
import fs from 'node:fs';
const shade = (c, f) => { const n = parseInt(c.slice(1), 16); const k = v => Math.max(0, Math.min(255, Math.round(v * f))); return '#' + ((1 << 24) | (k(n >> 16) << 16) | (k(n >> 8 & 255) << 8) | k(n & 255)).toString(16).slice(1); };
const ink = c => shade(c, .42);
let uid = 0, pre = 'p';
const f1 = v => (+v).toFixed(1);

/** One painted shape: cel shade band on the right and bottom (light from the upper left), soft outline in a darker tone. */
function part(d, fill, o = {}) {
  const id = pre + (uid++), dx = o.dx ?? 6, dy = o.dy ?? 3;
  const body = o.flat ? `<path d="${d}" fill="${fill}"/>`
    : `<g clip-path="url(#${id})"><path d="${d}" fill="${shade(fill, o.sf ?? .74)}"/><path d="${d}" fill="${fill}" transform="translate(${-dx} ${-dy})"/></g>`;
  return `<clipPath id="${id}"><path d="${d}"/></clipPath>${body}<path d="${d}" fill="none" stroke="${o.line || ink(fill)}" stroke-width="${o.lw ?? 2}" stroke-linejoin="round" stroke-linecap="round"/>`;
}
const line = (d, c, w = 1.6, op = 1) => `<path d="${d}" fill="none" stroke="${c}" stroke-width="${w}" stroke-linecap="round" stroke-linejoin="round"${op < 1 ? ` opacity="${op}"` : ''}/>`;
const dot = (x, y, r, c, op = 1) => `<circle cx="${f1(x)}" cy="${f1(y)}" r="${r}" fill="${c}"${op < 1 ? ` opacity="${op}"` : ''}/>`;
const eye = (x, y, r, iris, lid) => `<ellipse cx="${f1(x)}" cy="${f1(y)}" rx="${r}" ry="${r * .8}" fill="#f3ead6" stroke="${lid}" stroke-width="1.4"/>${dot(x + r * .25, y + r * .1, r * .55, iris)}${dot(x + r * .45, y - r * .2, r * .2, '#fff')}`;
/** Limb segment: a tapered capsule from a (width wa) to b (width wb). */
function taper(a, b, wa, wb) {
  const dx = b[0] - a[0], dy = b[1] - a[1], L = Math.hypot(dx, dy), nx = -dy / L, ny = dx / L;
  const p = (q, s, w) => `${f1(q[0] + nx * w * s / 2)} ${f1(q[1] + ny * w * s / 2)}`;
  return `M${p(a, 1, wa)} L${p(b, 1, wb)} A${wb / 2} ${wb / 2} 0 0 0 ${p(b, -1, wb)} L${p(a, -1, wa)} A${wa / 2} ${wa / 2} 0 0 0 ${p(a, 1, wa)}Z`;
}
const jag = (cx, cy, r1, r2, n, rot = 0, sy = 1) => { let d = ''; for (let i = 0; i < n * 2; i++) { const a = rot + Math.PI * i / n, r = i % 2 ? r2 : r1; d += (i ? ' L' : 'M') + f1(cx + Math.cos(a) * r) + ' ' + f1(cy + Math.sin(a) * r * sy); } return d + 'Z'; };
const lerp = (a, b, t) => [a[0] + (b[0] - a[0]) * t, a[1] + (b[1] - a[1]) * t];

// ---------- the rig: a front three-quarter stance, feet on y=390 ----------
function rig(p) {
  const G = 390, cx = 100, H = p.H, hh = p.hh, T = G - H;
  const r = { ...p, G, cx, T, hh, chin: T + hh, sh: T + hh * 1.3, waist: T + H * .45, hip: T + H * .53, knee: T + H * .75, ankle: G - hh * .3 };
  r.hx = cx + 3; r.hy = T + hh * .52;
  r.L = { hip: [cx - p.hw * .5, r.hip], knee: [cx - p.hw * .6, r.knee], ank: [cx - p.hw * .72, r.ankle] };
  r.R = { hip: [cx + p.hw * .5, r.hip], knee: [cx + p.hw * .62, r.knee], ank: [cx + p.hw * .76, r.ankle] };
  const ay = r.sh + p.arm * .45, ua = H * .19, fa = H * .16;
  r.L.sh = [cx - p.sw + p.arm * .45, ay]; r.L.el = [cx - p.sw - 3, ay + ua]; r.L.wr = [cx - p.sw + 1, ay + ua + fa];
  r.R.sh = [cx + p.sw - p.arm * .45, ay]; r.R.el = [cx + p.sw + 4, ay + ua]; r.R.wr = [cx + p.sw + 4, ay + ua + fa];
  return r;
}
function torsoPath(r, top = 0, bottom = 0) {
  const { cx, sh, waist, hip, sw, ww, hw } = r, t = sh - 2 + top;
  return `M${cx - sw} ${sh + 8} Q${cx - sw} ${t} ${cx - sw + 14} ${t} L${cx + sw - 14} ${t} Q${cx + sw} ${t} ${cx + sw} ${sh + 8} Q${cx + sw - 2} ${f1((sh + waist) / 2)} ${cx + ww} ${f1(waist)} L${cx + hw} ${f1(hip + bottom)} L${cx - hw} ${f1(hip + bottom)} L${cx - ww} ${f1(waist)} Q${cx - sw + 2} ${f1((sh + waist) / 2)} ${cx - sw} ${sh + 8}Z`;
}
/** Leg: skin (or fur, or scales), then trousers to 'knee', 'shin' or 'full'. */
function leg(r, s, o) {
  const j = r[s], w = r.leg, out = [];
  out.push(part(taper(j.hip, j.knee, w, w * .82), o.skin));
  out.push(part(taper(j.knee, j.ank, w * .82, w * .55), o.skin));
  if (o.pants) {
    out.push(part(taper(j.hip, j.knee, w + 5, w * .82 + 5), o.pants));
    if (o.pantsTo !== 'knee') { const end = o.pantsTo === 'shin' ? lerp(j.knee, j.ank, .55) : j.ank; out.push(part(taper(j.knee, end, w * .82 + 5, o.pantsTo === 'shin' ? w * .75 + 5 : w * .6 + 6), o.pants)); }
    else out.push(part(taper(j.knee, lerp(j.knee, j.ank, .12), w * .9 + 4, w * .86 + 4), shade(o.pants, .9)));
  }
  if (o.wrap) out.push(part(taper(lerp(j.knee, j.ank, .35), lerp(j.knee, j.ank, .8), w * .72 + 3, w * .6 + 3), o.wrap, { lw: 1.6 }) + line(`M${f1(j.ank[0] - w * .35)} ${f1(lerp(j.knee, j.ank, .5)[1])} l${f1(w * .7)} -3 M${f1(j.ank[0] - w * .33)} ${f1(lerp(j.knee, j.ank, .65)[1])} l${f1(w * .66)} -3`, ink(o.wrap), 1.2));
  return out.join('');
}
/** Foot: 'paw' (big furry), 'claw' (scaly toes with talons), 'boot', or 'hoof' (with a fur tuft). */
function foot(r, s, type, c, o = {}) {
  const [ax, ay] = r[s].ank, G = r.G, w = r.foot, dir = s === 'R' ? 1 : -1, toe = ax + dir * w * .25;
  if (type === 'hoof') {
    return part(jag(ax, ay - 2, w * .62, w * .42, 9, 0, .7), o.fur || c) + part(`M${f1(ax - w * .45)} ${f1(ay + 4)} L${f1(ax + w * .45)} ${f1(ay + 4)} L${f1(ax + w * .62)} ${G} L${f1(ax - w * .62)} ${G}Z`, '#2a2228') + line(`M${f1(ax)} ${f1(ay + 8)} L${f1(ax)} ${G}`, '#5a4a58', 1.4);
  }
  const d = `M${f1(ax - w * .5)} ${f1(ay - 6)} L${f1(ax + w * .5)} ${f1(ay - 6)} Q${f1(toe + w * .75)} ${G - 8} ${f1(toe + w * .7)} ${G} L${f1(toe - w * .7)} ${G} Q${f1(toe - w * .75)} ${G - 8} ${f1(ax - w * .5)} ${f1(ay - 6)}Z`;
  let x = part(d, c);
  if (type === 'boot') x += part(`M${f1(ax - w * .58)} ${f1(ay - 14)} L${f1(ax + w * .58)} ${f1(ay - 14)} L${f1(ax + w * .55)} ${f1(ay - 4)} L${f1(ax - w * .55)} ${f1(ay - 4)}Z`, shade(c, 1.15), { lw: 1.6 });
  if (type === 'paw') x += line([-.4, 0, .4].map(t => `M${f1(toe + t * w)} ${G - 1} l0 -6`).join(' '), ink(c), 1.4);
  if (type === 'claw') x += [-.5, 0, .5].map(t => `<path d="M${f1(toe + t * w - 2.5)} ${G - 2} l5 0 l${f1(dir * 1.5)} 5 z" fill="${o.talon || '#d8b04a'}" stroke="${ink(o.talon || '#d8b04a')}" stroke-width="1"/>`).join('') + line([-.25, .25].map(t => `M${f1(toe + t * w)} ${G - 1} l0 -7`).join(' '), ink(c), 1.2);
  return x;
}
/** Arm: skin, then sleeve 'short', 'rolled', 'long' or 'bell', an optional wrap, then a fist. */
function arm(r, s, o) {
  const j = r[s], w = r.arm, out = [];
  out.push(part(taper(j.sh, j.el, w, w * .86), o.skin));
  out.push(part(taper(j.el, j.wr, w * .86, w * .7), o.skin));
  if (o.sleeve) {
    if (o.sleeveLen === 'bell') out.push(part(taper(j.sh, j.el, w + 6, w + 4), o.sleeve) + part(`M${f1(j.el[0] - w * .55)} ${f1(j.el[1] - 6)} L${f1(j.el[0] + w * .55)} ${f1(j.el[1] - 6)} L${f1(j.wr[0] + w * 1.05)} ${f1(j.wr[1] - 4)} L${f1(j.wr[0] - w * 1.05)} ${f1(j.wr[1] - 4)}Z`, o.sleeve) + line(`M${f1(j.wr[0] - w)} ${f1(j.wr[1] - 8)} L${f1(j.wr[0] + w)} ${f1(j.wr[1] - 8)}`, o.trim || ink(o.sleeve), 2.6));
    else {
      out.push(part(taper(j.sh, o.sleeveLen === 'short' ? lerp(j.sh, j.el, .55) : o.sleeveLen === 'rolled' ? lerp(j.sh, j.el, .8) : j.el, w + 5, w * .9 + 5), o.sleeve));
      if (o.sleeveLen === 'rolled') out.push(part(taper(lerp(j.sh, j.el, .78), lerp(j.sh, j.el, .93), w + 6, w * .92 + 6), shade(o.sleeve, .92), { lw: 1.4 }));
      if (o.sleeveLen === 'long') out.push(part(taper(j.el, lerp(j.el, j.wr, .92), w * .86 + 5, w * .72 + 5), o.sleeve));
    }
  }
  if (o.wrap) out.push(part(taper(lerp(j.el, j.wr, .45), lerp(j.el, j.wr, .9), w * .8 + 4, w * .72 + 4), o.wrap, { lw: 1.6 }));
  return out.join('');
}
function fist(r, s, c) {
  const [x, y] = r[s].wr, w = r.arm * .82, h = r.arm * .95, dir = s === 'R' ? 1 : -1;
  return part(`M${f1(x - w / 2)} ${f1(y)} Q${f1(x - w / 2 - 2)} ${f1(y + h)} ${f1(x)} ${f1(y + h)} Q${f1(x + w / 2 + 2)} ${f1(y + h)} ${f1(x + w / 2)} ${f1(y)}Z`, c, { lw: 1.8 })
    + line(`M${f1(x - w * .3)} ${f1(y + h * .55)} L${f1(x + w * .3)} ${f1(y + h * .55)} M${f1(x + dir * w * .1)} ${f1(y + h * .55)} l0 ${f1(h * .4)}`, ink(c), 1.1, .8);
}
const neck = (r, c) => part(taper([r.cx + 2, r.chin - 6], [r.cx, r.sh + 4], r.neck, r.neck * 1.12), c);
const belt = (r, c, buckle = '#c9a03c', y = r.waist + 4, h = 9) => part(`M${f1(r.cx - r.ww - 3)} ${f1(y)} L${f1(r.cx + r.ww + 3)} ${f1(y - 2)} L${f1(r.cx + r.ww + 3)} ${f1(y + h - 2)} L${f1(r.cx - r.ww - 3)} ${f1(y + h)}Z`, c, { lw: 1.6 })
  + `<rect x="${f1(r.cx - 4)}" y="${f1(y - 2)}" width="10" height="${h + 2}" rx="1.5" fill="none" stroke="${buckle}" stroke-width="2.4"/>`;
const shadow = r => `<ellipse cx="${r.cx}" cy="${r.G}" rx="${f1(r.hw * 1.7)}" ry="7" fill="rgba(30,20,8,.3)"/>`;
const wrap = (P, vb = '0 0 200 400') => `<svg xmlns="http://www.w3.org/2000/svg" viewBox="${vb}">${P.join('')}</svg>`;

// ---------- Sapien: largest, hair all over in abluza, anildigo and verado; workers and farmers ----------
function sapien() {
  uid = 0; pre = 'sa';
  const r = rig({ H: 372, hh: 50, sw: 54, ww: 42, hw: 40, arm: 30, leg: 36, neck: 30, foot: 26 });
  const fur = '#4d5c9c', furL = '#7d8cc8', vio = '#7a62b0', pants = '#6e5638', kilt = '#7d7a3c', strap = '#6a4426', red = '#7a2a2c';
  const flick = (x, y, k = 1) => `M${f1(x)} ${f1(y)} q${2 * k} 5 0 10`;
  const P = [shadow(r)];
  // pitchfork, behind the right hand
  const [fx, fy] = r.R.wr;
  P.push(part(`M${f1(fx + 1)} ${r.T + 10} L${f1(fx + 7)} ${r.T + 10} L${f1(fx + 7)} ${r.G - 6} L${f1(fx + 1)} ${r.G - 6}Z`, '#8a6a3a', { lw: 1.6 }));
  P.push(line(`M${f1(fx - 10)} ${r.T + 12} L${f1(fx + 18)} ${r.T + 12} M${f1(fx - 10)} ${r.T + 12} l0 -30 M${f1(fx + 4)} ${r.T + 12} l0 -34 M${f1(fx + 18)} ${r.T + 12} l0 -30`, '#5a5a62', 3.2));
  for (const s of ['L', 'R']) { P.push(leg(r, s, { skin: fur, pants, pantsTo: 'knee' })); P.push(foot(r, s, 'paw', shade(fur, .95))); }
  P.push(line(['L', 'R'].map(s => flick(r[s].knee[0] - 6, r[s].knee[1] + 22) + ' ' + flick(r[s].knee[0] + 4, r[s].knee[1] + 40, -1)).join(' '), furL, 1.6, .8));
  P.push(part(torsoPath(r), fur));
  P.push(line(`M${r.cx - 20} ${r.sh + 30} q-6 14 0 26 M${r.cx + 14} ${r.sh + 28} q6 14 0 26 M${r.cx - 4} ${r.sh + 60} q-3 10 0 18`, shade(fur, .7), 2, .8));
  P.push(line([[-30, 20], [26, 16], [-10, 40], [34, 50], [-36, 60], [8, 84]].map(([x, y]) => flick(r.cx + x, r.sh + y)).join(' '), furL, 1.5, .7));
  P.push(line([[-22, 36], [20, 70], [-28, 92]].map(([x, y]) => flick(r.cx + x, r.sh + y, -1)).join(' '), vio, 1.6, .7));
  // trousers top, rope belt, tattered olive apron like the ICYN Brawler
  P.push(part(`M${r.cx - r.hw - 2} ${f1(r.waist + 6)} L${r.cx + r.hw + 2} ${f1(r.waist + 4)} L${r.cx + r.hw + 4} ${f1(r.hip + 12)} L${r.cx - r.hw - 4} ${f1(r.hip + 12)}Z`, pants));
  P.push(part(`M${r.cx - 22} ${f1(r.waist + 8)} L${r.cx + 24} ${f1(r.waist + 6)} L${r.cx + 22} ${f1(r.hip + 40)} L${r.cx + 12} ${f1(r.hip + 32)} L${r.cx + 4} ${f1(r.hip + 46)} L${r.cx - 6} ${f1(r.hip + 34)} L${r.cx - 14} ${f1(r.hip + 44)} L${r.cx - 20} ${f1(r.hip + 30)}Z`, kilt));
  P.push(part(`M${r.cx - r.ww - 4} ${f1(r.waist + 2)} L${r.cx + r.ww + 4} ${f1(r.waist)} L${r.cx + r.ww + 4} ${f1(r.waist + 8)} L${r.cx - r.ww - 4} ${f1(r.waist + 10)}Z`, '#b89a5a', { lw: 1.6 }));
  P.push(line(`M${r.cx - 20} ${f1(r.waist + 2)} l4 8 M${r.cx - 8} ${f1(r.waist + 1)} l4 8 M${r.cx + 4} ${f1(r.waist)} l4 8 M${r.cx + 16} ${f1(r.waist)} l4 8`, '#8a6a3a', 1.2));
  // leather strap across the chest to a satchel at the left hip
  P.push(part(`M${r.cx + r.sw - 16} ${r.sh - 2} L${r.cx + r.sw - 2} ${r.sh + 6} L${r.cx - r.ww + 4} ${f1(r.waist + 2)} L${r.cx - r.ww - 8} ${f1(r.waist - 6)}Z`, strap, { lw: 1.6 }));
  P.push(dot(r.cx + 4, r.sh + 44, 4, '#c9a03c'));
  P.push(part(`M${r.cx - r.hw - 14} ${f1(r.waist + 4)} L${r.cx - r.hw + 8} ${f1(r.waist + 2)} L${r.cx - r.hw + 10} ${f1(r.waist + 28)} L${r.cx - r.hw - 12} ${f1(r.waist + 30)}Z`, shade(strap, 1.15)));
  P.push(line(`M${r.cx - r.hw - 13} ${f1(r.waist + 12)} L${r.cx - r.hw + 9} ${f1(r.waist + 10)}`, ink(strap), 1.4));
  for (const s of ['L', 'R']) { P.push(arm(r, s, { skin: fur, wrap: red })); P.push(fist(r, s, shade(fur, 1.05))); }
  P.push(line(['L', 'R'].map(s => flick(r[s].sh[0] + (s === 'L' ? -8 : 6), r[s].sh[1] + 20) + ' ' + flick(r[s].el[0], r[s].el[1] - 18, -1)).join(' '), furL, 1.5, .7));
  // head: shaggy fur, lighter muzzle, straw hat
  P.push(neck(r, fur));
  const { hx, hy, hh } = r;
  P.push(part(jag(hx, hy, hh * .56, hh * .46, 15, .3), fur, { dx: 7, dy: 4 }));
  P.push(part(`M${hx - 12} ${hy - 4} Q${hx + 4} ${hy - 12} ${hx + 20} ${hy - 4} Q${hx + 22} ${hy + 14} ${hx + 6} ${hy + 18} Q${hx - 12} ${hy + 14} ${hx - 12} ${hy - 4}Z`, furL, { dx: 4, dy: 2 }));
  P.push(eye(hx - 4, hy - 2, 3.6, '#20183a', ink(fur)) + eye(hx + 12, hy - 2, 4, '#20183a', ink(fur)));
  P.push(line(`M${hx - 10} ${hy - 8} q6 -4 12 0 M${hx + 6} ${hy - 9} q7 -4 13 0`, shade(fur, .55), 3.2));
  P.push(`<ellipse cx="${hx + 6}" cy="${hy + 6}" rx="5" ry="3.6" fill="#241c3a"/>` + line(`M${hx} ${hy + 13} q6 3 12 0`, ink(furL), 1.6));
  P.push(line(`${flick(hx - 18, hy - 14)} ${flick(hx + 22, hy - 6, -1)} ${flick(hx - 22, hy + 6)}`, furL, 1.5, .8));
  P.push(part(`M${hx - 38} ${hy - 16} Q${hx} ${hy - 30} ${hx + 40} ${hy - 18} Q${hx + 34} ${hy - 8} ${hx} ${hy - 12} Q${hx - 32} ${hy - 8} ${hx - 38} ${hy - 16}Z`, '#d8b860', { lw: 1.8 }));
  P.push(part(`M${hx - 20} ${hy - 18} Q${hx - 18} ${hy - 44} ${hx + 2} ${hy - 44} Q${hx + 22} ${hy - 44} ${hx + 22} ${hy - 20} Q${hx} ${hy - 14} ${hx - 20} ${hy - 18}Z`, '#e2c670'));
  P.push(line(`M${hx - 19} ${hy - 24} Q${hx} ${hy - 18} ${hx + 22} ${hy - 25}`, '#8a2f2a', 4));
  P.push(fist(r, 'R', shade(fur, 1.05)));
  return wrap(P);
}

// ---------- Lizerus: strong and proud, thick scales in many colors; warriors, spiritual leaders, shopkeepers ----------
function lizerus() {
  uid = 0; pre = 'lz';
  const r = rig({ H: 346, hh: 46, sw: 46, ww: 34, hw: 36, arm: 25, leg: 30, neck: 24, foot: 22 });
  const sk = '#6f8a3e', belly = '#c8c08a', shirt = '#e6dcc0', vest = '#7a2a26', gold = '#c9a03c', pants = '#4e4a44';
  const scales = (x, y, n, s = 1) => Array.from({ length: n }, (_, i) => dot(x + (i % 3) * 5 * s + (i / 3 | 0) % 2 * 2.5, y + (i / 3 | 0) * 4.5, 1.5, shade(sk, .68))).join('');
  const P = [shadow(r)];
  for (const s of ['L', 'R']) { P.push(leg(r, s, { skin: sk, pants, pantsTo: 'shin' })); P.push(foot(r, s, 'claw', sk, { talon: '#e0c060' })); }
  P.push(scales(r.L.ank[0] - 6, r.L.ank[1] - 30, 6) + scales(r.R.ank[0] - 6, r.R.ank[1] - 30, 6));
  P.push(part(torsoPath(r), shirt));
  // burgundy shopkeeper vest with gold trim, open at the front
  P.push(part(`M${r.cx - r.sw + 4} ${r.sh} L${r.cx - 8} ${r.sh + 4} L${r.cx - 4} ${f1(r.hip + 20)} L${r.cx - r.hw - 4} ${f1(r.hip + 20)} Q${r.cx - r.ww - 4} ${f1(r.waist)} ${r.cx - r.sw + 4} ${r.sh}Z`, vest));
  P.push(part(`M${r.cx + r.sw - 4} ${r.sh} L${r.cx + 10} ${r.sh + 4} L${r.cx + 6} ${f1(r.hip + 20)} L${r.cx + r.hw + 4} ${f1(r.hip + 20)} Q${r.cx + r.ww + 4} ${f1(r.waist)} ${r.cx + r.sw - 4} ${r.sh}Z`, vest));
  P.push(line(`M${r.cx - 8} ${r.sh + 4} L${r.cx - 4} ${f1(r.hip + 20)} M${r.cx + 10} ${r.sh + 4} L${r.cx + 6} ${f1(r.hip + 20)}`, gold, 2.4));
  P.push(dot(r.cx - 8, r.sh + 30, 2.4, gold) + dot(r.cx - 7, r.sh + 46, 2.4, gold));
  P.push(belt(r, '#5a3a22', gold));
  P.push(part(`M${r.cx + r.ww - 2} ${f1(r.waist + 8)} Q${r.cx + r.ww + 12} ${f1(r.waist + 10)} ${r.cx + r.ww + 10} ${f1(r.waist + 26)} Q${r.cx + r.ww} ${f1(r.waist + 32)} ${r.cx + r.ww - 6} ${f1(r.waist + 22)}Z`, '#8a5a32', { lw: 1.6 }) + dot(r.cx + r.ww + 3, r.waist + 18, 2, gold));
  // ledger in the left hand, behind the fist
  const [lx, ly] = r.L.wr;
  P.push(part(`M${f1(lx - 18)} ${f1(ly - 6)} L${f1(lx + 8)} ${f1(ly - 10)} L${f1(lx + 12)} ${f1(ly + 26)} L${f1(lx - 14)} ${f1(ly + 30)}Z`, '#6a2a24') + line(`M${f1(lx - 15)} ${f1(ly - 3)} L${f1(lx - 11)} ${f1(ly + 27)}`, '#e8d8a8', 2));
  for (const s of ['L', 'R']) { P.push(arm(r, s, { skin: sk, sleeve: shirt, sleeveLen: 'rolled' })); P.push(fist(r, s, sk)); }
  P.push(scales(r.R.el[0] - 6, r.R.el[1] + 8, 6) + scales(r.L.el[0] - 6, r.L.el[1] + 8, 6));
  // head: long snout turned to the right, yellow eyes, small crest, pale throat
  P.push(neck(r, sk) + part(taper([r.cx + 6, r.chin - 2], [r.cx + 2, r.sh + 2], r.neck * .55, r.neck * .6), belly, { lw: 1.4 }));
  const { hx, hy } = r;
  P.push(part(`M${hx - 10} ${hy - 20} L${hx - 18} ${hy - 32} L${hx - 6} ${hy - 26} L${hx - 8} ${hy - 40} L${hx + 2} ${hy - 26} L${hx + 6} ${hy - 36} L${hx + 10} ${hy - 22}Z`, '#c86a30', { lw: 1.6 }));
  P.push(part(`M${hx - 18} ${hy} Q${hx - 18} ${hy - 24} ${hx} ${hy - 24} Q${hx + 18} ${hy - 24} ${hx + 22} ${hy - 10} L${hx + 40} ${hy - 2} Q${hx + 46} ${hy + 6} ${hx + 38} ${hy + 12} L${hx + 12} ${hy + 18} Q${hx - 12} ${hy + 22} ${hx - 18} ${hy}Z`, sk, { dx: 7, dy: 4 }));
  P.push(line(`M${hx + 8} ${hy + 10} Q${hx + 24} ${hy + 10} ${hx + 42} ${hy + 5}`, ink(sk), 1.8));
  P.push(dot(hx + 40, hy - 1, 1.5, ink(sk)) + scales(hx - 10, hy - 2, 6) + scales(hx + 18, hy - 14, 3));
  for (const [x, rr] of [[hx - 6, 3.4], [hx + 10, 4.2]]) P.push(`<ellipse cx="${x}" cy="${hy - 9}" rx="${rr}" ry="${rr * .85}" fill="#f2cf3a" stroke="${ink(sk)}" stroke-width="1.4"/><rect x="${f1(x - .8)}" y="${f1(hy - 9 - rr * .7)}" width="1.6" height="${f1(rr * 1.4)}" rx=".8" fill="#20140a"/>`);
  P.push(line(`M${hx - 11} ${hy - 13} q5 -3 10 0 M${hx + 4} ${hy - 14} q6 -3 12 0`, shade(sk, .5), 2.4));
  return wrap(P);
}

// ---------- Leyf: large, slick grerde-to-brozn skin, turtle head (from ICYN); caretakers and great cooks ----------
function leyf() {
  uid = 0; pre = 'ly';
  const r = rig({ H: 352, hh: 46, sw: 44, ww: 36, hw: 36, arm: 24, leg: 29, neck: 24, foot: 22 });
  const sk = '#8e8a42', tunic = '#5d6e3a', pants = '#6e2e2c', apron = '#e2d6b4', strap = '#6a4426', basket = '#b8894a';
  const P = [shadow(r)];
  for (const s of ['L', 'R']) { P.push(leg(r, s, { skin: sk, pants, pantsTo: 'shin', wrap: '#7a5a3a' })); P.push(foot(r, s, 'claw', sk, { talon: '#3a3028' })); }
  P.push(part(torsoPath(r, 0, 26), tunic));
  P.push(line(`M${r.cx - 26} ${r.sh + 16} L${r.cx + 26} ${r.sh + 50} M${r.cx - 28} ${r.sh + 40} L${r.cx + 22} ${r.sh + 72} M${r.cx + 24} ${r.sh + 16} L${r.cx - 24} ${r.sh + 52} M${r.cx + 26} ${r.sh + 40} L${r.cx - 20} ${r.sh + 76}`, shade(tunic, .78), 1.2, .9));
  // cook's apron with a stain, neck strap, belt, ladle tucked in
  P.push(part(`M${r.cx - 18} ${r.sh + 26} L${r.cx + 20} ${r.sh + 24} Q${r.cx + r.hw + 6} ${f1(r.hip)} ${r.cx + r.hw + 4} ${f1(r.hip + 52)} L${r.cx - r.hw - 4} ${f1(r.hip + 54)} Q${r.cx - r.hw - 6} ${f1(r.hip)} ${r.cx - 18} ${r.sh + 26}Z`, apron));
  P.push(line(`M${r.cx - 16} ${r.sh + 26} L${r.cx - 6} ${r.sh - 2} M${r.cx + 18} ${r.sh + 24} L${r.cx + 10} ${r.sh - 2}`, shade(apron, .7), 2.4));
  P.push(`<ellipse cx="${r.cx + 10}" cy="${f1(r.hip + 18)}" rx="7" ry="4" fill="#b5462a" opacity=".35"/>`);
  P.push(belt(r, strap, '#c9a03c', r.waist + 6));
  P.push(part(`M${r.cx - 20} ${f1(r.hip + 6)} L${r.cx - 14} ${f1(r.hip + 6)} L${r.cx - 14} ${f1(r.hip + 40)} L${r.cx - 20} ${f1(r.hip + 40)}Z`, '#a8804a', { lw: 1.4 }) + part(`M${r.cx - 26} ${f1(r.hip + 36)} Q${r.cx - 17} ${f1(r.hip + 58)} ${r.cx - 8} ${f1(r.hip + 36)}Z`, '#a8804a', { lw: 1.4 }));
  // basket hanging from the left hand
  const [lx, ly] = r.L.wr;
  P.push(line(`M${f1(lx - 18)} ${f1(ly + 26)} Q${f1(lx - 2)} ${f1(ly - 8)} ${f1(lx + 16)} ${f1(ly + 26)}`, '#8a6034', 3.4));
  P.push(part(`M${f1(lx - 14)} ${f1(ly + 22)} Q${f1(lx - 6)} ${f1(ly + 8)} ${f1(lx + 2)} ${f1(ly + 20)}Z`, '#5e9a3a', { lw: 1.4 }) + part(`M${f1(lx)} ${f1(ly + 22)} Q${f1(lx + 4)} ${f1(ly + 10)} ${f1(lx + 12)} ${f1(ly + 20)}Z`, '#d9772e', { lw: 1.4 }));
  P.push(part(`M${f1(lx - 22)} ${f1(ly + 22)} L${f1(lx + 20)} ${f1(ly + 22)} L${f1(lx + 15)} ${f1(ly + 46)} Q${f1(lx)} ${f1(ly + 50)} ${f1(lx - 17)} ${f1(ly + 46)}Z`, basket));
  P.push(line(`M${f1(lx - 20)} ${f1(ly + 30)} L${f1(lx + 18)} ${f1(ly + 30)} M${f1(lx - 18)} ${f1(ly + 38)} L${f1(lx + 16)} ${f1(ly + 38)} M${f1(lx - 8)} ${f1(ly + 22)} l1 25 M${f1(lx + 6)} ${f1(ly + 22)} l-1 25`, shade(basket, .66), 1.2, .8));
  for (const s of ['L', 'R']) { P.push(arm(r, s, { skin: sk, sleeve: tunic, sleeveLen: 'short', wrap: '#7a5232' })); P.push(fist(r, s, sk)); }
  P.push(line([r.L, r.R].map(j => `M${f1(j.el[0] - 6)} ${f1(j.el[1] + 4)} q6 2 12 0 M${f1(j.sh[0] - 5)} ${f1(j.sh[1] + 30)} q5 2 10 0`).join(' '), shade(sk, .7), 1.2, .8));
  // head: turtle head turned right, crown plates, a slick shine
  P.push(neck(r, sk) + line(`M${r.cx - 8} ${r.chin + 2} q10 4 20 0 M${r.cx - 8} ${r.chin + 9} q10 4 20 0`, shade(sk, .68), 1.3, .8));
  const { hx, hy } = r;
  P.push(part(`M${hx - 16} ${hy + 8} Q${hx - 20} ${hy - 24} ${hx + 2} ${hy - 26} Q${hx + 24} ${hy - 26} ${hx + 26} ${hy - 4} Q${hx + 28} ${hy + 10} ${hx + 16} ${hy + 14} Q${hx} ${hy + 20} ${hx - 16} ${hy + 8}Z`, sk, { dx: 7, dy: 4 }));
  P.push(part(`M${hx - 10} ${hy - 16} Q${hx - 4} ${hy - 26} ${hx + 8} ${hy - 25} Q${hx + 6} ${hy - 18} ${hx - 2} ${hy - 14}Z`, shade(sk, .84), { flat: true, lw: 1.3 }) + part(`M${hx + 10} ${hy - 25} Q${hx + 20} ${hy - 22} ${hx + 22} ${hy - 14} Q${hx + 14} ${hy - 14} ${hx + 8} ${hy - 18}Z`, shade(sk, .84), { flat: true, lw: 1.3 }));
  P.push(line(`M${hx + 4} ${hy + 8} Q${hx + 16} ${hy + 10} ${hx + 27} ${hy + 1}`, ink(sk), 1.8) + dot(hx + 25, hy - 6, 1.3, ink(sk)));
  P.push(eye(hx - 5, hy - 7, 3.6, '#2a1b10', ink(sk)) + eye(hx + 12, hy - 7, 4.2, '#2a1b10', ink(sk)));
  P.push(line(`M${hx - 10} ${hy - 11} q5 -3 10 0 M${hx + 6} ${hy - 12} q6 -3 12 0`, shade(sk, .5), 2.2));
  P.push(`<ellipse cx="${hx - 4}" cy="${hy - 20}" rx="8" ry="2.6" fill="#fff" opacity=".25" transform="rotate(-14 ${hx - 4} ${hy - 20})"/>`);
  return wrap(P);
}

// ---------- Melkin: smallest, compact; smooth skin with hair on head and face; crafters, artists, first musicians ----------
function melkin() {
  uid = 0; pre = 'mk';
  const r = rig({ H: 222, hh: 42, sw: 36, ww: 32, hw: 32, arm: 19, leg: 24, neck: 16, foot: 20 });
  const sk = '#a8784a', hair = '#4a2e1a', shirt = '#a04a2e', apron = '#7a5232', boot = '#3e2a1c';
  const P = [shadow(r)];
  // lute on the back: neck over the left shoulder
  P.push(part(`M${r.cx - 30} ${r.sh - 30} L${r.cx - 24} ${r.sh - 33} L${r.cx - 6} ${r.sh + 20} L${r.cx - 12} ${r.sh + 22}Z`, '#7a4a26', { lw: 1.4 }) + part(`M${r.cx - 34} ${r.sh - 34} L${r.cx - 24} ${r.sh - 38} L${r.cx - 22} ${r.sh - 30} L${r.cx - 31} ${r.sh - 27}Z`, '#5a3418', { lw: 1.2 }));
  for (const s of ['L', 'R']) { P.push(leg(r, s, { skin: sk, pants: '#5a4a3a', pantsTo: 'full' })); P.push(foot(r, s, 'boot', boot)); }
  P.push(part(torsoPath(r, 0, 8), shirt));
  P.push(part(`M${r.cx - 20} ${r.sh + 14} L${r.cx + 22} ${r.sh + 12} Q${r.cx + r.hw + 4} ${f1(r.hip)} ${r.cx + r.hw + 2} ${f1(r.hip + 30)} L${r.cx - r.hw - 2} ${f1(r.hip + 32)} Q${r.cx - r.hw - 4} ${f1(r.hip)} ${r.cx - 20} ${r.sh + 14}Z`, apron));
  P.push(line(`M${r.cx - 12} ${f1(r.waist + 10)} l0 14 M${r.cx - 4} ${f1(r.waist + 8)} l0 18 M${r.cx + 4} ${f1(r.waist + 10)} l0 12`, '#c8ccd2', 2.4) + line(`M${r.cx - 16} ${f1(r.waist + 10)} L${r.cx + 10} ${f1(r.waist + 8)}`, ink(apron), 2));
  P.push(belt(r, '#3a2414', '#c9a03c', r.waist));
  // hammer in the right hand
  const [hxr, hyr] = r.R.wr;
  P.push(part(`M${f1(hxr - 2)} ${f1(hyr - 8)} L${f1(hxr + 3)} ${f1(hyr - 8)} L${f1(hxr + 3)} ${f1(hyr + 40)} L${f1(hxr - 2)} ${f1(hyr + 40)}Z`, '#8a6a3a', { lw: 1.4 }) + part(`M${f1(hxr - 10)} ${f1(hyr + 36)} L${f1(hxr + 12)} ${f1(hyr + 36)} L${f1(hxr + 12)} ${f1(hyr + 48)} L${f1(hxr - 10)} ${f1(hyr + 48)}Z`, '#7a7e86', { lw: 1.6 }));
  for (const s of ['L', 'R']) { P.push(arm(r, s, { skin: sk, sleeve: shirt, sleeveLen: 'long' })); P.push(fist(r, s, sk)); }
  // head: round face, big hair and beard
  P.push(neck(r, sk));
  const { hx, hy, hh } = r;
  P.push(part(`M${hx - 20} ${hy - 8} Q${hx - 22} ${hy - 30} ${hx} ${hy - 30} Q${hx + 24} ${hy - 30} ${hx + 24} ${hy - 4} Q${hx + 22} ${hy + 18} ${hx + 2} ${hy + 18} Q${hx - 18} ${hy + 18} ${hx - 20} ${hy - 8}Z`, hair, { dx: 5, dy: 3 }));
  P.push(part(`M${hx - 16} ${hy - 8} Q${hx - 16} ${hy - 22} ${hx + 2} ${hy - 22} Q${hx + 20} ${hy - 22} ${hx + 20} ${hy - 6} Q${hx + 20} ${hy + 8} ${hx + 2} ${hy + 10} Q${hx - 16} ${hy + 8} ${hx - 16} ${hy - 8}Z`, sk, { dx: 5, dy: 3 }));
  P.push(part(`M${hx - 16} ${hy - 12} Q${hx - 10} ${hy - 28} ${hx + 4} ${hy - 26} Q${hx + 22} ${hy - 26} ${hx + 22} ${hy - 12} Q${hx + 10} ${hy - 20} ${hx - 2} ${hy - 16} Q${hx - 10} ${hy - 12} ${hx - 16} ${hy - 6}Z`, hair, { lw: 1.6 }));
  P.push(part(`M${hx - 14} ${hy + 2} Q${hx - 12} ${hy + 30} ${hx + 3} ${hy + 34} Q${hx + 18} ${hy + 30} ${hx + 20} ${hy + 2} Q${hx + 12} ${hy + 12} ${hx + 3} ${hy + 8} Q${hx - 6} ${hy + 12} ${hx - 14} ${hy + 2}Z`, hair, { lw: 1.6 }));
  P.push(line(`M${hx - 4} ${hy + 14} q2 8 0 14 M${hx + 8} ${hy + 14} q-2 8 0 12`, shade(hair, 1.5), 1.2, .8));
  P.push(eye(hx - 6, hy - 6, 3.2, '#2a1b10', ink(sk)) + eye(hx + 10, hy - 6, 3.6, '#2a1b10', ink(sk)));
  P.push(line(`M${hx - 10} ${hy - 11} q4 -2 8 0 M${hx + 6} ${hy - 11} q5 -2 9 0`, hair, 2.4));
  P.push(part(`M${hx + 2} ${hy - 3} Q${hx + 10} ${hy - 2} ${hx + 9} ${hy + 4} Q${hx + 4} ${hy + 6} ${hx + 1} ${hy + 3}Z`, shade(sk, .95), { lw: 1.3, flat: true }));
  P.push(dot(hx - 10, hy + 2, 3, '#d86a5a', .3) + dot(hx + 15, hy + 2, 3, '#d86a5a', .3) + line(`M${hx} ${hy + 8} q4 2 8 0`, '#2a1a10', 1.4));
  P.push(part(`M${hx - 18} ${hy - 4} Q${hx - 26} ${hy - 6} ${hx - 22} ${hy + 4} Q${hx - 18} ${hy + 4} ${hx - 16} ${hy + 2}Z`, sk, { lw: 1.4 }));
  return wrap(P);
}

// ---------- Dimoneesh: curved horns swept back, hooves; skin wheck to verado to bleck; scholars and teachers ----------
function dimoneesh() {
  uid = 0; pre = 'dm';
  const r = rig({ H: 326, hh: 44, sw: 40, ww: 30, hw: 36, arm: 21, leg: 26, neck: 18, foot: 22 });
  const sk = '#7d64b0', robe = '#2c2434', trim = '#7a5aa8', sash = '#6a4a9a', gold = '#c9a03c', legFur = '#c8b8dc', horn = '#e6dcc4';
  const hem = r.G - r.hh * 1.25;
  const P = [shadow(r)];
  for (const s of ['L', 'R']) { P.push(leg(r, s, { skin: legFur })); P.push(foot(r, s, 'hoof', legFur, { fur: legFur })); }
  P.push(line(['L', 'R'].map(s => `M${f1(r[s].ank[0] - 6)} ${f1(r[s].ank[1] - 24)} q2 6 0 12 M${f1(r[s].ank[0] + 4)} ${f1(r[s].ank[1] - 30)} q-2 6 0 12`).join(' '), shade(legFur, .7), 1.3));
  // long robe, A-line to below the knee, with trim, sash and a gold collar
  const robeD = `M${r.cx - r.sw} ${r.sh + 8} Q${r.cx - r.sw} ${r.sh - 2} ${r.cx - r.sw + 14} ${r.sh - 2} L${r.cx + r.sw - 14} ${r.sh - 2} Q${r.cx + r.sw} ${r.sh - 2} ${r.cx + r.sw} ${r.sh + 8} L${r.cx + r.ww + 2} ${f1(r.waist)} L${r.cx + r.hw + 18} ${f1(hem)} L${r.cx - r.hw - 16} ${f1(hem + 2)} L${r.cx - r.ww - 2} ${f1(r.waist)}Z`;
  P.push(part(robeD, robe, { sf: .7 }));
  P.push(line(`M${r.cx - r.hw - 14} ${f1(hem - 4)} L${r.cx + r.hw + 16} ${f1(hem - 6)}`, trim, 4) + line(`M${r.cx + 4} ${r.sh + 6} L${r.cx + 8} ${f1(hem - 6)}`, trim, 4));
  P.push(part(`M${r.cx - 6} ${f1(r.waist + 10)} L${r.cx + 16} ${f1(r.waist + 10)} L${r.cx + 14} ${f1(r.hip + 70)} L${r.cx + 5} ${f1(r.hip + 80)} L${r.cx - 4} ${f1(r.hip + 70)}Z`, sash, { lw: 1.6 }));
  P.push(part(`M${r.cx - r.ww - 3} ${f1(r.waist - 2)} L${r.cx + r.ww + 3} ${f1(r.waist - 4)} L${r.cx + r.ww + 3} ${f1(r.waist + 10)} L${r.cx - r.ww - 3} ${f1(r.waist + 12)}Z`, sash, { lw: 1.6 }));
  // scroll case at the left hip, like the ICYN Soul Seer
  P.push(part(taper([r.cx - r.ww - 16, r.waist + 2], [r.cx - r.ww - 4, r.waist + 44], 10, 10), '#e2d6b4', { lw: 1.6 }) + line(`M${r.cx - r.ww - 18} ${f1(r.waist + 12)} l12 -2 M${r.cx - r.ww - 14} ${f1(r.waist + 36)} l12 -2`, gold, 2.2));
  // book in the left hand
  const [lx, ly] = r.L.wr;
  P.push(part(`M${f1(lx - 16)} ${f1(ly - 10)} L${f1(lx + 8)} ${f1(ly - 14)} L${f1(lx + 12)} ${f1(ly + 20)} L${f1(lx - 12)} ${f1(ly + 24)}Z`, '#3e5a8a') + line(`M${f1(lx - 13)} ${f1(ly - 7)} L${f1(lx - 9)} ${f1(ly + 21)}`, gold, 2) + dot(lx, ly + 4, 3, gold));
  for (const s of ['L', 'R']) { P.push(arm(r, s, { skin: sk, sleeve: robe, sleeveLen: 'bell', trim })); P.push(fist(r, s, sk)); }
  P.push(neck(r, sk));
  P.push(part(`M${r.cx - 22} ${r.sh - 2} Q${r.cx} ${r.sh + 12} ${r.cx + 24} ${r.sh - 4} L${r.cx + 18} ${r.sh + 10} Q${r.cx + 2} ${r.sh + 26} ${r.cx - 16} ${r.sh + 12}Z`, gold, { lw: 1.6 }) + `<path d="M${r.cx} ${r.sh + 10} l5 6 l-5 7 l-5 -7z" fill="#3cc8d8" stroke="${ink(gold)}" stroke-width="1.2"/>`);
  // head: violet face, pointed ears, horns swept back, dark hair
  const { hx, hy } = r;
  P.push(part(`M${hx - 4} ${hy - 20} Q${hx - 20} ${hy - 44} ${hx - 40} ${hy - 34} Q${hx - 46} ${hy - 24} ${hx - 38} ${hy - 16} Q${hx - 36} ${hy - 28} ${hx - 26} ${hy - 30} Q${hx - 16} ${hy - 26} ${hx - 12} ${hy - 12}Z`, horn, { lw: 1.6 }));
  P.push(part(`M${hx - 12} ${hy - 2} L${hx - 34} ${hy - 14} L${hx - 12} ${hy + 6}Z`, sk, { lw: 1.6 }));
  P.push(part(`M${hx - 14} ${hy - 6} Q${hx - 14} ${hy - 26} ${hx + 3} ${hy - 26} Q${hx + 20} ${hy - 26} ${hx + 20} ${hy - 6} Q${hx + 19} ${hy + 14} ${hx + 5} ${hy + 20} Q${hx - 10} ${hy + 18} ${hx - 14} ${hy - 6}Z`, sk, { dx: 6, dy: 3 }));
  P.push(part(`M${hx - 15} ${hy - 6} Q${hx - 16} ${hy - 28} ${hx + 3} ${hy - 28} Q${hx + 22} ${hy - 28} ${hx + 21} ${hy - 10} Q${hx + 8} ${hy - 20} ${hx - 6} ${hy - 16} Q${hx - 10} ${hy - 12} ${hx - 15} ${hy - 2}Z`, '#2a2036', { lw: 1.6 }));
  P.push(part(`M${hx + 8} ${hy - 22} Q${hx + 4} ${hy - 46} ${hx - 18} ${hy - 48} Q${hx - 8} ${hy - 40} ${hx - 6} ${hy - 22}Z`, shade(horn, .94), { lw: 1.6 }));
  P.push(line(`M${hx - 30} ${hy - 32} l2 6 M${hx - 22} ${hy - 32} l0 6 M${hx - 10} ${hy - 42} l2 6 M${hx - 2} ${hy - 38} l-1 6`, shade(horn, .66), 1.2));
  P.push(eye(hx - 5, hy - 5, 3.4, '#6a3ab0', ink(sk)) + eye(hx + 11, hy - 5, 3.8, '#6a3ab0', ink(sk)));
  P.push(line(`M${hx - 9} ${hy - 10} q4 -2 8 0 M${hx + 7} ${hy - 11} q5 -2 9 0`, '#2a2036', 2));
  P.push(line(`M${hx + 7} ${hy - 2} q3 5 0 8 M${hx + 2} ${hy + 11} q4 2 8 0`, ink(sk), 1.4));
  return wrap(P);
}

const folk = { leyf, sapien, lizerus, melkin, dimoneesh };
fs.mkdirSync('art-src/folk', { recursive: true });
const svgs = {};
for (const [k, f] of Object.entries(folk)) { svgs[k] = f(); fs.writeFileSync(`art-src/folk/${k}.svg`, svgs[k]); }

const title = k => k[0].toUpperCase() + k.slice(1);
const lab = `<!doctype html><html><head><meta charset="utf-8"><title>Talus Townsfolk</title><meta name="viewport" content="width=device-width,initial-scale=1">
<style>body{margin:0;background:#2b2418;color:#f1e6cc;font:15px Georgia,serif;padding:16px}h1{font-size:1.4rem;margin:.2em 0}.sub{color:#cbb98f;margin:0 0 14px}
.row{display:flex;gap:12px;flex-wrap:wrap;align-items:flex-end;margin-bottom:12px}.card{background:radial-gradient(ellipse at 50% 85%,#b3b166 0,#8f9450 55%,#55602e 100%);border-radius:10px;padding:8px;text-align:center}
.card .n{color:#2b2418;font-weight:bold;font-size:.9rem}.big svg{height:250px;width:auto;display:block}.small svg{height:90px;width:auto;display:block;margin:auto}</style></head><body>
<h1>Talus Townsfolk</h1><p class="sub">Our own art, drawn in code in the ICYN hero style. Top: full size. Bottom: board size.</p>
<div class="row">${Object.entries(svgs).map(([k, s]) => `<div class="card big">${s}<div class="n">${title(k)}</div></div>`).join('')}</div>
<div class="row">${Object.entries(svgs).map(([k, s]) => `<div class="card small">${s}<div class="n">${title(k)}</div></div>`).join('')}</div>
</body></html>`;
fs.writeFileSync('docs/art-lab/townsfolk.html', lab);
console.log('wrote', Object.keys(svgs).join(', '));
