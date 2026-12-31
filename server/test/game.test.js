import test from 'node:test';
import assert from 'node:assert/strict';
import { World, rules, day, hour } from './world.js';
import { giant, start } from '../src/game.js';

const eq = assert.deepEqual, plenty = Object.fromEntries(rules.species.map(s => [s.name, 1000])), key = i => 'key-of-a-present-' + i;
const bite = (id, more) => ({ t: 'bite', id, calm: 0, king: false, ...more });
const quietly = async work => { const say = console.error; console.error = () => { }; try { return await work(); } finally { console.error = say; } };
// a start that is `ago` seconds in the past
function round(w, ago = 100) { let slot = Math.floor(w.time / 450e3) + 1; const r = start(slot); w.time = (r + ago) * 1000; return r; }

test('the first message is me, with everything in it', async () => {
  const w = new World(); eq(w.game.signIn('g', 's'), { fresh: true }); eq(w.game.signIn('g', 's2'), { fresh: false });
  const l = w.open('s'), me = l.got[0];
  eq(l.got.length, 1); eq(me.t, 'me'); eq(me.sessions, 2); eq(me.linked, null); eq(me.old, false); eq(me.keep, {}); eq(me.notices, []); eq(me.now, w.time);
  eq(me.bag, { fish: {}, own: [], dried: 0, today: 0, left: 500 }); assert(me.cast.need >= 32 && me.cast.need <= 72); eq(me.cast.ago, 0);
});

test('fishing: a whole round', async () => {
  const w = new World(), l = await w.person('a'), c = w.bag(l).cast; w.time = c.at + c.need * 1000; w.queue = [.5, 0, 1 - 1e-9, .5];
  const b = await w.ask(l, bite(c.id));
  eq([b.t, b.fish, b.kg, b.heavy, b.ago], ['bite', 'Cá lòng tong', .1, 14, 0]);
  w.pass(14 / 1.7); w.queue = [.25]; const from = l.got.length; await w.ask(l, { t: 'land', id: c.id });
  const [bag, cast] = l.got.slice(from);
  eq(bag, { t: 'bag', fish: { 'Cá lòng tong': [1, .1, 1] }, own: [], dried: 3, today: 1, left: 499 });
  eq([cast.t, cast.need, cast.ago], ['cast', 42, -5.5]); assert(cast.id !== c.id);
});

test('fishing: ranks, worth and how heavy', async () => {
  for (const [r, rank] of [[.0003, 4], [.005, 3], [.1, 2], [.5, 1], [.9, 0]]) {
    const w = new World(), l = await w.person('a'), b = await w.fish(l, r), s = rules.species.find(s => s.name === b.fish);
    eq(s.rank, rank); assert(b.kg >= s.least && b.kg <= s.most); assert(b.heavy >= 6 + 5 * rank && b.heavy <= 12 + 5 * rank);
    eq(w.bag(l).dried, s.worth); eq((w.bag(l).cast.at - w.time) / 1000, rank > 2 ? 9 : 5.5);
  }
});

test('attack: biting and landing too early, again and again', async () => {
  const w = new World(), l = await w.person('a'); await w.fish(l); const c = w.bag(l).cast; // a new one, 5.5 s from now
  w.time = c.at; let a = await w.ask(l, bite(c.id)); eq([a.t, a.id], ['wait', c.id]); assert(Math.abs(a.s - (c.need - 3)) < .11);
  w.time = c.at + c.need * 1000 - 3100; eq((await w.ask(l, bite(c.id))).t, 'wait');
  const b = await w.ask(l, bite(c.id)); eq(b.t, 'bite'); // 1.1 seconds early is the clock of the other one
  a = await w.ask(l, { t: 'land', id: c.id }); eq(a.t, 'wait'); assert(a.s > 0);
  eq(w.bag(l).today, 1);
  w.pass(a.s); await w.ask(l, { t: 'land', id: c.id }); eq(w.bag(l).today, 2);
});

test('attack: the same cast again is the same fish, and landing it twice is one', async () => {
  const w = new World(), l = await w.person('a'), c = w.bag(l).cast; w.pass(200);
  const strip = b => ({ ...b, ago: 0 }), b = strip(await w.ask(l, bite(c.id)));
  for (let i = 0; i < 5; i++) eq(strip(await w.ask(l, bite(c.id, { calm: 1 }))), b);
  w.pass(30); await w.ask(l, { t: 'land', id: c.id }); w.pass(30);
  eq((await w.ask(l, { t: 'land', id: c.id })).t, 'cast'); eq(w.bag(l).today, 1);
});

test('attack: landing what did not bite, and a cast of somebody else', async () => {
  const w = new World(), a = await w.person('a'), b = await w.person('b'); w.pass(500);
  eq((await w.ask(a, { t: 'land', id: w.bag(a).cast.id })).t, 'cast');
  const c = w.bag(b).cast; await w.ask(b, bite(c.id)); w.pass(60);
  eq((await w.ask(a, { t: 'land', id: c.id })).id, w.bag(a).cast.id); eq((await w.ask(a, bite(c.id))).t, 'cast');
  eq([w.bag(a).today, w.bag(b).today], [0, 0]);
});

