// Scenery options for Farluck Farm (N8, Dec 2): the yard and Cecil's kitchen drawn with more detail,
// in two looks: "storybook" (the current outlined style, much more detail) and "lamplit" (the same drawing
// with soft light, shadow and a painted grain). Writes an HTML page; bake it with --png <dir> (headless Edge).
//   node tools/farluck_scenery_options.mjs <out.html> [--png <dir>]
import fs from 'node:fs';
import path from 'node:path';
import os from 'node:os';
import { execFileSync } from 'node:child_process';

const OL = '#1d140c';
let seed = 7;
const rnd = () => (seed = (seed * 16807) % 2147483647) / 2147483647;
const R = (a, b) => a + rnd() * (b - a);
const shade = (c, f) => { const n = parseInt(c.slice(1), 16); const k = v => Math.max(0, Math.min(255, Math.round(v * f))); return '#' + ((1 << 24) | (k(n >> 16) << 16) | (k(n >> 8 & 255) << 8) | k(n & 255)).toString(16).slice(1); };
const sw = (w = 2) => `stroke="${OL}" stroke-width="${w}" stroke-linejoin="round"`;

// ---------- Cecil ----------
// standing (the current drawing, facing left)
function cecilStand(x, y) {
  const s = `stroke="${OL}" stroke-width="1.6" stroke-linejoin="round"`;
  return `<g transform="translate(${x} ${y}) scale(-1 1)"><ellipse cx="0" cy="0" rx="24" ry="6.5" fill="rgba(0,0,0,.3)"/>
  <path d="M26 -10 L34 -112" stroke="${OL}" stroke-width="5"/><path d="M26 -10 L34 -112" stroke="#8a6a3a" stroke-width="3"/><path d="M24 -112 h20 l-2 10 h-16z" fill="#8a8a92" ${s}/>
  <path d="M-9 -36 h8 v28 h-8z M2 -36 h8 v28 h-8z" fill="#3e5a7a" ${s}/><path d="M-11 -10 h10 q4 0 4 6 v4 h-14z M1 -10 h10 q4 0 4 6 v4 h-14z" fill="#4a2e18" ${s}/>
  <path d="M-15 -78 Q-18 -56 -15 -34 L15 -34 Q18 -56 15 -78 Q0 -84 -15 -78Z" fill="#b84a3a" ${s}/>
  <path d="M-15 -66 h30 M-15 -54 h30 M-6 -80 v46 M6 -80 v46" stroke="#7a2a20" stroke-width="1.6" opacity=".7"/>
  <path d="M-12 -62 h24 v26 h-24z" fill="#4f6f8f" ${s}/><path d="M-10 -62 L-12 -80 M10 -62 L12 -80" stroke="#4f6f8f" stroke-width="4"/><rect x="-5" y="-56" width="10" height="7" fill="#3e5a7a" ${s}/><circle cx="-8" cy="-60" r="1.6" fill="#d8b04a"/><circle cx="8" cy="-60" r="1.6" fill="#d8b04a"/>
  <path d="M12 -74 Q22 -60 26 -50" stroke="${OL}" stroke-width="9" stroke-linecap="round" fill="none"/><path d="M12 -74 Q22 -60 26 -50" stroke="#b84a3a" stroke-width="6.5" stroke-linecap="round" fill="none"/><circle cx="27" cy="-48" r="4" fill="#86a352" ${s}/>
  ${cecilHead(s)}</g>`;
}
function cecilHead(s) {
  return `<path d="M-12 -82 Q-14 -104 2 -106 Q14 -106 18 -98 L30 -94 Q33 -88 27 -85 L6 -80 Q-8 -78 -12 -82Z" fill="#86a352" ${s}/>
  <circle cx="-4" cy="-88" r="1.5" fill="#6a8440"/><circle cx="1" cy="-84" r="1.2" fill="#6a8440"/><circle cx="-7" cy="-95" r="1.3" fill="#6a8440"/>
  <path d="M15 -88 L28 -89" stroke="${OL}" stroke-width="1.2"/><circle cx="28" cy="-92" r="1" fill="${OL}"/>
  <circle cx="9" cy="-96" r="1.9" fill="#1b140c"/><path d="M5 -100 q4 -2 8 0" stroke="#6a8440" stroke-width="1.6" fill="none"/>
  <path d="M10 -86 q5 3 10 1" stroke="${OL}" stroke-width="1.2" fill="none"/>
  <ellipse cx="2" cy="-102" rx="26" ry="6" fill="#d8b65a" ${s}/><path d="M-11 -102 Q-10 -120 2 -120 Q14 -120 15 -102Z" fill="#e2c46a" ${s}/><path d="M-11 -106 h26" stroke="#8a3a2a" stroke-width="3"/>
  <path d="M-20 -101 l4 2 M-10 -98 l2 3 M14 -98 l-1 3 M24 -101 l-4 2" stroke="#a8863a" stroke-width="1.2"/>`;
}
// sitting in his rocking chair, bandaged foot up on a stool (faces left, toward the room)
function cecilChair(x, y) {
  const s = `stroke="${OL}" stroke-width="1.6" stroke-linejoin="round"`;
  const chair = `<g>
    <ellipse cx="-4" cy="2" rx="62" ry="9" fill="rgba(0,0,0,.32)"/>
    <path d="M-52 0 Q-6 14 44 -2" fill="none" stroke="${OL}" stroke-width="7" stroke-linecap="round"/><path d="M-52 0 Q-6 14 44 -2" fill="none" stroke="#7a4a26" stroke-width="4.5" stroke-linecap="round"/>
    <path d="M30 -2 L36 -142 M-30 4 L-26 -48" stroke="${OL}" stroke-width="8" stroke-linecap="round"/><path d="M30 -2 L36 -142 M-30 4 L-26 -48" stroke="#8a5a30" stroke-width="5" stroke-linecap="round"/>
    <path d="M14 -4 L18 -60 M-12 4 L-10 -48" stroke="${OL}" stroke-width="7" stroke-linecap="round"/><path d="M14 -4 L18 -60 M-12 4 L-10 -48" stroke="#8a5a30" stroke-width="4" stroke-linecap="round"/>
    <path d="M36 -142 Q20 -150 6 -140" fill="none" stroke="${OL}" stroke-width="8" stroke-linecap="round"/><path d="M36 -142 Q20 -150 6 -140" fill="none" stroke="#9a6a3a" stroke-width="5" stroke-linecap="round"/>
    ${[0, 1, 2].map(i => `<path d="M${8 + i * 9} -138 L${12 + i * 7} -62" stroke="${OL}" stroke-width="5"/><path d="M${8 + i * 9} -138 L${12 + i * 7} -62" stroke="#8a5a30" stroke-width="3"/>`).join('')}
    <path d="M-34 -50 L34 -56 L36 -46 L-32 -40Z" fill="#9a6a3a" ${s}/>
    <path d="M-30 -50 L-28 -78 M-30 -78 h18" stroke="${OL}" stroke-width="6" stroke-linecap="round"/><path d="M-30 -50 L-28 -78 M-30 -78 h18" stroke="#8a5a30" stroke-width="3.5" stroke-linecap="round"/>
    <path d="M-30 -60 Q-4 -66 30 -64 L30 -54 Q-4 -56 -30 -50Z" fill="#c98a4a" ${s} opacity=".95"/>
  </g>`;
  const stool = `<g transform="translate(-70 0)"><ellipse cx="0" cy="2" rx="22" ry="5" fill="rgba(0,0,0,.28)"/>
    <path d="M-14 0 L-10 -26 M14 0 L10 -26 M0 2 L0 -26" stroke="${OL}" stroke-width="6" stroke-linecap="round"/><path d="M-14 0 L-10 -26 M14 0 L10 -26 M0 2 L0 -26" stroke="#7a4a26" stroke-width="3.5" stroke-linecap="round"/>
    <ellipse cx="0" cy="-28" rx="20" ry="6" fill="#9a6a3a" ${s}/><path d="M-12 -46 q12 -8 24 0 l2 14 q-14 6 -28 0z" fill="#a85a3a" ${s}/></g>`;
  const body = `<g>
    <path d="M14 -60 Q-6 -64 -26 -60 L-54 -64 L-56 -52 L-28 -46 Q-4 -42 16 -46Z" fill="#3e5a7a" ${s}/>
    <path d="M-50 -66 Q-58 -66 -64 -60 L-66 -54 Q-70 -52 -84 -54 Q-88 -60 -84 -64 Q-70 -70 -50 -66Z" fill="#4a2e18" ${s}/>
    <path d="M-58 -68 Q-50 -70 -46 -60 Q-50 -50 -58 -50 Q-64 -58 -58 -68Z" fill="#f1e8d4" ${s}/><path d="M-57 -66 l6 10 M-54 -68 l4 12 M-60 -58 l8 -4" stroke="#c9bca0" stroke-width="1.2"/>
    <path d="M10 -56 Q12 -40 4 -18 L-6 -18 Q0 -38 -4 -54Z" fill="#3e5a7a" ${s}/><path d="M-8 -20 h12 q6 0 6 6 v4 h-20z" fill="#4a2e18" ${s}/>
    <path d="M24 -120 Q30 -92 22 -58 L-8 -56 Q-14 -90 -6 -120 Q8 -126 24 -120Z" fill="#b84a3a" ${s}/>
    <path d="M24 -106 h-30 M24 -92 h-32 M24 -78 h-32 M14 -122 v64 M2 -122 v64" stroke="#7a2a20" stroke-width="1.6" opacity=".7"/>
    <path d="M18 -98 h-24 v40 h24z" fill="#4f6f8f" ${s}/><path d="M16 -98 L20 -120 M-4 -98 L-6 -120" stroke="#4f6f8f" stroke-width="4"/><rect x="0" y="-90" width="10" height="7" fill="#3e5a7a" ${s}/><circle cx="-2" cy="-96" r="1.6" fill="#d8b04a"/><circle cx="14" cy="-96" r="1.6" fill="#d8b04a"/>
    <path d="M-4 -114 Q-18 -96 -30 -80" stroke="${OL}" stroke-width="9" stroke-linecap="round" fill="none"/><path d="M-4 -114 Q-18 -96 -30 -80" stroke="#b84a3a" stroke-width="6.5" stroke-linecap="round" fill="none"/><circle cx="-31" cy="-78" r="4.5" fill="#86a352" ${s}/>
    <path d="M-42 -96 h16 l-2 20 h-12z" fill="#e8dcc0" ${s}/><path d="M-27 -92 q8 2 4 10 l-3 -1" fill="none" stroke="${OL}" stroke-width="2"/><path d="M-36 -100 q4 -8 0 -14 M-30 -100 q4 -8 0 -14" stroke="#efe0b8" stroke-width="2" fill="none" opacity=".8"/>
    <g transform="translate(12 -36) scale(-1 1)">${cecilHead(s)}</g>
  </g>`;
  return `<g transform="translate(${x} ${y})">${stool}${chair}${body}</g>`;
}

