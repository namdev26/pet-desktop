// The server on this computer, without Cloudflare and without Google: the same index.js and room.js, with stand-ins for what is around them.
//   node local.js <port> [database file]
// GET /login?...&who=b signs in as the test person "b" (else PERSON, else "a"). LOCAL_TOKENS=1: "test:<uid>:<since ms>" is a good Firebase token.
// OLD_UNTIL as in the Worker, else the moment this was started. POST /~shift <ms> moves the clock.
import http from 'node:http';
import { createHash, randomUUID } from 'node:crypto';
import { DatabaseSync } from 'node:sqlite';

const sha = s => createHash('sha256').update(s).digest('base64url');

// Both ends of a WebSocketPair: what the room holds, and what hangs on the wire.
class Sock {
  constructor() { this.readyState = 1; this.waiting = []; this.parts = []; this.rest = Buffer.alloc(0); }
  serializeAttachment(v) { this.kept = structuredClone(v); }
  deserializeAttachment() { return structuredClone(this.kept); }
  send(text) { if (this.readyState !== 1) throw Error('closed'); this.frame(1, Buffer.from(text)); }
  close(code, why = '') {
    if (this.readyState !== 1) return;
    this.readyState = 2; const b = Buffer.alloc(2 + Buffer.byteLength(why)); b.writeUInt16BE(code); b.write(why, 2); this.frame(8, b);
    setTimeout(() => this.raw?.destroy(), 1000).unref(); // the other one should have answered by then
  }
  frame(kind, data) {
    const n = data.length, head = Buffer.alloc(n < 126 ? 2 : n < 65536 ? 4 : 10); head[0] = 128 | kind;
    if (n < 126) head[1] = n; else if (n < 65536) { head[1] = 126; head.writeUInt16BE(n, 2); } else { head[1] = 127; head.writeBigUInt64BE(BigInt(n), 2); }
    const all = Buffer.concat([head, data]); if (this.raw) this.raw.write(all); else this.waiting.push(all);
  }
  open(raw, first, told) {
    this.raw = raw; this.told = told;
    for (const w of this.waiting) raw.write(w);
    raw.on('data', d => this.read(d)); raw.on('error', () => { }); raw.on('close', () => { this.readyState = 3; told.close(); });
    if (first.length) this.read(first);
  }
  read(data) {
    this.rest = Buffer.concat([this.rest, data]);
    while (this.rest.length >= 2 && this.readyState < 3) {
      const b = this.rest, last = b[0] & 128, kind = b[0] & 15; let n = b[1] & 127, at = 2;
      if (b[0] & 112 || !(b[1] & 128) || kind > 7 && (n > 125 || !last)) return this.fail(1002); // a client has to mask
      if (n === 126) { if (b.length < 4) return; n = b.readUInt16BE(2); at = 4; } else if (n === 127) { if (b.length < 10) return; n = Number(b.readBigUInt64BE(2)); at = 10; }
      if (n + this.parts.reduce((s, p) => s + p.length, 0) > 16384) return this.fail(1009);
      if (b.length < at + 4 + n) return;
      const mask = b.subarray(at, at + 4), part = Buffer.from(b.subarray(at + 4, at + 4 + n)); this.rest = b.subarray(at + 4 + n);
      for (let i = 0; i < n; i++) part[i] ^= mask[i & 3];
      if (kind === 8) { if (this.readyState === 1) { this.readyState = 2; this.frame(8, part.subarray(0, 2)); } this.raw.end(); return; }
      if (kind === 9) { this.frame(10, part); continue; }
      if (kind === 10) continue;
      if (kind > 2 || (kind === 0) !== (this.kind !== undefined)) return this.fail(1002);
      this.kind ??= kind; this.parts.push(part); if (!last) continue;
      const all = Buffer.concat(this.parts), text = this.kind === 1; this.parts = []; this.kind = undefined;
      if (this.readyState !== 1) continue;
      if (!text) { this.told.message(all); continue; }
      let s; try { s = new TextDecoder('utf-8', { fatal: true, ignoreBOM: true }).decode(all); } catch (e) { return this.fail(1007); }
      this.told.message(s);
    }
  }
  fail(code) { this.close(code); this.raw.removeAllListeners('data'); this.raw.resume(); this.raw.end(); }
}

// What the Workers runtime has and node has not.
globalThis.WebSocketPair = class { constructor() { this[0] = this[1] = new Sock(); } };
globalThis.WebSocketRequestResponsePair = class { constructor(request, response) { this.request = request; this.response = response; } };
const Plain = globalThis.Response;
globalThis.Response = class extends Plain { constructor(body, init) { if (init?.webSocket) { super(null); this.webSocket = init.webSocket; } else super(body, init); } };
const { default: worker, Room } = await import('./src/index.js');

