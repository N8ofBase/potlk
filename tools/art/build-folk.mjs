// Our own townsfolk art, drawn in code as flat lofi SVG (one shade band per shape, hand-placed shine, warm dark outline).
// Writes art-src/folk/<lifeform>.svg and docs/art-lab/townsfolk.html.  Usage (from the repo root): node tools/art/build-folk.mjs
import fs from 'node:fs';
const OL = '#2a1b10';
const shade = (c, f) => { const n = parseInt(c.slice(1), 16); const k = v => Math.max(0, Math.min(255, Math.round(v * f))); return '#' + ((1 << 24) | (k(n >> 16) << 16) | (k(n >> 8 & 255) << 8) | k(n & 255)).toString(16).slice(1); };
let uid = 0, pre = 'p';
/** One painted shape: shade color underneath, base color shifted toward the light (upper left), then the outline. */
function part(d, fill, o = {}) {
  const id = pre + (uid++), dx = o.dx ?? 5, dy = o.dy ?? 4, lw = o.lw ?? 2.4;
  const body = o.flat ? `<path d="${d}" fill="${fill}"/>`
    : `<g clip-path="url(#${id})"><path d="${d}" fill="${shade(fill, o.sf ?? .76)}"/><path d="${d}" fill="${fill}" transform="translate(${-dx} ${-dy})"/></g>`;
  return `<clipPath id="${id}"><path d="${d}"/></clipPath>${body}<path d="${d}" fill="none" stroke="${o.line || OL}" stroke-width="${lw}" stroke-linejoin="round" stroke-linecap="round"/>`;
}
const line = (d, c = OL, w = 1.6, op = 1) => `<path d="${d}" fill="none" stroke="${c}" stroke-width="${w}" stroke-linecap="round" stroke-linejoin="round"${op < 1 ? ` opacity="${op}"` : ''}/>`;
const dot = (x, y, r, c, op = 1) => `<circle cx="${x}" cy="${y}" r="${r}" fill="${c}"${op < 1 ? ` opacity="${op}"` : ''}/>`;
const eye = (x, y, iris = OL) => `<ellipse cx="${x}" cy="${y}" rx="7.5" ry="7" fill="#f6efdc" stroke="${OL}" stroke-width="2"/>${dot(x + 2.5, y + 1, 3.8, iris)}${dot(x + 3.8, y - .4, 1.3, '#fff')}`;
const svgWrap = (P, vb = '15 0 180 300') => `<svg xmlns="http://www.w3.org/2000/svg" viewBox="${vb}">${P.join('')}</svg>`;