test('attack: a calm pond is only believed when there was time for it', async () => {
  // .02 is a rare one only with luck above 2.67, so with calm above .56
  for (const [over, calm, rank] of [[0, 1, 2], [20, 1, 2], [42, 1, 3], [42, 0, 2], [1000, .5, 2]]) {
    const w = new World(), l = await w.person('a'), c = w.bag(l).cast; w.time = c.at + (c.need + over) * 1000 - 1000; w.queue = [.02];
    const b = await w.ask(l, bite(c.id, { calm })); eq(rules.species.find(s => s.name === b.fish).rank, rank, over + ' ' + calm);
  }
});

test('attack: king only after a giant of the last 72 hours', async () => {
  const w = new World(), l = await w.person('a'), rank = async king => { const c = w.bag(l).cast; w.time = Math.max(w.time, c.at + c.need * 1000 - 1000); w.queue = [.01]; const b = await w.ask(l, bite(c.id, { king })); w.pass(30); await w.ask(l, { t: 'land', id: c.id }); return rules.species.find(s => s.name === b.fish).rank; };
  eq(await rank(true), 2);
  eq((await w.ask(l, { t: 'giant', n: 1, round: round(w) })).t, 'ok');
  eq(await rank(true), 3); eq(await rank(false), 2);
  w.pass(72 * 3600); eq(await rank(true), 2);
});

test('attack: more than 500 a day. The next day begins in Vietnam', async () => {
  const w = new World(), l = await w.person('a'); w.time = Date.UTC(2027, 0, 4, 17); // midnight there
  for (let i = 0; i < 500; i++) eq((await w.fish(l)).t, 'bite');
  eq(l.got.findLast(m => m.t === 'bag').left, 0);
  const f = await w.fish(l), next = Date.UTC(2027, 0, 5, 17);
  eq(f.t, 'full'); assert(Math.abs(f.s - (next - w.time) / 1000) < .2); eq(w.bag(l).today, 500);
  w.time = next - 2000; eq((await w.fish(l)).t, 'full'); w.time = next; eq((await w.fish(l)).t, 'bite');
  eq(w.bag(l).today, 1);
});

test('two computers: one line, both see it', async () => {
  const w = new World(), a = await w.person('a'); w.game.signIn('g-a', 'a-2'); const b = w.open('a-2'), c = w.bag(a).cast; w.pass(200);
  await w.ask(a, bite(c.id)); eq(b.got.at(-1).t, 'bite'); w.pass(30); await w.ask(b, { t: 'land', id: c.id });
  eq(a.got.at(-1).t, 'cast'); eq(a.got.at(-2).today, 1); eq(w.bag(a).today, 1);
  const late = w.open('a-1'); eq(late.got.length, 1); w.pass(200); await w.ask(a, bite(w.bag(a).cast.id)); eq(w.open('a-1').got.map(m => m.t), ['me', 'bite']);
});

test('clothes: price, once, never without fish', async () => {
  const w = new World(), l = await w.person('a'), buy = { t: 'buy', n: 5, skin: 'Straw' };
  eq(await w.ask(l, buy), { t: 'no', n: 5, why: 'poor' });
  w.put(l, { 'Cá lòng tong': 50, 'Cá lóc': 14 }); eq((await w.ask(l, buy)).why, 'poor'); eq(w.have(l, 'Cá lòng tong'), 50); // nothing of it is taken
  w.put(l, { 'Cá lóc': 1 }); eq(await w.ask(l, buy), { t: 'ok', n: 5 });
  eq([w.have(l, 'Cá lòng tong'), w.have(l, 'Cá lóc'), w.bag(l).own], [10, 0, ['Straw']]); eq(w.kept(l), w.bag(l));
  w.put(l, plenty); const before = structuredClone(w.bag(l)); eq((await w.ask(l, buy)).why, 'had'); eq(w.bag(l), before);
  for (const skin of ['None', 'Cap', '__proto__', 'constructor', null, 3, undefined, ['Straw']]) eq((await w.ask(l, { ...buy, skin })).why, 'unknown');
  eq(w.bag(l), before);
});

test('a guild costs what it costs', async () => {
  const w = new World(), l = await w.person('a'), pay = { t: 'pay', n: 1, what: 'guild' };
  eq((await w.ask(l, pay)).why, 'poor'); w.put(l, { 'Cá rô': 31, 'Cá hồng': 10, 'Cá deadline': 1 });
  eq((await w.ask(l, pay)).t, 'ok'); eq([w.have(l, 'Cá rô'), w.have(l, 'Cá hồng'), w.have(l, 'Cá deadline')], [1, 0, 0]);
  eq((await w.ask(l, pay)).why, 'poor'); eq((await w.ask(l, { ...pay, what: 'x' })).why, 'unknown');
});

