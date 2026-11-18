// Bakes the prototype's character art into PNG sprites for Unity, unchanged.
// The drawing is charSVG from castle-comet.html (the same as hex-3v3.html's heroSVG for every Keeper, plus townsfolk).
//   Keepers:   every Lifeform x Role x the 4 skin colors from Create Your Past (LF_COLORS), cloak = the battle ROLE_LOOK.
//   Townsfolk: every Lifeform x the 4 skin colors, role "Folk", cloth = FOLK_CLOTH.
// It serves a page on 127.0.0.1 that draws each SVG into a canvas and posts the PNG back; open the printed URL in a
// browser (the Claude browser pane works). Files land in <out-dir> with .meta files (sprite, pivot at the feet, sized so
// one sprite matches the 3v3 board's 0.42 figure scale on the 30-px-per-unit prototype map). The server stops when done.
// Usage: node tools/make_keeper_sprites.mjs <castle-comet.html> <out-dir> [port]   (--metas: only rewrite the .meta files)
import { readFileSync, writeFileSync, mkdirSync, existsSync, readdirSync } from 'node:fs';
import { createServer } from 'node:http';
import { createHash } from 'node:crypto';
import { join } from 'node:path';

const [src, out, port = '8766'] = process.argv.slice(2).filter(a => !a.startsWith('--'));
if (!src || !out) throw new Error('usage: node tools/make_keeper_sprites.mjs <castle-comet.html> <out-dir> [port]');
const html = readFileSync(src, 'utf8');
const cut = (a, b) => { const i = html.indexOf(a), j = html.indexOf(b, i); if (i < 0 || j < 0) throw new Error('not found: ' + a); return html.slice(i, j); };
const draw = cut('function shade(c,f)', '/* ---------- classic character art');
const looks = ['const SKIN =', 'const ROLE_LOOK =', 'const LF_COLORS=', 'const FOLK_CLOTH=', 'const SIZE ='].map(k => html.split('\n').find(l => l.startsWith(k)));
if (looks.some(l => !l)) throw new Error('look tables not found');
// The castle folk (CAST: Bruxanna, Wexler, Shnee, Faux, Treywind...) in their outfits (WEAR) and Wexler's specs, baked as cast-<id>.
const castBits = ['const specs', 'const WS'].map(k => html.split('\n').find(l => l.startsWith(k)));
const wearAt = html.indexOf('const WEAR = {');
if (wearAt < 0) throw new Error('WEAR not found');
castBits.push(html.slice(wearAt, html.indexOf('\n};', wearAt) + 3));
// What townsfolk wear, by Lifeform: charSVG draws it for every townsfolk figure.
const folkWearAt = html.indexOf('const FOLK_WEAR = {');
if (folkWearAt < 0) throw new Error('FOLK_WEAR not found');
castBits.push(html.slice(folkWearAt, html.indexOf('\n};', folkWearAt) + 3));
const castAt = html.indexOf('const CAST = {'), castCode = castAt < 0 ? null : html.slice(castAt, html.indexOf('};', castAt) + 2);
if (castBits.some(l => !l) || !castCode) throw new Error('CAST not found');
const castOnly = process.argv.includes('--cast-only');

// Figure box in drawing units: x -55..55, y -128..8 (feet at y=0). 4 px per unit.
const PX = 4, X0 = -55, Y0 = -128, W = 110, H = 136;
const PIVOT_Y = (H + Y0) / H; // feet height from the bottom, as a fraction
const PPU = (PX * 30 / 0.42).toFixed(3); // 30 map px per world unit, figures drawn at 0.42 on the board
const slug = s => s.toLowerCase().replace(/\s+/g, '-');

const page = `<!doctype html><html><head><meta charset="utf-8"><title>Keeper Sprites</title></head>
<body style="background:#2b2418;color:#f1e6cc;font:15px Georgia,serif;padding:16px"><h1>Baking Keeper sprites…</h1><p id="s"></p><div id="g"></div>
<script>
${draw}
${looks.join('\n')}
${castBits.join('\n')}
${castCode}
const jobs = [];
for (const lf of Object.keys(SKIN)) LF_COLORS[lf].forEach((skin, i) => {
  for (const role of Object.keys(ROLE_LOOK)) jobs.push({ name: ${JSON.stringify('')} + slug(lf) + '-' + slug(role) + '-' + i, L: { lf, role, skin, cloak: ROLE_LOOK[role], size: SIZE(lf) } });
  jobs.push({ name: slug(lf) + '-folk-' + i, L: { lf, role: 'Folk', skin, cloak: FOLK_CLOTH[lf], size: SIZE(lf) } });
});
for (const [id, c] of Object.entries(CAST)) jobs.push({ name: 'cast-' + id, L: { lf: c.lf, role: c.role, skin: SKIN[c.lf], cloak: c.cloak, size: SIZE(c.lf) }, opt: { extra: c.extra, noProp: c.noProp, body: c.body, noFolkWear: c.noFolkWear, noCrest: c.noCrest } });
if (${castOnly}) jobs.splice(0, jobs.length, ...jobs.filter(j => j.name.startsWith('cast-')));
function slug(s) { return s.toLowerCase().replace(/\\s+/g, '-'); }
(async () => {
  let n = 0;
  for (const j of jobs) {
    const svg = '<svg xmlns="http://www.w3.org/2000/svg" viewBox="${X0} ${Y0} ${W} ${H}" width="${W * PX}" height="${H * PX}">' + charSVG(j.L, j.opt || {}) + '</svg>';
    const img = new Image(); img.src = 'data:image/svg+xml;charset=utf-8,' + encodeURIComponent(svg); await img.decode();
    const c = document.createElement('canvas'); c.width = ${W * PX}; c.height = ${H * PX};
    c.getContext('2d').drawImage(img, 0, 0);
    const blob = await new Promise(r => c.toBlob(r, 'image/png'));
    await fetch('/save/' + j.name, { method: 'POST', body: blob });
    if (n < 30) { img.style.height = '90px'; document.getElementById('g').appendChild(img); }
    document.getElementById('s').textContent = ++n + ' / ' + jobs.length;
  }
  await fetch('/done', { method: 'POST' });
  document.querySelector('h1').textContent = 'Done: ' + n + ' sprites';
})();
</script></body></html>`;