// ---------- Leyf townsfolk: large, slick grerde-to-brozn skin, turtle head (from ICYN), caretaker and cook ----------
function leyf(o = {}) {
  uid = 0; pre = 'ly';
  const sk = o.skin || '#7d9a4e', skD = shade(sk, .74), plate = shade(sk, .82);
  const shirt = '#e6d8b4', apron = o.apron || '#5f7f3f', pants = '#7a5a3a', scarf = '#e0b23c', basket = '#b8894a';
  const P = [];
  P.push(`<ellipse cx="100" cy="287" rx="50" ry="9" fill="rgba(30,20,8,.32)"/>`);
  // back arm (behind body), hangs down
  P.push(part('M66 120 Q54 146 56 176 L70 178 Q70 150 80 126Z', shade(shirt, .9)));
  P.push(part('M56 172 Q54 190 60 198 Q70 202 72 192 L70 174Z', skD));
  // back leg
  P.push(part('M98 196 L120 196 L118 244 L100 246Z', shade(pants, .85)));
  P.push(part('M102 242 L116 242 L116 272 L103 272Z', skD));
  P.push(part('M98 270 L118 268 Q134 270 138 284 L98 286Z', shade(sk, .62)));
  P.push(line('M126 285 l3 3 M133 284 l3 3', '#3a2a18', 2.2));
  // front leg
  P.push(part('M68 196 L96 196 L94 248 L72 250Z', pants));
  P.push(line('M71 238 Q84 242 95 237', shade(pants, .7), 2));
  P.push(part('M76 246 L92 246 L92 274 L77 274Z', sk));
  P.push(line('M79 254 q6 2 11 0 M79 262 q6 2 11 0', skD, 1.3, .8));
  P.push(part('M72 272 L94 270 Q112 272 116 286 L72 288Z', shade(sk, .8)));
  P.push(line('M100 287 l3 3 M108 286 l3 3 M114 285 l3 3', '#3a2a18', 2.2));
  // body: big round shirt, belly forward
  P.push(part('M64 116 Q58 160 64 202 L124 202 Q140 166 128 120 Q100 104 64 116Z', shirt));
  // apron with pocket, herb sprig, and ties
  P.push(part('M84 128 L120 124 Q138 168 128 240 L80 242 Q74 186 84 128Z', apron));
  P.push(part('M92 182 L120 180 L120 202 Q106 208 92 202Z', shade(apron, .88), { lw: 1.8 }));
  P.push(line('M100 182 q-3 -12 4 -18 M104 170 q6 -2 8 -8 M101 175 q-6 -2 -8 -7', '#4f8a3a', 2.2));
  P.push(line('M64 166 Q96 174 130 164', shade(apron, .7), 3));
  P.push(line('M84 128 Q92 112 104 106 M120 124 Q118 112 112 104', shade(apron, .7), 2.4));
  // neck and scarf
  P.push(part('M90 96 L120 92 L120 120 L92 122Z', sk));
  P.push(line('M96 104 q10 3 20 -1 M96 111 q10 3 20 -1', skD, 1.3, .8));
  P.push(part('M86 114 Q104 124 124 112 L122 122 Q112 130 108 140 Q100 130 88 124Z', scarf, { lw: 2 }));
  // head: turtle head facing right, scale plates on the crown, slick shine
  P.push(part('M86 90 Q80 48 112 42 Q142 38 152 62 Q158 78 146 88 Q128 98 104 100 Q90 100 86 90Z', sk, { dx: 6, dy: 5 }));
  P.push(part('M94 60 Q104 44 120 44 Q118 54 110 60 Q102 64 94 60Z', plate, { lw: 1.6, flat: true }));
  P.push(part('M120 44 Q134 44 140 54 Q130 58 122 56Z', plate, { lw: 1.6, flat: true }));
  P.push(part('M90 74 Q92 62 100 64 Q102 72 96 78Z', plate, { lw: 1.6, flat: true }));
  P.push(line('M128 86 Q140 86 150 78', OL, 2));               // mouth
  P.push(line('M134 88 q4 3 9 1', skD, 1.4, .8));                // chin fold
  P.push(dot(151, 67, 1.6, OL));                                   // nostril
  P.push(eye(130, 64));
  P.push(line('M121 58 Q130 53 139 59', OL, 2.6));                 // calm, friendly lid
  P.push(`<ellipse cx="112" cy="52" rx="10" ry="4" fill="#fff" opacity=".28" transform="rotate(-12 112 52)"/>`); // slick shine
  // front arm, sleeve rolled to the elbow, carrying a basket of produce
  P.push(part('M110 120 Q122 132 124 152 L110 156 Q102 140 98 126Z', shirt));
  P.push(line('M110 150 Q117 152 124 148', shade(shirt, .7), 2));
  P.push(part('M112 152 L124 150 Q132 166 140 172 L130 182 Q118 172 112 152Z', sk));
  P.push(line('M118 160 q4 1 7 -1', skD, 1.3, .8));
  P.push(part('M136 156 Q146 146 160 150 Q158 160 148 164Z', '#5e9a3a', { lw: 1.8 }));          // leafy greens
  P.push(part('M120 162 Q118 150 128 148 Q138 148 138 160Z', '#d9772e', { lw: 1.8 }));          // norangia root
  P.push(part('M138 162 Q140 150 152 152 Q160 156 156 166Z', '#b5462a', { lw: 1.8 }));          // rojed fruit
  P.push(part('M112 162 L166 160 L160 192 Q140 198 118 192Z', basket));
  P.push(line('M116 172 L163 170 M117 181 L161 179 M128 162 L127 194 M141 161 L141 196 M153 161 L154 194', shade(basket, .68), 1.4, .8));
  P.push(part('M126 172 Q132 166 140 172 L138 182 Q130 186 126 180Z', sk, { lw: 2 }));             // hand on the rim
  return svgWrap(P);
}