test('a present: from one bag into the other, with a notice', async () => {
  const w = new World(), a = await w.person('a'), b = await w.person('b'); await w.ask(a, { t: 'name', name: 'Mun' }); w.put(a, { 'Cá rô': 7 });
  eq(await w.ask(a, { t: 'give', n: 2, key: key(1), to: 'b', fish: 'Cá rô', count: 5 }), { t: 'ok', n: 2 });
  eq([w.have(a, 'Cá rô'), w.have(b, 'Cá rô')], [2, 5]); eq(w.bag(b).fish['Cá rô'], [0, 0, 5]); eq(b.got.at(-2).fish['Cá rô'], [0, 0, 5]);
  const { id, ...n } = b.got.at(-1); eq(n, { t: 'notice', what: 'fish', from: 'a', name: 'Mun', fish: 'Cá rô', n: 5, at: w.time });
  const again = w.open('b-1').got[0].notices; eq(again.length, 1); eq(again[0].id, id); eq(again[0].fish, 'Cá rô');
  await w.ask(a, { t: 'seen', ids: [id] }); eq(w.open('b-1').got[0].notices.length, 1); // not theirs
  await w.ask(b, { t: 'seen', ids: [id] }); eq(w.open('b-1').got[0].notices, []);
});

test('a present to somebody who is not there, and is not in memory', async () => {
  const w = new World(); let a = await w.person('a'), b = await w.person('b'); w.put(a, plenty); w.put(b, { 'Cá rô': 3 }); await w.fish(a); const mine = w.have(a, 'Cá rô');
  while (w.game.rest()); w.restart(); a = w.open('a-1'); eq(w.game.known.has(b.account), false);
  await w.ask(a, { t: 'give', n: 2, key: key(1), to: 'b', fish: 'Cá rô', count: 5 }); eq([w.have(b, 'Cá rô'), w.kept(b).fish['Cá rô'][2], w.have(a, 'Cá rô')], [8, 8, mine - 5]);
});

test('a present loses no common fish that is not written yet, on either side', async () => {
  const w = new World(); let a = await w.person('a'), b = await w.person('b'); w.put(a, { 'Cá rô': 5 });
  await w.fish(a); await w.fish(b); await w.fish(b); eq(w.kept(a).today, 0); eq(w.game.dirty.size, 2);
  await w.ask(a, { t: 'give', n: 2, key: key(1), to: 'b', fish: 'Cá rô', count: 5 }); eq(w.game.dirty.size, 0);
  const [x, y] = [structuredClone(w.bag(a)), structuredClone(w.bag(b))]; w.restart(); eq([w.bag(a), w.bag(b)], [x, y]); eq([x.today, y.today], [1, 2]);
});

test('attack: the same present again, also after a restart', async () => {
  const w = new World(); let a = await w.person('a'); const b = await w.person('b'), g = { t: 'give', n: 2, key: key(1), to: 'b', fish: 'Cá rô', count: 5 }; w.put(a, { 'Cá rô': 50 });
  for (let i = 0; i < 3; i++) eq((await w.ask(a, g)).t, 'ok');
  w.restart(); a = w.open('a-1'); eq((await w.ask(a, { ...g, n: 9, count: 20 })).t, 'ok');
  eq([w.have(a, 'Cá rô'), w.have(b, 'Cá rô')], [45, 5]); eq(w.open('b-1').got[0].notices.length, 1);
  w.put(b, { 'Cá rô': 5 }); eq((await w.ask(w.open('b-1'), { ...g, to: 'a' })).t, 'ok'); eq(w.have(a, 'Cá rô'), 50); // the key of somebody else is another key
});

test('attack: presents of nothing, of less than nothing, of too much', async () => {
  const w = new World(), a = await w.person('a'), b = await w.person('b'), g = { t: 'give', n: 2, to: 'b', fish: 'Cá rô', count: 5 }; let i = 0;
  const why = async m => (await w.ask(a, { ...g, key: key(++i), ...m })).why; w.put(a, { 'Cá rô': 60, 'Cá voi KPI': 2 });
  for (const count of [0, -1, -5, 1.5, 1e-9, 1e308, 100, null, '5', [5], true, {}]) eq(await why({ count }), 'unknown', String(count));
  eq((await w.ask(a, '{"t":"give","n":2,"key":"' + key(++i) + '","to":"b","fish":"Cá rô","count":1e999}')).why, 'unknown'); // infinity
  eq(await why({ count: undefined }), 'unknown'); eq(await why({ count: 61 }), 'poor');
  for (const fish of ['Cá', '__proto__', 'constructor', 'toString', '', null, 0, ['Cá rô'], 'Cá voi KPI']) eq(await why({ fish }), 'unknown', String(fish));
  for (const k of ['short', 'x'.repeat(65), 'with space in the key', 5, null]) eq(await why({ key: k }), 'unknown');
  for (const to of [null, 5, {}, ['b']]) eq(await why({ to }), 'unknown');
  for (const to of ['c', '', '__proto__', b.account, "' OR 1=1 --"]) eq(await why({ to }), 'nobody');
  eq(await why({ to: 'a' }), 'self'); eq([w.have(a, 'Cá rô'), w.have(b, 'Cá rô')], [60, 0]);
});

test('attack: a young account gives nothing, an old identity does', async () => {
  const w = new World({ oldUntil: Date.UTC(2027, 0, 4) }), a = await w.person('a', 2.9), b = await w.person('b', 0), g = { t: 'give', n: 2, key: key(1), to: 'b', fish: 'Cá rô', count: 5 }; w.put(a, { 'Cá rô': 60 });
  eq((await w.ask(a, g)).why, 'young'); w.pass(.11 * day / 1000); eq((await w.ask(a, g)).t, 'ok');
  w.game.signIn('g-o', 'o'); const o = w.open('o'); w.tokens.o = { uid: 'o', since: Date.UTC(2026, 11, 1) }; eq((await w.ask(o, { t: 'link', n: 1, token: 'o', own: [] })).old, true);
  w.put(o, { 'Cá rô': 60 }); eq((await w.ask(o, g)).t, 'ok');
});

