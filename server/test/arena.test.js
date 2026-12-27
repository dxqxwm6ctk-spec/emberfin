import test from 'node:test';
import assert from 'node:assert/strict';
import WebSocket from 'ws';
import { start } from '../src/index.js';
import { Room, SAFE, ROUND, PODIUM } from '../src/room.js';
import { think, newMind, MERCY } from '../src/bots.js';
import { World, sizeOf, START_MASS, TICK, LEAP_ROLL } from '../src/rules.js';
import { Mode, Out } from '../src/wire.js';
import { clean } from '../src/names.js';
import { Reports, KEEP_MS } from '../src/reports.js';
import { LENGTHS, NOTICE, plain } from '../src/laws.js';
import { FRY_WANTED, FRY_MAX, KINDS } from '../src/fry.js';

const seeded = (s = 1) => () => { s = (s + 0x6d2b79f5) | 0; let t = Math.imul(s ^ (s >>> 15), 1 | s); t = (t + Math.imul(t ^ (t >>> 7), 61 | t)) ^ t; return ((t ^ (t >>> 14)) >>> 0) / 4294967296; };
const who = { hero: 0, skin: 0, nameA: 1, nameB: 2, num: 3 };
/** A room with only the fish a test puts in it. */
function quiet() { const r = new Room(1, seeded()); r.fish.clear(); r.fry.all.clear(); for (const s of r.fry.shoals) s.left = 0; r.fry.refill = 1e9; r.fillBots = () => {}; return r; }
function put(r, mass, x, y, extra = {}) { const f = r.spawn({ ...who, ...extra }, mass); Object.assign(f, { x, y, safe: 0, fx: 1, fy: 0, size: sizeOf(mass) }); return f; }

function player(port, mode, code = 0, token = 0, more = {}) {
  const ws = new WebSocket(`ws://127.0.0.1:${port}/play`, { headers: more.headers }), p = { ws, got: {}, count: {}, bytes: 0, closed: null, seq: 0 }; ws.binaryType = 'nodebuffer';
  ws.on('open', () => { if (more.name !== undefined) ws.send(Buffer.concat([Buffer.from([5]), Buffer.from(more.name)])); if (more.level) ws.send(Buffer.from([7, more.level])); const b = Buffer.alloc(16); b.set([1, more.proto ?? 2, 0, 0, 5, 6, 7, mode]); b.writeUInt32LE(code, 8); b.writeUInt32LE(token, 12); ws.send(b); });
  ws.on('message', d => { p.got[d[0]] = d; p.count[d[0]] = (p.count[d[0]] ?? 0) + 1; p.bytes += d.length; }); ws.on('close', c => p.closed = c); ws.on('error', () => {});
  p.go = () => ws.send(Buffer.from([4])); p.steer = (x, y, dash = 0) => { const b = Buffer.alloc(6); b[0] = 2; b.writeUInt16LE(++p.seq & 65535, 1); b.writeInt8(Math.round(x * 127), 3); b.writeInt8(Math.round(y * 127), 4); b[5] = dash; if (ws.readyState === 1) ws.send(b); };
  Object.defineProperties(p, { code: { get: () => p.got[Out.lobby]?.readUInt32LE(1) }, members: { get: () => p.got[Out.lobby]?.[6] }, id: { get: () => p.got[Out.welcome]?.readUInt16LE(6) }, token: { get: () => p.got[Out.welcome]?.readUInt32LE(2) } }); return p;
}
const until = async (f, what, ms = 3000) => { const t = Date.now(); while (!f()) { if (Date.now() - t > ms) assert.fail('timed out: ' + what); await new Promise(r => setTimeout(r, 10)); } };

