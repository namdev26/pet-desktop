// The room everybody is in: sockets, timers and the database. What happens in it is decided in game.js.
import { Game, sha, text64 } from './game.js';
import { clock, firebase } from './google.js';

const quiet = 20e3, late = 9 * 60e3; // milliseconds. Bags are written when it was quiet for so long, or after so long with the last ones out before ten minutes are over

// Who has IPv6 has as many addresses as he likes, with the same first four groups.
function home(ip) {
  if (!ip.includes(':')) return ip;
  const [a, b = []] = ip.split('::').map(s => s.split(':'));
  return [...a, ...Array(8 - a.length - b.length).fill('0'), ...b].slice(0, 4).join(':');
}

export class Room {
  constructor(ctx, env) {
    this.ctx = ctx; this.env = env;
    this.lines = new Map(); // by the id in the attachment of the socket. Gone when the room slept, then line() makes them again
    this.tries = new Map(); this.minute = 0;
    const sql = ctx.storage.sql, db = {
      rows: 0, // written so far
      all: (q, ...a) => sql.exec(q, ...a).toArray(),
      run: (q, ...a) => { const c = sql.exec(q, ...a); db.rows += c.rowsWritten; },
      tx: work => ctx.storage.transactionSync(work),
    };
    this.game = new Game({
      db, now: () => clock(env), dice: () => crypto.getRandomValues(new Uint32Array(1))[0] / 2 ** 32,
      say: (line, message) => this.tell(line, JSON.stringify(message)),
      send: (account, message, but) => { const text = JSON.stringify(message); for (const l of this.sockets(account)) if (l !== but) this.tell(l, text); },
      drop: (account, code, which) => { for (const l of this.sockets(account)) if (which(l)) this.end(l, code); },
      check: token => firebase(env, token),
      keys: { oldUntil: +env.OLD_UNTIL || 0 },
    });
    ctx.setWebSocketAutoResponse(new WebSocketRequestResponsePair('p', 'q')); // does not wake the room
  }

  line(ws) {
    const kept = ws.deserializeAttachment(); let l = this.lines.get(kept.id);
    if (!l) this.lines.set(kept.id, l = { ...kept, ws });
    return l;
  }
  sockets(account) { return this.ctx.getWebSockets(account).filter(ws => ws.readyState === 1).map(ws => this.line(ws)).filter(l => !l.gone); }
  tell(line, text) { try { line.ws.send(text); } catch (e) { } } // it is closing, the truth comes again with "me"
  end(line, code) { line.gone = true; try { line.ws.close(code, ''); } catch (e) { } }

  // Only index.js gets here, and with these paths.
  async fetch(request) {
    this.stir();
    const path = new URL(request.url).pathname, now = clock(this.env), answer = (status, value) => Response.json(value, { status });
    if (path === '/try') { // to sign in. shortcut: forgotten when the room sleeps, keep it in the database if somebody makes use of that
      if (now - this.minute >= 60e3) { this.minute = now; this.tries.clear(); }
      const who = home(await request.text()), n = (this.tries.get(who) || 0) + 1; this.tries.set(who, n);
      return answer(200, { busy: n > 30 }); // a whole office can be behind one address
    }
    if (path === '/session') {
      const session = text64(crypto.getRandomValues(new Uint8Array(32)));
      const r = this.game.signIn(await request.text(), await sha(session));
      return r.why ? answer(403, r) : answer(200, { session, ...r });
    }
    if (path === '/admin') {
      try { const m = await request.json(); return answer(200, { sockets: this.ctx.getWebSockets().length, answer: m.do === 'back' ? await this.back(m) : this.game.admin(m) }); }
      catch (e) { return answer(400, { why: e.message }); }
    }
    const session = await sha(/^Bearer ([\w-]{43})$/.exec(request.headers.get('Authorization'))?.[1] ?? ''), who = this.game.enter(session);
    if (who.status) return new Response(null, { status: who.status });
    const others = this.sockets(who.account).sort((a, b) => a.since - b.since);
    for (const l of others.slice(0, Math.max(0, others.length - 4))) this.end(l, 4009);
    const pair = new WebSocketPair(), ws = pair[1];
    this.ctx.acceptWebSocket(ws, [who.account]);
    ws.serializeAttachment({ id: crypto.randomUUID(), account: who.account, session, since: now });
    this.game.hello(this.line(ws));
    return new Response(null, { status: 101, webSocket: pair[0] });
  }

  // The whole database as it was at that moment. What is only in memory goes as well, that is why the room has to end.
  async back({ at, bookmark }) {
    const store = this.ctx.storage, now = Date.now();
    if (bookmark === undefined && !(Number.isInteger(at) && at < now && at > now - 30 * 864e5)) throw Error('unknown');
    const undo = await store.onNextSessionRestoreBookmark(bookmark ?? await store.getBookmarkForTime(at));
    setTimeout(() => this.ctx.abort(), 500); // the answer has to get out first
    return { bookmark: undo };
  }

  async webSocketMessage(ws, text) {
    this.stir();
    const line = this.line(ws); if (ws.readyState !== 1) return;
    if (typeof text !== 'string') text = ''; // counts for the limit, says nothing
    if (text.length > 16384 || new TextEncoder().encode(text).length > 16384) return this.end(line, 1009);
    await this.game.handle(line, text);
  }
  webSocketClose(ws) { this.lines.delete(ws.deserializeAttachment()?.id); try { ws.close(1000, ''); } catch (e) { } }
  webSocketError(ws) { this.webSocketClose(ws); }

  // A timer keeps the room awake, and what is not written yet with it. When nobody asks for anything it is written soon, so that the room can
  // sleep. With many people it never does: a crash, or a new version that nobody ran "node admin.js save" for, costs the common fish of up to ten minutes.
  stir() { this.last = Date.now(); this.first ||= this.last; this.timer ||= setTimeout(() => this.rest(), quiet); }
  rest() {
    const now = Date.now(); let pause = 0;
    if (now - this.last < quiet && now - this.first < late) pause = quiet - (now - this.last);
    else try { if (this.game.rest()) pause = 1000; else if (this.game.dirty.size) { this.first = now; pause = quiet; } } catch (e) { console.error(e); pause = 60e3; } // out of free rows: they stay in memory and it is tried again
    this.timer = pause ? setTimeout(() => this.rest(), pause) : 0;
    if (!pause) this.first = 0;
  }
}
