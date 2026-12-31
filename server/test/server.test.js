import test, { after, before } from 'node:test';
import assert from 'node:assert/strict';
import http from 'node:http';
import net from 'node:net';
import { execFile } from 'node:child_process';
import { createHash, randomBytes } from 'node:crypto';
import { serve } from '../local.js';

const eq = assert.deepEqual, sha = s => createHash('sha256').update(s).digest('base64url'), secret = () => randomBytes(32).toString('base64url');
let s, ip = 1; const port = 45678;
before(async () => { s = await serve(0, ':memory:', { check: async t => { const m = /^test:(\w+):(\d+)$/.exec(t); return m && { uid: m[1], since: +m[2] }; }, OLD_UNTIL: 1000 }); });
after(() => s.close());

const post = (at, path, m, headers = {}) => fetch(at.url + path, { method: 'POST', body: typeof m === 'string' ? m : JSON.stringify(m), headers: { 'cf-connecting-ip': '10.0.0.' + ip++, ...headers } }).then(async r => [r.status, (r.headers.get('content-type') || '').includes('json') ? await r.json() : null]);
// the browser: from /login over Google to the listener of the app
async function browser(at, who, verifier, state = secret()) {
  const one = await fetch(at.url + '/login?' + new URLSearchParams({ port, state, challenge: sha(verifier), who }), { redirect: 'manual' }), two = await fetch(one.headers.get('location'), { redirect: 'manual' }), back = new URL(two.headers.get('location'));
  eq([one.status, two.status, back.origin, back.searchParams.get('state')], [302, 302, 'http://127.0.0.1:' + port, state]); return back.searchParams.get('code');
}
async function signIn(at, who) { const verifier = secret(), [status, r] = await post(at, '/login', { code: await browser(at, who, verifier), verifier, port }); eq(status, 200); return r; }
// a client that can wait for a message
async function open(at, session, v = 1) {
  const ws = new WebSocket(at.url.replace('http', 'ws') + '/play?v=' + v, { headers: { Authorization: 'Bearer ' + session } }), got = [], waiting = []; let n = 0;
  ws.onmessage = e => { const m = e.data === 'q' ? 'q' : JSON.parse(e.data); const i = waiting.findIndex(w => w.want(m)); if (i >= 0) waiting.splice(i, 1)[0].done(m); else got.push(m); };
  const c = { ws, got, closed: new Promise(done => ws.onclose = e => done(e.code)), say: m => ws.send(typeof m === 'string' ? m : JSON.stringify(m)),
    next: want => new Promise((done, fail) => { const f = typeof want === 'string' ? m => m.t === want : want, i = got.findIndex(f); if (i >= 0) return done(got.splice(i, 1)[0]); const t = setTimeout(() => fail(Error('nothing came: ' + want + ' ' + JSON.stringify(got))), 3000); waiting.push({ want: f, done: m => { clearTimeout(t); done(m); } }); }),
    ask: m => { const k = ++n; c.say({ ...m, n: k }); return c.next(x => x.n === k && (x.t === 'ok' || x.t === 'no')); } };
  await new Promise((done, fail) => { ws.onopen = done; ws.onerror = () => fail(Error('refused')); }); return c;
}
const status = (at, path, headers = {}) => new Promise((done, fail) => http.get(at.url + path, { headers: { Connection: 'Upgrade', Upgrade: 'websocket', 'Sec-WebSocket-Version': 13, 'Sec-WebSocket-Key': 'AAAAAAAAAAAAAAAAAAAAAA==', ...headers } }, r => { r.resume(); done(r.statusCode); }).on('upgrade', (r, raw) => { raw.destroy(); done(101); }).on('error', fail));
const shift = ms => post(s, '/~shift', String(ms));