// ---------- shared body for the other Lifeforms (same frame: feet on y≈287, facing right) ----------
const jag = (cx, cy, r1, r2, n, rot = 0) => { let d = ''; for (let i = 0; i < n * 2; i++) { const a = rot + Math.PI * i / n, r = i % 2 ? r2 : r1; d += (i ? ' L' : 'M') + (cx + Math.cos(a) * r).toFixed(1) + ' ' + (cy + Math.sin(a) * r).toFixed(1); } return d + 'Z'; };
function legs(P, o, back) {
  const sk = back ? shade(o.legSkin || o.skin, .74) : (o.legSkin || o.skin), x = back ? 30 : 0;
  const pants = back ? shade(o.pants, .85) : o.pants;
  if (!o.robe) P.push(part(`M${68 + x} 196 L${96 + x} 196 L${94 + x} 248 L${72 + x} 250Z`, pants));
  if (o.feet === 'boot') {
    P.push(part(`M${74 + x} 244 L${94 + x} 244 L${94 + x} 272 L${75 + x} 272Z`, back ? shade(o.boot, .8) : o.boot));
    P.push(part(`M${72 + x} 270 L${95 + x} 268 Q${112 + x} 272 ${114 + x} 286 L${72 + x} 288Z`, back ? shade(o.boot, .75) : shade(o.boot, .9)));
  } else if (o.feet === 'hoof') {
    P.push(part(`M${76 + x} 246 L${92 + x} 246 L${92 + x} 272 L${77 + x} 272Z`, sk));
    P.push(part(`M${74 + x} 270 L${96 + x} 270 L${100 + x} 287 L${72 + x} 287Z`, back ? '#2a2220' : '#3a302a'));
    P.push(line(`M${86 + x} 276 L${87 + x} 287`, '#6a5a50', 1.6));
  } else {
    P.push(part(`M${76 + x} 246 L${92 + x} 246 L${92 + x} 274 L${77 + x} 274Z`, sk));
    P.push(part(`M${72 + x} 272 L${94 + x} 270 Q${112 + x} 272 ${116 + x} 286 L${72 + x} 288Z`, shade(sk, back ? .62 : .8)));
    P.push(line(`M${100 + x} 287 l3 3 M${108 + x} 286 l3 3 M${114 + x} 285 l3 3`, '#3a2a18', 2.2));
  }
}
function base(o, head, outfit, hold, prop = '', propBack = '') {
  const P = [], sk = o.skin, skD = shade(sk, .74);
  P.push(`<ellipse cx="100" cy="287" rx="48" ry="9" fill="rgba(30,20,8,.32)"/>`);
  P.push(propBack);
  P.push(part('M66 120 Q54 146 56 176 L70 178 Q70 150 80 126Z', shade(o.sleeve, .85)));
  P.push(part('M56 172 Q54 190 60 198 Q70 202 72 192 L70 174Z', o.handSkin ? shade(o.handSkin, .74) : skD));
  legs(P, o, true); legs(P, o, false);
  P.push(part(o.robe ? 'M64 116 Q54 190 58 262 L130 262 Q136 180 126 120 Q98 106 64 116Z' : 'M66 118 Q60 160 66 202 L122 202 Q134 166 126 120 Q98 106 66 118Z', o.shirt));
  P.push(outfit);
  P.push(part('M92 96 L118 92 L118 120 L94 122Z', o.neck || sk));
  P.push(head);
  P.push(prop);
  // front arm: sleeve to the elbow, forearm, hand at about (138,172)
  P.push(part('M108 120 Q122 132 124 152 L110 156 Q100 140 98 126Z', o.sleeve));
  P.push(part('M112 150 L124 148 Q132 162 142 168 L134 180 Q120 170 112 150Z', o.forearm || o.handSkin || sk));
  P.push(hold);
  const s = o.scale || 1;
  return svgWrap([`<g transform="translate(100 287) scale(${s}) translate(-100 -287)">${P.join('')}</g>`]);
}