// ---------- the kitchen ----------
function kitchen() {
  seed = 11;
  const planks = [...Array(14)].map((_, k) => { const x = k * 70 - 10, c = shade('#8a6a46', R(.86, 1.08));
    return `<rect x="${x}" y="0" width="70" height="300" fill="${c}"/><path d="M${x} 0 V300" stroke="#4a321e" stroke-width="2.5" opacity=".55"/>
      ${[...Array(3)].map(() => { const gx = x + R(10, 60); return `<path d="M${gx} ${R(0, 60)} q${R(-6, 6)} ${R(60, 120)} ${R(-4, 4)} ${R(140, 240)}" stroke="#5a3e26" stroke-width="1.2" fill="none" opacity=".35"/>`; }).join('')}
      ${rnd() < .5 ? `<ellipse cx="${x + R(18, 52)}" cy="${R(40, 260)}" rx="4" ry="7" fill="#5a3e26" opacity=".45"/>` : ''}`; }).join('');
  const wainscot = `<rect x="0" y="300" width="960" height="100" fill="#6a4a2c"/>${[0, 1, 2].map(k => `<path d="M0 ${312 + k * 30} H960" stroke="#3e2814" stroke-width="2" opacity=".5"/>`).join('')}
    <rect x="0" y="292" width="960" height="12" fill="#9a6e40" ${sw(2)}/>`;
  const beam = `<rect x="0" y="0" width="960" height="34" fill="#4a3018" ${sw(3)}/><path d="M0 12 H960 M0 24 H960" stroke="#2e1c0c" stroke-width="1.5" opacity=".5"/>
    ${[[150, 'herb'], [210, 'herb'], [270, 'garlic'], [600, 'pot'], [650, 'pan'], [880, 'herb']].map(([x, k]) => {
      if (k === 'herb') return `<path d="M${x} 34 V64" stroke="#6a5030" stroke-width="2"/><path d="M${x} 62 q-14 22 -8 46 M${x} 62 q0 26 0 50 M${x} 62 q14 22 8 46" stroke="#5f7f3a" stroke-width="7" stroke-linecap="round" fill="none"/><path d="M${x} 62 q-8 22 -4 44 M${x} 62 q8 22 4 44" stroke="#8fae5a" stroke-width="3" stroke-linecap="round" fill="none"/><rect x="${x - 6}" y="58" width="12" height="7" fill="#b8844a" ${sw(1.2)}/>`;
      if (k === 'garlic') return `<path d="M${x} 34 V58" stroke="#6a5030" stroke-width="2"/>${[0, 1, 2, 3].map(i => `<ellipse cx="${x + (i % 2 ? 8 : -8)}" cy="${66 + i * 14}" rx="9" ry="8" fill="#f0e6d0" ${sw(1.4)}/>`).join('')}`;
      if (k === 'pot') return `<path d="M${x} 34 V60" stroke="#3a2a1a" stroke-width="2"/><path d="M${x - 22} 62 h44 l-4 30 q-18 8 -36 0z" fill="#c07a3a" ${sw(2)}/><path d="M${x - 16} 66 v22" stroke="#f0b070" stroke-width="3" opacity=".6"/>`;
      return `<path d="M${x} 34 V54" stroke="#3a2a1a" stroke-width="2"/><circle cx="${x}" cy="80" r="24" fill="#3a3a44" ${sw(2)}/><circle cx="${x}" cy="80" r="17" fill="#2a2a32"/><path d="M${x} 56 v-4" stroke="${OL}" stroke-width="5"/>`;
    }).join('')}`;
  const door = `<rect x="14" y="240" width="82" height="176" fill="#2e1e10"/><rect x="20" y="246" width="70" height="170" fill="#4a3018" ${sw(3)}/>
    ${[0, 1, 2].map(k => `<path d="M${20 + k * 23 + 23} 246 V416" stroke="#2e1c0c" stroke-width="1.6" opacity=".7"/>`).join('')}
    <path d="M20 276 h52 M20 380 h52" stroke="#2a2a30" stroke-width="7"/><circle cx="26" cy="276" r="2.5" fill="#8a8a92"/><circle cx="26" cy="380" r="2.5" fill="#8a8a92"/>
    <path d="M78 330 h8 v8 h-8z" fill="#2a2a30"/><circle cx="82" cy="334" r="3" fill="#c99a3c"/>
    <path d="M108 250 v14" stroke="#3a2614" stroke-width="5" stroke-linecap="round"/><path d="M108 262 q-10 30 -4 70 l10 0 q4 -40 -2 -70z" fill="#4f7aa0" ${sw(1.6)}/><path d="M104 300 h12 M104 312 h12" stroke="#e8d8a8" stroke-width="2"/>`;
  const win = `<rect x="404" y="96" width="162" height="140" fill="#3a2614"/>
    <rect x="420" y="110" width="130" height="110" fill="url(#kSky)"/>
    <path d="M420 190 Q460 168 500 182 T550 176 V220 H420Z" fill="#a8b870"/><path d="M420 204 Q470 192 550 200 V220 H420Z" fill="#8a9a52"/>
    ${[432, 448, 464, 480, 496, 512, 528, 544].map(x => `<path d="M${x} 214 v-12" stroke="#7a5a30" stroke-width="2"/>`).join('')}<path d="M420 206 H550" stroke="#7a5a30" stroke-width="2"/>
    <circle cx="520" cy="138" r="12" fill="#fff4c8" opacity=".8"/>
    <path d="M485 110 V220 M420 165 H550" stroke="#4a2e16" stroke-width="5"/><rect x="420" y="110" width="130" height="110" fill="none" ${sw(4)}/>
    <path d="M400 96 h170 v10 h-170z" fill="#6a4426" ${sw(2)}/>
    <path d="M404 104 q24 50 6 132 l-14 -4 q-2 -70 -6 -128z" fill="#d8584a" ${sw(1.6)}/><path d="M566 104 q-24 50 -6 132 l14 -4 q2 -70 6 -128z" fill="#d8584a" ${sw(1.6)}/>
    ${[0, 1, 2, 3, 4, 5].map(i => `<path d="M${398 + i * 2} ${116 + i * 20} h10 M${562 - i * 2} ${116 + i * 20} h10" stroke="#f6e6c8" stroke-width="3" opacity=".7"/>`).join('')}
    <rect x="396" y="236" width="178" height="12" fill="#8a5a30" ${sw(2)}/><path d="M462 236 q-4 -22 10 -28 q14 6 10 28z" fill="#5f8f3a" ${sw(1.4)}/><path d="M458 236 h28 l-4 -10 h-20z" fill="#b8643a" ${sw(1.4)}/>`;
  // grandmother's shelf, low now (within reach), with a little portrait above it
  const jars = [['#c96b3a', 'beans'], ['#8fc274', 'sage'], ['#e8c260', 'corn'], ['#9a5ad0', 'plum'], ['#d8d0b8', 'salt']];
  const shelf = `<rect x="178" y="190" width="54" height="64" rx="4" fill="#7a4a26" ${sw(2.5)}/><rect x="186" y="198" width="38" height="48" rx="3" fill="#e8d8b8"/>
    <circle cx="205" cy="216" r="9" fill="#86a352" ${sw(1.2)}/><path d="M192 246 q13 -26 26 0" fill="#a85a8a" ${sw(1.2)}/><path d="M194 211 q11 -10 22 0" fill="#c9c0a8" ${sw(1)}/>
    <path d="M118 282 h168 l-6 12 h-156z" fill="#7a5030" ${sw(2.5)}/><path d="M128 294 l8 18 M276 294 l-8 18" stroke="${OL}" stroke-width="5"/><path d="M128 294 l8 18 M276 294 l-8 18" stroke="#7a5030" stroke-width="3"/>
    ${jars.map(([c, l], i) => { const x = 128 + i * 31, h = 34 + (i % 2) * 8; return `<rect x="${x}" y="${282 - h}" width="24" height="${h}" rx="5" fill="${c}" ${sw(1.6)}/><rect x="${x + 3}" y="${282 - h - 6}" width="18" height="7" rx="2" fill="#8a6a46" ${sw(1.2)}/><rect x="${x + 3}" y="${282 - h + 12}" width="18" height="11" fill="#f2e8d0" ${sw(.8)}/><path d="M${x + 6} ${282 - h + 16} h12 M${x + 6} ${282 - h + 19} h8" stroke="#6a4a2a" stroke-width="1"/><path d="M${x + 5} ${282 - h + 4} v${h - 10}" stroke="#fff" stroke-width="2" opacity=".35"/>`; }).join('')}`;
  const table = `<ellipse cx="395" cy="432" rx="120" ry="12" fill="rgba(0,0,0,.25)"/>
    <path d="M310 386 l-6 46 M480 386 l6 46 M330 386 l-2 40 M460 386 l2 40" stroke="${OL}" stroke-width="12" stroke-linecap="round"/><path d="M310 386 l-6 46 M480 386 l6 46 M330 386 l-2 40 M460 386 l2 40" stroke="#5a3a1e" stroke-width="8" stroke-linecap="round"/>
    <path d="M294 366 h202 l4 18 h-210z" fill="#9a6a38" ${sw(2.5)}/><path d="M296 372 h200" stroke="#c08a50" stroke-width="2" opacity=".7"/><path d="M360 366 l-2 18 M430 366 l2 18" stroke="#5a3a1e" stroke-width="1.4"/>
    <path d="M318 366 q4 -18 20 -20 h18 q16 2 20 20z" fill="#9a9488" ${sw(1.8)}/><path d="M326 358 q20 6 42 0" stroke="#6a6458" stroke-width="1.6" fill="none"/><path d="M356 344 l14 -28" stroke="${OL}" stroke-width="8" stroke-linecap="round"/><path d="M356 344 l14 -28" stroke="#b8b0a0" stroke-width="5" stroke-linecap="round"/>
    <rect x="398" y="358" width="54" height="9" rx="2" fill="#c09060" ${sw(1.6)}/><path d="M408 356 q8 -10 16 0 M424 356 q6 -8 12 0" stroke="#5f8f3a" stroke-width="4" stroke-linecap="round" fill="none"/>
    <path d="M466 366 v-20 h12 v20z" fill="#e8dcc0" ${sw(1.4)}/><path d="M472 346 q-4 -8 0 -14 q4 6 0 14z" fill="#ffcf6a"/><circle cx="472" cy="338" r="14" fill="#ffcf6a" opacity=".18"/>`;
  const stove = `<circle cx="690" cy="330" r="150" fill="url(#kFire)"/>
    <rect x="740" y="34" width="24" height="230" fill="#33333c" ${sw(2.5)}/>${[90, 160, 230].map(y => `<rect x="736" y="${y}" width="32" height="8" fill="#4a4a54" ${sw(1.6)}/>`).join('')}
    <path d="M618 410 l-6 20 M762 410 l6 20" stroke="${OL}" stroke-width="10" stroke-linecap="round"/>
    <rect x="606" y="262" width="168" height="150" rx="8" fill="#3a3a44" ${sw(3)}/><rect x="600" y="252" width="180" height="16" rx="4" fill="#4a4a56" ${sw(2.5)}/>
    <rect x="618" y="282" width="68" height="56" rx="4" fill="#2a2a32" ${sw(2)}/><path d="M630 300 h44 M630 312 h44 M630 324 h44" stroke="#ff9a3a" stroke-width="4" opacity=".85"/><path d="M630 300 h44 M630 312 h44 M630 324 h44" stroke="#1a1418" stroke-width="2" stroke-dasharray="4 3"/>
    <rect x="696" y="282" width="66" height="104" rx="4" fill="#30303a" ${sw(2)}/><rect x="742" y="322" width="12" height="26" rx="3" fill="#c99a3c" ${sw(1.4)}/>
    <rect x="618" y="348" width="68" height="40" rx="4" fill="#1a1410" ${sw(2)}/><path d="M630 386 q12 -26 22 -2 q10 -30 22 2z" fill="#f0a040"/><path d="M640 386 q8 -14 14 0 q6 -16 12 0z" fill="#ffe08a"/>
    <path d="M610 270 h160" stroke="#6a6a78" stroke-width="2" opacity=".7"/>
    <path d="M630 252 h70 l-6 -30 h-58z" fill="#5a5a66" ${sw(2)}/><path d="M628 222 h74" stroke="${OL}" stroke-width="5" stroke-linecap="round"/><path d="M640 230 v18" stroke="#8a8a98" stroke-width="3" opacity=".6"/>
    <path d="M712 252 q0 -26 22 -26 q22 0 22 26z" fill="#c07a3a" ${sw(2)}/><path d="M756 238 q14 -4 18 -14" stroke="${OL}" stroke-width="5" fill="none" stroke-linecap="round"/><path d="M722 226 q12 -16 24 0" stroke="${OL}" stroke-width="3.5" fill="none"/>
    <path d="M675 218 q6 -14 0 -26 q-6 -12 0 -24 M700 218 q6 -14 0 -26 q-6 -12 0 -24" stroke="#efe0b8" stroke-width="3" fill="none" opacity=".75" stroke-linecap="round"/>
    <g transform="translate(560 432)"><path d="M0 0 h40 v-36 h-40z" fill="#7a5030" ${sw(2)}/>${[0, 1, 2].map(i => `<circle cx="${8 + i * 12}" cy="-42" r="7" fill="#a87a4a" ${sw(1.4)}/><circle cx="${8 + i * 12}" cy="-42" r="3" fill="#c8a070"/>`).join('')}</g>`;
  const floor = `<rect y="400" width="960" height="140" fill="#5a3e26"/>
    ${[0, 1, 2, 3, 4].map(k => { const y = 400 + k * 28; return `<path d="M0 ${y} H960" stroke="#3a2614" stroke-width="2" opacity=".55"/>` + [...Array(6)].map(() => { const x = R(0, 960); return `<path d="M${x} ${y} v28" stroke="#3a2614" stroke-width="2" opacity=".45"/>`; }).join('') + `<path d="M0 ${y + 4} H960" stroke="#7a5638" stroke-width="1.5" opacity=".35"/>`; }).join('')}
    <path d="M0 400 H960" stroke="#2e1c0c" stroke-width="5"/>
    <ellipse cx="790" cy="482" rx="150" ry="34" fill="#a8483a" ${sw(2)}/><ellipse cx="790" cy="482" rx="122" ry="26" fill="#d8a050"/><ellipse cx="790" cy="482" rx="94" ry="19" fill="#5a7a9a"/><ellipse cx="790" cy="482" rx="64" ry="12" fill="#d8c8a0"/>
    ${[...Array(18)].map((_, i) => { const a = i / 18 * Math.PI * 2; return `<path d="M${790 + Math.cos(a) * 140} ${482 + Math.sin(a) * 31} l${Math.cos(a) * 8} ${Math.sin(a) * 3}" stroke="#7a2a20" stroke-width="2"/>`; }).join('')}`;
  const defs = `<defs><linearGradient id="kSky" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#8ec4ec"/><stop offset="1" stop-color="#f6e2b0"/></linearGradient>
    <radialGradient id="kFire"><stop offset="0" stop-color="#ffd27a" stop-opacity=".55"/><stop offset="1" stop-color="#ff8a3a" stop-opacity="0"/></radialGradient></defs>`;
  return { back: defs + planks + wainscot + beam + door + win + shelf + floor + table + stove, cecil: cecilChair(850, 486), lights: [[485, 165, 360, '#fff2c8', .35], [690, 340, 260, '#ffb060', .45], [472, 338, 90, '#ffd27a', .4]], window: [420, 110, 130, 110] };
}