test('from the browser to a fish, clothes and a present', async () => {
  const a = await signIn(s, 'a'), b = await signIn(s, 'b'); eq([a.fresh, (await signIn(s, 'a')).fresh], [true, false]); assert.match(a.session, /^[\w-]{43}$/);
  const x = await open(s, a.session), y = await open(s, b.session), me = await x.next('me'); await y.next('me'); eq([me.sessions, me.bag.left], [2, 500]);
  x.say('p'); eq(await x.next(m => m === 'q'), 'q');
  eq((await x.ask({ t: 'link', token: 'test:ua:500', own: ['Straw'] })).old, true); eq((await x.next('bag')).own, ['Straw']); eq((await y.ask({ t: 'link', token: 'test:ub:5000', own: ['Straw'] })).old, false); eq((await y.ask({ t: 'link', token: 'test:ua:500', own: [] })).why, 'had');
  await y.next('bag'); await shift(100e3); x.say({ t: 'bite', id: me.cast.id, calm: 0, king: false }); const bite = await x.next('bite'); await shift(30e3); x.say({ t: 'land', id: bite.id });
  const bag = await x.next('bag'); eq(bag.fish[bite.fish], [1, bite.kg, 1]); assert.notEqual((await x.next('cast')).id, bite.id);
  eq((await x.ask({ t: 'buy', skin: 'Bee' })).why, 'poor');
  eq((await x.ask({ t: 'give', key: 'k'.repeat(20), to: 'ub', fish: bite.fish, count: 1 })).t, 'ok'); eq((await y.next('notice')).fish, bite.fish); eq((await y.next('bag')).fish[bite.fish][2], 1);
  x.ws.close(); y.ws.close(); await x.closed;
});

test('the room sleeps and wakes up: the lines go on, nothing is lost', async () => {
  const { session } = await signIn(s, 'sleepy'), x = await open(s, session), me = await x.next('me'); await shift(100e3); s.room.game.dice = () => .5; // a common one, the rare ones are written at once
  x.say({ t: 'bite', id: me.cast.id, calm: 0, king: false }); const b = await x.next('bite'); await shift(30e3);
  s.room.last = s.room.first = 0; s.room.rest(); eq([s.room.game.dirty.size, s.room.timer], [0, 0]); s.wake();
  x.say({ t: 'land', id: b.id }); eq((await x.next('bag')).today, 1); assert(s.room.timer); eq(s.room.game.dirty.size, 1); // which keeps it awake
  clearTimeout(s.room.timer); s.room.rest(); eq(s.room.game.dirty.size, 1);
  s.room.game.rest = () => false; s.room.first = 0; clearTimeout(s.room.timer); s.room.rest(); delete s.room.game.rest; assert(s.room.timer && s.room.first > 0); clearTimeout(s.room.timer); // a round is over, what came in meanwhile keeps it awake
  s.room.first = 0; s.room.rest(); eq(s.room.game.dirty.size, 0); // still busy, but it was long enough
  s.wake(); const y = await open(s, session); eq((await y.next('me')).bag.today, 1); eq((await y.ask({ t: 'out' })).t, 'ok'); s.wake(); eq((await y.ask({ t: 'out', me: true })).t, 'ok'); eq([await x.closed, await y.closed], [4001, 4001]); eq(await status(s, '/play?v=1', { Authorization: 'Bearer ' + session }), 401);
});

test('attack: signing in with a wrong code, verifier, port, twice', async () => {
  const v = secret(), login = m => post(s, '/login', m), code = await browser(s, 'x', v);
  eq(await login({ code, verifier: secret(), port }), [400, { why: 'code' }]); eq(await login({ code, verifier: v, port }), [400, { why: 'code' }]); // used up
  const c2 = await browser(s, 'x', v); eq((await login({ code: c2, verifier: v, port: port + 1 }))[0], 400);
  const c3 = await browser(s, 'x', v); eq((await login({ code: c3, verifier: v, port }))[0], 200); eq((await login({ code: c3, verifier: v, port }))[0], 400);
  for (const m of ['', '{', 'null', '[]', {}, { code: 5, verifier: v, port }, { code: 'x', verifier: 'short', port }, { code: 'x', verifier: v, port: '45678' }, { code: 'x', verifier: v, port: 80 }, { code: 'x'.repeat(3000), verifier: v, port }, 'x'.repeat(20000)]) eq(await login(m), [400, { why: 'code' }]);
});

test('attack: /login only leads to Google and back to this computer', async () => {
  const good = { port, state: secret(), challenge: secret() }, get = q => fetch(s.url + '/login?' + new URLSearchParams(q), { redirect: 'manual' });
  for (const bad of [{ port: 80 }, { port: 65536 }, { port: '1234@evil.example' }, { port: 'x' }, { port: '' }, { state: 'x' }, { state: 'x'.repeat(129) }, { state: 'x'.repeat(43) + '&a=b' }, { challenge: '' }]) eq((await get({ ...good, ...bad })).status, 400, JSON.stringify(bad));
  const to = new URL((await get({ ...good, redirect_uri: 'http://evil.example/', GOOGLE_AUTH: 'http://evil.example/', client_id: 'evil' })).headers.get('location'));
  eq([to.origin + to.pathname, to.searchParams.get('redirect_uri'), to.searchParams.get('client_id'), to.searchParams.get('scope'), to.searchParams.get('code_challenge_method')], [s.url + '/~google', 'http://127.0.0.1:' + port + '/', 'local', 'openid', 'S256']);
});