// Sapien: largest; hair all over in abluza, anildigo and verado; workers and farmers.
function sapien() {
  uid = 0; pre = 'sa';
  const fur = '#5868a8', furD = '#3c4682', face = '#8e9bd2', vio = '#7a5aa8';
  const o = { skin: fur, legSkin: fur, sleeve: '#c0643a', shirt: '#c0643a', pants: '#6a5236', feet: 'boot', boot: '#5a3a1e', scale: 1.08 };
  const outfit = part('M80 126 L118 124 Q128 166 124 204 L74 204 Q72 166 80 126Z', '#6a7fa0') // overalls bib (faded abluza)
    + line('M84 128 Q90 112 98 108 M114 124 Q114 112 110 104', '#4a5a78', 3) + dot(86, 132, 2.4, '#d8b04a') + dot(113, 130, 2.4, '#d8b04a')
    + part('M92 150 L112 150 L112 166 L92 166Z', '#5a6e8e', { lw: 1.6 });
  const head = part(jag(112, 74, 34, 27, 14, .2), furD, { flat: true })
    + part(jag(113, 74, 29, 23, 13, .5), fur)
    + line('M96 64 q3 8 0 14 M104 92 q4 6 2 12 M92 82 q2 6 0 10', vio, 2, .8)
    + part('M118 64 Q140 62 146 76 Q146 92 128 94 Q116 92 118 64Z', face)
    + `<ellipse cx="144" cy="74" rx="5" ry="4" fill="#2a1b30"/>` + line('M128 86 q6 3 12 0', OL, 1.8)
    + eye(128, 68, '#2a1b30') + line('M120 60 q8 -4 16 0', furD, 3.4)
    + part('M70 54 Q112 42 156 54 Q150 62 112 60 Q76 62 70 54Z', '#e2c46a', { lw: 2 })      // straw hat brim
    + part('M90 52 Q92 30 112 28 Q132 30 134 52 Q112 56 90 52Z', '#e8cf7a') + line('M91 46 Q112 51 133 46', '#b5462a', 3.5);
  const hold = part('M132 166 Q140 160 146 168 L142 180 Q134 182 132 174Z', fur, { lw: 2 });
  const propBack = part('M146 44 L152 46 L136 286 L130 284Z', '#8a6a3a', { lw: 2 }) + part('M140 38 L166 42 L164 52 L142 50Z', '#9aa0a8', { lw: 2 }); // hoe
  return base(o, head, outfit, hold, '', propBack);
}