// ---------- the yard ----------
function yard() {
  seed = 23;
  const sky = `<rect width="960" height="540" fill="url(#ySky)"/><circle cx="640" cy="250" r="70" fill="#fff0c0" opacity=".55"/><circle cx="640" cy="250" r="40" fill="#fff6d8"/>
    ${[[180, 90, 1], [520, 70, .8], [800, 120, 1.1]].map(([x, y, s]) => `<g transform="translate(${x} ${y}) scale(${s})" opacity=".9"><ellipse cx="0" cy="0" rx="70" ry="18" fill="#fff4e0"/><ellipse cx="-24" cy="-12" rx="34" ry="20" fill="#fff8ec"/><ellipse cx="22" cy="-10" rx="30" ry="18" fill="#fff8ec"/><ellipse cx="0" cy="6" rx="66" ry="8" fill="#f0c8a0" opacity=".6"/></g>`).join('')}`;
  const far = `<path d="M0 270 Q120 220 240 250 T480 240 T720 236 T960 252 V320 H0Z" fill="#b89a78" opacity=".7"/>
    <path d="M0 290 Q160 256 330 280 T680 272 T960 282 V330 H0Z" fill="#a8946a"/>
    ${[...Array(9)].map((_, i) => { const x = 40 + i * 110 + R(-20, 20), y = 282 + R(-6, 6); return `<g opacity=".8"><rect x="${x - 2}" y="${y - 10}" width="4" height="12" fill="#5a4a30"/><circle cx="${x}" cy="${y - 18}" r="${R(10, 15)}" fill="#7a8a4a"/><circle cx="${x - 4}" cy="${y - 22}" r="6" fill="#9aa860"/></g>`; }).join('')}
    ${[0, 1, 2, 3, 4].map(k => `<path d="M0 ${300 + k * 6} Q480 ${292 + k * 6} 960 ${302 + k * 6}" stroke="#9a8658" stroke-width="2" fill="none" opacity=".5"/>`).join('')}`;
  const field = `<path d="M0 312 Q480 296 960 314 V540 H0Z" fill="url(#yGround)"/>`;
  const house = `<g>
    <ellipse cx="210" cy="356" rx="200" ry="16" fill="rgba(0,0,0,.25)"/>
    <rect x="300" y="60" width="44" height="120" fill="#8a7a6a" ${sw(2.5)}/>${[0, 1, 2, 3, 4, 5].map(k => [0, 1].map(j => `<rect x="${300 + (k % 2) * 11 + j * 22}" y="${62 + k * 20}" width="20" height="18" fill="${shade('#9a8a78', R(.85, 1.1))}" stroke="#5a4a3a" stroke-width="1.2"/>`).join('')).join('')}<rect x="294" y="52" width="56" height="12" fill="#6a5a4a" ${sw(2)}/>
    <rect x="60" y="182" width="290" height="160" fill="#a8744a" ${sw(3)}/>
    ${[...Array(9)].map((_, k) => `<path d="M60 ${198 + k * 16} H350" stroke="#7a4e2c" stroke-width="2"/><path d="M60 ${190 + k * 16} H350" stroke="#c08a5a" stroke-width="1.2" opacity=".5"/>`).join('')}
    <rect x="56" y="330" width="298" height="22" fill="#8a8478" ${sw(2.5)}/>${[...Array(12)].map((_, k) => `<path d="M${56 + k * 25 + (k % 2) * 8} 330 v22" stroke="#5a564c" stroke-width="1.4"/>`).join('')}
    <clipPath id="yRoofH"><path d="M30 190 L205 70 L380 190Z"/></clipPath><path d="M30 190 L205 70 L380 190Z" fill="#8a3a2a" ${sw(3)}/><g clip-path="url(#yRoofH)">
    ${[...Array(7)].map((_, k) => { const y = 92 + k * 15, w = (y - 70) / 120 * 175; return `<path d="M${205 - w} ${y} H${205 + w}" stroke="#5a2018" stroke-width="2"/>` + [...Array(Math.floor(w / 14))].map((__, j) => `<path d="M${205 - w + j * 28 + (k % 2) * 14} ${y} v-14" stroke="#5a2018" stroke-width="1.2" opacity=".7"/>`).join(''); }).join('')}
    </g><path d="M30 190 L205 70 L380 190" fill="none" stroke="#5a2018" stroke-width="7" stroke-linecap="round"/>
    <path d="M120 230 h72 l10 16 h-92z" fill="#6a3a22" ${sw(2)}/>
    <rect x="132" y="246" width="48" height="96" fill="#4a2e18" ${sw(2.5)}/><path d="M148 246 v96 M164 246 v96" stroke="#2e1c0c" stroke-width="1.4"/><circle cx="172" cy="296" r="3" fill="#c99a3c"/>
    <path d="M112 246 v96 M200 246 v96" stroke="${OL}" stroke-width="8"/><path d="M112 246 v96 M200 246 v96" stroke="#8a5a30" stroke-width="5"/>
    <path d="M118 342 h76 v8 h-76z M110 350 h92 v8 h-92z" fill="#9a8a70" ${sw(1.8)}/>
    ${[[78, 218], [236, 218]].map(([x, y]) => `<rect x="${x - 6}" y="${y - 6}" width="80" height="72" fill="#5a3a20"/><rect x="${x}" y="${y}" width="68" height="60" fill="url(#yWin)" ${sw(2.5)}/><path d="M${x + 34} ${y} v60 M${x} ${y + 30} h68" stroke="#4a2e16" stroke-width="3"/>
      <path d="M${x} ${y} q14 26 4 60 l-4 0z M${x + 68} ${y} q-14 26 -4 60 l4 0z" fill="#f6e6c8" opacity=".85"/>
      <rect x="${x - 6}" y="${y + 60}" width="80" height="14" fill="#7a4a26" ${sw(2)}/>${[0, 1, 2, 3, 4].map(i => `<circle cx="${x + 2 + i * 16}" cy="${y + 56}" r="6" fill="${['#e85a6a', '#f2c84a', '#d8584a', '#f2a0c0', '#e8d860'][i]}" ${sw(1)}/><path d="M${x + 2 + i * 16} ${y + 62} v-4" stroke="#4a7a2a" stroke-width="3"/>`).join('')}`).join('')}
    <g transform="translate(40 344)"><rect x="0" y="-30" width="50" height="30" fill="#7a5030" ${sw(2)}/>${[0, 1, 2, 3].map(i => `<circle cx="${8 + (i % 2) * 18 + (i > 1 ? 9 : 0)}" cy="${-36 - (i > 1 ? 14 : 0)}" r="8" fill="#a87a4a" ${sw(1.4)}/>`).join('')}</g>
    <path d="M292 150 q-10 -24 6 -42 q-12 -20 4 -38 q-8 -14 2 -26" fill="none" stroke="#f6efe2" stroke-width="9" opacity=".5" stroke-linecap="round"/>
  </g>`;
  const fence = `<g>${[...Array(12)].map((_, i) => { const x = 380 + i * 30; return `<rect x="${x}" y="${300}" width="8" height="${44}" fill="#8a6a40" ${sw(1.6)}/><path d="M${x + 1} 300 l3 -6 l3 6" fill="#8a6a40" ${sw(1.2)}/>`; }).join('')}
    <path d="M380 312 H720 M380 330 H720" stroke="${OL}" stroke-width="7"/><path d="M380 312 H720 M380 330 H720" stroke="#a8804a" stroke-width="4.5"/>
    ${[[420, '#f2c84a'], [470, '#f2c84a'], [690, '#f2c84a']].map(([x, c]) => `<path d="M${x} 340 Q${x - 4} 290 ${x + 2} 250" stroke="#4a7a2a" stroke-width="4" fill="none"/><path d="M${x} 300 q-14 -4 -18 -14 M${x} 290 q14 -4 16 -14" stroke="#5f8f3a" stroke-width="5" stroke-linecap="round" fill="none"/>${[...Array(10)].map((_, j) => { const a = j / 10 * Math.PI * 2; return `<ellipse cx="${x + 2 + Math.cos(a) * 11}" cy="${250 + Math.sin(a) * 11}" rx="7" ry="3.5" transform="rotate(${a * 57.3} ${x + 2 + Math.cos(a) * 11} ${250 + Math.sin(a) * 11})" fill="${c}" stroke="#a87a1a" stroke-width=".8"/>`; }).join('')}<circle cx="${x + 2}" cy="250" r="7" fill="#6a4020" ${sw(1.2)}/>`).join('')}</g>`;
  const shed = `<g>
    <ellipse cx="820" cy="380" rx="140" ry="14" fill="rgba(0,0,0,.25)"/>
    <rect x="700" y="200" width="240" height="176" fill="#7a5a3a" ${sw(3)}/>
    ${[...Array(12)].map((_, k) => `<rect x="${700 + k * 20}" y="200" width="20" height="176" fill="${shade('#7a5a3a', R(.85, 1.12))}" stroke="#3e2a18" stroke-width="1.4"/>${rnd() < .4 ? `<circle cx="${710 + k * 20}" cy="${R(220, 360)}" r="2.5" fill="#3e2a18" opacity=".6"/>` : ''}`).join('')}
    <clipPath id="yRoofS"><path d="M680 206 L820 126 L960 206Z"/></clipPath><path d="M680 206 L820 126 L960 206Z" fill="#5a4a3a" ${sw(3)}/><g clip-path="url(#yRoofS)">${[...Array(5)].map((_, k) => `<path d="M680 ${194 - k * 14} H960" stroke="#3a2e22" stroke-width="2"/>`).join('')}${[...Array(14)].map((_, j) => `<path d="M${690 + j * 20} 126 v80" stroke="#3a2e22" stroke-width="1" opacity=".5"/>`).join('')}</g><path d="M680 206 L820 126 L960 206" fill="none" stroke="${OL}" stroke-width="3"/>
    
    <rect x="776" y="252" width="92" height="124" fill="#4a3220" ${sw(2.5)}/><path d="M776 252 L868 376 M868 252 L776 376" stroke="#6a4a30" stroke-width="7"/><path d="M776 252 L868 376 M868 252 L776 376" stroke="${OL}" stroke-width="1.2" opacity=".6"/>
    <path d="M776 274 h20 M776 354 h20" stroke="#2a2a30" stroke-width="6"/><rect x="852" y="306" width="10" height="16" fill="#2a2a30"/>
    <rect x="720" y="230" width="36" height="30" fill="#2a1e14" ${sw(2)}/><path d="M738 230 v30 M720 245 h36" stroke="#6a4a30" stroke-width="3"/>
    <g transform="translate(886 376)"><path d="M0 0 l-6 -60" stroke="${OL}" stroke-width="5"/><path d="M0 0 l-6 -60" stroke="#8a6a3a" stroke-width="3"/><path d="M-12 -64 h14 l-2 -10 h-10z" fill="#8a8a92" ${sw(1.4)}/></g>
    <g transform="translate(724 376)"><path d="M-14 0 q-4 -30 2 -44 h24 q6 14 2 44z" fill="#d8c08a" ${sw(1.8)}/><path d="M-10 -44 q12 -10 24 0" fill="#c8b07a" ${sw(1.4)}/><path d="M-6 -20 h14" stroke="#8a6a3a" stroke-width="1.6"/></g>
  </g>`;
  const well = `<g transform="translate(500 412)"><ellipse cx="0" cy="6" rx="66" ry="15" fill="rgba(0,0,0,.28)"/>
    <path d="M-48 -110 v100 M48 -110 v100" stroke="${OL}" stroke-width="10"/><path d="M-48 -110 v100 M48 -110 v100" stroke="#7a5030" stroke-width="7"/>
    <path d="M-66 -104 L0 -146 L66 -104Z" fill="#8a3a2a" ${sw(2.5)}/>${[0, 1, 2].map(k => `<path d="M${-56 + k * 12} ${-110 + k * -8} H${56 - k * 12}" stroke="#5a2018" stroke-width="1.6"/>`).join('')}
    <path d="M-48 -84 H48" stroke="${OL}" stroke-width="6"/><path d="M-48 -84 H48" stroke="#9a6a3a" stroke-width="4"/><circle cx="56" cy="-84" r="8" fill="#6a4426" ${sw(1.6)}/><path d="M56 -84 l10 12" stroke="${OL}" stroke-width="3"/>
    <path d="M0 -84 V-48" stroke="#c8b080" stroke-width="2"/><path d="M-10 -48 h20 l-2 18 h-16z" fill="#8a6a40" ${sw(1.6)}/><path d="M-9 -42 h18" stroke="#4a4a50" stroke-width="2"/>
    <path d="M-60 -24 Q0 -38 60 -24 V0 Q0 14 -60 0Z" fill="#9a948a" ${sw(2.5)}/>
    ${[...Array(10)].map((_, i) => `<path d="M${-56 + i * 12 + (i % 2) * 3} ${-26 + Math.abs(i - 4.5) * 1.2} v${24 + (i % 3) * 2}" stroke="#6a665c" stroke-width="1.6"/>`).join('')}
    <path d="M-60 -12 Q0 -24 60 -12" stroke="#6a665c" stroke-width="1.6" fill="none"/><ellipse cx="0" cy="-26" rx="58" ry="10" fill="#2a2420" ${sw(2)}/><path d="M-30 -10 q8 -3 16 0 M14 -8 q10 -3 18 0" stroke="#5f7f3a" stroke-width="3" opacity=".8"/></g>`;
  const path_ = `<path d="M156 360 Q200 420 300 450 T520 470" stroke="#c8a878" stroke-width="44" fill="none" opacity=".55" stroke-linecap="round"/>
    ${[[170, 372], [196, 398], [228, 420], [266, 438], [306, 452], [350, 460], [398, 466], [446, 470]].map(([x, y], i) => `<ellipse cx="${x}" cy="${y}" rx="${16 + (i % 3) * 3}" ry="${7 + (i % 2) * 2}" fill="#b8a888" ${sw(1.6)}/><ellipse cx="${x - 3}" cy="${y - 2}" rx="8" ry="3" fill="#d8c8a8" opacity=".7"/>`).join('')}`;
  const clear = (x, y) => (x > 430 && x < 570 && y < 430) || (x > 680 && y < 390);
  const tufts = [...Array(70)].map(() => { const x = R(0, 960), y = R(360, 535), h = R(8, 18); if (clear(x, y)) return ''; const _c = 0, c = rnd() < .5 ? '#6e7a36' : '#a8935a'; return `<path d="M${x} ${y} l-3 -${h} M${x} ${y} l0 -${h * 1.2} M${x} ${y} l3 -${h}" stroke="${c}" stroke-width="2" stroke-linecap="round"/>`; }).join('')
    + [...Array(16)].map(() => { const x = R(20, 940), y = R(380, 530); return `<circle cx="${x}" cy="${y}" r="3" fill="${rnd() < .5 ? '#f2e8f0' : '#f2c84a'}"/>`; }).join('')
    + [...Array(10)].map(() => { const x = R(20, 940), y = R(390, 530); return `<ellipse cx="${x}" cy="${y}" rx="${R(5, 9)}" ry="${R(3, 5)}" fill="#9a8e7a" stroke="#5a5040" stroke-width="1.2"/>`; }).join('');
  const defs = `<defs><linearGradient id="ySky" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#e8a878"/><stop offset=".55" stop-color="#f8d8a8"/><stop offset="1" stop-color="#fbe8c4"/></linearGradient>
    <linearGradient id="yGround" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#b0a068"/><stop offset=".5" stop-color="#9a8a52"/><stop offset="1" stop-color="#6e6236"/></linearGradient>
    <linearGradient id="yWin" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#fff2b0"/><stop offset="1" stop-color="#f6c860"/></linearGradient></defs>`;
  return { back: defs + sky + far + field + house + fence + shed + path_ + well + tufts, cecil: cecilStand(620, 478), lights: [[640, 250, 520, '#fff0c0', .35], [114, 248, 90, '#ffd27a', .45], [272, 248, 90, '#ffd27a', .45]] };
}

