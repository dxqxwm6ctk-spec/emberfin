import http from 'node:http';
import { pathToFileURL } from 'node:url';
import { WebSocketServer } from 'ws';
import { PROTO, TICK } from './rules.js';
import { clean } from './names.js';
import { Room, MAX_HUMANS } from './room.js';
import { Parties } from './party.js';
import { Reports } from './reports.js';
import { In, Mode, read, pong, refused, laws } from './wire.js';

// Phones on one mobile network share an address, so the limit per address is generous.
const MAX_ROOMS = Number(process.env.MAX_ROOMS) || 4, OWN_ROOMS = Number(process.env.OWN_ROOMS) || 2 /* seas teams keep to themselves, never taken from the open ones */, MAX_CLIENTS = MAX_ROOMS * MAX_HUMANS + 40, PER_ADDRESS = Number(process.env.PER_ADDRESS) || 40, IDLE_MS = 20000, MAX_PER_SECOND = 70;
/** Reasons the phone understands. */
export const Close = { bad: 4000, update: 4001, full: 4002, noTeam: 4003, teamFull: 4004, crowd: 4008, fast: 4009 };
const refuse = (ws, code, why) => { if (ws.readyState === 1) ws.send(refused(code)); ws.close(code, why); setTimeout(() => ws.terminate(), 2000).unref(); };

