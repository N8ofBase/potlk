// The opening's words and the Keeper-building tables for Unity, read straight out of the prototypes:
//   world-intro.html: the 9 narration lines (SC[].t)
//   create-past.html: Lifeform and Role cards, role bonuses, colors, Role intro titles, name ideas, the screens' lines
//   castle-comet.html: Lifeform and Role numbers (heroStats), Features, level 1 and 3 abilities (L1, L3; Treywind teaches level 3), Crit Dice, the Forge
//                      (starter weapons), the "Create Your Future" and long-mirror lines
// Also writes Core.Tests/Fixtures/heroes.json: heroStats() and abilityOf() for every Lifeform x Role x pick, from the
// prototype's own code, which HeroParityTests compares against HeroBuild.
// Usage: node tools/make_story_data.mjs <prototypes/html dir> <out story.json> <fixtures dir>
import fs from 'node:fs'; import path from 'node:path';
const [dir, outFile, fixDir] = process.argv.slice(2);
if (!dir || !outFile || !fixDir) throw new Error('usage: node tools/make_story_data.mjs <prototypes/html dir> <story.json> <fixtures dir>');
const read = f => fs.readFileSync(path.join(dir, f), 'utf8');
const cc = read('castle-comet.html'), wi = read('world-intro.html'), cp = read('create-past.html');
const line = (s, start) => { const l = s.split('\n').find(x => x.startsWith(start)); if (!l) throw new Error('line not found: ' + start); return l; };
const block = (s, start) => { const i = s.indexOf(start); if (i < 0) throw new Error('not found: ' + start); return s.slice(i, s.indexOf('\n};', i) + 3); };
const between = (s, a, b) => { const i = s.indexOf(a), j = s.indexOf(b, i); if (i < 0 || j < 0) throw new Error('not found: ' + a); return s.slice(i, j); };
const fnAt = (s, name) => { const i = s.indexOf('function ' + name + '('); if (i < 0) throw new Error('fn not found: ' + name); let d = 0, k = s.indexOf('{', i); for (; k < s.length; k++) { if (s[k] === '{') d++; else if (s[k] === '}' && --d === 0) break; } return s.slice(i, k + 1); };

