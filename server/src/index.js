// The door: pages, the way to Google and back, and on to the room. Keeps nothing.
import { authUrl, swap } from './google.js';
import { sha } from './game.js';
import { home, privacy } from './pages.js';
export { Room } from './room.js';

const page = html => new Response(html, { headers: { 'Content-Type': 'text/html; charset=utf-8', 'Content-Security-Policy': "default-src 'none'; style-src 'unsafe-inline'", 'X-Content-Type-Options': 'nosniff', 'Referrer-Policy': 'no-referrer' } });
const answer = (status, value) => Response.json(value, { status, headers: { 'Cache-Control': 'no-store' } });
const key = s => typeof s === 'string' && /^[A-Za-z0-9_-]{43,128}$/.test(s), port = n => Number.isInteger(n) && n >= 1024 && n <= 65535;

export default {
  async fetch(request, env) {
    const url = new URL(request.url), way = (request.method === 'HEAD' ? 'GET' : request.method) + ' ' + url.pathname;
    const room = (path, init) => env.ROOM.get(env.ROOM.idFromName('all'), { locationHint: 'apac-se' }).fetch(new Request('https://room' + path, init));

    if (way === 'GET /') return page(home);
    if (way === 'GET /rieng-tu') return page(privacy);

    if (way === 'GET /login') {
      const q = url.searchParams;
      if (!port(+q.get('port')) || !key(q.get('state')) || !key(q.get('challenge'))) return new Response('?', { status: 400 });
      return new Response(null, { status: 302, headers: { 'Cache-Control': 'no-store', 'Referrer-Policy': 'no-referrer', Location: authUrl(env) + '?' + new URLSearchParams({
        response_type: 'code', client_id: env.GOOGLE_ID, scope: 'openid', redirect_uri: 'http://127.0.0.1:' + +q.get('port') + '/', state: q.get('state'), code_challenge: q.get('challenge'), code_challenge_method: 'S256', prompt: 'select_account' }) } });
    }

    if (way === 'POST /login') {
      const m = await read(request);
      if (typeof m?.code !== 'string' || m.code === '' || m.code.length > 2048 || !key(m.verifier) || !port(m.port)) return answer(400, { why: 'code' });
      try {
        if ((await (await room('/try', { method: 'POST', body: request.headers.get('CF-Connecting-IP') || '' })).json()).busy) return answer(403, { why: 'busy' });
        const who = await swap(env, m);
        if (who.why) return answer(who.why === 'code' ? 400 : 401, who);
        const r = await room('/session', { method: 'POST', body: who.sub });
        return answer(r.status, await r.json());
      } catch (e) { console.error(e); return answer(403, { why: 'busy' }); } // the room cannot write or is not there, most likely the free limits of today are used up
    }

    if (way === 'GET /play') {
      if (!(+url.searchParams.get('v') >= 1) || request.headers.get('Upgrade')?.toLowerCase() !== 'websocket') return new Response(null, { status: 426 });
      return room('/play', { headers: { Upgrade: 'websocket', Authorization: request.headers.get('Authorization') || '' } });
    }

    if (way === 'POST /admin') {
      // hashes, so that the time it takes tells nothing about the key
      if (!env.ADMIN_KEY || await sha(request.headers.get('Authorization') || '') !== await sha('Bearer ' + env.ADMIN_KEY)) return new Response(null, { status: 401 });
      const r = await room('/admin', { method: 'POST', body: JSON.stringify(await read(request) ?? {}) });
      return answer(r.status, await r.json());
    }
    return new Response(null, { status: 404 });
  },
};

async function read(request) {
  if (+request.headers.get('Content-Length') > 8192) return null;
  try { const text = await request.text(); return text.length > 8192 ? null : JSON.parse(text); } catch (e) { return null; }
}