export function start(port = 0, host = '0.0.0.0') {
  const rooms = new Map(), clients = new Set(), perAddress = new Map(), parties = new Parties(), reports = new Reports(); let nextRoom = 1;
  const status = () => ({ ok: true, game: 'emberfin-arena', proto: PROTO, players: clients.size, rooms: rooms.size, teams: parties.byCode.size });
  const server = http.createServer((q, s) => { const ok = q.method === 'GET' && (q.url === '/' || q.url === '/health'); s.writeHead(ok ? 200 : 404, { 'content-type': 'application/json', 'cache-control': 'no-store' }); s.end(JSON.stringify(ok ? status() : { ok: false })); });
  const wss = new WebSocketServer({ server, path: '/play', maxPayload: 64, perMessageDeflate: false });
  const count = own => { let n = 0; for (const r of rooms.values()) if (!!r.laws === own) n++; return n; };
  /** A sea for one team alone, or null when all of them are taken. */
  const ownSea = p => { if (count(true) >= OWN_ROOMS) return null; const r = new Room(nextRoom++, Math.random, p.laws); rooms.set(r.id, r); return r; };
  const place = seats => { let best = null; for (const r of rooms.values()) if (!r.laws && r.humans + seats <= MAX_HUMANS && (!best || r.humans > best.humans)) best = r; if (!best && count(false) < MAX_ROOMS) { best = new Room(nextRoom++); rooms.set(best.id, best); } return best; };

  /** Puts a player in the water: beside their team if they have one, or back in the fish they lost touch with. */
  function dive(c) {
    if (c.fish) return true; const p = c.party; let room = null;
    if (c.token) for (const r of rooms.values()) for (const f of r.fish.values()) if (f.ghost > 0 && f.token === c.token) room = r;
    room ??= c.room; // after a death, back into the same sea
    if (!room && p?.room && rooms.get(p.room.id) === p.room && p.room.humans < MAX_HUMANS) room = p.room;
    if (!room && p?.laws.own) { room = ownSea(p); if (!room) { refuse(c.ws, Close.full, 'full'); return false; } }
    room ??= place(p ? p.members.size : 1) ?? place(1); if (!room) { refuse(c.ws, Close.full, 'full'); return false; }
    if (c.room && c.room !== room) c.room.exit(c); if (p) { p.room = room; p.started = true; } room.enter(c, { ...c.who, party: parties.flag(c), laws: p?.laws, token: c.token }); if (p?.laws.versus) c.side = c.fish.party & 1; /* a fish they came back to keeps its side */ c.secret = c.fish.token; c.token = 0; return true;
  }
  function hello(c, m) {
    if (c.who) return; if (m.proto !== PROTO) { refuse(c.ws, Close.update, 'update'); return; }
    c.who = { hero: m.hero, skin: m.skin, nameA: m.nameA, nameB: m.nameB, num: m.num % 100, name: reports.gone(c.name) ? '' : c.name, level: c.level }; c.token = m.mode === Mode.back ? m.token : 0;
    // A phone that woke up on a new line may still have its old one open here: the new one takes over.
    if (c.token) for (const o of clients) if (o !== c && o.fish?.token === c.token) { o.room.exit(o, true); parties.leave(o, true); o.ws.terminate(); }
    const code = m.code >= 10000 && m.code < 100000 ? m.code : 0;
    if (m.mode === Mode.create) { const p = parties.create(); if (!p) { refuse(c.ws, Close.full, 'full'); return; } parties.add(p, c); }
    else if (m.mode === Mode.join || m.mode === Mode.back && code) {
      let p = parties.join(c, code, c.token); if (p === null && m.mode === Mode.back) { p = parties.create(code); if (p) parties.add(p, c); } // the server restarted: the first one back reopens the team
      if (!p) { refuse(c.ws, p === false ? Close.teamFull : Close.noTeam, 'team'); return; }
    }
    if (m.mode === Mode.solo || c.token) { dive(c); if (c.party) parties.tell(c.party); }
  }
  /** One player's complaint hides the name on their own phone; enough of them take it away here for a day. */
  function report(c, id) {
    const name = c.room?.named.get(id); if (!name || id === c.fish?.id || ++c.reports > 20 || !reports.add(name, c.from)) return;
    for (const r of rooms.values()) r.unname(n => reports.gone(n)); for (const o of clients) if (o.who?.name && reports.gone(o.who.name)) { o.who.name = ''; if (o.party) parties.tell(o.party); }
  }
  /** The leader takes everyone who is waiting; the others can follow once the team is in the water. */
  function go(c) {
    const p = c.party; if (!c.who) return; if (!p) { dive(c); return; } if (c !== p.leader && !p.started) return;
    if (c === p.leader && !p.started && p.laws.own && count(true) >= OWN_ROOMS) { c.send(laws(p, true)); return; }
    if (c === p.leader && !p.started) for (const m of [...p.members]) dive(m); else dive(c); parties.tell(p);
  }

  wss.on('connection', (ws, q) => {
    const from = String(q.headers['x-forwarded-for'] ?? q.socket.remoteAddress).split(',')[0].trim(), n = (perAddress.get(from) ?? 0) + 1; ws.on('error', () => {}); if (n > PER_ADDRESS || clients.size >= MAX_CLIENTS) { refuse(ws, Close.crowd, 'crowded'); return; } perAddress.set(from, n);
    q.socket.setNoDelay(true);
    // Snapshots are skipped for anyone whose line is backed up; the next one replaces them anyway.
    const c = { ws, from, reports: 0, secret: 0, who: null, name: '', level: 0, token: 0, party: null, side: 0, room: null, fish: null, proto: PROTO, heard: Date.now(), count: 0, countAt: 0, send(m, droppable = false) { if (ws.readyState === 1 && !(droppable && ws.bufferedAmount > 24000)) ws.send(m); } }; clients.add(c);
    ws.on('message', data => {
      const now = Date.now(); if (now - c.countAt > 1000) { c.countAt = now; c.count = 0; } if (++c.count > MAX_PER_SECOND) { refuse(ws, Close.fast, 'too fast'); return; } const m = read(data); if (!m) { refuse(ws, Close.bad, 'bad message'); return; } c.heard = now;
      if (m.t === In.ping) c.send(pong(m.at));
      else if (m.t === In.input) { const f = c.fish; if (f) { f.dx = m.dx; f.dy = m.dy; f.seq = m.seq; if (m.dash) f.wantDash = true; } }
      else if (m.t === In.go) go(c); else if (m.t === In.bye) { c.room?.exit(c); parties.leave(c); ws.close(1000); setTimeout(() => ws.terminate(), 2000).unref(); } // leaving on purpose; a proxy may not say so
      else if (m.t === In.level) { if (m.level <= c.level) return; c.level = m.level; if (c.who) { c.who.level = m.level; if (c.fish) c.room.ranked(c.fish, m.level); } }
      else if (m.t === In.report) report(c, m.id);
      else if (m.t === In.laws) parties.rule(c, m);
      else if (m.t === In.side) parties.cross(c);
      else if (m.t === In.name) { if (!c.who) c.name = clean(m.name); } else hello(c, m);
    });
    // 1000 is a player who chose to leave; anything else is a line that dropped.
    ws.on('close', code => { clients.delete(c); const dropped = code !== 1000 && code < 4000; c.room?.exit(c, dropped); parties.leave(c, dropped); const k = perAddress.get(from) - 1; if (k > 0) perAddress.set(from, k); else perAddress.delete(from); });
  });

  let last = performance.now(), debt = 0;
  const clock = setInterval(() => {
    const now = performance.now(); debt = Math.min(debt + (now - last) / 1000, TICK * 4); last = now;
    parties.tick(); while (debt >= TICK) { debt -= TICK; for (const r of rooms.values()) { if (r.humans) { r.empty = 0; r.step(TICK); } else if ((r.empty += TICK) > 20) rooms.delete(r.id); else if (r.empty < 16) r.step(TICK); } }
  }, 10);
  const sweep = setInterval(() => { const now = Date.now(); for (const c of clients) if (now - c.heard > IDLE_MS) c.ws.terminate(); parties.sweep(now); reports.sweep(now); }, 5000);
  const stop = () => new Promise(done => { clearInterval(clock); clearInterval(sweep); for (const c of clients) c.ws.close(1012, 'restart'); wss.close(); server.close(() => done()); setTimeout(() => { for (const c of clients) c.ws.terminate(); server.closeAllConnections?.(); }, 800).unref(); });
  return new Promise(ready => server.listen(port, host, () => ready({ port: server.address().port, stop, rooms, clients, parties, reports, status })));
}

if (import.meta.url === pathToFileURL(process.argv[1] ?? '').href) {
  const s = await start(Number(process.env.PORT) || 8787); console.log(`arena listening on ${s.port}, protocol ${PROTO}`);
  for (const sig of ['SIGTERM', 'SIGINT']) process.on(sig, async () => { await s.stop(); process.exit(0); });
}