test('a bigger fish swallows a smaller one, which bursts into small fish', () => { const r = quiet(), a = put(r, 60, 0, 0), b = put(r, 10, a.size * 0.4, 0); r.contact(a, b); assert.ok(!r.fish.has(b.id)); assert.ok(a.mass > 60); assert.ok(r.fry.all.size > 0); assert.equal(a.eaten, 1); });
test('equal fish cannot eat each other', () => { const r = quiet(), a = put(r, 20, 0, 0), b = put(r, 20, 0.3, 0); r.contact(a, b); r.contact(b, a); assert.equal(r.fish.size, 2); });
test('team mates neither eat nor bite each other', () => { const r = quiet(), a = put(r, 60, 0, 0, { party: 4 }), b = put(r, 10, 0.4, 0, { party: 4 }); b.dashT = 0.2; r.contact(a, b); r.contact(b, a); assert.equal(r.fish.size, 2); assert.equal(a.mass, 60); });
test('friends eat each other only when their own team allows it', () => { const r = quiet(), laws = plain(), a = put(r, 60, 0, 0, { party: 4, laws }), b = put(r, 10, 0.4, 0, { party: 4, laws }); r.contact(a, b); assert.ok(r.fish.has(b.id)); laws.friends = true; r.contact(a, b); assert.ok(!r.fish.has(b.id)); assert.equal(a.eaten, 1);
  const c = put(r, 60, 20, 0, { party: 5, laws: plain() }), d = put(r, 10, 20.4, 0, { party: 5, laws: c.laws }); r.contact(c, d); assert.ok(r.fish.has(d.id), 'another team keeps its peace'); });
test('in a calm sea computer fish neither chase nor eat people, but still eat each other', () => { const r = quiet(); r.laws = { ...plain(), own: true, calm: true, round: 2 }; r.time = 1000; const b = put(r, 60, 0, 0), h = put(r, 14, 0.6, 0); h.born = 0; h.client = {}; b.bot = true; b.ai = { ...newMind(r.rng), greed: 12 }; r.contact(b, h); assert.ok(r.fish.has(h.id)); h.x = 4; think(b, r); assert.equal(b.ai.after, 0); const o = put(r, 14, 0.6, 0); o.bot = true; o.ai = newMind(r.rng); r.contact(b, o); assert.ok(!r.fish.has(o.id)); r.restart(); assert.equal(r.left, LENGTHS[2]); });
test('a small fish that dashes into a big tail tears a bite out of it', () => { const r = quiet(), big = put(r, 200, 0, 0), s = put(r, 12, -big.size * 0.36 - 0.4, 0); s.dashT = 0.2; r.contact(s, big); assert.ok(big.mass < 200); assert.ok(s.mass > 12); assert.ok(r.fry.all.size > 0); assert.ok(r.fish.has(s.id)); });
test('nothing can touch a fish in the air, and it comes back down', () => {
  const r = quiet(), s = put(r, 10, 0, World.top - 0.2), big = put(r, 200, 0, World.top - 1.5); s.dy = 1; s.dx = 0.3; big.dy = 1; big.leapRest = 99; r.step(TICK); assert.equal(s.leap, 1); for (let i = 0; i < 6; i++) { r.contact(big, s); r.step(TICK); } assert.ok(r.fish.has(s.id)); big.x = -60;
  for (let i = 0; i < LEAP_ROLL / TICK + 2; i++) r.step(TICK); assert.equal(s.leap, 0); assert.ok(s.leapRest > 0); });
test('computer fish leave a newcomer alone, then hunt', () => { const r = quiet(), b = put(r, 60, 0, 0), h = put(r, 14, 4, 0); b.ai = { ...newMind(r.rng), greed: 12 }; h.client = {}; r.fry.add(r.fry.shoals[0], -3, 0); think(b, r); assert.ok(b.dx < 0, 'goes for the little fish'); r.time = MERCY + 1; think(b, r); assert.ok(b.dx > 0, 'goes for the fish'); });
test('a long run keeps every fish inside the sea and the little fish topped up', () => { const r = new Room(2, seeded(5)); for (let i = 0; i < 12000; i++) { r.step(TICK); for (const f of r.fish.values()) assert.ok(Number.isFinite(f.x + f.y + f.mass) && Math.abs(f.x) <= World.halfWidth && f.y >= World.bottom && f.y <= World.top && f.mass >= START_MASS * 0.5); } assert.ok(r.fry.all.size >= FRY_WANTED * 0.85 && r.fry.all.size <= FRY_MAX); for (const f of r.fry.all.values()) assert.ok(Number.isFinite(f.x + f.y) && Math.abs(f.x) <= World.halfWidth && f.y >= World.bottom && f.y <= World.top); assert.ok([...r.fish.values()].some(f => f.eaten > 0), 'bots eat'); });