// the lamplit look: the same drawing with soft light pools, shadow, a vignette and a painted grain
function lamplit(s, id, dusk) {
  const L = s.lights.map(([x, y, r, c, o], i) => `<radialGradient id="${id}L${i}" cx="${x}" cy="${y}" r="${r}" gradientUnits="userSpaceOnUse"><stop offset="0" stop-color="${c}" stop-opacity="${o}"/><stop offset="1" stop-color="${c}" stop-opacity="0"/></radialGradient>`).join('');
  const shafts = s.window ? (() => { const [x, y, w, h] = s.window; return `<path d="M${x} ${y} L${x + w} ${y} L${x + w + 220} 540 L${x + 40} 540Z" fill="url(#${id}Shaft)" style="mix-blend-mode:screen"/>`; })() : '';
  return `<defs>${L}
      <radialGradient id="${id}Vig" cx="480" cy="290" r="620" gradientUnits="userSpaceOnUse"><stop offset=".55" stop-color="#1a0e06" stop-opacity="0"/><stop offset="1" stop-color="#1a0e06" stop-opacity=".62"/></radialGradient>
      <linearGradient id="${id}Floor" x1="0" y1="0" x2="0" y2="1"><stop offset=".6" stop-color="#1a0e06" stop-opacity="0"/><stop offset="1" stop-color="#1a0e06" stop-opacity=".35"/></linearGradient><linearGradient id="${id}Shaft" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#fff2c8" stop-opacity=".28"/><stop offset="1" stop-color="#fff2c8" stop-opacity="0"/></linearGradient>
      <filter id="${id}Grain" x="0" y="0" width="100%" height="100%"><feTurbulence type="fractalNoise" baseFrequency=".9" numOctaves="2" seed="4"/><feColorMatrix type="saturate" values="0"/><feComponentTransfer><feFuncA type="linear" slope="0" intercept=".22"/></feComponentTransfer></filter>
      <filter id="${id}Soft"><feGaussianBlur stdDeviation=".6"/></filter>
      <filter id="${id}Bloom"><feGaussianBlur stdDeviation="10"/></filter>
    </defs>
    ${s.back}
    <rect width="960" height="540" fill="${dusk ? '#3a2a5a' : '#6a3a1a'}" opacity=".22" style="mix-blend-mode:multiply"/>
    ${shafts}
    ${s.lights.map((_, i) => `<rect width="960" height="540" fill="url(#${id}L${i})" style="mix-blend-mode:screen"/>`).join('')}
    ${s.cecil}<rect width="960" height="540" fill="url(#${id}Floor)"/>
    <rect width="960" height="540" fill="#000" filter="url(#${id}Grain)" opacity="1" style="mix-blend-mode:soft-light"/>
    <rect width="960" height="540" fill="url(#${id}Vig)"/>`;
}

