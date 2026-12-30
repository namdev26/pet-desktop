// A small stand-in for the Firebase Realtime Database that obeys docs/firebase-rules.json, to try the network code without the real one.
// node test/Server.js <port> <rules.json>      Guilds.cs talks to it. POST /~rules swaps the rules, POST /~shift moves the clock.
const http = require('http'), fs = require('fs');
let rules = JSON.parse(fs.readFileSync(process.argv[3], 'utf8')).rules, db = null, shift = 0, users = 0;
const listeners = new Set(), steps = p => p.split('/').filter(Boolean), clock = () => Date.now() + shift;
String.prototype.matches = function (r) { return r.test(this); };
const at = (tree, path) => path.reduce((n, k) => n && typeof n === 'object' ? n[k] ?? null : null, tree) ?? null;
class Snap {
  constructor(tree, path) { this.t = tree; this.p = path; }
  val() { const v = at(this.t, this.p); return v; }
  exists() { return this.val() !== null; }
  child(p) { if (String(p).includes('null')) throw Error('null in a path'); return new Snap(this.t, this.p.concat(steps(p))); }
  parent() { return new Snap(this.t, this.p.slice(0, -1)); }
  hasChildren(k) { const v = this.val(); return v !== null && typeof v === 'object' && k.every(x => v[x] !== undefined); }
  isString() { return typeof this.val() === 'string'; } isNumber() { return typeof this.val() === 'number'; } isBoolean() { return typeof this.val() === 'boolean'; }
}
const cache = {};
function test(rule, vars, auth, before, after, path, now) {
  if (rule === undefined) return undefined;
  if (typeof rule === 'boolean') return rule;
  const names = Object.keys(vars), key = names.join() + '#' + rule;
  const f = cache[key] ??= new Function('auth', 'data', 'newData', 'root', 'now', ...names, 'return (' + rule + ')');
  try { return f(auth, new Snap(before, path), new Snap(after, path), new Snap(before, []), now, ...names.map(n => vars[n])) === true; } catch (e) { return false; } // an error in a rule is a no
}
// the rule for the next step, and what its $name stands for
function down(node, key, vars) {
  if (!node) return [undefined, vars];
  if (node[key] !== undefined && !key.startsWith('.')) return [node[key], vars];
  const wild = Object.keys(node).find(k => k.startsWith('$'));
  return wild ? [node[wild], { ...vars, [wild]: key }] : [undefined, vars];
}
function allowed(kind, path, auth, before, after, now) {
  let node = rules, vars = {};
  for (let i = 0; ; i++) {
    if (node && test(node[kind], vars, auth, before, after, path.slice(0, i), now)) return true;
    if (i === path.length || !node) return false;
    [node, vars] = down(node, path[i], vars);
  }
}
function valid(path, auth, before, after, now) {
  let node = rules, vars = {};
  const good = (n, v, p) => !n || at(after, p) === null || test(n['.validate'], v, auth, before, after, p, now) !== false;
  for (let i = 0; i < path.length; i++) { if (!good(node, vars, path.slice(0, i))) return false; [node, vars] = down(node, path[i], vars); }
  const below = (n, v, p) => {
    if (!good(n, v, p)) return false;
    const here = at(after, p);
    return here === null || typeof here !== 'object' || Object.keys(here).every(k => { const [m, w] = down(n, k, v); return below(m, w, p.concat(k)); });
  };
  return below(node, vars, path);
}
const real = (v, now) => v === null || typeof v !== 'object' ? v : v['.sv'] === 'timestamp' ? now : Object.fromEntries(Object.entries(v).map(([k, x]) => [k, real(x, now)]).filter(([, x]) => x !== null));
function put(tree, path, v) {
  if (path.length === 0) return v !== null && typeof v === 'object' && Object.keys(v).length === 0 ? null : v;
  const d = tree && typeof tree === 'object' ? { ...tree } : {}, c = put(d[path[0]] ?? null, path.slice(1), v);
  if (c === null) delete d[path[0]]; else d[path[0]] = c;
  return Object.keys(d).length ? d : null;
}
function tell(changes) {
  for (const l of listeners) {
    const mine = changes.filter(([p]) => l.path.every((k, i) => i >= p.length || p[i] === k));
    if (!mine.length) continue;
    if (mine.some(([p]) => p.length <= l.path.length)) l.out('put', { path: '/', data: at(db, l.path) });
    else if (mine.length === 1) l.out('put', { path: '/' + mine[0][0].slice(l.path.length).join('/'), data: mine[0][1] });
    else l.out('patch', { path: '/', data: Object.fromEntries(mine.map(([p, v]) => [p.slice(l.path.length).join('/'), v])) });
  }
}
http.createServer((q, a) => {
  let body = ''; q.on('data', d => body += d); q.on('end', () => {
    const now = clock(), u = new URL(q.url, 'http://x');
    a.setHeader('Date', new Date(now).toUTCString());
    const say = (n, v) => { a.statusCode = n; a.end(v === undefined ? '' : JSON.stringify(v)); };
    if (u.pathname === '/~rules') { rules = JSON.parse(body).rules; return say(200, true); }
    if (u.pathname === '/~shift') { shift += +body; return say(200, true); }
    if (u.pathname === '/~all') return say(200, db);
    if (u.pathname === '/signUp') { const id = 'user' + String.fromCharCode(65 + users++); return say(200, { localId: id, idToken: id, refreshToken: 'r' + id, expiresIn: '3600' }); }
    if (u.pathname === '/token') { const id = new URLSearchParams(body).get('refresh_token').slice(1); return say(200, { id_token: id, refresh_token: 'r' + id, expires_in: '3600' }); }
    const path = steps(decodeURIComponent(u.pathname.replace(/\.json$/, ''))), auth = u.searchParams.get('auth') ? { uid: u.searchParams.get('auth') } : null, no = () => say(401, { error: 'Permission denied' });
    if (q.method === 'GET') {
      if (!allowed('.read', path, auth, db, db, now)) return no();
      const v = at(db, path);
      if (q.headers.accept !== 'text/event-stream') return say(200, u.searchParams.has('shallow') && v ? Object.fromEntries(Object.keys(v).map(k => [k, true])) : v);
      a.writeHead(200, { 'Content-Type': 'text/event-stream' });
      const l = { path, out: (e, d) => a.write('event: ' + e + '\ndata: ' + JSON.stringify(d) + '\n\n') };
      l.out('put', { path: '/', data: v }); listeners.add(l); a.on('close', () => listeners.delete(l)); return;
    }
    const v = q.method === 'DELETE' ? null : real(JSON.parse(body), now);
    // null is a deletion and gets lost in real(), so the keys come from what was sent
    const changes = q.method === 'PATCH' ? Object.keys(JSON.parse(body)).map(k => [path.concat(steps(k)), v[k] ?? null]) : [[path, v]];
    let after = db; for (const [p, x] of changes) after = put(after, p, x);
    for (const [p] of changes) if (!allowed('.write', p, auth, db, after, now) || !valid(p, auth, db, after, now)) { console.log('no: ' + auth?.uid + ' ' + q.method + ' ' + p.join('/')); return no(); }
    db = after; tell(changes); a.statusCode = 204; a.end();
  });
}).listen(+process.argv[2], '127.0.0.1', () => console.log('ready'));