export function serve(port = 0, file = ':memory:', settings = {}) {
  const base = new DatabaseSync(file), socks = new Set(), codes = new Map(); let shift = 0, auto, room;
  const ctx = {
    storage: {
      sql: { exec(q, ...a) { const s = base.prepare(q); return /^select/i.test(q) ? { rowsWritten: 0, toArray: () => s.all(...a) } : { rowsWritten: Number(s.run(...a).changes), toArray: () => [] }; } },
      transactionSync(work) { base.exec('BEGIN'); try { const r = work(); base.exec('COMMIT'); return r; } catch (e) { if (base.isTransaction) base.exec('ROLLBACK'); throw e; } },
    },
    acceptWebSocket(ws, tags) { ws.tags = tags; socks.add(ws); },
    getWebSockets: tag => [...socks].filter(s => s.readyState < 3 && (!tag || s.tags.includes(tag))),
    setWebSocketAutoResponse(pair) { auto = pair; },
  };
  const env = {
    GOOGLE_ID: 'local', GOOGLE_SECRET: 'local', ADMIN_KEY: 'local', OLD_UNTIL: process.env.OLD_UNTIL ?? Date.now(), FIREBASE_PROJECT: 'local', now: () => Date.now() + shift,
    check: process.env.LOCAL_TOKENS === '1' ? async t => { const m = /^test:([\w-]{1,128}):(\d+)$/.exec(t); return m && { uid: m[1], since: +m[2] }; } : undefined,
    ROOM: { idFromName: n => n, get: () => ({ fetch: r => room.fetch(r) }) }, ...settings,
  };
  const wake = () => { clearTimeout(room?.timer); room = new Room(ctx, env); }; wake();

  async function answer(q, body) {
    const url = new URL(q.url, 'http://127.0.0.1:' + server.address().port), headers = new Headers(); let r;
    for (const [k, v] of Object.entries(q.headers)) headers.set(k, String(v));
    if (!headers.has('cf-connecting-ip')) headers.set('cf-connecting-ip', q.socket.remoteAddress);
    if (url.pathname === '/~shift') { shift += +body; return Response.json(shift); }
    // Google: nobody is asked anything, the code goes straight to the app
    if (url.pathname === '/~google') {
      const s = url.searchParams, code = randomUUID(); codes.set(code, { who: s.get('who') || process.env.PERSON || 'a', challenge: s.get('code_challenge'), back: s.get('redirect_uri') });
      return new Response(null, { status: 302, headers: { Location: s.get('redirect_uri') + '?' + new URLSearchParams({ state: s.get('state'), code }) } });
    }
    if (url.pathname === '/~token') {
      const s = new URLSearchParams(body), c = codes.get(s.get('code')); codes.delete(s.get('code'));
      if (!c || c.challenge !== sha(s.get('code_verifier')) || c.back !== s.get('redirect_uri') || s.get('client_id') !== env.GOOGLE_ID || s.get('client_secret') !== env.GOOGLE_SECRET) return Response.json({ error: 'invalid_grant' }, { status: 400 });
      const part = v => Buffer.from(JSON.stringify(v)).toString('base64url');
      return Response.json({ id_token: part({ alg: 'none' }) + '.' + part({ iss: 'https://accounts.google.com', aud: env.GOOGLE_ID, sub: 'test-' + c.who, exp: env.now() / 1000 + 3600 }) + '.' });
    }
    r = await worker.fetch(new Request(url, { method: q.method, headers, body: q.method === 'GET' || q.method === 'HEAD' ? undefined : body }), env);
    if (url.pathname === '/login' && r.status === 302 && url.searchParams.has('who')) r = new Response(null, { status: 302, headers: { Location: r.headers.get('Location') + '&who=' + encodeURIComponent(url.searchParams.get('who')) } });
    return r;
  }
  const server = http.createServer((q, a) => {
    let body = ''; q.setEncoding('utf8'); q.on('data', d => body += d); q.on('end', async () => {
      try { const r = await answer(q, body); a.writeHead(r.status, Object.fromEntries(r.headers)); a.end(Buffer.from(await r.arrayBuffer())); }
      catch (e) { console.error(e); a.writeHead(500); a.end(); }
    });
  });
  server.on('upgrade', async (q, raw, first) => {
    raw.on('error', () => { });
    const r = await answer(q, ''), ws = r.webSocket;
    if (!ws) return raw.end('HTTP/1.1 ' + r.status + ' ' + http.STATUS_CODES[r.status] + '\r\nContent-Length: 0\r\nConnection: close\r\n\r\n');
    raw.setNoDelay(true);
    raw.write('HTTP/1.1 101 Switching Protocols\r\nUpgrade: websocket\r\nConnection: Upgrade\r\nSec-WebSocket-Accept: ' + createHash('sha1').update(q.headers['sec-websocket-key'] + '258EAFA5-E914-47DA-95CA-C5AB0DC85B11').digest('base64') + '\r\n\r\n');
    ws.open(raw, first, {
      message: m => m === auto.request ? ws.send(auto.response) : room.webSocketMessage(ws, m).catch(e => console.error(e)),
      close: () => { if (socks.delete(ws)) room.webSocketClose(ws); },
    });
  });
  server.listen(port, '127.0.0.1');
  return new Promise(done => server.on('listening', () => {
    const url = 'http://127.0.0.1:' + server.address().port;
    env.GOOGLE_AUTH ??= url + '/~google'; env.GOOGLE_TOKEN ??= url + '/~token';
    done({ url, env, base, wake, get room() { return room; }, close() { clearTimeout(room.timer); for (const s of socks) s.raw?.destroy(); server.close(); server.closeAllConnections(); } });
  }));
}

if (import.meta.main) serve(+process.argv[2] || 8787, process.argv[3]).then(s => console.log('ready ' + s.url));