test('attack: more than thirty tries a minute from one address', async () => {
  const t = () => post(s, '/login', { code: 'x', verifier: secret(), port }, { 'cf-connecting-ip': '1.2.3.4' }); await shift(60e3);
  for (let i = 0; i < 30; i++) eq((await t())[1].why, 'code'); eq(await t(), [403, { why: 'busy' }]); await signIn(s, 'other'); await shift(61e3); eq((await t())[1].why, 'code');
  // an IPv6 connection has as many addresses as it likes, with the same first four groups
  const from = ip => post(s, '/login', { code: 'x', verifier: secret(), port }, { 'cf-connecting-ip': ip }).then(r => r[1].why); for (let i = 0; i < 30; i++) eq(await from('2001:db8::1:' + i + ':2:3:4'), 'code');
  for (const ip of ['2001:db8:0:1::9', '2001:db8:0:1:5:6:7:8']) eq(await from(ip), 'busy', ip); eq(await from('2001:db8::2:0:0:0:1'), 'code'); eq(await from('2001:db8::'), 'code'); eq(await from('::1'), 'code');
  const v = secret(), code = await browser(s, 'x', v), say = console.error; console.error = () => { }; s.room.game.signIn = () => { throw Error('disk'); }; eq(await post(s, '/login', { code, verifier: v, port }), [403, { why: 'busy' }]); delete s.room.game.signIn; console.error = say;
});

test('attack: an id_token that is not for this app, too old, or none', async () => {
  let body; const fake = http.createServer((q, a) => a.end(JSON.stringify(body))).listen(0, '127.0.0.1'); await new Promise(d => fake.on('listening', d));
  const at = await serve(0, ':memory:', { GOOGLE_TOKEN: 'http://127.0.0.1:' + fake.address().port }), login = async more => { body = { id_token: 'x.' + Buffer.from(JSON.stringify({ iss: 'https://accounts.google.com', aud: 'local', sub: '1', exp: Date.now() / 1000 + 60, ...more })).toString('base64url') + '.x' }; return post(at, '/login', { code: 'x', verifier: secret(), port }); };
  const say = console.error; console.error = () => { };
  eq((await login({}))[0], 200); for (const m of [{ aud: 'other' }, { iss: 'https://evil.example' }, { exp: 1 }, { sub: 5 }, { sub: '' }]) eq(await login(m), [401, { why: 'google' }]);
  body = {}; eq(await post(at, '/login', { code: 'x', verifier: secret(), port }), [401, { why: 'google' }]); fake.close(); fake.closeAllConnections(); eq((await login({}))[1].why, 'google'); console.error = say; at.close();
});

test('who gets no line', async () => {
  const { session } = await signIn(s, 'c'), auth = { Authorization: 'Bearer ' + session };
  eq(await status(s, '/play?v=1', auth), 101); eq(await status(s, '/play?v=0', auth), 426); eq(await status(s, '/play', auth), 426); eq((await fetch(s.url + '/play?v=1', { headers: auth })).status, 426);
  for (const a of ['', 'Bearer', 'Bearer ' + secret(), 'Bearer ' + sha(session), session, 'Bearer ' + session + 'x']) eq(await status(s, '/play?v=1', { Authorization: a }), 401, a); // the hash from the database opens nothing
  for (const p of ['/session', '/try', '/x']) eq((await post(s, p, 'test-c'))[0], 404); eq((await fetch(s.url + '/session')).status, 404); // doors of the room
});

test('five lines of one account, the oldest goes', async () => {
  const { session } = await signIn(s, 'd'), all = []; for (let i = 0; i < 6; i++) { all.push(await open(s, session)); await all[i].next('me'); }
  eq(await all[0].closed, 4009); all[1].say({ t: 'name', name: 'x' }); eq((await all[1].ask({ t: 'pay', what: 'guild' })).why, 'poor'); for (const c of all.slice(1)) eq(c.ws.readyState, 1); eq((await all[5].ask({ t: 'out', me: true })).t, 'ok'); for (const c of all.slice(1)) eq(await c.closed, 4001);
});

