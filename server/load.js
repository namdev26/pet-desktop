// Many people at once: node server/load.js <ws-url> <people> <minutes> [speed]
// Only against server/local.js, whose stand-ins let anybody in: LOCAL_TOKENS=1 node server/local.js 8787, then node server/load.js ws://127.0.0.1:8787 100 10
// They fish the way the app does at a desk where somebody works. speed: so much faster than the clock on the wall, that of the server is moved along.
import { createHash, randomBytes } from 'node:crypto';
import { readFileSync } from 'node:fs';

const [url, people, minutes, speed = 1] = process.argv.slice(2).map((x, i) => i ? +x : x.replace(/\/+$/, ''));
if (!/^wss?:/.test(url) || !(people > 0) || !(minutes > 0) || !(speed > 0)) { console.error('node server/load.js <ws-url> <people> <minutes> [speed]'); process.exit(1); }
const site = url.replace('ws', 'http'), { clothes } = JSON.parse(readFileSync(new URL('src/rules.json', import.meta.url), 'utf8'));
const sent = {}, got = {}, refused = {}, dropped = {}, took = [], trouble = {}, everybody = [];
const add = (what, key) => { what[key] = (what[key] ?? 0) + 1; }, sum = o => Object.values(o).reduce((a, b) => a + b, 0);
const sleep = s => new Promise(r => setTimeout(r, s * 1000)), token = () => randomBytes(32).toString('base64url');
let over = false, up = 0, most = 0;

// The browser and the listener of the app in one: follows the redirects until the code comes back.
async function signIn(who) {
  const state = token(), verifier = token(), port = 1024 + who;
  let at = `${site}/login?port=${port}&state=${state}&challenge=${createHash('sha256').update(verifier).digest('base64url')}&who=load${who}`;
  for (let i = 0; i < 5; i++) {
    const r = await fetch(at, { redirect: 'manual' }), to = new URL(r.headers.get('location') ?? '/', at);
    if (r.status !== 302) throw Error(`sign in: ${r.status} at ${at.split('?')[0]}`);
    if (to.port !== String(port)) { at = to.href; continue; }
    if (to.searchParams.get('state') !== state) throw Error('sign in: another state');
    const a = await fetch(site + '/login', { method: 'POST', /* else all of them are one address, which may try 10 times a minute */ headers: { 'cf-connecting-ip': '10.0.' + (who >> 8) + '.' + (who & 255) }, body: JSON.stringify({ code: to.searchParams.get('code'), verifier, port }) });
    if (!a.ok) throw Error(`sign in: ${a.status} ${await a.text()}`);
    return (await a.json()).session;
  }
  throw Error('sign in: goes round in circles');
}

class Person {
  constructor(who) { this.who = who; this.n = 0; this.asked = new Map(); this.tries = 0; }
  say(m, answer) {
    if (this.line?.readyState !== 1) return;
    this.line.send(typeof m === 'string' ? m : JSON.stringify(m)); add(sent, m.t ?? m);
    if (answer) this.asked.set(answer, performance.now());
  }
  ask(m) { this.say({ n: ++this.n, ...m }, this.n); }
  heard(answer) { const at = this.asked.get(answer); if (at) { took.push(performance.now() - at); this.asked.delete(answer); } }
  // One thing at a time to wait for, as there is one line in the water. s: seconds of the server
  later(s, work) { clearTimeout(this.next); this.next = setTimeout(work, Math.max(0, s) / speed * 1000); }

  open() {
    const line = this.line = new WebSocket(url + '/play?v=1', { headers: { authorization: 'Bearer ' + this.session } });
    line.onopen = () => { most = Math.max(most, ++up); this.was = true; this.tries = 0; this.last = Date.now(); };
    line.onmessage = e => { this.last = Date.now(); this.hear(e.data); };
    line.onerror = () => { };
    line.onclose = e => {
      if (this.was) up--; this.was = false; clearTimeout(this.next); this.asked.clear();
      if (over) return;
      if (!this.meant) add(dropped, e.code);
      const wait = this.meant ? 1 : Math.min(60, 2 ** ++this.tries) * (.7 + .6 * Math.random());
      this.meant = false; setTimeout(() => { if (!over) this.open(); }, wait * 1000);
    };
    clearInterval(this.beat); this.beat = setInterval(() => { if (Date.now() - this.last > 75e3) line.close(); else this.say('p', 'q'); }, 30e3);
  }

