// Balance check for Farluck Farm's fights: plays many bouts of one fight in farluck-battle.html (headless Edge), with the
// computer playing your level 1 Keeper too, and prints the win rate for each Role.
// Usage: node tools/sim_farluck_fights.mjs <prototypes/html dir> <fight: shed|well|garden|rotfang|nest|cloaks> [bouts per Role] [tune JSON]
//   tune (Rotfang): {"life":20,"def":12,"hit":2,"cecil":0.5,"dice":[[2,6]],"dmg":0,"screech":3,"summon":2,"plague":[1,3],"speed":0}
//   other fights: the JSON joins the fight's cfg, for example {"level":2,"fear":4} for the cave fights
//   "gear": [damage, Defense] your Keeper's gear bonuses, for example {"gear":[1,1]} for starting gear (N8, Nov 19)
// Example: node tools/sim_farluck_fights.mjs .claude/skills/path-of-the-light-keeper/prototypes/html rotfang 40 '{"life":22}'
import fs from 'node:fs'; import path from 'node:path'; import os from 'node:os'; import http from 'node:http';
import { spawn } from 'node:child_process';
const [dir, fight = 'rotfang', boutsArg = '30', tuneArg] = process.argv.slice(2);
if (!dir) throw new Error('usage: node tools/sim_farluck_fights.mjs <prototypes/html dir> <fight> [bouts per Role] [tune JSON]');
const bouts = +boutsArg, tune = tuneArg ? JSON.parse(tuneArg) : undefined;
const ROLES = ['Brawler', 'Champion', 'Maverick', 'Soul Seer', 'Whisper'], LFS = ['Lizerus', 'Sapien', 'Leyf', 'Dimoneesh', 'Melkin'];

const types = { '.html': 'text/html', '.js': 'text/javascript', '.jpg': 'image/jpeg', '.png': 'image/png', '.webp': 'image/webp', '.svg': 'image/svg+xml' };
const server = http.createServer((req, res) => {
  const p = decodeURIComponent(req.url.split('?')[0].split('#')[0]);
  const file = path.join(path.resolve(dir), p);
  if (!file.startsWith(path.resolve(dir)) || !fs.existsSync(file) || fs.statSync(file).isDirectory()) { res.writeHead(404); return res.end(); }
  res.writeHead(200, { 'content-type': types[path.extname(file)] || 'application/octet-stream' }); fs.createReadStream(file).pipe(res);
});
await new Promise(r => server.listen(0, '127.0.0.1', r));
const port = server.address().port, dbg = 9336, edge = 'C:/Program Files (x86)/Microsoft/Edge/Application/msedge.exe';
const proc = spawn(edge, ['--headless=new', '--disable-gpu', `--remote-debugging-port=${dbg}`, `--user-data-dir=${path.join(os.tmpdir(), 'lk-farluck-sim')}`, 'about:blank'], { stdio: 'ignore' });
const sleep = ms => new Promise(r => setTimeout(r, ms));
let target = null;
for (let t = 0; t < 100 && !target; t++) { await sleep(200); try { target = (await (await fetch(`http://127.0.0.1:${dbg}/json`)).json()).find(x => x.type === 'page'); } catch {} }
if (!target) { proc.kill(); server.close(); throw new Error('Edge did not start'); }
const ws = new WebSocket(target.webSocketDebuggerUrl); await new Promise((ok, bad) => { ws.onopen = ok; ws.onerror = bad; });
let id = 1; const waiting = new Map();
ws.onmessage = e => { const d = JSON.parse(e.data); if (waiting.has(d.id)) { waiting.get(d.id)(d); waiting.delete(d.id); } };
const send = (method, params = {}) => new Promise(ok => { const i = id++; waiting.set(i, d => ok(d.result)); ws.send(JSON.stringify({ id: i, method, params })); });
const evaluate = async expression => { const r = await send('Runtime.evaluate', { expression, awaitPromise: true, returnByValue: true }); if (r.exceptionDetails) throw new Error(JSON.stringify(r.exceptionDetails).slice(0, 600)); return r.result.value; };

// in the page: no waits, the computer plays both sides, and each bout's result
const runner = `(async () => {
  reduce = true; PACE.sim = 0; G.pace = 'sim'; G.autoA = true;
  const out = [];
  for (let k = 0; k < ${bouts}; k++) {
    document.querySelectorAll('.banner').forEach(b => b.remove());
    G.called = false; G.screech = 0; G.reinforced = false; G.over = false; G.autoA = true;
    startBout();
    for (let t = 0; t < 200000 && !G.over; t++) await new Promise(r => setTimeout(r, 0));
    const me = G.units.find(u => u.team === 'A'), boss = G.units.find(u => u.boss);
    out.push({ won: G.over && me.alive, over: G.over, cecil: !!G.cecil, rounds: G.round, life: me.life, max: me.max, boss: boss ? boss.life : null });
  }
  return out;
})()`;
try {
  const rows = [];
  for (let i = 0; i < ROLES.length; i++) {
    // "feature": your Keeper's Feature; the rest of the JSON tunes Rotfang, or joins the cfg in other fights (level, fear, curse)
    const { feature, gear, ...rest } = tune || {}, t2 = Object.keys(rest).length ? rest : null;
    const cfg = { lf: LFS[i], role: ROLES[i], fight, ...(feature ? { feature } : {}), ...(gear ? { dmg: gear[0], def: gear[1] } : {}), ...(t2 ? (fight === 'rotfang' ? { tune: t2 } : t2) : {}) };
    await send('Page.navigate', { url: `http://127.0.0.1:${port}/farluck-battle.html#${encodeURIComponent(JSON.stringify(cfg))}` });
    for (let t = 0; t < 100 && await evaluate('typeof startBout').catch(() => '') !== 'function'; t++) await sleep(100);
    await sleep(300);
    const res = await evaluate(runner);
    const wins = res.filter(r => r.won).length, avg = k => (res.reduce((s, r) => s + (r[k] || 0), 0) / res.length).toFixed(1);
    rows.push({ role: ROLES[i], lf: LFS[i], wins, cecil: res.filter(r => r.cecil).length, cecilWins: res.filter(r => r.cecil && r.won).length, open: res.filter(r => !r.over).length, bouts: res.length, pct: Math.round(100 * wins / res.length), rounds: avg('rounds'), bossLeft: avg('boss') });
  }
  console.log(`${fight}${tune ? ' ' + JSON.stringify(tune) : ''}`);
  for (const r of rows) console.log(`  ${r.role.padEnd(9)} (${r.lf.padEnd(9)}) ${String(r.pct).padStart(3)}% won  ${r.wins}/${r.bouts}  ${r.rounds} rounds  boss left ${r.bossLeft}${r.cecil ? `  Cecil helped ${r.cecil} (won ${r.cecilWins})` : ""}${r.open ? `  (${r.open} unfinished)` : ""}`);
  const all = rows.reduce((s, r) => s + r.wins, 0), n = rows.reduce((s, r) => s + r.bouts, 0);
  console.log(`  all       ${Math.round(100 * all / n)}% won  ${all}/${n}`);
} finally { ws.close(); server.close(); proc.kill(); }
