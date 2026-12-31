// A Game without a room around it: a clock, dice and a database that do what the test says.
import { DatabaseSync } from 'node:sqlite';
import { Game } from '../src/game.js';
import rules from '../src/rules.json' with { type: 'json' };
export { rules };
export const day = 864e5, hour = 36e5;

export class World {
  time = Date.UTC(2027, 0, 4, 3); // ten in the morning in Vietnam
  queue = []; lines = []; writes = 0; fail = 0; keys = {}; tokens = {};
  dice = Math.random;
  constructor(keys = {}) { this.keys = keys; this.base = new DatabaseSync(':memory:'); this.restart(); }
  // as after a crash: what was not written is gone
  restart() {
    const w = this, db = {
      rows: 0, all: (q, ...a) => w.base.prepare(q).all(...a),
      run: (q, ...a) => { if (w.fail && --w.fail === 0) throw Error('disk'); w.writes++; db.rows += Number(w.base.prepare(q).run(...a).changes); },
      tx: f => { w.base.exec('BEGIN'); try { const r = f(); w.base.exec('COMMIT'); return r; } catch (e) { w.base.exec('ROLLBACK'); throw e; } },
    };
    this.lines = [];
    this.game = new Game({
      db, now: () => this.time, dice: () => this.queue.length ? this.queue.shift() : this.dice(), keys: this.keys,
      say: (l, m) => l.got.push(structuredClone(m)), send: (id, m, but) => { for (const l of this.lines) if (l.account === id && l !== but) l.got.push(structuredClone(m)); },
      drop: (id, code, which) => { for (const l of this.lines.filter(l => l.account === id && which(l))) { l.gone = true; l.code = code; this.lines.splice(this.lines.indexOf(l), 1); } },
      check: async t => { if (t === 'broken') throw Error('no keys'); return this.tokens[t] ?? null; },
    });
  }
  open(session) { const r = this.game.enter(session); if (r.status) return r.status; const l = { account: r.account, session, got: [] }; this.lines.push(l); this.game.hello(l); return l; }
  // an account of `age` days, known to its friends by its own name
  async person(who, age = 4) {
    this.time -= age * day; this.game.signIn('g-' + who, who + '-1'); const l = this.open(who + '-1'); this.time += age * day;
    this.tokens[who] = { uid: who, since: this.time }; await this.ask(l, { t: 'link', n: 1, token: who, own: [] }); return l;
  }
  async ask(line, m) { const from = line.got.length; this.pass(1); await this.game.handle(line, typeof m === 'string' ? m : JSON.stringify(m)); return line.got.slice(from).at(-1); }
  pass(s) { this.time += s * 1000; }
  bag(line) { return this.game.get(line.account).bag; }
  put(line, fish) { this.game.change([line.account], a => { for (const f in fish) { a.bag.fish[f] ??= [0, 0, 0]; a.bag.fish[f][2] += fish[f]; } }); }
  have(line, fish) { return this.bag(line).fish[fish]?.[2] ?? 0; }
  kept(line) { return JSON.parse(this.base.prepare('SELECT json FROM bag WHERE account = ?').get(line.account).json); }
  // waits as long as it takes and pulls it out. r: the die for the rank
  async fish(line, r = .5) {
    const c = this.bag(line).cast; this.time = Math.max(this.time, c.at + c.need * 1000); this.queue = [r];
    const b = await this.ask(line, { t: 'bite', id: c.id, calm: 0, king: false }); if (b.t !== 'bite') return b;
    this.pass(b.heavy / 1.7); await this.ask(line, { t: 'land', id: c.id }); return b;
  }
}
