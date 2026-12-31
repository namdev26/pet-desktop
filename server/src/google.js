// What Google says about somebody: the sign-in with the account, and the tokens of the old Firebase identities.
export const clock = env => env.now ? env.now() : Date.now(); // env.now and env.check are functions, only local.js can pass those
const bytes = s => Uint8Array.from(atob(s.replace(/-/g, '+').replace(/_/g, '/')), c => c.charCodeAt(0));
const read = s => JSON.parse(new TextDecoder().decode(bytes(s)));
const wait = () => AbortSignal.timeout(10e3);

export const authUrl = env => env.GOOGLE_AUTH || 'https://accounts.google.com/o/oauth2/v2/auth';

// { sub } or { why }
export async function swap(env, { code, verifier, port }) {
  try {
    const r = await fetch(env.GOOGLE_TOKEN || 'https://oauth2.googleapis.com/token', {
      method: 'POST', signal: wait(),
      body: new URLSearchParams({ grant_type: 'authorization_code', code, code_verifier: verifier, client_id: env.GOOGLE_ID, client_secret: env.GOOGLE_SECRET, redirect_uri: 'http://127.0.0.1:' + port + '/' }),
    });
    if (r.status === 400) return { why: 'code' };
    // straight from Google over TLS, so its signature needs no check
    const t = read((await r.json()).id_token.split('.')[1]);
    const good = (t.iss === 'https://accounts.google.com' || t.iss === 'accounts.google.com') && t.aud === env.GOOGLE_ID && t.exp * 1000 > clock(env) && typeof t.sub === 'string' && t.sub !== '';
    return good ? { sub: t.sub } : { why: 'google' };
  } catch (e) { console.error(String(e)); return { why: 'google' }; }
}

let keys = [], until = 0;
// { uid, since } of a Firebase ID token, null when it is not good. Throws when Google's keys cannot be had.
export async function firebase(env, token) {
  if (env.check) return env.check(token);
  let head, body, sign; const part = token.split('.'), now = clock(env);
  try { head = read(part[0]); body = read(part[1]); sign = bytes(part[2]); } catch (e) { return null; }
  if (part.length !== 3 || head?.alg !== 'RS256' || !env.FIREBASE_PROJECT) return null;
  if (now >= until) {
    const r = await fetch(env.FIREBASE_KEYS || 'https://www.googleapis.com/service_accounts/v1/jwk/securetoken@system.gserviceaccount.com', { signal: wait() });
    if (!r.ok) throw Error('keys ' + r.status);
    keys = (await r.json()).keys; until = now + 1000 * (/max-age=(\d+)/.exec(r.headers.get('Cache-Control'))?.[1] ?? 0);
  }
  const jwk = keys.find(k => k.kid === head.kid); if (!jwk) return null;
  const rsa = { name: 'RSASSA-PKCS1-v1_5', hash: 'SHA-256' }, key = await crypto.subtle.importKey('jwk', { kty: jwk.kty, n: jwk.n, e: jwk.e }, rsa, false, ['verify']);
  if (!await crypto.subtle.verify(rsa, key, sign, new TextEncoder().encode(part[0] + '.' + part[1]))) return null;
  const good = body.aud === env.FIREBASE_PROJECT && body.iss === 'https://securetoken.google.com/' + env.FIREBASE_PROJECT && body.exp * 1000 > now && typeof body.sub === 'string' && body.sub !== '' && body.sub.length <= 128 && body.auth_time > 0;
  return good ? { uid: body.sub, since: body.auth_time * 1000 } : null;
}
