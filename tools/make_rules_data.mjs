// Rules data for the Unity port, read straight out of the prototype so the numbers can't drift.
// Pulls LIFEFORMS, ROLES, TIER_CD, the F(...) ability lists and COMBOS from the "rules data" section of
// hex-3v3.html (between the "rules data" and "map: a mirror-fair" markers) and writes one JSON file.
// Usage: node tools/make_rules_data.mjs <hex-3v3.html> <out.json>
import { readFileSync, writeFileSync, mkdirSync } from 'node:fs';
import { dirname } from 'node:path';

const [src, out] = process.argv.slice(2);
if (!src || !out) throw new Error('usage: node tools/make_rules_data.mjs <hex-3v3.html> <out.json>');
const lines = readFileSync(src, 'utf8').split('\n');
const a = lines.findIndex(l => l.includes('rules data')), b = lines.findIndex(l => l.includes('map: a mirror-fair'));
if (a < 0 || b < 0) throw new Error('markers not found in ' + src);
const R = new Function(lines.slice(a + 1, b).join('\n') + '\nreturn { LIFEFORMS, ROLES, TIER_CD, FAMS, COMBOS };')();

// the D12 Calamity and Enhancement tables: rows like  2: ['Butterfingers', '-3 on the next attack roll', () => ...]
function ceRows(fn) {
  const all = lines.join('\n'), at = all.indexOf('function ' + fn + '(u)'), end = all.indexOf('}[n];', at);
  if (at < 0 || end < 0) throw new Error(fn + ' table not found in ' + src);
  const rows = [...all.slice(at, end).matchAll(/(\d+): \['((?:[^'\\]|\\.)*)', '((?:[^'\\]|\\.)*)'/g)].map(m => ({ n: +m[1], name: m[2].replace(/\\'/g, "'"), text: m[3].replace(/\\'/g, "'") }));
  if (rows.length !== 12) throw new Error(fn + ': expected 12 rows, found ' + rows.length);
  return rows;
}

const abilities = [];
for (const f of R.FAMS) f.versions.forEach((v, i) => abilities.push({ ...v, pick: i }));
const data = {
  source: 'prototypes/html/hex-3v3.html',
  lifeforms: R.LIFEFORMS,
  roles: R.ROLES,
  tierCooldown: R.TIER_CD,
  abilities,
  combos: R.COMBOS,
  ce: { calamities: ceRows('calamity'), enhancements: ceRows('enhancement') },   // names and words (what they do stays in code)
};
mkdirSync(dirname(out), { recursive: true });
writeFileSync(out, JSON.stringify(data, null, 1));
console.log(`${out}: ${Object.keys(data.lifeforms).length} Lifeforms, ${Object.keys(data.roles).length} Roles, ${abilities.length} abilities, ${data.combos.length} Combos, ${data.ce.calamities.length} Calamities, ${data.ce.enhancements.length} Enhancements`);