const K = kitchen(), Y = yard();
const scenes = [
  ['kitchen-storybook', 'Kitchen · Storybook', `${K.back}${K.cecil}<rect width="960" height="540" fill="#1a0e06" opacity=".08"/>`],
  ['kitchen-lamplit', 'Kitchen · Lamplit', lamplit(K, 'k', false)],
  ['yard-storybook', 'Yard · Storybook', `${Y.back}${Y.cecil}`],
  ['yard-lamplit', 'Yard · Lamplit', lamplit(Y, 'y', false)],
];
const svgOf = body => `<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 960 540" width="1920" height="1080" style="display:block">${body}</svg>`;

const [out, flag, pngDir] = process.argv.slice(2);
if (!out) { console.error('usage: node tools/farluck_scenery_options.mjs <out.html> [--png <dir>]'); process.exit(1); }
fs.mkdirSync(path.dirname(path.resolve(out)), { recursive: true });
fs.writeFileSync(out, `<!doctype html><meta charset="utf-8"><title>Farluck scenery options</title><body style="margin:0;background:#111;color:#eee;font:16px sans-serif">${scenes.map(([, t, b]) => `<h2 style="margin:16px">${t}</h2>${svgOf(b).replace('width="1920" height="1080"', 'width="960" height="540"')}`).join('')}</body>`);
console.log('wrote ' + out);
if (flag === '--png' && pngDir) {
  const edge = ['C:/Program Files (x86)/Microsoft/Edge/Application/msedge.exe', 'C:/Program Files/Microsoft/Edge/Application/msedge.exe'].find(p => fs.existsSync(p));
  fs.mkdirSync(pngDir, { recursive: true });
  for (const [name, , body] of scenes) {
    const f = path.resolve(pngDir, name + '.html');
    fs.writeFileSync(f, `<!doctype html><meta charset="utf-8"><body style="margin:0;overflow:hidden">${svgOf(body)}</body>`);
    const png = path.resolve(pngDir, name + '.png'); if (fs.existsSync(png)) fs.unlinkSync(png);
    execFileSync(edge, ['--headless=new', '--disable-gpu', '--hide-scrollbars', '--force-device-scale-factor=1', '--window-size=1920,1080', '--virtual-time-budget=5000',
      `--user-data-dir=${path.join(os.tmpdir(), 'lk-scenery-' + name)}`, `--screenshot=${png}`, 'file:///' + f.replace(/\\/g, '/')], { stdio: 'ignore' });
    // Edge's launcher can return before the screenshot is written
    const nap = new Int32Array(new SharedArrayBuffer(4));
    for (let t = 0; t < 400 && !(fs.existsSync(png) && fs.statSync(png).size > 0); t++) Atomics.wait(nap, 0, 0, 100);
    Atomics.wait(nap, 0, 0, 400);
    fs.unlinkSync(f); console.log(fs.existsSync(png) ? 'baked ' + name : 'MISSING ' + name);
  }
}
