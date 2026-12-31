// The rules of the game, see PROTOCOL.md. Knows nothing of sockets and nothing of Cloudflare.
import rules from './rules.json' with { type: 'json' };

const minute = 60e3, hour = 60 * minute, day = 24 * hour;
const Rare = 3, Largest = 99;
const limits = { fish: 500, gifts: 200, suits: 5, giants: 64, changes: 300, signIns: 20 }; // of one account, a day

// Maps, because a name comes from outside and could be "__proto__".
const species = new Map(rules.species.map(s => [s.name, s])), clothes = new Map(Object.entries(rules.clothes));

const tables = [
  'CREATE TABLE IF NOT EXISTS account (id TEXT PRIMARY KEY, google TEXT NOT NULL UNIQUE, uid TEXT UNIQUE, name TEXT NOT NULL, made INTEGER NOT NULL, old INTEGER NOT NULL, banned INTEGER NOT NULL) WITHOUT ROWID',
  'CREATE TABLE IF NOT EXISTS bag (account TEXT PRIMARY KEY, json TEXT NOT NULL) WITHOUT ROWID',
  'CREATE TABLE IF NOT EXISTS session (hash TEXT PRIMARY KEY, account TEXT NOT NULL, made INTEGER NOT NULL, used INTEGER NOT NULL) WITHOUT ROWID',
  'CREATE INDEX IF NOT EXISTS session_account ON session (account)',
  'CREATE TABLE IF NOT EXISTS keep (account TEXT, what TEXT, rev INTEGER NOT NULL, text TEXT NOT NULL, PRIMARY KEY (account, what)) WITHOUT ROWID',
  'CREATE TABLE IF NOT EXISTS notice (id INTEGER PRIMARY KEY AUTOINCREMENT, account TEXT NOT NULL, at INTEGER NOT NULL, json TEXT NOT NULL)', // the app remembers ids, so none may come twice
  'CREATE INDEX IF NOT EXISTS notice_account ON notice (account)',
  'CREATE TABLE IF NOT EXISTS gift (account TEXT, key TEXT, at INTEGER NOT NULL, PRIMARY KEY (account, key)) WITHOUT ROWID',
  'CREATE TABLE IF NOT EXISTS ledger (account TEXT, n INTEGER, at INTEGER NOT NULL, what TEXT NOT NULL, json TEXT NOT NULL, PRIMARY KEY (account, n)) WITHOUT ROWID',
  'CREATE TABLE IF NOT EXISTS moved (uid TEXT PRIMARY KEY) WITHOUT ROWID', // hashes. Outlives the account: else erase and link would give the old clothes again and again
  'CREATE TABLE IF NOT EXISTS count (one INTEGER PRIMARY KEY, json TEXT NOT NULL)',
];