const meta = name => {
  const guid = createHash('md5').update('lightkeeper-keeper-sprite:' + name).digest('hex');
  const sid = createHash('md5').update('lightkeeper-keeper-sprite-id:' + name).digest('hex');
  return `fileFormatVersion: 2
guid: ${guid}
TextureImporter:
  internalIDToNameTable: []
  externalObjects: {}
  serializedVersion: 13
  mipmaps:
    mipMapMode: 0
    enableMipMap: 0
    sRGBTexture: 1
    linearTexture: 0
    fadeOut: 0
    borderMipMap: 0
    mipMapsPreserveCoverage: 0
    alphaTestReferenceValue: 0.5
    mipMapFadeDistanceStart: 1
    mipMapFadeDistanceEnd: 3
  bumpmap:
    convertToNormalMap: 0
    externalNormalMap: 0
    heightScale: 0.25
    normalMapFilter: 0
    flipGreenChannel: 0
  isReadable: 0
  streamingMipmaps: 0
  streamingMipmapsPriority: 0
  vTOnly: 0
  ignoreMipmapLimit: 0
  grayScaleToAlpha: 0
  generateCubemap: 6
  cubemapConvolution: 0
  seamlessCubemap: 0
  textureFormat: 1
  maxTextureSize: 2048
  textureSettings:
    serializedVersion: 2
    filterMode: 1
    aniso: 1
    mipBias: 0
    wrapU: 1
    wrapV: 1
    wrapW: 1
  nPOTScale: 0
  lightmap: 0
  compressionQuality: 50
  spriteMode: 1
  spriteExtrude: 1
  spriteMeshType: 1
  alignment: 9
  spritePivot: {x: 0.5, y: ${PIVOT_Y.toFixed(5)}}
  spritePixelsToUnits: ${PPU}
  spriteBorder: {x: 0, y: 0, z: 0, w: 0}
  spriteGenerateFallbackPhysicsShape: 0
  alphaUsage: 1
  alphaIsTransparency: 1
  spriteTessellationMethod: 0
  spriteTessellationDetail: -1
  spriteGeometrySubdivision: -1
  textureType: 8
  textureShape: 1
  singleChannelComponent: 0
  flipbookRows: 1
  flipbookColumns: 1
  maxTextureSizeSet: 0
  compressionQualitySet: 0
  textureFormatSet: 0
  ignorePngGamma: 0
  applyGammaDecoding: 0
  swizzle: 50462976
  cookieLightType: 0
  platformSettings:
  - serializedVersion: 4
    buildTarget: DefaultTexturePlatform
    maxTextureSize: 2048
    resizeAlgorithm: 0
    textureFormat: -1
    textureCompression: 0
    compressionQuality: 50
    crunchedCompression: 0
    allowsAlphaSplitting: 0
    overridden: 0
    ignorePlatformSupport: 0
    androidETC2FallbackOverride: 0
    forceMaximumCompressionQuality_BC6H_BC7: 0
  spriteSheet:
    serializedVersion: 2
    sprites: []
    outline: []
    customData:
    physicsShape: []
    bones: []
    spriteID: ${sid}
    internalID: 0
    vertices: []
    indices:
    edges: []
    weights: []
    secondaryTextures: []
    spriteCustomMetadata:
      entries: []
    nameFileIdTable: {}
  mipmapLimitGroupName:
  pSDRemoveMatte: 0
  userData:
  assetBundleName:
  assetBundleVariant:
`;
};

mkdirSync(out, { recursive: true });
if (process.argv.includes('--metas')) { // only rewrite the .meta files of PNGs already baked
  const pngs = readdirSync(out).filter(f => f.endsWith('.png'));
  for (const f of pngs) writeFileSync(join(out, f + '.meta'), meta(f.slice(0, -4)));
  console.log('rewrote ' + pngs.length + ' .meta files');
  process.exit(0);
}
mkdirSync(out, { recursive: true });
let saved = 0;
const server = createServer((req, res) => {
  if (req.method === 'GET') { res.writeHead(200, { 'Content-Type': 'text/html' }); return res.end(page); }
  const chunks = []; req.on('data', c => chunks.push(c));
  req.on('end', () => {
    if (req.url === '/done') { res.end('ok'); console.log(`saved ${saved} sprites to ${out}`); server.close(); return; }
    const m = /^\/save\/([a-z0-9-]+)$/.exec(req.url);
    if (!m) { res.writeHead(400); return res.end(); }
    writeFileSync(join(out, m[1] + '.png'), Buffer.concat(chunks));
    if (!existsSync(join(out, m[1] + '.png.meta'))) writeFileSync(join(out, m[1] + '.png.meta'), meta(m[1]));
    saved++; res.end('ok');
  });
});
server.listen(+port, '127.0.0.1', () => console.log(`open http://127.0.0.1:${port}/ to bake the sprites`));