  hear(text) {
    if (text === 'q') { add(got, 'q'); return this.heard('q'); }
    const m = JSON.parse(text); add(got, m.t);
    if (m.t === 'me') { this.bag = m.bag; this.uid = m.linked; this.cast(m.cast); if (!this.uid) this.ask({ t: 'link', token: `test:load${this.who}:1`, own: [] }); }
    else if (m.t === 'bag') { this.bag = m; this.heard('land'); }
    else if (m.t === 'cast') { this.cast(m); this.now_and_then(); }
    else if (m.t === 'bite') { this.heard('bite'); this.later(Math.max(2.5, m.heavy / 1.7) - m.ago, () => this.say({ t: 'land', id: m.id }, 'land')); }
    else if (m.t === 'wait') { this.heard('bite'); this.heard('land'); add(refused, 'wait'); this.later(m.s + .1, this.again); }
    else if (m.t === 'full') { this.heard('bite'); add(refused, 'full'); }
    else if (m.t === 'notice') this.say({ t: 'seen', ids: [m.id] });
    else if (m.t === 'ok' || m.t === 'no') { this.heard(m.n); if (m.t === 'no') add(refused, m.why); else if ('old' in m) this.uid = 'load' + this.who; }
  }
  cast({ id, need, ago }) { this.again = () => this.say({ t: 'bite', id, calm: Math.random() / 4, king: false }, 'bite'); this.later(need - ago, this.again); }

  // Each of them once in 200 catches, about half a day of work
  now_and_then() {
    const r = Math.random(), can = Object.keys(clothes).find(c => !this.bag.own.includes(c) && Object.entries(clothes[c]).every(([f, n]) => this.bag.fish[f]?.[2] >= n));
    if (r < .005) { this.meant = true; this.line.close(); }
    else if (r < .01) this.ask({ t: 'buy', skin: can ?? 'Straw' });
    else if (r < .015) {
      const fish = Object.keys(this.bag.fish).find(f => this.bag.fish[f][2] > 0), to = everybody[Math.floor(Math.random() * everybody.length)];
      if (fish && to !== this && to.uid) this.ask({ t: 'give', key: token(), to: to.uid, fish, count: 1 });
    }
  }
}

const from = performance.now(), end = from + minutes * 60e3, spent = () => ((performance.now() - from) / 1000).toFixed(0) + ' s';
function report(last) {
  took.sort((a, b) => a - b);
  const p = q => took.length ? took[Math.min(took.length - 1, Math.floor(q * took.length))].toFixed(1) : '-';
  console.log(`${spent()}: ${up} people (${most} at most), sent ${sum(sent)}, answers ${took.length}, ms p50 ${p(.5)} p95 ${p(.95)} p99 ${p(.99)} most ${p(1)}, refused ${sum(refused)}, dropped ${sum(dropped)}`);
  if (last) console.log({ sent, got, refused, dropped, trouble });
}
const news = setInterval(report, 60e3);
let moved = from;
if (speed > 1) setInterval(() => { const now = performance.now(), by = (speed - 1) * (now - moved); moved = now; fetch(site + '/~shift', { method: 'POST', body: String(by) }).catch(() => { }); }, 50);
await Promise.all(Array.from({ length: people }, async (_, i) => {
  await sleep(i * Math.min(.02, minutes * 6 / people)); // not all at the same moment, also not in the morning
  const one = new Person(i);
  try { one.session = await signIn(i); } catch (e) { return add(trouble, e.cause?.code ?? e.message); }
  everybody.push(one); one.open();
}));
console.log(`${spent()}: ${everybody.length} signed in`);
await sleep((end - performance.now()) / 1000);
over = true; clearInterval(news); report(true);
process.exit(everybody.length === people && !sum(dropped) ? 0 : 1);