test('attack: a flood, and messages that are too big', async () => {
  const { session } = await signIn(s, 'e'), x = await open(s, session); for (let i = 0; i < 60; i++) x.say('{}'); eq(await x.closed, 4008); await shift(60e3);
  const y = await open(s, session); y.say('x'.repeat(16385)); eq(await y.closed, 1009); const z = await open(s, session); z.say(JSON.stringify({ t: 'x', x: 'ê'.repeat(8100) })); z.ws.send(new Uint8Array(5)); eq((await z.ask({ t: 'pay', what: 'guild' })).why, 'poor'); z.say('ê'.repeat(8193)); eq(await z.closed, 1009);
});

test('the frames of local.js: in pieces, ping, unmasked, broken', async () => {
  const { session } = await signIn(s, 'f'), frame = (first, data, mask = randomBytes(4)) => { const d = Buffer.from(data), n = d.length, h = n < 126 ? Buffer.from([first, 128 | n]) : Buffer.from([first, 254, n >> 8, n & 255]); return Buffer.concat([h, mask, d.map((b, i) => b ^ mask[i & 3])]); };
  const line = async () => { const raw = net.connect(+new URL(s.url).port, '127.0.0.1'); let all = Buffer.alloc(0), end = false; raw.on('data', d => all = Buffer.concat([all, d])); raw.on('close', () => end = true); raw.on('error', () => { });
    raw.write('GET /play?v=1 HTTP/1.1\r\nHost: x\r\nUpgrade: websocket\r\nConnection: Upgrade\r\nSec-WebSocket-Version: 13\r\nSec-WebSocket-Key: dGhlIHNhbXBsZSBub25jZQ==\r\nAuthorization: Bearer ' + session + '\r\n\r\n');
    const until = async f => { for (let i = 0; i < 200; i++) { if (f()) return; await new Promise(d => setTimeout(d, 10)); } assert.fail('nothing came'); }; await until(() => all.includes('"t":"me"')); assert(all.includes('s3pPLMBiTxaQ9kYGzzhZRbK+xOo=')); all = Buffer.alloc(0); return { raw, until, has: x => all.includes(x), ended: () => end }; };
  let l = await line(); const m = Buffer.from('{"t":"buy","n":7,"skin":"Mũ"}');
  for (const b of Buffer.concat([frame(1, m.subarray(0, 24)), frame(0x89, 'hi'), frame(0, m.subarray(24, 26)), frame(0x80, m.subarray(26))])) l.raw.write(Buffer.from([b])); // byte by byte, a letter cut in two
  await l.until(() => l.has('{"t":"no","n":7,"why":"unknown"}')); assert(l.has(Buffer.from([0x8a, 2, 104, 105]))); l.raw.write(frame(0x88, [3, 232])); await l.until(() => l.has(Buffer.from([0x88, 2, 3, 232])) && l.ended());
  for (const [bytes, code] of [[Buffer.from([0x81, 2, 104, 105]), 1002], [frame(0x81, [0xff, 0xfe]), 1007], [frame(0x80, 'x'), 1002], [frame(0xC1, 'x'), 1002], [Buffer.from([0x81, 255, 0, 0, 0, 1, 0, 0, 0, 0]), 1009]]) { l = await line(); l.raw.write(bytes); await l.until(() => l.has(Buffer.from([0x88, 2, code >> 8, code & 255])) && l.ended()); }
});

test('the token of an old identity, with real signatures', async () => {
  const rsa = { name: 'RSASSA-PKCS1-v1_5', hash: 'SHA-256' }, make = () => crypto.subtle.generateKey({ ...rsa, modulusLength: 2048, publicExponent: new Uint8Array([1, 0, 1]) }, true, ['sign', 'verify']), k = await make(), other = await make(); let asked = 0, up = true;
  const jwk = { ...await crypto.subtle.exportKey('jwk', k.publicKey), kid: 'one' }, keys = http.createServer((q, a) => { asked++; a.writeHead(up ? 200 : 500, { 'Cache-Control': 'public, max-age=100' }); a.end(JSON.stringify({ keys: [jwk] })); }).listen(0, '127.0.0.1'); await new Promise(d => keys.on('listening', d));
  const at = await serve(0, ':memory:', { check: undefined, FIREBASE_PROJECT: 'proj', FIREBASE_KEYS: 'http://127.0.0.1:' + keys.address().port, OLD_UNTIL: Date.now() }), part = v => Buffer.from(JSON.stringify(v)).toString('base64url'), now = Date.now() / 1000;
  const token = async (more = {}, head = {}, key = k) => { const t = part({ alg: 'RS256', kid: 'one', ...head }) + '.' + part({ aud: 'proj', iss: 'https://securetoken.google.com/proj', sub: 'me', auth_time: now - 1000, exp: now + 1000, ...more }); return t + '.' + Buffer.from(await crypto.subtle.sign(rsa, key.privateKey, Buffer.from(t))).toString('base64url'); };
  const x = await open(at, (await signIn(at, 'a')).session), link = token => x.ask({ t: 'link', token, own: ['Tet'] }), good = await token(), [h, , sig] = good.split('.'), say = console.error; console.error = () => { };
  up = false; eq((await link(good)).why, 'busy'); up = true;
  for (const t of ['', 'x', '..', 'a.b.c', 'null.null.null', good + '.x', good.slice(0, -8) + 'AAAAAAAA', h + '.' + part({ aud: 'proj', sub: 'you' }) + '.' + sig, part({ alg: 'none', kid: 'one' }) + '.' + good.split('.')[1] + '.', await token({}, { alg: 'HS256' }), await token({}, { kid: 'two' }), await token({}, {}, other), await token({ aud: 'other' }), await token({ iss: 'https://securetoken.google.com/other' }), await token({ exp: now - 1 }), await token({ sub: '' }), await token({ auth_time: undefined })]) eq((await link(t)).why, 'token', t);
  eq((await link(good)).old, true); eq((await x.next('bag')).own, ['Tet']); eq(asked, 2); console.error = say; keys.close(); keys.closeAllConnections(); at.close(); // once failed, then kept
});