test('attack: 200 fish and 5 clothes a day', async () => {
  const w = new World(), a = await w.person('a'), b = await w.person('b'); let i = 0; w.put(a, plenty);
  const fish = count => w.ask(a, { t: 'give', n: 2, key: key(++i), to: 'b', fish: 'Cá rô', count }), suit = skin => w.ask(a, { t: 'give', n: 2, key: key(++i), to: 'b', skin });
  await fish(99); await fish(99); eq((await fish(3)).why, 'limit'); eq((await fish(2)).t, 'ok'); eq((await fish(1)).why, 'limit'); eq(w.have(b, 'Cá rô'), 200);
  for (const s of ['Winter', 'Straw', 'Rain', 'Chef', 'Tet']) eq((await suit(s)).t, 'ok'); eq((await suit('Bee')).why, 'limit');
  w.restart(); eq((await w.ask(w.open('a-1'), { t: 'give', n: 2, key: key(++i), to: 'b', fish: 'Cá rô', count: 1 })).why, 'limit');
  w.pass(day / 1000); eq((await w.ask(w.open('a-1'), { t: 'give', n: 2, key: key(++i), to: 'b', fish: 'Cá rô', count: 1 })).t, 'ok');
});

test('clothes as a present: paid in fish, and fish for who has them', async () => {
  const w = new World(), a = await w.person('a'), b = await w.person('b'), g = { t: 'give', n: 2, to: 'b', skin: 'Straw' }, price = rules.clothes.Straw;
  eq((await w.ask(a, { ...g, key: key(0) })).why, 'poor'); w.put(a, { 'Cá lòng tong': 80, 'Cá lóc': 30 });
  await w.ask(a, { ...g, key: key(1) }); eq(w.bag(b).own, ['Straw']); eq(b.got.at(-1).had, false); eq(w.have(b, 'Cá lóc'), 0); eq(w.bag(a).own, []);
  await w.ask(a, { ...g, key: key(2) }); eq(w.bag(b).own, ['Straw']); eq([b.got.at(-1).had, b.got.at(-1).skin], [true, 'Straw']);
  for (const f in price) eq([w.have(a, f), w.have(b, f)], [0, price[f]]);
  eq((await w.ask(a, { ...g, key: key(3), skin: '__proto__' })).why, 'unknown');
});

test('the giants are those of Giant.cs', () => {
  // the rounds come from the C# itself, see Rules in test/Test.cs
  for (const { slot, round, fish, weight, share } of rules.check) { eq(start(slot), round); eq(giant(round), { fish, kg: weight, share: Object.entries(share) }); }
});

test('a giant: in the book, the share in the stock, once', async () => {
  const w = new World(), l = await w.person('a'), r = round(w, 100), g = giant(r), ask = { t: 'giant', n: 3, round: r };
  eq((await w.ask(l, ask)).t, 'ok'); eq(w.bag(l).fish, { [g.fish]: [1, g.kg, 1], [g.share[0][0]]: [0, 0, 1], [g.share[1][0]]: [0, 0, 3] }); eq(w.kept(l), w.bag(l));
  eq((await w.ask(l, ask)).why, 'twice'); w.restart(); eq((await w.ask(w.open('a-1'), ask)).why, 'twice'); w.pass(1000); eq((await w.ask(w.open('a-1'), ask)).why, 'twice');
  eq(w.bag(l).fish[g.fish][0], 1); eq(w.bag(l).today, 0);
});

test('attack: giants that are none, too early, too late, too many', async () => {
  const w = new World(), l = await w.person('a'), r = round(w, 0), why = async round => { const a = await w.ask(l, { t: 'giant', n: 3, round }); return a.why ?? a.t; };
  for (const x of [r + 1, r - 1, r + .5, 0, -r, String(r), null, 1e300, NaN]) eq(await why(x), 'unknown', String(x));
  w.time = (r + 1) * 1000; eq(await why(r), 'early'); w.time = (r - 100) * 1000; eq(await why(r), 'early');
  w.time = (r + 240) * 1000; eq(await why(r), 'old'); w.time = (r + 4) * 1000; eq(await why(r), 'ok');
  w.time = Date.UTC(2027, 0, 5, 17); let n = 0, a; do a = await why(round(w, 60)); while (a === 'ok' && ++n < 100); eq([n, a], [64, 'limit']);
});

