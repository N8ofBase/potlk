// The editable story doc (docs/story.md) <-> the opening and Create Your Past words in the prototypes.
// Used by tools/dialog_doc.mjs (export / import / check do both docs). Each piece of text can live in more
// than one prototype (the castle and create-past.html keep their own copies); import changes every copy.
import { readFileSync, writeFileSync } from 'node:fs';
import { join } from 'node:path';

export function storyDoc(ROOT) {
  const DIR = join(ROOT, '.claude/skills/path-of-the-light-keeper/prototypes/html');
  const DOC = join(ROOT, 'docs/story.md');
  const FILES = { cc: 'castle-comet.html', cp: 'create-past.html', wi: 'world-intro.html' };
  const read = () => Object.fromEntries(Object.entries(FILES).map(([k, f]) => [k, readFileSync(join(DIR, f), 'utf8')]));

  const between = (s, a, b) => { const i = s.indexOf(a), j = s.indexOf(b, i + a.length); if (i < 0 || j < 0) throw new Error('not found: ' + a); return [i, j]; };
  const lineAt = (s, start) => { const i = s.indexOf(start); if (i < 0) throw new Error('not found: ' + start); return [i, s.indexOf('\n', i)]; };
  const blockAt = (s, start) => { const i = s.indexOf(start); if (i < 0) throw new Error('not found: ' + start); return [i, s.indexOf('\n};', i) + 3]; };
  const slice = (s, r) => s.slice(r[0], r[1]);
  const esc = v => JSON.stringify(v).replace(/[\u0080-￿]/g, c => '\\u' + c.charCodeAt(0).toString(16).padStart(4, '0'));
  const SCENES = ['Love', 'The sparks', 'Talus', 'The five peoples', 'The red cloaks', 'The Legion of Starvos', 'The comet', 'The Light Keepers', 'The title page'];

  /** Every slot: label, section, value, and where it lives ({ file, range(s) -> [a,b], kind: 'js' | 'raw' }). */
  function slots(f) {
    const out = [];
    const add = (section, label, value, places, opts = {}) => out.push({ section, label, value, places, ...opts });
    // the opening (world-intro.html SC[].t)
    const sc = r => between(r, 'const SC=[', 'let at=-1');
    const scText = [...slice(f.wi, sc(f.wi)).matchAll(/\{ t:("(?:[^"\\]|\\.)*")/g)].map(m => JSON.parse(m[1]));
    if (scText.length !== SCENES.length) throw new Error('expected 9 opening lines, found ' + scText.length);
    scText.forEach((t, i) => add('The opening', `${i + 1}. ${SCENES[i]}`, t, [{ file: 'wi', range: sc, kind: 'js' }], { bold: true }));
    // Create Your Past: the pick screen
    const P = new Function(`${slice(f.cp, between(f.cp, 'const LIFEFORMS={', 'const ROLES={'))}\n${slice(f.cp, lineAt(f.cp, 'const ROLES={'))}\n${slice(f.cp, lineAt(f.cp, 'const INTRO_TITLE='))}\n${slice(f.cp, lineAt(f.cp, 'const NAME_IDEAS='))}\nreturn { LIFEFORMS, ROLES, INTRO_TITLE, NAME_IDEAS };`)();
    const C = new Function(`${slice(f.cc, blockAt(f.cc, 'const LIFEFORMS = {'))}\n${slice(f.cc, blockAt(f.cc, 'const ROLES = {'))}\n${slice(f.cc, lineAt(f.cc, 'const INTRO_TITLE = '))}\nreturn { LIFEFORMS, ROLES, INTRO_TITLE };`)();
    const whole = s => [0, s.length];
    const pickLead = /<p class="lead">([^<]*)<\/p>/.exec(slice(f.cp, between(f.cp, 'function renderPick', 'function startIntro')))[1];
    add('Create Your Past', 'The pick screen', pickLead, [{ file: 'cp', range: whole, kind: 'raw' }, { file: 'cc', range: whole, kind: 'raw' }]);
    const ccLf = r => blockAt(r, 'const LIFEFORMS = {'), cpLf = r => between(r, 'const LIFEFORMS={', 'const ROLES={');
    for (const lf of Object.keys(C.LIFEFORMS)) {
      add('Lifeforms', `${lf}: the card`, C.LIFEFORMS[lf].t, [{ file: 'cc', range: ccLf, kind: 'js' }, { file: 'cp', range: cpLf, kind: 'js' }], { copies: [P.LIFEFORMS[lf]?.t] });
      add('Lifeforms', `${lf}: their moment`, C.LIFEFORMS[lf].line, [{ file: 'cc', range: ccLf, kind: 'js' }, { file: 'cp', range: cpLf, kind: 'js' }], { copies: [P.LIFEFORMS[lf]?.line], note: 'the line about your Lifeform in a story moment' });
    }
    const ccRoles = r => blockAt(r, 'const ROLES = {'), cpRoles = r => lineAt(r, 'const ROLES={');
    for (const role of Object.keys(C.ROLES)) {
      add('Roles', `${role}: the card`, C.ROLES[role].t, [{ file: 'cc', range: ccRoles, kind: 'js' }, { file: 'cp', range: cpRoles, kind: 'js' }], { copies: [P.ROLES[role]?.t] });
      add('Roles', `${role}: intro title`, P.INTRO_TITLE[role][0], [], { title: [role, 0], copies: [C.INTRO_TITLE[role]?.[0]] });
      add('Roles', `${role}: intro place`, P.INTRO_TITLE[role][1], [], { title: [role, 1], copies: [C.INTRO_TITLE[role]?.[1]] });
    }
    // naming
    add('Your new name', 'The question', /<p class="say">([^<]*)<\/p>/.exec(slice(f.cp, between(f.cp, 'function askName', 'function done')))[1], [{ file: 'cp', range: whole, kind: 'raw' }]);
    add('Your new name', 'The note under the box', /"(Two to eighteen letters[^"]*)"/.exec(f.cp)[1], [{ file: 'cp', range: whole, kind: 'js' }]);
    add('Your new name', 'Name ideas', P.NAME_IDEAS.join(', '), [], { ideas: true, note: 'separate them with commas' });
    // Create Your Future
    const fut = r => between(r, 'function showFuture', 'function ');
    add('Create Your Future', 'Waking up', /<p class="lead">([^<]*)<\/p>/.exec(slice(f.cc, fut(f.cc)))[1], [{ file: 'cc', range: fut, kind: 'raw' }]);
    const av = r => between(r, 'function showAvatar', '\nfunction ');
    add('Create Your Future', 'The long mirror, the first time', /first \? `([^`]*)` : "Change your look/.exec(slice(f.cc, av(f.cc)))[1], [{ file: 'cc', range: av, kind: 'raw' }]);
    return { list: out, P, C };
  }

  const toDoc = (s, bold) => bold ? s.replace(/<b>/g, '**').replace(/<\/b>/g, '**') : s;
  const fromDoc = (s, bold) => { if (!bold) return s; let n = 0; return s.replace(/\*\*/g, () => (n++ % 2 ? '</b>' : '<b>')); };

  function exportDoc() {
    const { list } = slots(read());
    const warn = [];
    for (const s of list) for (const c of s.copies || []) if (c !== undefined && c !== s.value) warn.push(`${s.label}: the two prototypes disagree ("${c}")`);
    const L = ['# The opening and Create Your Past', '',
      'The words from the opening narration through naming your new self. **This file is the one to edit.** The Role intros (the last day of each life, with their answers) are in [dialog.md](dialog.md), under "Create Your Past: the Role intros". Then run:', '',
      '```powershell', 'node tools/dialog_doc.mjs import', '```', '',
      'That one command does both docs: it writes the words into every prototype that has a copy (`world-intro.html`, `create-past.html`, `castle-comet.html`) and rebuilds the game\'s story and dialog data.', '',
      'Change the words under each `###` heading. Keep the headings as they are. `**Love**` is shown in bold. Bonuses, Life and colors are rules, so they are not here.', ''];
    let section = null;
    for (const s of list) {
      if (s.section !== section) { section = s.section; L.push('---', '', `## ${section}`, ''); }
      L.push(`### ${s.label}`, '');
      if (s.note) L.push(`<!-- ${s.note} -->`);
      L.push(toDoc(s.value, s.bold), '');
    }
    writeFileSync(DOC, L.join('\n'));
    console.log(`${DOC}: ${list.length} pieces of text`);
    if (warn.length) console.log('Note:\n  ' + warn.join('\n  '));
  }

  function parse(text) {
    const vals = {}, problems = [];
    let label = null, buf = [], inFence = false, n = 0;
    const flush = () => { if (label !== null) vals[label] = buf.join(' ').trim(); };
    for (const raw of text.split(/\r?\n/)) {
      n++;
      const line = raw.trim();
      if (line.startsWith('```')) { inFence = !inFence; continue; }
      if (inFence) continue;
      if (line.startsWith('### ')) { flush(); label = line.slice(4).trim(); buf = []; if (label in vals) problems.push(`docs/story.md line ${n}: "${label}" is there twice`); continue; }
      if (line.startsWith('## ') || line.startsWith('# ') || line === '---') { flush(); label = null; continue; }
      if (label === null || !line || /^<!--.*-->$/.test(line)) continue;
      buf.push(line);
    }
    flush();
    return { vals, problems };
  }

  /** Apply docs/story.md to the files (in memory). Returns { files, changes, problems }. */
  function apply() {
    const f = read(), out = { ...f };
    const { list } = slots(f);
    const { vals, problems } = parse(readFileSync(DOC, 'utf8'));
    const known = new Set(list.map(s => s.label));
    for (const k of Object.keys(vals)) if (!known.has(k)) problems.push(`docs/story.md: I don't know the heading "${k}" (keep the headings as they are)`);
    const changes = [];
    const titles = {};
    let ideas = null;
    for (const s of list) {
      if (!(s.label in vals)) { problems.push(`docs/story.md: "${s.label}" is missing`); continue; }
      const v = fromDoc(vals[s.label], s.bold);
      if (!v) { problems.push(`docs/story.md: "${s.label}" is empty`); continue; }
      if (s.bold && (v.match(/<b>/g) || []).length !== (v.match(/<\/b>/g) || []).length) problems.push(`"${s.label}": a ** is missing its pair`);
      if (s.title) { (titles[s.title[0]] = titles[s.title[0]] || [])[s.title[1]] = v; if (v !== s.value) changes.push(`~ ${s.label}`); continue; }
      if (s.ideas) { ideas = v.split(',').map(x => x.trim()).filter(Boolean); if (v !== s.value) changes.push(`~ ${s.label}`); continue; }
      if (v === s.value) continue;
      changes.push(`~ ${s.label}`);
      for (const p of s.places) {
        if (p.kind === 'raw' && /[`<>]|\$\{/.test(v.replace(/<\/?b>/g, ''))) { problems.push(`"${s.label}": please leave out \` < > and \${ here`); continue; }
        const text = out[p.file], r = p.range(text), region = slice(text, r);
        const forms = p.kind === 'raw' ? [[s.value, v]] : [[JSON.stringify(s.value), JSON.stringify(v)], [esc(s.value), esc(v)]];
        const hit = forms.map(([o, nw]) => [o, nw, region.split(o).length - 1]).find(x => x[2] > 0);
        if (!hit) { problems.push(`"${s.label}": couldn't find the old words in ${FILES[p.file]}`); continue; }
        if (hit[2] > 1) { problems.push(`"${s.label}": the old words show up ${hit[2]} times in ${FILES[p.file]}, so I can't tell which to change`); continue; }
        out[p.file] = text.slice(0, r[0]) + region.replace(hit[0], () => hit[1]) + text.slice(r[1]);
      }
    }
    // the intro titles and name ideas are rewritten as whole lines in each file
    const titleLine = sep => `const INTRO_TITLE${sep}{` + Object.entries(titles).map(([k, [a, b]]) => `${/^\w+$/.test(k) ? k : JSON.stringify(k)}:[${esc(a)},${esc(b)}]`).join(',') + '};';
    for (const [file, start, sep] of [['cp', 'const INTRO_TITLE=', '='], ['cc', 'const INTRO_TITLE = ', ' = ']]) {
      const r = lineAt(out[file], start), want = titleLine(sep);
      if (slice(out[file], r) !== want && changes.some(c => /intro (title|place)/.test(c))) out[file] = out[file].slice(0, r[0]) + want + out[file].slice(r[1]);
    }
    if (ideas && changes.includes('~ Name ideas')) { const r = lineAt(out.cp, 'const NAME_IDEAS='); out.cp = out.cp.slice(0, r[0]) + `const NAME_IDEAS=[${ideas.map(esc).join(',')}];` + out.cp.slice(r[1]); }
    // read it all back: every slot must now hold the doc's words, in every copy
    if (!problems.length) {
      const back = slots(out);
      for (const s of back.list) {
        const want = s.ideas ? ideas.join(', ') : fromDoc(vals[s.label], s.bold);
        if (s.value !== want || (s.copies || []).some(c => c !== undefined && c !== want)) problems.push(`"${s.label}" did not read back the same; nothing written`);
      }
    }
    return { files: out, orig: f, changes, problems };
  }

  function write(res) {
    for (const k of Object.keys(FILES)) if (res.files[k] !== res.orig[k]) { writeFileSync(join(DIR, FILES[k]), res.files[k]); console.log(`Wrote ${FILES[k]}.`); }
  }
  return { exportDoc, apply, write, DOC };
}
