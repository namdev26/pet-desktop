// SITE=https://... ADMIN_KEY=... node admin.js stats | save (all bags, right before a new version) | find <name, id or uid> | look <id> | ban <id> | unban <id>
//   back <time here, like "2027-01-05 14:30"> puts everything back to that moment, for everybody. undo <bookmark> takes that back
const [what, x = ''] = process.argv.slice(2), { SITE, ADMIN_KEY } = process.env;
if (!what || !SITE || !ADMIN_KEY) { console.log('SITE=https://... ADMIN_KEY=... node admin.js stats | save | find <name, id or uid> | look <id> | ban <id> | unban <id> | back <time> | undo <bookmark>'); process.exit(1); }
const r = await fetch(new URL('/admin', SITE), { method: 'POST', headers: { Authorization: 'Bearer ' + ADMIN_KEY }, body: JSON.stringify(what === 'back' ? { do: 'back', at: Date.parse(x) } : what === 'undo' ? { do: 'back', bookmark: x } : { do: what, id: x, text: x }) });
if (what === 'back') console.log('back to ' + new Date(x));
console.dir(r.headers.get('Content-Type')?.includes('json') ? await r.json() : r.status, { depth: null, maxArrayLength: null });
if (!r.ok) process.exitCode = 1;