class No extends Error {}
const no = why => { throw new No(why); };
const whole = (x, least, most) => Number.isInteger(x) && x >= least && x <= most;
const id = () => crypto.getRandomValues(new Uint32Array(1))[0];
const tenth = s => Math.round(s * 10) / 10, soon = s => Math.ceil(s * 10) / 10, size = s => new TextEncoder().encode(s).length;
const clean = s => [...s.replace(/[\p{C}\p{Zl}\p{Zp}]/gu, '').trim()].slice(0, 16).join('').trim(); // \p{C}: control characters, those that turn the text around, halves of a pair
export const text64 = bytes => btoa(String.fromCharCode(...bytes)).replace(/\+/g, '-').replace(/\//g, '_').replace(/=/g, '');
export const sha = async text => text64(new Uint8Array(await crypto.subtle.digest('SHA-256', new TextEncoder().encode(text))));

// ---- the giants, the same numbers as in src/Fishing/Giant.cs ----

const u64 = x => BigInt.asUintN(64, x);
function lot(round, which, sides) {
  let x = u64(BigInt(round) * 0x9E3779B97F4A7C15n + BigInt(which) * 0xD1B54A32D192ED03n);
  x = u64((x ^ x >> 30n) * 0xBF58476D1CE4E5B9n); x = u64((x ^ x >> 27n) * 0x94D049BB133111EBn); x ^= x >> 31n;
  return Number(x % BigInt(sides));
}
export const start = slot => slot * rules.slot + rules.gather + lot(slot, 0, rules.spread + 1);
export function giant(round) {
  const f = rules.giants[lot(round, 1, rules.giants.length)], one = (rank, which) => { const some = rules.species.filter(s => s.rank === rank); return some[lot(round, which, some.length)].name; };
  return { fish: f.name, kg: Math.round(f.least + (f.most - f.least) * Math.pow(lot(round, 2, 1000) / 1000, 1.6)), share: [[one(3, 3), 1], [one(2, 4), 3]] };
}

// ---- the bag ----

const entry = (bag, fish) => bag.fish[fish] ??= [0, 0, 0]; // caught, best, stock
function note(bag, fish, kg) { const e = entry(bag, fish); e[0]++; e[1] = Math.max(e[1], kg); e[2]++; }
function take(bag, price) {
  for (const [fish, n] of price) if (!(bag.fish[fish]?.[2] >= n)) no('poor');
  for (const [fish, n] of price) bag.fish[fish][2] -= n;
}
function put(bag, price) { for (const [fish, n] of price) entry(bag, fish)[2] += n; }

export class Game {
  // say(line, message): to this one. send(account, message, but): to every line of the account, but not to `but`.
  // drop(account, code, which): ends those of them for which `which` is true and marks them as gone. check(token): { uid, since }, null when it is not good, throws when it cannot tell.
  constructor({ db, now, dice, send, say, drop, check, keys = {} }) {
    Object.assign(this, { db, now, dice, send, say, drop, check, oldUntil: keys.oldUntil || 0, day: { ...limits, ...keys.day } });
    this.known = new Map(); // accounts with their bags, for as long as the room is awake
    this.dirty = new Set(); // the bags with something in them that is not written
    this.tallies = new Map(); // see tally
    this.round = []; // those of them that are being written now
    for (const t of tables) db.run(t);
    const [c] = db.all('SELECT json FROM count');
    this.count = c ? JSON.parse(c.json) : { day: 0, rows: 0, messages: 0, cleaned: 0 };
  }

  get(id) {
    let me = this.known.get(id);
    if (!me) {
      const [row] = this.db.all('SELECT a.*, b.json FROM account a JOIN bag b ON b.account = a.id WHERE a.id = ?', id);
      if (!row) return null;
      const { json, ...rest } = row;
      this.known.set(id, me = { ...rest, bag: JSON.parse(json) });
    }
    const today = this.today();
    if (me.bag.day !== today) Object.assign(me.bag, { day: today, today: 0, gifts: 0, suits: 0, giants: 0 });
    return me;
  }
  today() { return Math.floor((this.now() + 7 * hour) / day); } // Vietnam
  // What this person of Google did today. Not in the account: erasing that and signing in again would start it over, and every round costs rows.
  // shortcut: forgotten when the room sleeps, keep it in the database if somebody makes use of that
  tally(google) {
    if (this.tallied !== this.today()) { this.tallied = this.today(); this.tallies.clear(); }
    let t = this.tallies.get(google); if (!t) this.tallies.set(google, t = { signIns: 0, changes: 0 });
    return t;
  }
  save(me) { this.db.run('UPDATE bag SET json = ? WHERE account = ?', JSON.stringify(me.bag), me.id); }
  // Works on copies, they count only when all of it is written. Everything the bags had in them that was not written goes along.
  change(ids, work) {
    const mine = ids.map(id => structuredClone(this.get(id)));
    this.db.tx(() => { work(...mine); mine.forEach(a => this.save(a)); });
    for (const a of mine) { this.known.set(a.id, a); this.dirty.delete(a.id); }
  }
  ledger(account, what, more) { this.db.run('INSERT INTO ledger SELECT ?1, COALESCE(MAX(n), 0) + 1, ?2, ?3, ?4 FROM ledger WHERE account = ?1', account, this.now(), what, JSON.stringify(more)); }

  // ---- what the app is told ----

  bag({ bag: b }) { return { t: 'bag', fish: b.fish, own: b.own, dried: b.dried, today: b.today, left: Math.max(0, this.day.fish - b.today) }; }
  line({ bag: { cast: c } }) { return { t: 'cast', id: c.id, need: c.need, ago: (this.now() - c.at) / 1000 }; }
  hook(me) { const c = me.bag.cast; return c.fish ? { t: 'bite', id: c.id, fish: c.fish, kg: c.kg, heavy: c.heavy, ago: (this.now() - c.bit) / 1000 } : this.line(me); }
  hello(line) {
    const me = this.get(line.account), { t, ...bag } = this.bag(me), { t: _, ...cast } = this.line(me);
    const keep = {}; for (const k of this.db.all('SELECT what, rev, text FROM keep WHERE account = ?', me.id)) keep[k.what] = { rev: k.rev, text: k.text };
    this.say(line, {
      t: 'me', id: me.id, now: this.now(), name: me.name, old: !!me.old, linked: me.uid, bag, cast, keep,
      sessions: this.sessions(me.id),
      notices: this.db.all('SELECT id, json FROM notice WHERE account = ? ORDER BY id LIMIT 100', me.id).map(r => ({ id: r.id, ...JSON.parse(r.json) })),
    });
    if (me.bag.cast.fish) this.say(line, this.hook(me));
  }
  ok(line, m, more) { this.say(line, { t: 'ok', n: m.n, ...more }); }

  // ---- signing in ----

  cast(bag, pause) { bag.cast = { id: id(), at: this.now() + pause, need: tenth(32 + 40 * this.dice()) }; }
  signIn(google, hash) {
    const [row] = this.db.all('SELECT id, banned FROM account WHERE google = ?', google), now = this.now();
    if (row?.banned) return { why: 'banned' };
    if (++this.tally(google).signIns > this.day.signIns) return { why: 'busy' };
    const id = row?.id ?? crypto.randomUUID().slice(-12); let gone;
    this.db.tx(() => {
      if (!row) {
        const bag = { fish: {}, own: [], dried: 0, day: 0, today: 0, gifts: 0, suits: 0, giants: 0, giant: 0, won: 0 }; this.cast(bag, 0);
        this.db.run('INSERT INTO account (id, google, name, made, old, banned) VALUES (?, ?, ?, ?, 0, 0)', id, google, '', now);
        this.db.run('INSERT INTO bag VALUES (?, ?)', id, JSON.stringify(bag));
      }
      gone = this.db.all('SELECT hash FROM session WHERE account = ? ORDER BY used DESC, made DESC LIMIT -1 OFFSET 9', id).map(r => r.hash);
      for (const h of gone) this.db.run('DELETE FROM session WHERE hash = ?', h);
      this.db.run('INSERT INTO session VALUES (?, ?, ?, ?)', hash, id, now, now);
      this.ledger(id, 'in', { fresh: !row });
    });
    if (gone.length) this.drop(id, 4001, l => gone.includes(l.session));
    this.tellSessions(id); // the others see that somebody has come in
    return { fresh: !row };
  }
  sessions(id) { return this.db.all('SELECT COUNT(*) AS n FROM session WHERE account = ?', id)[0].n; }
  tellSessions(id) { this.send(id, { t: 'sessions', n: this.sessions(id) }); }
  // { account } or { status }
  enter(hash) {
    const [s] = this.db.all('SELECT s.account, s.used, a.banned FROM session s JOIN account a ON a.id = s.account WHERE s.hash = ?', hash);
    if (!s || s.used < this.now() - 60 * day) return { status: 401 };
    if (s.banned) return { status: 403 };
    this.touch(hash);
    return { account: s.account };
  }
  touch(hash) { try { this.db.run('UPDATE session SET used = ? WHERE hash = ? AND used < ?', this.now(), hash, this.now() - day); } catch (e) { console.error(e); } } // no reason to turn anybody away

  // ---- what the app asks for ----

  async handle(line, text) {
    if (line.gone) return;
    this.turn(); this.count.messages++;
    const me = this.get(line.account), now = this.now();
    if (!me || me.banned) return;
    // of the account, not of the line: else it would be enough to connect again
    me.room = Math.min(40, (me.room ?? 40) + Math.max(0, now - (me.asked ?? now)) * .004); me.asked = now;
    if (--me.room < 0) { me.room = Math.min(0, me.room + 1); this.drop(me.id, 4008, l => l === line); return; }
    if (!(now - line.touched < day)) { line.touched = now; this.touch(line.session); }
    let m; try { m = JSON.parse(text); } catch (e) { return; }
    if (!m || typeof m.t !== 'string' || !Object.hasOwn(asks, m.t)) return;
    const [work, answers] = asks[m.t];
    if (answers && !whole(m.n, 0, Number.MAX_SAFE_INTEGER)) return;
    try { await work.call(this, line, m, me); }
    catch (e) {
      const why = e instanceof No ? e.message : 'busy';
      if (why === 'busy') console.error(e);
      if (answers) this.say(line, { t: 'no', n: m.n, why });
      else if (why === 'busy' && (m.t === 'bite' || m.t === 'land')) this.say(line, { t: 'wait', id: m.id, s: 60 }); // could not be written, most likely the free rows of today are used up
    }
  }
  // A rare one is written at once, the others wait for rest().
  settle(me, rare, work) { if (rare) this.change([me.id], work); else { work(me); this.dirty.add(me.id); } }

  bite(line, m, me) {
    if (!whole(m.id, 0, 2 ** 32) || typeof m.calm !== 'number' || !(m.calm >= 0 && m.calm <= 1) || typeof m.king !== 'boolean') return;
    const b = me.bag, c = b.cast, now = this.now();
    if (m.id !== c.id || c.fish) return this.say(line, this.hook(me)); // drawn already, or another computer was faster
    const over = (now - c.at) / 1000 - c.need;
    if (over < -2) return this.say(line, { t: 'wait', id: c.id, s: soon(-2 - over) });
    if (b.today >= this.day.fish) return this.say(line, { t: 'full', id: c.id, s: soon(((b.day + 1) * day - 7 * hour - now) / 1000) });
    // while nobody works the line goes at .45, so a calm pond takes its time
    const calm = Math.max(0, Math.min(m.calm, (over / .55 - 16) / 60)), luck = (1 + 3 * calm) * (m.king && now - b.won < 72 * hour ? 1.5 : 1), r = this.dice();
    const rank = r < .0004 * luck ? 4 : r < .0075 * luck ? 3 : r < .0075 * luck + .2 ? 2 : r > .87 ? 0 : 1, some = rules.species.filter(s => s.rank === rank), s = some[Math.floor(this.dice() * some.length)];
    const fish = { fish: s.name, kg: Math.round((s.least + (s.most - s.least) * Math.pow(this.dice(), 2.2)) * 1000) / 1000, heavy: tenth(6 + 5 * rank + 6 * this.dice()), bit: now };
    this.settle(me, rank >= Rare, a => Object.assign(a.bag.cast, fish));
    this.send(me.id, this.hook(this.get(me.id)));
  }

  land(line, m, me) {
    if (!whole(m.id, 0, 2 ** 32)) return;
    const c = me.bag.cast;
    if (m.id !== c.id || !c.fish) return this.say(line, this.hook(me));
    const s = species.get(c.fish), wait = Math.max(2.5, c.heavy / 1.7) - 2 - (this.now() - c.bit) / 1000;
    if (wait > 0) return this.say(line, { t: 'wait', id: c.id, s: soon(wait) });
    this.settle(me, s.rank >= Rare, a => {
      note(a.bag, c.fish, c.kg); a.bag.dried += s.worth; a.bag.today++;
      this.cast(a.bag, s.rank >= Rare ? 9000 : 5500);
      if (s.rank >= Rare) this.ledger(a.id, 'fish', { fish: c.fish, kg: c.kg });
    });
    const after = this.get(me.id);
    this.send(me.id, this.bag(after)); this.send(me.id, this.line(after));
  }

  // everybody of the account sees the new bag, who asked for it an answer
  done(line, m, more) { this.send(line.account, this.bag(this.get(line.account))); this.ok(line, m, more); }

  buy(line, m, me) {
    const price = clothes.get(m.skin); if (!price) no('unknown');
    if (me.bag.own.includes(m.skin)) no('had');
    this.change([me.id], a => { take(a.bag, Object.entries(price)); a.bag.own.push(m.skin); this.ledger(a.id, 'buy', { skin: m.skin }); });
    this.done(line, m);
  }
  pay(line, m, me) {
    if (m.what !== 'guild') no('unknown');
    this.change([me.id], a => { take(a.bag, Object.entries(rules.guild)); this.ledger(a.id, 'pay', { what: m.what }); });
    this.done(line, m);
  }

  give(line, m, me) {
    const suit = m.skin !== undefined, price = suit ? clothes.get(m.skin) : species.has(m.fish) && whole(m.count, 1, Largest) ? { [m.fish]: m.count } : null;
    if (!price || typeof m.key !== 'string' || !/^[\w-]{16,64}$/.test(m.key) || typeof m.to !== 'string') no('unknown');
    if (this.db.all('SELECT 1 FROM gift WHERE account = ? AND key = ?', me.id, m.key).length) return this.ok(line, m); // the answer got lost
    if (m.to === me.uid) no('self');
    const [other] = this.db.all('SELECT id FROM account WHERE uid = ?', m.to), now = this.now(); let notice;
    if (!other) no('nobody');
    if (!me.old && now - me.made < 3 * day) no('young');
    if (suit ? me.bag.suits >= this.day.suits : me.bag.gifts + m.count > this.day.gifts) no('limit');
    this.change([me.id, other.id], (a, b) => {
      const fish = Object.entries(price), had = suit && b.bag.own.includes(m.skin);
      take(a.bag, fish); if (suit) a.bag.suits++; else a.bag.gifts += m.count;
      if (suit && !had) b.bag.own.push(m.skin); else put(b.bag, fish);
      notice = suit ? { what: 'skin', from: a.uid, name: a.name, skin: m.skin, had, at: now } : { what: 'fish', from: a.uid, name: a.name, fish: m.fish, n: m.count, at: now };
      this.db.run('INSERT INTO notice (account, at, json) VALUES (?, ?, ?)', b.id, now, JSON.stringify(notice));
      notice = { t: 'notice', id: this.db.all('SELECT last_insert_rowid() AS id')[0].id, ...notice };
      this.db.run('INSERT INTO gift VALUES (?, ?, ?)', a.id, m.key, now);
      const what = suit ? { skin: m.skin, had } : { fish: m.fish, n: m.count };
      this.ledger(a.id, 'give', { to: b.id, ...what }); this.ledger(b.id, 'get', { from: a.id, ...what });
    });
    this.send(other.id, this.bag(this.get(other.id))); this.send(other.id, notice);
    this.done(line, m);
  }

  giant(line, m, me) {
    if (!whole(m.round, 0, 1e11) || start(Math.floor(m.round / rules.slot)) !== m.round) no('unknown');
    const ago = this.now() / 1000 - m.round;
    if (ago < 5) no('early');
    if (me.bag.giant === m.round) no('twice'); // the last one is enough to know: before the next one starts this one is too old
    if (ago > 240) no('old');
    if (me.bag.giants >= this.day.giants) no('limit');
    const g = giant(m.round);
    this.change([me.id], a => { note(a.bag, g.fish, g.kg); put(a.bag, g.share); a.bag.giants++; a.bag.giant = m.round; a.bag.won = this.now(); this.ledger(a.id, 'giant', { round: m.round, fish: g.fish, kg: g.kg }); });
    this.done(line, m);
  }

  async link(line, m) {
    if (typeof m.token !== 'string' || !Array.isArray(m.own) || m.own.length > 100) no('unknown');
    const who = await this.check(m.token); if (!who) no('token');
    const mark = await sha(who.uid), me = this.get(line.account); // time has passed, look again
    if (!me || me.banned || line.gone) return;
    if (me.uid === who.uid) return this.ok(line, m, { old: !!me.old });
    if (me.uid) no('had');
    if (this.db.all('SELECT 1 FROM account WHERE uid = ?', who.uid).length) no('taken');
    this.change([me.id], a => {
      a.uid = who.uid;
      const own = [];
      if (who.since < this.oldUntil && !this.db.all('SELECT 1 FROM moved WHERE uid = ?', mark).length) {
        a.old = 1; this.db.run('INSERT INTO moved VALUES (?)', mark);
        for (const o of new Set(m.own)) if (clothes.has(o) && !a.bag.own.includes(o)) own.push(o);
        a.bag.own.push(...own);
      }
      this.db.run('UPDATE account SET uid = ?, old = ? WHERE id = ?', a.uid, a.old, a.id);
      this.ledger(a.id, 'link', { own });
    });
    this.done(line, m, { old: !!this.get(me.id).old });
  }

  name(line, m, me) {
    const name = typeof m.name === 'string' ? clean(m.name) : '';
    if (!name || name === me.name || ++this.tally(me.google).changes > this.day.changes) return;
    this.db.run('UPDATE account SET name = ? WHERE id = ?', name, me.id); me.name = name;
  }
  keep(line, m, me) {
    if (m.what !== 'herd' && m.what !== 'friends' || typeof m.text !== 'string' || !whole(m.rev, 0, Number.MAX_SAFE_INTEGER)) no('unknown');
    if (size(m.text) > 8192) no('big');
    const [now] = this.db.all('SELECT rev, text FROM keep WHERE account = ? AND what = ?', me.id, m.what);
    if (now && now.rev !== m.rev) { this.say(line, { t: 'keep', what: m.what, rev: now.rev, text: now.text }); no('old'); }
    if (++this.tally(me.google).changes > this.day.changes) no('limit');
    this.db.run('INSERT OR REPLACE INTO keep VALUES (?, ?, ?, ?)', me.id, m.what, m.rev + 1, m.text);
    this.send(me.id, { t: 'keep', what: m.what, rev: m.rev + 1, text: m.text }, line);
    this.ok(line, m, { rev: m.rev + 1 });
  }
  seen(line, m, me) {
    if (!Array.isArray(m.ids) || m.ids.length > 100 || !m.ids.every(i => whole(i, 0, Number.MAX_SAFE_INTEGER))) return;
    me.room -= m.ids.length / 10; // each of them is a row that is read, and those have a limit too
    this.db.tx(() => { for (const i of m.ids) this.db.run('DELETE FROM notice WHERE id = ? AND account = ?', i, me.id); });
  }

  here(line, m, me) { this.send(me.id, { t: 'here' }, line); } // it speaks for the user now, the others are silent

  out(line, m, me) {
    const which = m.me === true ? l => l.session === line.session : l => l.session !== line.session;
    this.db.run('DELETE FROM session WHERE account = ? AND hash ' + (m.me === true ? '=' : '<>') + ' ?', me.id, line.session);
    this.tellSessions(me.id); this.ok(line, m); this.drop(me.id, 4001, which);
  }
  erase(line, m, me) {
    this.db.tx(() => {
      for (const t of ['bag', 'session', 'keep', 'notice', 'gift', 'ledger']) this.db.run('DELETE FROM ' + t + ' WHERE account = ?', me.id);
      this.db.run('DELETE FROM account WHERE id = ?', me.id);
    });
    this.known.delete(me.id); this.dirty.delete(me.id);
    this.ok(line, m); this.drop(me.id, 4001, () => true);
  }

  // ---- now and then ----

  // Writes what is waiting, 50 bags at a time, and once a day throws away what is too old. True: this round is not over.
  // What changes again meanwhile waits for the next one: with many people that saves a third of the writes.
  rest() {
    if (!this.round.length) this.round = [...this.dirty];
    const some = this.round.slice(0, 50).filter(id => this.dirty.has(id)), now = this.now(), c = this.turn();
    this.db.tx(() => {
      for (const id of some) { const me = this.get(id); if (me) this.save(me); }
      if (c.cleaned !== c.day) {
        for (const t of ['ledger', 'notice', 'gift']) this.db.run('DELETE FROM ' + t + ' WHERE at < ?', now - 90 * day);
        this.db.run('DELETE FROM session WHERE used < ?', now - 60 * day);
      }
      this.db.run('INSERT OR REPLACE INTO count VALUES (1, ?)', JSON.stringify({ ...c, rows: c.rows + this.db.rows, cleaned: c.day }));
    });
    for (const id of some) this.dirty.delete(id);
    this.round.splice(0, 50);
    c.rows += this.db.rows; c.cleaned = c.day; this.db.rows = 0;
    return this.round.length > 0;
  }
  turn() { const today = Math.floor(this.now() / day), c = this.count; if (c.day !== today) { Object.assign(c, { day: today, rows: 0, messages: 0 }); this.db.rows = 0; } return c; } // the free limits begin again at midnight UTC

  admin(m) {
    const who = () => this.get(typeof m.id === 'string' ? m.id : '') || no('unknown');
    if (m.do === 'stats') return { accounts: this.db.all('SELECT COUNT(*) AS n FROM account')[0].n, waiting: this.dirty.size, rows: this.turn().rows + this.db.rows, messages: this.count.messages };
    if (m.do === 'save') { do this.rest(); while (this.dirty.size); return { waiting: 0 }; } // before a new version, that one begins with what is written
    if (m.do === 'find') { const x = String(m.text ?? ''); return this.db.all('SELECT id, uid, name, made, banned FROM account WHERE id = ?1 OR uid = ?1 OR instr(name, ?1) LIMIT 50', x); }
    if (m.do === 'look') { const { google, ...me } = who(); return { ...me, ledger: this.db.all('SELECT at, what, json FROM ledger WHERE account = ? ORDER BY n DESC LIMIT 200', me.id) }; }
    if (m.do === 'ban' || m.do === 'unban') {
      const banned = m.do === 'ban' ? 1 : 0;
      this.change([who().id], a => { a.banned = banned; this.db.run('UPDATE account SET banned = ? WHERE id = ?', banned, a.id); this.ledger(a.id, m.do, {}); });
      if (banned) this.drop(m.id, 4003, () => true);
      return { id: m.id, banned };
    }
    no('unknown');
  }
}

// what can be asked, and whether it gets an answer
const p = Game.prototype, asks = {
  bite: [p.bite], land: [p.land], name: [p.name], seen: [p.seen], here: [p.here],
  buy: [p.buy, true], pay: [p.pay, true], give: [p.give, true], giant: [p.giant, true], link: [p.link, true], keep: [p.keep, true], out: [p.out, true], erase: [p.erase, true],
};