test('an old identity brings its clothes, once', async () => {
  const w = new World({ oldUntil: Date.UTC(2027, 0, 1) }), old = { uid: 'x', since: Date.UTC(2026, 11, 29) }; w.tokens = { x: old, y: { ...old, uid: 'y' }, z: { uid: 'z', since: Date.UTC(2027, 0, 1) } };
  const person = s => { w.game.signIn('g' + s, s); return w.open(s); }, link = (l, token, own = ['Straw', 'Bee', 'Straw', '__proto__', 'Hat', 5]) => w.ask(l, { t: 'link', n: 1, token, own });
  const a = person('a'); eq(await link(a, 'x'), { t: 'ok', n: 1, old: true }); eq(w.bag(a).own, ['Straw', 'Bee']); eq(w.bag(a).fish, {});
  eq((await link(a, 'x', ['Tet'])).t, 'ok'); eq((await link(a, 'y', ['Tet'])).why, 'had'); eq(w.bag(a).own, ['Straw', 'Bee']);
  const b = person('b'); eq((await link(b, 'x')).why, 'taken'); eq((await link(b, 'nothing')).why, 'token'); eq((await quietly(() => link(b, 'broken'))).why, 'busy');
  eq(await link(b, 'z'), { t: 'ok', n: 1, old: false }); eq(w.bag(b).own, []); // a new one has none to bring
  const d = person('c'); for (const own of [null, 'Straw', {}, Array(101).fill('Straw')]) eq((await w.ask(d, { t: 'link', n: 1, token: 'y', own })).why, 'unknown');
  await w.ask(a, { t: 'erase', n: 1 }); w.game.signIn('ga', 'a'); const c = w.open('a'); eq(await link(c, 'x'), { t: 'ok', n: 1, old: false }); eq(w.bag(c).own, []); // not again after erasing
  eq(w.open('a').got[0].linked, 'x');
});

test('erase leaves nothing but what others got', async () => {
  const w = new World(), a = await w.person('a'), b = await w.person('b'); w.put(a, plenty); w.put(b, plenty); await w.fish(a);
  await w.ask(a, { t: 'give', n: 1, key: key(1), to: 'b', fish: 'Cá rô', count: 1 }); await w.ask(b, { t: 'give', n: 1, key: key(1), to: 'a', fish: 'Cá rô', count: 1 }); await w.ask(a, { t: 'keep', n: 1, what: 'herd', rev: 0, text: 'x' });
  const from = a.got.length; await w.ask(a, { t: 'erase', n: 8 }); eq(a.got.slice(from), [{ t: 'ok', n: 8 }]); eq(a.code, 4001);
  for (const t of ['bag', 'session', 'keep', 'notice', 'gift', 'ledger']) eq(w.base.prepare('SELECT COUNT(*) n FROM ' + t + ' WHERE account = ?').get(a.account).n, 0, t);
  eq(w.base.prepare('SELECT COUNT(*) n FROM account').get().n, 1); eq(w.open('a-1'), 401); while (w.game.rest()); eq(w.game.signIn('g-a', 'n'), { fresh: true }); eq(w.bag(w.open('n')).fish, {});
  eq((await w.ask(b, { t: 'give', n: 1, key: key(2), to: 'a', fish: 'Cá rô', count: 1 })).why, 'nobody');
});

test('attack: erasing and signing in again does not start the day over', async () => {
  const w = new World(); let n = 0, rows = 0, r; w.game.turn();
  for (; n < 100 && !(r = w.game.signIn('g', 's' + n)).why; n++) { const l = w.open('s' + n), db = w.game.db, from = db.rows; for (let i = 0; i < 38; i++) await w.ask(l, { t: 'name', name: n + ' ' + i }); rows += db.rows - from; await w.ask(l, { t: 'erase', n: 1 }); }
  eq([n, r], [20, { why: 'busy' }]); eq(rows, 300); // a name is one row, and all the accounts of one person have the changes of one day
  eq(w.game.signIn('other', 'o'), { fresh: true }); w.pass(day / 1000); eq(w.game.signIn('g', 'next'), { fresh: true });
});

test('sessions: ten at most, 60 days, signing out', async () => {
  const w = new World(); for (let i = 0; i < 10; i++) { w.game.signIn('g', 's' + i); w.pass(1); } const lines = [0, 1, 9].map(i => w.open('s' + i));
  w.game.signIn('g', 's10'); eq([lines[0].code, lines[1].code], [4001, undefined]); eq([w.open('s0'), w.open('nothing')], [401, 401]); eq(w.open('s10').got[0].sessions, 10);
  await w.ask(lines[1], { t: 'out', n: 1, me: true }); eq(lines[1].code, 4001); eq(w.open('s1'), 401); eq(lines[2].code, undefined);
  await w.ask(lines[2], { t: 'out', n: 2 }); eq(lines[2].got.at(-1), { t: 'ok', n: 2 }); eq(w.open('s10'), 401); eq(w.open('s9').got[0].sessions, 1);
  w.pass(59 * 86400); assert(w.open('s9').account); w.pass(59 * 86400); assert(w.open('s9').account); w.pass(61 * 86400); eq(w.open('s9'), 401);
  w.game.rest(); eq(w.base.prepare('SELECT COUNT(*) n FROM session').get().n, 0);
});