test('a newcomer can eat the smallest fish at once, and they are put back', () => { const r = quiet(), a = put(r, START_MASS, 0, 0); assert.ok(sizeOf(START_MASS) * 0.9 > KINDS[1].hi); const s = r.fry.shoals[0], f = r.fry.add(s, a.size * 0.4, 0); r.step(TICK); assert.ok(!r.fry.all.has(f.id)); assert.ok(a.mass > START_MASS); r.fry.refill = 0; for (let i = 0; i < 3000; i++) r.step(TICK); assert.ok(r.fry.all.size > FRY_WANTED * 0.9); });
test('typed names keep readable letters and drop the rest', () => {
  for (const [a, b] of [['Hasan', 'Hasan'], ['  أبو   حسن  ', 'أبو حسن'], ['<size=99>Bob', 'size99Bob'], ['José ١٢', 'Jose 12'], ['a😀', ''], ['', ''], ['Abcdefghijklmnopq', 'Abcdefghijklmn'], ['fuck you', ''], ['F.u.c.k', ''], ['sh1t', ''], ['كس', ''], ['الكس', ''], ['كسلان', 'كسلان'], ['Scunthorpe', 'Scunthorpe'], ['Essex', 'Essex'], ['Moussa', 'Moussa'], ['نيكول', 'نيكول'], ['Dickson', 'Dickson']]) assert.equal(clean(a), b, a);
});
test('the biggest fish wears the crown, the bell stops the eating, and everyone starts small again', () => {
  const r = quiet(), got = [], c = { send: m => got.push(m) }, a = put(r, 90, 0, 0), b = put(r, 15, 30, 0), z = put(r, 40, -30, 0); r.clients.add(c); c.fish = b; b.client = c; b.eaten = 2; const last = t => got.filter(m => m[0] === t).at(-1);
  r.step(TICK); assert.equal(r.king, a); const m = last(Out.round); assert.equal(m[1], 0); assert.equal(m.readUInt16LE(6), a.id); assert.ok(m.readUInt16LE(2) > (ROUND - 1) * 10);
  a.mass = 12; z.mass = 13; r.boardIn = 0; r.step(TICK); assert.equal(r.king, null, 'nobody is big enough yet'); a.mass = 90; z.mass = 40;
  r.left = TICK / 2; r.step(TICK); assert.ok(r.over); const p = last(Out.podium); assert.equal(p[4], 3, 'place'); assert.equal(p.readUInt16LE(13), 2, 'eaten'); assert.equal(p[15], 3, 'three winners'); assert.equal(p.readUInt16LE(16), a.id); assert.equal(last(Out.round)[1], 1);
  Object.assign(b, { x: a.x + a.size * 0.4, y: a.y }); r.contact(a, b); assert.ok(r.fish.has(b.id), 'nobody is eaten at the prize giving'); r.grow(a, 50); assert.equal(a.mass, 90);
  for (let i = 0; i < PODIUM / TICK + 2; i++) r.step(TICK); assert.ok(!r.over); assert.equal(r.number, 2); for (const f of [a, b, z]) { assert.ok(f.mass < START_MASS * 1.5); assert.equal(f.eaten, 0); } assert.ok(r.left > ROUND - 1); });
test('a name goes after complaints from two places, and comes back after a day', () => {
  const r = new Reports(); assert.ok(!r.add('Bad Guy', '1.1.1.1', 0)); assert.ok(!r.add('bad guy', '1.1.1.1', 0), 'the same place twice'); assert.ok(!r.gone('Bad Guy')); assert.ok(r.add('BADGUY', '2.2.2.2', 0)); assert.ok(r.gone('Bad.Guy')); assert.ok(!r.gone('Good Guy')); assert.ok(!r.gone(''));
  const kept = JSON.stringify([...r.names].map(([k, x]) => [k, ...x.by])); assert.ok(!kept.includes('1.1.1') && !/bad/i.test(kept), 'only marks are kept'); r.sweep(KEEP_MS - 1); assert.ok(r.gone('Bad Guy')); r.sweep(KEEP_MS + 1); assert.ok(!r.gone('Bad Guy')); });