// Lizerus: strong and proud, thick scales in many colors; warriors, spiritual leaders, shopkeepers.
function lizerus() {
  uid = 0; pre = 'lz';
  const sk = '#3f8f96', skD = shade(sk, .72), belly = '#d8c890', crest = '#e07a34';
  const o = { skin: sk, sleeve: '#efe2c4', shirt: '#efe2c4', pants: '#4a4a5a', feet: 'claw', neck: belly };
  const outfit = part('M78 124 L96 122 L94 204 L72 204 Q70 160 78 124Z', '#8a2f2a') + part('M108 122 L124 120 Q132 164 124 204 L106 204Z', '#8a2f2a')
    + line('M66 196 L124 196', '#3a2414', 5) + part('M100 190 L112 190 L114 206 L100 206Z', '#d8b04a', { lw: 1.6 })
    + part('M80 198 Q76 214 86 218 Q96 216 94 200Z', '#6a4426', { lw: 1.8 }) + dot(87, 208, 1.8, '#e8c868');            // coin pouch
  const head = part('M96 52 L76 30 L96 44 L88 22 L106 42 L110 24 L118 46Z', crest, { lw: 2 })
    + part('M88 92 Q82 54 108 48 Q126 46 134 58 L162 66 Q168 74 160 81 L132 88 Q112 98 96 98Z', sk, { dx: 6, dy: 5 })
    + line('M134 82 L160 76', OL, 2) + dot(160, 69, 1.6, OL)
    + [[100, 70], [106, 80], [98, 84], [112, 88], [94, 76]].map(([x, y]) => dot(x, y, 2.2, skD)).join('')
    + `<ellipse cx="120" cy="64" rx="7" ry="6" fill="#f2d23a" stroke="${OL}" stroke-width="2"/><rect x="119.2" y="59" width="2" height="10" rx="1" fill="${OL}"/>`
    + line('M112 56 Q121 52 130 57', OL, 2.6) + `<ellipse cx="112" cy="54" rx="9" ry="3" fill="#fff" opacity=".22"/>`;
  const prop = part('M126 156 L158 150 L162 176 L130 182Z', '#7a2a26', { lw: 2 }) + line('M131 160 L158 155', '#e8d8a8', 1.6) + line('M146 152 L149 179', '#d8b04a', 2);  // ledger
  const hold = part('M128 166 Q138 160 144 168 L140 180 Q132 182 128 174Z', sk, { lw: 2 });
  return base(o, head, outfit, hold, prop);
}

// Melkin: smallest, compact; smooth yemillow, brozn or bleck skin with matching hair on head and face; crafters, artists, first musicians.
function melkin() {
  uid = 0; pre = 'mk';
  const sk = '#d6a650', hair = '#7a4a26';
  const o = { skin: sk, sleeve: '#4f7a8a', shirt: '#4f7a8a', pants: '#6a4a2c', feet: 'boot', boot: '#4a2e18', scale: .62 };
  const outfit = part('M82 132 L118 128 Q128 166 122 206 L78 206 Q74 168 82 132Z', '#8a5a32')   // leather crafting apron
    + line('M90 160 L90 176 M98 158 L98 178 M106 160 L106 174', '#cfd6dc', 2.6) + line('M88 156 L110 154', '#5a3a1e', 3);
  const head = part('M98 66 L66 46 L94 84Z', sk, { lw: 2 })
    + part('M84 90 Q78 46 114 42 Q150 42 152 74 Q150 102 116 104 Q90 104 84 90Z', sk, { dx: 6, dy: 5 })
    + part('M82 78 Q76 36 116 34 Q146 34 154 60 Q132 50 112 58 Q96 64 92 84Z', hair)
    + part('M106 86 Q114 120 140 110 Q154 100 152 78 Q138 94 120 88Z', hair)                        // beard
    + line('M126 96 q6 2 11 -1', '#4a2a14', 1.8) + dot(150, 80, 2.4, shade(sk, .7))
    + eye(130, 72, '#3a2414') + line('M122 63 q8 -4 16 0', hair, 3.6) + dot(118, 84, 4, '#e88a6a', .35);
  const prop = part('M142 150 L176 112 L182 118 L148 156Z', '#7a4a26', { lw: 2 })                    // lute neck
    + part('M120 168 Q120 148 140 148 Q160 150 160 168 Q158 186 140 188 Q122 188 120 168Z', '#c08a44') + dot(140, 168, 5, '#3a2414')
    + line('M146 160 L178 116 M144 158 L176 114', '#efe6cc', .8);
  const hold = part('M130 164 Q140 158 146 166 L142 178 Q134 180 130 172Z', sk, { lw: 2 });
  return base(o, head, outfit, hold, prop);
}