test('a ban ends the line and the way back', async () => {
  const w = new World(), a = await w.person('a'); w.put(a, plenty); w.game.admin({ do: 'ban', id: a.account }); eq(a.code, 4003); eq(w.open('a-1'), 403); eq(w.game.signIn('g-a', 'n'), { why: 'banned' });
  const n = a.got.length; a.gone = false; await w.ask(a, { t: 'buy', n: 1, skin: 'Straw' }); eq(a.got.length, n); w.restart(); eq(w.open('a-1'), 403);
  w.game.admin({ do: 'unban', id: a.account }); assert(w.open('a-1').account); assert.throws(() => w.game.admin({ do: 'ban', id: '__proto__' })); assert.throws(() => w.game.admin({ do: 'x' }));
  await w.fish(w.open('a-1')); eq(w.kept(a).today, 0); eq(w.game.admin({ do: 'save' }), { waiting: 0 }); eq(w.kept(a).today, 1);
  eq(w.game.admin({ do: 'find', text: 'a' })[0].id, a.account); const look = w.game.admin({ do: 'look', id: a.account }); eq(look.ledger.map(l => l.what), ['unban', 'ban', 'link', 'in']); assert(!('google' in look));
});

test('attack: a flood ends the line, on all lines of an account together', async () => {
  const w = new World(), a = await w.person('a'); w.game.signIn('g-a', 'a-2'); const b = w.open('a-2'); w.pass(60);
  for (let i = 0; i < 20; i++) { await w.game.handle(a, '{}'); await w.game.handle(b, 'x'); } eq([a.code, b.code], [undefined, undefined]);
  await w.game.handle(a, '{}'); eq([a.code, b.code], [4008, undefined]); await w.game.handle(a, '{"t":"out","n":1}'); assert(w.open('a-2').account);
  w.pass(60); for (let i = 0; i < 400; i++) { await w.game.handle(b, '{}'); w.pass(.25); } eq(b.code, undefined);
});

test('attack: long lists of presents that were seen count for the limit as well', async () => {
  const w = new World(), a = await w.person('a'), ids = Array.from({ length: 100 }, (_, i) => i + 1); let done = 0; w.pass(60);
  await w.ask(a, { t: 'seen', ids }); eq(a.code, undefined); // as after a long holiday
  for (let i = 0; i < 400; i++) { const l = w.lines.find(l => l.account === a.account) ?? w.open('a-1'), from = w.writes; await w.game.handle(l, JSON.stringify({ t: 'seen', ids })); done += w.writes - from; w.pass(.25); }
  assert(done < 400 * 100 / 8, String(done)); // 36 a second instead of 400, also for one who comes back at once
});

test('attack: broken messages do nothing', async () => {
  const w = new World(), l = await w.person('a'); w.put(l, plenty); const before = JSON.stringify(w.bag(l)), n = l.got.length, id = w.bag(l).cast.id; w.pass(100);
  for (const m of ['', '{', 'null', '5', '"buy"', '[]', '{"t":5}', '{"t":["buy"],"n":1,"skin":"Straw"}', '{"t":"__proto__","n":1}', '{"t":"constructor"}', '{"t":"toString"}', '{"t":"buy","skin":"Straw"}', '{"t":"buy","n":-1,"skin":"Straw"}', '{"t":"buy","n":"1","skin":"Straw"}', '{"t":"seen","ids":["1"]}', '{"t":"seen"}', '{"t":"name","name":{}}',
    { t: 'bite', id }, { t: 'bite', id, calm: 2, king: false }, { t: 'bite', id, calm: -1, king: false }, { t: 'bite', id, calm: '1', king: false }, { t: 'bite', id, calm: 0, king: 1 }, { t: 'bite', id: String(id), calm: 0, king: false }, { t: 'land' }, { t: 'land', id: 1.5 }]) await w.ask(l, m);
  eq(l.got.length, n); eq(JSON.stringify(w.bag(l)), before);
});

test('the other computers hear which one is in use', async () => {
  const w = new World(), a = await w.person('a'), c = await w.person('c'); w.game.signIn('g-a', 'a-2'); const b = w.open('a-2'), n = [a.got.length, c.got.length];
  await w.ask(a, { t: 'here' }); eq(b.got.at(-1), { t: 'here' }); eq([a.got.length, c.got.length], n);
});

test('names are cleaned', async () => {
  const w = new World(), l = await w.person('a'), name = async n => { await w.ask(l, { t: 'name', name: n }); return w.open('a-1').got[0].name; };
  eq(await name(' Mèo\u0000 \u202Eđen\n '), 'Mèo đen'); eq(await name(' \u200B\n'), 'Mèo đen'); eq(await name('x'.repeat(20)), 'x'.repeat(16)); eq(await name('🐱'.repeat(20)), '🐱'.repeat(16)); eq(await name('\uD800a'), 'a');
});

test('what is kept: the newer one wins, the others hear of it', async () => {
  const w = new World(), a = await w.person('a'); w.game.signIn('g-a', 'a-2'); const b = w.open('a-2'), keep = (l, rev, text, what = 'herd') => w.ask(l, { t: 'keep', n: 1, what, rev, text });
  eq(await keep(a, 0, 'one'), { t: 'ok', n: 1, rev: 1 }); eq(b.got.at(-1), { t: 'keep', what: 'herd', rev: 1, text: 'one' });
  const from = b.got.length; eq((await keep(b, 0, 'two')).why, 'old'); eq(b.got[from], { t: 'keep', what: 'herd', rev: 1, text: 'one' }); eq((await keep(b, 1, 'two')).rev, 2);
  eq((await keep(a, 2, 'ê'.repeat(4097))).why, 'big'); eq((await keep(a, 2, 'x'.repeat(8192))).t, 'ok'); eq((await keep(a, 0, 'x', 'bag')).why, 'unknown'); eq((await keep(a, 3, 5)).why, 'unknown');
  await keep(a, 0, 'secret', 'friends'); w.restart(); eq(w.open('a-1').got[0].keep.friends, { rev: 1, text: 'secret' });
  let r = 3, x; const l = w.open('a-1'); while ((x = await keep(l, r, 'x')).t === 'ok') r++; eq(x.why, 'limit'); assert(r > 290 && r < 310);
});