// castle-comet: the rules for building a Keeper
const C = new Function(`${line(cc, 'const STATN =')}\n${block(cc, 'const LIFEFORMS = {')}\n${block(cc, 'const ROLES = {')}\n${line(cc, 'const L1 =')}
${line(cc, 'const L3 =')}\n${block(cc, 'const FEATURES = {')}\n${between(cc, 'const ROLE_FEATURES = {', 'const featuresFor')}\n${between(cc, 'const FORGE = [', 'const GEAR =')}\n${block(cc, 'const DICE = {')}
let S = { hero: {} };
${fnAt(cc, 'heroStats')}
${line(cc, 'const abilityOf =')}
return { STATN, LIFEFORMS, ROLES, L1, L3, FEATURES, ROLE_FEATURES, FORGE, STARTER_WEAPON, STARTER_EXTRA, DICE, heroStats, abilityOf };`)();
// world-intro: narration only (the paintings are baked by make_scene_art.mjs)
const scText = [...between(wi, 'const SC=[', 'let at=-1').matchAll(/\{ t:("(?:[^"\\]|\\.)*")/g)].map(m => JSON.parse(m[1]));
const scTitle = between(wi, 'const SC=[', 'let at=-1').split('\n { t:').map(s => /title:true/.test(s)).slice(1);
if (scText.length !== 9) throw new Error('expected 9 opening lines, found ' + scText.length);
// create-past: the pick and naming screens
const P = new Function(`${between(cp, 'const LIFEFORMS={', 'const ROLES={')}
${line(cp, 'const ROLES={')}\n${line(cp, 'const ROLE_BONUS=')}\n${line(cp, 'const LF_COLORS=')}\n${line(cp, 'const INTRO_TITLE=')}\n${line(cp, 'const NAME_IDEAS=')}
return { LIFEFORMS, ROLES, ROLE_BONUS, LF_COLORS, INTRO_TITLE, NAME_IDEAS };`)();
const pickLead = /<p class="lead">([^<]*)<\/p>/.exec(between(cp, 'function renderPick', 'function startIntro'))[1];
const namePrompt = /<p class="say">([^<]*)<\/p>/.exec(between(cp, 'function askName', 'function done'))[1];
const nameNote = /"Two to eighteen letters[^"]*"/.exec(cp)[0].slice(1, -1);
const future = /<p class="lead">([^<]*)<\/p>/.exec(fnAt(cc, 'showFuture'))[1];
const mirrorFirst = /first \? `([^`]*)` : "Change your look/.exec(fnAt(cc, 'showAvatar'))[1];

const statKeys = ['P', 'E', 'S', 'C'];
const bonus = b => ({ P: b.P || 0, E: b.E || 0, S: b.S || 0, C: b.C || 0, Def: b.def || 0 });
const data = {
  source: 'prototypes/html: world-intro.html, create-past.html, castle-comet.html',
  statNames: C.STATN,
  lifeforms: Object.fromEntries(Object.entries(C.LIFEFORMS).map(([k, v]) => [k, { text: v.t, line: v.line, bonus: bonus(v.b), bonusText: P.LIFEFORMS[k].b, colors: P.LF_COLORS[k] }])),
  roles: Object.fromEntries(Object.entries(C.ROLES).map(([k, v]) => [k, { text: v.t, life: v.life, bonus: bonus(v.b), damage: v.dmg || 0, main: v.main, hue: v.hue, bonusText: P.ROLE_BONUS[k], introTitle: P.INTRO_TITLE[k][0], introPlace: P.INTRO_TITLE[k][1],
    starterWeapon: C.STARTER_WEAPON[k] || C.FORGE.find(g => g.slot === 'weapon' && g.roles.includes(k)).id, starterExtra: C.STARTER_EXTRA[k] || '',
    focuses: Object.fromEntries(Object.entries(C.L1[k]).map(([f, list]) => [f, list.map(a => ({ name: a.name, text: a.t }))])),
    focuses3: Object.fromEntries(Object.entries(C.L3[k]).map(([f, list]) => [f, list.map(a => ({ name: a.name, text: a.t }))])) }])),
  features: Object.fromEntries(Object.entries(C.FEATURES).map(([k, v]) => [k, { action: v[0], text: v[1] }])),
  roleFeatures: C.ROLE_FEATURES, // each Role's 4 starting Features (all 20 at level 10)
  forge: C.FORGE.map(g => ({ id: g.id, name: g.name, slot: g.slot })),
  dice: Object.fromEntries(Object.entries(C.DICE).map(([part, opts]) => [part, Object.fromEntries(Object.entries(opts).map(([k, o]) => [k, { label: o[0], color: typeof o[1] === 'string' ? o[1] : null, price: o[o.length - 1] }]))])),
  nameIdeas: P.NAME_IDEAS,
  opening: scText.map((t, i) => ({ text: t, title: !!scTitle[i] })),
  lines: { pickLead, namePrompt, nameNote, future, mirrorFirst },
};
fs.mkdirSync(path.dirname(outFile), { recursive: true });
fs.writeFileSync(outFile, JSON.stringify(data, null, 1));
console.log(`${outFile}: ${Object.keys(data.lifeforms).length} Lifeforms, ${Object.keys(data.roles).length} Roles, ${Object.keys(data.features).length} Features, ${data.opening.length} opening lines`);

// fixtures: the prototype's own heroStats() and abilityOf() for every build
const cases = [];
for (const lf of Object.keys(C.LIFEFORMS)) for (const role of Object.keys(C.ROLES)) for (const focus of Object.keys(C.L1[role])) for (const ab of [0, 1]) {
  const h = { lf, role, focus, ab }, st = C.heroStats(h), a = C.abilityOf(h);
  cases.push({ lf, role, focus, ab, stats: { life: st.life, def: st.def, P: st.P, E: st.E, S: st.S, C: st.C, dmg: st.dmg }, ability: a.name });
}
cases.push({ lf: 'Leyf', role: 'Whisper', focus: 'Nonsense', ab: 1, stats: C.heroStats({ lf: 'Leyf', role: 'Whisper' }), ability: C.abilityOf({ lf: 'Leyf', role: 'Whisper', focus: 'Nonsense', ab: 1 }).name });
fs.mkdirSync(fixDir, { recursive: true });
fs.writeFileSync(path.join(fixDir, 'heroes.json'), JSON.stringify({ source: 'castle-comet.html heroStats/abilityOf', cases }));
console.log(`${path.join(fixDir, 'heroes.json')}: ${cases.length} builds`);