test('over the wire', async t => {
  const s = await start(0, '127.0.0.1');
  await t.test('playing alone goes straight in and gets snapshots', async () => { const a = player(s.port, Mode.solo); await until(() => a.count[Out.snapshot] > 5, 'snapshots'); assert.ok(a.id > 0); assert.ok(a.got[Out.board]); a.ws.close(1000); });
  await t.test('typed names reach the team and the whole sea', async () => {
    const a = player(s.port, Mode.create, 0, 0, { name: 'أبو حسن' }); await until(() => a.code, 'code'); const b = player(s.port, Mode.join, a.code, 0, { name: '' }); await until(() => a.members === 2, 'two waiting');
    assert.ok(b.got[Out.mates].toString().includes('أبو حسن')); a.go(); await until(() => a.id && b.id, 'all in'); const late = player(s.port, Mode.solo, 0, 0, { name: 'Late Fish' }); await until(() => late.id && b.got[Out.names]?.toString().includes('Late Fish'), 'the newcomer is named');
    assert.ok(late.got[Out.names].toString().includes('أبو حسن')); for (const p of [a, b, late]) p.ws.close(1000); await new Promise(r => setTimeout(r, 100));
  });
  await t.test('reported names leave the sea, also for the one who comes back with it', async () => {
    const via = ip => ({ headers: { 'x-forwarded-for': ip } }), a = player(s.port, Mode.solo, 0, 0, { name: 'Nasty One' }), b = player(s.port, Mode.solo, 0, 0, { name: 'Bee Bee', ...via('10.0.0.2') }), c = player(s.port, Mode.solo, 0, 0, via('10.0.0.3')); await until(() => a.id && b.id && c.id && c.got[Out.names], 'in'); const say = (p, id) => { const m = Buffer.alloc(3); m[0] = 8; m.writeUInt16LE(id, 1); p.ws.send(m); }, room = [...s.rooms.values()].find(r => r.fish.has(a.id));
    say(b, b.id); say(b, 60000); say(b, a.id); say(b, a.id); await new Promise(r => setTimeout(r, 100)); assert.equal(room.fish.get(a.id).name, 'Nasty One', 'one place is not enough'); say(c, a.id); await until(() => room.fish.get(a.id).name === '', 'taken away'); await until(() => a.got[Out.names].length === 5 && a.got[Out.names][4] === 0, 'everyone is told');
    assert.equal(room.fish.get(b.id).name, 'Bee Bee'); assert.equal(b.closed, null); const back = player(s.port, Mode.solo, 0, 0, { name: 'nasty one' }); await until(() => back.id, 'back'); assert.equal(room.fish.get(back.id)?.name ?? '', ''); for (const p of [a, b, c, back]) p.ws.close(1000); await new Promise(r => setTimeout(r, 100));
  });
  await t.test('the round clock and the winners reach every player, also one who comes in late', async () => {
    const a = player(s.port, Mode.solo, 0, 0, { name: 'Hasan' }); await until(() => a.got[Out.round] && a.id, 'clock'); const r = [...s.rooms.values()].find(x => x.fish.has(a.id)); r.fish.get(a.id).mass = 900; r.left = 0.01; await until(() => a.got[Out.podium], 'winners'); const p = a.got[Out.podium]; assert.equal(p[4], 1); assert.equal(p.readUInt16LE(16), a.id); assert.ok(p.toString().includes('Hasan'));
    const late = player(s.port, Mode.solo); await until(() => late.got[Out.podium], 'late one sees them'); assert.equal(late.got[Out.podium][4], 0); r.left = 0.01; await until(() => a.got[Out.round][1] === 0, 'next round'); assert.ok(r.fish.get(a.id).mass < 30); for (const x of [a, late]) x.ws.close(1000); await new Promise(q => setTimeout(q, 100));
  });
  await t.test('levels reach the team, the sea and those who come later, and only go up', async () => {
    const lv = (p, id) => { const m = p.levels ?? {}; return m[id]; }, watch = p => { p.levels = {}; p.ws.on('message', d => { if (d[0] === Out.levels) for (let i = 0; i < d[1]; i++) p.levels[d.readUInt16LE(2 + i * 3)] = d[4 + i * 3]; }); return p; };
    const a = watch(player(s.port, Mode.create, 0, 0, { level: 12 })); await until(() => a.code, 'code'); const b = watch(player(s.port, Mode.join, a.code, 0)); await until(() => b.got[Out.ranks]?.length === 4, 'two ranked'); assert.deepEqual([...b.got[Out.ranks]], [Out.ranks, 2, 12, 0]);
    a.go(); await until(() => a.id && b.id && lv(b, a.id) === 12, 'the mate sees it'); const late = watch(player(s.port, Mode.solo, 0, 0, { level: 200 })); await until(() => late.id && lv(late, a.id) === 12 && lv(b, late.id) === 99, 'late one, held to the top level'); assert.equal(lv(late, b.id), undefined); assert.ok(Object.keys(late.levels).length === 2, 'computer fish have none');
    a.ws.send(Buffer.from([7, 13])); await until(() => lv(b, a.id) === 13, 'level up while swimming'); const n = b.count[Out.levels]; a.ws.send(Buffer.from([7, 4])); await new Promise(r => setTimeout(r, 120)); assert.equal(b.count[Out.levels], n); for (const p of [a, b, late]) p.ws.close(1000); await new Promise(r => setTimeout(r, 100));
  });
  await t.test('saying goodbye takes the fish out at once', async () => { const a = player(s.port, Mode.solo), b = player(s.port, Mode.solo); await until(() => a.id && b.id, 'in'); b.ws.send(Buffer.from([6])); await until(() => a.got[Out.leave]?.readUInt16LE(1) === b.id && b.closed === 1000, 'gone'); a.ws.close(1000); });
  await t.test('a team waits for its leader, then shares one sea', async () => {
    const a = player(s.port, Mode.create); await until(() => a.code, 'code'); assert.ok(a.code >= 10000 && a.code < 100000); const b = player(s.port, Mode.join, a.code), c = player(s.port, Mode.join, a.code); await until(() => a.members === 3, 'three waiting'); b.go(); await new Promise(r => setTimeout(r, 150)); assert.equal(b.id, undefined, 'only the leader starts');
    a.go(); await until(() => a.id && b.id && c.id, 'all in'); const room = [...s.rooms.values()].find(r => r.fish.get(a.id)?.party); assert.equal(new Set([a, b, c].map(p => room.fish.get(p.id).party)).size, 1);
    const late = player(s.port, Mode.join, a.code); await until(() => late.members === 4, 'late friend'); late.go(); await until(() => late.id, 'late friend in'); assert.ok(room.fish.has(late.id));
    const fish = room.fish.get(b.id), token = b.token, id = b.id; fish.mass = 55; b.ws.terminate(); await until(() => fish.ghost > 0, 'ghost'); fish.safe = 99; const back = player(s.port, Mode.back, a.code, token); await until(() => back.id, 'back'); assert.equal(back.id, id); assert.ok(fish.mass >= 50); await until(() => a.members === 4, 'team whole again');
    const again = player(s.port, Mode.back, a.code, c.token); await until(() => again.id && c.closed, 'new line replaces the old one'); assert.equal(again.id, c.id); assert.ok(room.fish.has(c.id)); again.ws.close(1000); await until(() => a.members === 3, 'one left');
    a.ws.close(1000); await until(() => !room.fish.has(a.id), 'leader left'); await until(() => [late, back].some(p => { const l = p.got[Out.lobby]; for (let i = 0; i < l[6]; i++) if ((l[7 + i * 6 + 5] & 3) === 3) return true; }), 'new leader'); for (const p of [back, late]) p.ws.close(1000);
  });
  await t.test('only the leader sets the rules, strangers stay out, and a change in the water waits', async () => {
    const say = (p, bits, round = 1) => p.ws.send(Buffer.from([9, bits, round])), law = p => [...(p.got[Out.laws] ?? [])], pause = ms => new Promise(r => setTimeout(r, ms)), leads = p => { const l = p.got[Out.lobby]; for (let i = 0; i < l[6]; i++) if ((l[12 + i * 6] & 3) === 3) return true; return false; };
    const a = player(s.port, Mode.create); await until(() => a.code, 'code'); const b = player(s.port, Mode.join, a.code), alone = player(s.port, Mode.solo); await until(() => a.members === 2 && alone.id, 'two waiting'); assert.deepEqual(law(b), [29, 0, 1, 0, 1, 0, 0]);
    say(b, 7, 2); say(alone, 7, 2); await pause(120); assert.deepEqual(law(a), [29, 0, 1, 0, 1, 0, 0], 'nobody else is listened to'); assert.equal(b.closed, null); assert.equal(alone.closed, null);
    say(a, 4, 2); await pause(80); assert.equal(law(b)[1], 0, 'computer fish and rounds are not theirs to change in the open sea'); say(a, 5, 0); await until(() => law(b)[1] === 5 && law(b)[2] === 0, 'told');
    a.go(); await until(() => a.id && b.id, 'in'); const p = s.parties.byCode.get(a.code), room = p.room; assert.ok(room.laws === p.laws && room.humans === 2 && room.left > LENGTHS[0] - 5 && room.left <= LENGTHS[0]); const more = [1, 2, 3].map(() => player(s.port, Mode.solo)); await until(() => more.every(x => x.id), 'strangers in'); assert.equal(room.humans, 2, 'strangers swim elsewhere');
    say(a, 2, 1); await until(() => law(b)[5] > 0, 'announced'); assert.equal(law(b)[1], 5); assert.equal(law(b)[3], 3, 'the sea itself cannot change now'); assert.ok(law(b)[5] <= NOTICE); assert.equal(p.laws.friends, false); p.nextAt = Date.now(); await until(() => law(b)[1] === 3 && law(b)[5] === 0, 'in force'); assert.equal(room.fish.get(b.id).laws.friends, true); say(a, 1); await until(() => law(b)[5] > 0, 'announced again'); say(a, 3); await until(() => law(b)[5] === 0, 'taken back'); assert.equal(p.laws.friends, true);
    const token = a.token; a.ws.terminate(); await until(() => leads(b), 'the next one leads'); const back = player(s.port, Mode.back, p.code, token); await until(() => back.id && back.members === 2, 'back'); assert.ok(leads(back) && !leads(b), 'the leader leads again'); const liar = player(s.port, Mode.back, p.code, 12345); await until(() => liar.id, 'liar'); assert.ok(!leads(liar)); say(liar, 1); await pause(100); assert.equal(p.next, null);
    const lead = [1, 2].map(() => player(s.port, Mode.create)); await until(() => lead.every(x => x.code), 'codes'); for (const x of lead) say(x, 1); await pause(80); lead[0].go(); await until(() => lead[0].id, 'second sea'); lead[1].go(); await until(() => law(lead[1])[6] === 1, 'none left'); assert.equal(lead[1].closed, null); say(lead[1], 0); await pause(60); lead[1].go(); await until(() => lead[1].id, 'swims with everyone');
    for (const bad of [[9], [9, 8, 1], [9, 1, 3], [9, 1, 1, 1]]) { const x = player(s.port, Mode.solo); await until(() => x.id, 'in'); x.ws.send(Buffer.from(bad)); await until(() => x.closed, 'closed'); assert.equal(x.closed, 4000); }
    for (const x of [b, back, liar, alone, ...more, ...lead]) x.ws.close(1000); await pause(100);
  });
  await t.test('wrong codes, full teams, old versions and rubbish are turned away', async () => {
    const x = player(s.port, Mode.join, 9); await until(() => x.closed, 'closed'); assert.equal(x.closed, 4003); assert.deepEqual([...x.got[Out.refused]], [Out.refused, 3]); const old = player(s.port, Mode.solo, 0, 0, { proto: 0 }); await until(() => old.closed, 'closed'); assert.equal(old.closed, 4001);
    const a = player(s.port, Mode.create); await until(() => a.code, 'code'); const m = [1, 2, 3, 4, 5].map(() => player(s.port, Mode.join, a.code)); await until(() => a.members === 6, 'six'); const z = player(s.port, Mode.join, a.code); await until(() => z.closed, 'closed'); assert.equal(z.closed, 4004); for (const p of [a, ...m]) p.ws.close(1000);
    for (const junk of [Buffer.alloc(0), Buffer.from([99]), Buffer.from([2, 1]), 'text', Buffer.alloc(400)]) { const w = new WebSocket(`ws://127.0.0.1:${s.port}/play`); let shut = false; w.on('close', () => shut = true); w.on('error', () => {}); w.on('open', () => w.send(junk)); await until(() => shut, 'junk closed'); }
    const f = player(s.port, Mode.solo); await until(() => f.id, 'in'); for (let i = 0; i < 90; i++) f.steer(1, 0); await until(() => f.closed, 'flood closed'); assert.equal(f.closed, 4009);
  });
  await s.stop();
});