test('a write that fails changes nothing, in memory as in the database', async () => {
  const w = new World({ oldUntil: 4e12 }), a = await w.person('a'), b = await w.person('b'); w.put(a, plenty); await w.fish(a); await w.fish(b);
  w.game.signIn('g-c', 'c'); const c = w.open('c'); w.tokens.c = { uid: 'c', since: 1 }; const r = round(w, 50); await w.ask(a, { t: 'name', name: 'A' }); await w.ask(c, '{}');
  const all = () => JSON.stringify(['account', 'bag', 'session', 'keep', 'notice', 'gift', 'ledger', 'moved'].map(t => w.base.prepare('SELECT * FROM ' + t).all()));
  for (const [l, m] of [[a, { t: 'buy', n: 1, skin: 'Bee' }], [a, { t: 'pay', n: 1, what: 'guild' }], [a, { t: 'give', n: 1, key: key(1), to: 'b', fish: 'Cá rô', count: 9 }], [a, { t: 'give', n: 1, key: key(2), to: 'b', skin: 'Hero' }], [a, { t: 'giant', n: 1, round: r }], [c, { t: 'link', n: 1, token: 'c', own: ['Tet'] }], [a, { t: 'keep', n: 1, what: 'herd', rev: 0, text: 'x' }], [a, { t: 'erase', n: 1 }]]) {
    let fails = 0;
    for (let i = 1; ; i++) { // at the first write, at the second...
      const memory = JSON.stringify([w.bag(a), w.bag(b), w.bag(c)]), disk = all(), before = w.time; w.fail = i; const got = await quietly(() => w.ask(l, m)); w.time = before;
      if (w.fail > 0) { w.fail = 0; eq(got.t, 'ok', JSON.stringify(m)); break; }
      fails++; eq(got, { t: 'no', n: 1, why: 'busy' }); if (l.account) eq(JSON.stringify([w.bag(a), w.bag(b), w.bag(c)]), memory); eq(all(), disk);
    }
    assert(fails > 0);
  }
  // a rare one
  const k = w.bag(b).cast; w.pass(300); w.queue = [.0001]; w.fail = 1; eq(await quietly(() => w.ask(b, bite(k.id))), { t: 'wait', id: k.id, s: 60 }); eq(w.bag(b).cast.fish, undefined); eq((await w.ask(b, bite(k.id))).t, 'bite');
});

test('common fish are written late, 50 bags at a time, rare ones at once', async () => {
  const w = new World(), some = []; for (let i = 0; i < 60; i++) some.push(await w.person('p' + i)); while (w.game.rest());
  const writes = w.writes; for (const l of some) await w.fish(l); eq(w.writes, writes); eq(w.game.rest(), true); eq(w.game.dirty.size, 10); eq(w.writes, writes + 51); eq(w.game.rest(), false); eq(some.map(l => w.kept(l).today), some.map(() => 1));
  // one that changes again while the others are being written waits for the next round
  for (const l of some) await w.fish(l); eq(w.game.rest(), true); await w.fish(some[0]); eq([w.game.rest(), w.game.dirty.size, w.kept(some[0]).today], [false, 1, 2]); eq([w.game.rest(), w.game.dirty.size, w.kept(some[0]).today], [false, 0, 3]);
  await w.fish(some[0], .0001); const legend = structuredClone(w.bag(some[0])); eq(w.kept(some[0]), legend); w.restart(); eq(w.bag(some[0]), legend);
  // on the hook when the room goes down: the same one is there again
  const l = w.open('p0-1'), c = w.bag(l).cast; w.pass(300); w.queue = [.005]; const b = await w.ask(l, bite(c.id)); w.restart(); eq(w.open('p0-1').got[1].fish, b.fish);
});

test('what is old is thrown away, and the counters start again at midnight UTC', async () => {
  const w = new World(), a = await w.person('a'), b = await w.person('b'); w.put(a, plenty); await w.ask(a, { t: 'give', n: 1, key: key(1), to: 'b', fish: 'Cá rô', count: 1 }); w.game.rest();
  const s = w.game.admin({ do: 'stats' }); eq([s.accounts, s.waiting], [2, 0]); assert(s.rows > 0 && s.messages >= 3); w.restart(); eq(w.game.admin({ do: 'stats' }).messages, s.messages);
  const n = t => w.base.prepare('SELECT COUNT(*) n FROM ' + t).get().n; w.pass(80 * 86400); w.game.rest(); eq([n('gift'), n('notice')], [1, 1]); eq(w.game.admin({ do: 'stats' }).messages, 0);
  w.pass(11 * 86400); w.game.rest(); eq([n('gift'), n('notice'), n('ledger')], [0, 0, 0]); eq(w.have(b, 'Cá rô'), 1);
});

// ---- by chance ----