test('admin', async () => {
  const { session } = await signIn(s, 'bad'), x = await open(s, session), id = (await x.next('me')).id, admin = (m, key = 'local') => post(s, '/admin', m, { Authorization: 'Bearer ' + key });
  for (const k of ['', 'x', 'undefined']) eq((await admin({ do: 'stats' }, k))[0], 401); eq((await admin({ do: 'x' }))[0], 400); eq((await admin('{'))[0], 400);
  const [, st] = await admin({ do: 'stats' }); assert(st.sockets >= 1 && st.answer.accounts > 3 && st.answer.rows > 10 && st.answer.messages > 10);
  const run = (...a) => new Promise(done => execFile(process.execPath, [new URL('../admin.js', import.meta.url).pathname.slice(1), ...a], { env: { ...process.env, SITE: s.url, ADMIN_KEY: 'local' } }, (e, out) => done(out)));
  assert.match(await run('look', id), /ledger/); assert.match(await run('save'), /waiting: 0/); await run('ban', id); eq(await x.closed, 4003); eq(await status(s, '/play?v=1', { Authorization: 'Bearer ' + session }), 403);
  const v = secret(); eq(await post(s, '/login', { code: await browser(s, 'bad', v), verifier: v, port }), [403, { why: 'banned' }]);
  const none = await serve(0, ':memory:', { ADMIN_KEY: '' }); eq((await post(none, '/admin', { do: 'stats' }, { Authorization: 'Bearer ' }))[0], 401); none.close();
});

test('the whole database goes back to an earlier moment', async () => {
  const store = s.room.ctx.storage, told = [], gone = new Promise(done => s.room.ctx.abort = done); store.getBookmarkForTime = async at => 'mark of ' + at; store.onNextSessionRestoreBookmark = async b => { told.push(b); return 'before'; };
  const admin = m => post(s, '/admin', m, { Authorization: 'Bearer local' }), hour = 36e5, now = Date.now();
  for (const at of [undefined, null, 'x', now + hour, now - 31 * 24 * hour]) eq((await admin({ do: 'back', at }))[0], 400); eq(told, []);
  const r = await admin({ do: 'back', at: now - hour }); eq([r[0], r[1].answer, told], [200, { bookmark: 'before' }, ['mark of ' + (now - hour)]]); await gone;
  eq((await admin({ do: 'back', bookmark: 'before' }))[0], 200); eq(told[1], 'before'); await new Promise(d => setTimeout(d, 600));
});

test('the others hear that somebody has signed in, and out', async () => {
  const a = await signIn(s, 'many'), x = await open(s, a.session); eq((await x.next('me')).sessions, 1); const b = await signIn(s, 'many'); eq((await x.next('sessions')).n, 2);
  const y = await open(s, b.session); eq((await y.ask({ t: 'out', me: true })).t, 'ok'); eq((await x.next('sessions')).n, 1); x.ws.close();
});

test('the pages', async () => { for (const [p, has] of [['/', 'https://github.com/namdev26/pet-desktop'], ['/rieng-tu', 'Người giữ server']]) { const r = await fetch(s.url + p); eq(r.status, 200); assert((await r.text()).includes(has)); eq((await fetch(s.url + p, { method: 'HEAD' })).status, 200); } });