// Dimoneesh: curved horns swept back, hooves; skin from wheck to verado and bleck; scholars and teachers.
function dimoneesh() {
  uid = 0; pre = 'dm';
  const sk = '#8a72b4', horn = '#e6dcc4';
  const o = { skin: sk, sleeve: '#2f4a6e', shirt: '#2f4a6e', pants: '#2f4a6e', feet: 'hoof', robe: true, scale: .92 };
  const outfit = line('M96 116 L94 262', '#d8b04a', 3) + line('M60 254 L130 254', '#d8b04a', 3) + part('M86 116 Q100 128 118 114 L116 124 Q100 136 88 126Z', '#d8b04a', { lw: 1.8 });
  const head = part('M100 52 Q84 20 56 26 Q42 30 46 44 Q58 34 74 38 Q88 44 92 60Z', horn, { lw: 2 })    // back-swept horn
    + line('M60 30 l3 8 M70 32 l2 8 M80 38 l0 8', shade(horn, .7), 1.4)
    + part('M96 70 L72 80 Q78 90 98 84Z', sk, { lw: 2 })                                                      // goat ear
    + part('M86 88 Q80 50 112 46 Q142 46 150 70 Q152 86 140 92 Q124 100 104 100 Q90 100 86 88Z', sk, { dx: 6, dy: 5 })
    + part('M116 50 Q110 28 88 26 Q100 34 104 54Z', shade(horn, .92), { lw: 2 })                            // near horn
    + part('M136 92 Q140 106 134 112 Q128 104 130 94Z', shade(sk, .6), { lw: 1.6 })                          // goatee
    + line('M132 88 q8 1 14 -3', OL, 1.8) + dot(149, 74, 1.6, OL)
    + eye(128, 68, '#2a3a6a') + `<circle cx="129" cy="68" r="10" fill="none" stroke="#c9a03c" stroke-width="2"/>` + line('M119 66 L104 62', '#c9a03c', 1.6);
  const prop = part('M118 150 L152 146 L154 180 L120 184Z', '#9a3a2e', { lw: 2 }) + line('M124 152 L124 182', '#e8d8a8', 2) + line('M130 160 L146 158', '#d8b04a', 1.6);   // book
  const hold = part('M130 164 Q140 158 146 166 L142 178 Q134 180 130 172Z', sk, { lw: 2 });
  return base(o, head, outfit, hold, prop);
}

const folk = { leyf, sapien, lizerus, melkin, dimoneesh };
fs.mkdirSync('art-src/folk', { recursive: true });
const svgs = {};
for (const [k, f] of Object.entries(folk)) { svgs[k] = f(); fs.writeFileSync(`art-src/folk/${k}.svg`, svgs[k]); }

const title = k => k[0].toUpperCase() + k.slice(1);
const lab = `<!doctype html><html><head><meta charset="utf-8"><title>Talus Townsfolk</title><meta name="viewport" content="width=device-width,initial-scale=1">
<style>body{margin:0;background:#2b2418;color:#f1e6cc;font:15px Georgia,serif;padding:16px}h1{font-size:1.4rem;margin:.2em 0}.sub{color:#cbb98f;margin:0 0 14px}
.row{display:flex;gap:12px;flex-wrap:wrap;align-items:flex-end;margin-bottom:12px}.card{background:radial-gradient(ellipse at 50% 85%,#b3b166 0,#8f9450 55%,#55602e 100%);border-radius:10px;padding:8px;text-align:center}
.card .n{color:#2b2418;font-weight:bold;font-size:.9rem}.big svg{height:270px;width:auto;display:block}.small svg{height:84px;width:auto;display:block;margin:auto}</style></head><body>
<h1>Talus Townsfolk</h1><p class="sub">Our own art, drawn in code. Top: full size. Bottom: board size.</p>
<div class="row">${Object.entries(svgs).map(([k, s]) => `<div class="card big">${s}<div class="n">${title(k)}</div></div>`).join('')}</div>
<div class="row">${Object.entries(svgs).map(([k, s]) => `<div class="card small">${s}<div class="n">${title(k)}</div></div>`).join('')}</div>
</body></html>`;
fs.writeFileSync('docs/art-lab/townsfolk.html', lab);
console.log('wrote', Object.keys(svgs).join(', '));