const total = bags => { const t = {}; for (const b of bags) for (const f in b.fish) t[f] = (t[f] ?? 0) + b.fish[f][2]; return Object.fromEntries(Object.entries(t).filter(e => e[1]).sort()); };
for (const crash of [false, true]) test('thousands of random things' + (crash ? ', and crashes' : ', restarts and writes that fail') + ': no fish comes from nowhere, none is lost', async t => {
  const w = new World(), names = ['a', 'b', 'c', 'd', 'e'], any = x => x[Math.floor(Math.random() * x.length)], done = {}; let lines = [], keys = [];
  w.dice = () => Math.random() ** 3; // many rare ones
  for (const n of names) lines.push(await w.person(n));
  const should = {}, add = (list, sign) => { for (const [f, n] of list) should[f] = (should[f] ?? 0) + sign * n; };
  const say = console.error; console.error = () => { };
  try {
    for (let i = 0; i < 6000; i++) {
      const l = any(lines), what = any(['fish', 'fish', 'fish', 'fish', 'fish', 'fish', 'buy', 'pay', 'give', 'give', 'suit', 'again', 'giant', 'rest', 'restart', 'day', 'junk']); let m, r;
      w.pass(Math.random() * 20); if (!crash && Math.random() < .1) w.fail = 1 + Math.floor(Math.random() * 6);
      if (what === 'fish') for (let k = 0; k < 4; k++) { const caught = () => Object.values(w.bag(l).fish).reduce((s, e) => s + e[0], 0), n = caught(), b = await w.fish(l, w.dice()); if (caught() === n + 1) { add([[b.fish, 1]], 1); r = b; } }
      else if (what === 'buy') { const skin = any(Object.keys(rules.clothes)); r = await w.ask(l, { t: 'buy', n: 1, skin }); if (r.t === 'ok') add(Object.entries(rules.clothes[skin]), -1); }
      else if (what === 'pay') { r = await w.ask(l, { t: 'pay', n: 1, what: 'guild' }); if (r.t === 'ok') add(Object.entries(rules.guild), -1); }
      else if (what === 'give') { m = { t: 'give', n: 1, key: key(i), to: any(names), fish: any(rules.species).name, count: 1 + Math.floor(Math.random() * 9) }; r = await w.ask(l, m); if (r.t === 'ok') keys.push([l, m]); }
      else if (what === 'suit') { const skin = any(Object.keys(rules.clothes)), to = any(names), had = w.bag(lines[names.indexOf(to)]).own.includes(skin); m = { t: 'give', n: 1, key: key(i), to, skin }; r = await w.ask(l, m); if (r.t === 'ok') { keys.push([l, m]); if (!had) add(Object.entries(rules.clothes[skin]), -1); } }
      else if (what === 'again' && keys.length) { const [who, old] = any(keys); r = await w.ask(lines.find(x => x.account === who.account), old); }
      else if (what === 'giant') { const x = round(w, 5 + Math.random() * 200); r = await w.ask(l, { t: 'giant', n: 1, round: x }); if (r.t === 'ok') { const g = giant(x); add([[g.fish, 1], ...g.share], 1); } }
      else if (what === 'rest') try { w.game.rest(); r = { t: 'ok' }; } catch (e) { }
      else if (what === 'restart') { w.fail = 0; if (!crash) while (w.game.dirty.size) w.game.rest(); w.restart(); lines = names.map(n => w.open(n + '-1')); r = { t: 'ok' }; }
      else if (what === 'day') { w.pass(Math.random() * 15000); }
      else if (what === 'junk') await w.ask(l, any(['{', { t: 'give', n: 1, key: key(i), to: any(names), fish: 'Cá rô', count: -5 }, { t: 'land', id: 7 }]));
      w.fail = 0; if (r && r.t !== 'no') done[what] = (done[what] ?? 0) + 1;
      const bags = lines.map(l => w.bag(l)); for (const b of bags) { for (const f in b.fish) assert(b.fish[f][2] >= 0, f); eq(new Set(b.own).size, b.own.length); }
      if (!crash) eq(total(bags), Object.fromEntries(Object.entries(should).filter(e => e[1]).sort()), what);
      else if (i % 20 === 0) { // common ones may be gone after a crash, but then from the book as well: caught + shares - prices, by book and ledger
        const sum = {}, plus = (f, n) => sum[f] = (sum[f] ?? 0) + n; for (const b of bags) for (const f in b.fish) plus(f, b.fish[f][0]);
        for (const x of w.base.prepare("SELECT what, json FROM ledger WHERE what IN ('buy', 'pay', 'give', 'giant')").all()) {
          const j = JSON.parse(x.json), price = x.what === 'pay' ? rules.guild : x.what === 'buy' || x.what === 'give' && j.skin && !j.had ? rules.clothes[j.skin] : {};
          for (const f in price) plus(f, -price[f]); if (x.what === 'giant') for (const [f, n] of giant(j.round).share) plus(f, n);
        }
        eq(total(bags), Object.fromEntries(Object.entries(sum).filter(e => e[1]).sort()));
      }
    }
  } finally { console.error = say; }
  for (const what of ['fish', 'buy', 'pay', 'give', 'suit', 'again', 'giant', 'restart']) assert(done[what] > 0, what + ' ' + done[what]);
  t.diagnostic(JSON.stringify(done));
});
