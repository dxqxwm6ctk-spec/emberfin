// The binary messages. Little-endian throughout; ArenaWire.cs is the other half.
export const In = { hello: 1, input: 2, ping: 3, go: 4, name: 5, bye: 6, level: 7, report: 8, laws: 9, side: 10 };
export const Out = { welcome: 10, snapshot: 11, join: 12, leave: 13, fry: 14, gulp: 15, kill: 16, dead: 17, pong: 18, board: 19, bite: 20, lobby: 21, names: 22, mates: 23, refused: 24, round: 25, podium: 26, levels: 27, ranks: 28, laws: 29, sides: 30, boosts: 31, boost: 32 };
const q = v => Math.max(-32767, Math.min(32767, Math.round(v * 100)));

/** How a player arrives: alone, opening a team, joining one by code, or coming back after a dropped line. */
export const Mode = { solo: 0, create: 1, join: 2, back: 3 };

export class Writer {
  constructor(n = 256) { this.b = Buffer.allocUnsafe(n); this.p = 0; }
  need(n) { if (this.p + n > this.b.length) { const c = Buffer.allocUnsafe(Math.max(this.b.length * 2, this.p + n)); this.b.copy(c, 0, 0, this.p); this.b = c; } }
  u8(v) { this.need(1); this.b[this.p++] = v & 255; return this; }
  u16(v) { this.need(2); this.p = this.b.writeUInt16LE(v & 65535, this.p); return this; }
  u32(v) { this.need(4); this.p = this.b.writeUInt32LE(v >>> 0, this.p); return this; }
  pos(v) { this.need(2); this.p = this.b.writeInt16LE(q(v), this.p); return this; }
  text(s) { const t = Buffer.from(s); this.u8(t.length); this.need(t.length); t.copy(this.b, this.p); this.p += t.length; return this; }
  done() { return this.b.subarray(0, this.p); }
}
const who = (w, f) => w.u16(f.id).u8(f.hero).u8(f.skin).u8(f.nameA).u8(f.nameB).u8(f.num).u16(f.party);

export const welcome = (room, me, proto) => { const w = new Writer(4096).u8(Out.welcome).u8(proto).u32(me.token).u16(me.id).u8(room.biome).u16(room.seed).u16(Math.round(room.world.halfWidth * 10)); w.u8(room.fish.size); for (const f of room.fish.values()) who(w, f); return w.done(); };
export const join = f => who(new Writer(20).u8(Out.join), f).done();
export const leave = f => new Writer(4).u8(Out.leave).u16(f.id).done();
/** The little fish near one player, a few times a second. Any that are missing have swum out of sight. */
export const fry = (time, near) => { const w = new Writer(8 + near.length * 7).u8(Out.fry).u32(time).u8(near.length); for (const f of near) w.u16(f.id).u8(f.kind).pos(f.x).pos(f.y); return w.done(); };
export const gulp = list => { const w = new Writer(8 + list.length * 4).u8(Out.gulp).u8(list.length); for (const [id, by] of list) w.u16(id).u16(by); return w.done(); };
export const kill = (v, k, x, y) => new Writer(16).u8(Out.kill).u16(v).u16(k).pos(x).pos(y).done();
export const bite = (v, k, x, y) => new Writer(16).u8(Out.bite).u16(v).u16(k).pos(x).pos(y).done();
export const dead = d => new Writer(24).u8(Out.dead).u16(d.killer).u8(d.rank).u32(d.best).u16(d.eaten).u16(d.seconds).done();
/** Why the line is about to close. Render's proxy does not pass close codes on, so the reason travels as a message too. */
export const refused = code => Buffer.from([Out.refused, code - 4000]);
export const pong = t => new Writer(8).u8(Out.pong).u32(t).done();
export const board = (humans, total, rank, top) => { const w = new Writer(48).u8(Out.board).u8(humans).u8(total).u8(rank).u8(top.length); for (const f of top) w.u16(f.id).u32(scoreOf(f)); return w.done(); };
/** The waiting room. Flags: 1 leader, 2 you, 4 already swimming, 8 on the second side. */
export const lobby = (party, me) => { const w = new Writer(64).u8(Out.lobby).u32(party.code).u8(party.started ? 1 : 0).u8(party.members.size); for (const c of party.members) w.u8(c.who.hero).u8(c.who.skin).u8(c.who.nameA).u8(c.who.nameB).u8(c.who.num).u8((c === party.leader ? 1 : 0) | (c === me ? 2 : 0) | (c.fish ? 4 : 0) | (c.side ? 8 : 0)); return w.done(); };
/** Typed names (empty when one was taken away): fish by id, and a waiting room in the order of the lobby message that follows. */
export const names = fish => { const w = new Writer(128).u8(Out.names).u8(fish.length); for (const f of fish) w.u16(f.id).text(f.name); return w.done(); };
export const mates = party => { const w = new Writer(128).u8(Out.mates).u8(party.members.size); for (const c of party.members) w.text(c.who.name); return w.done(); };
/** Players' levels, by fish; computer fish have none. Older phones skip both messages. */
export const levels = fish => { const w = new Writer(128).u8(Out.levels).u8(fish.length); for (const f of fish) w.u16(f.id).u8(f.level); return w.done(); };
export const ranks = party => { const w = new Writer(16).u8(Out.ranks).u8(party.members.size); for (const c of party.members) w.u8(c.who.level); return w.done(); };
const lawBits = l => (l.own ? 1 : 0) | (l.friends ? 2 : 0) | (l.calm ? 4 : 0) | (l.hidden ? 8 : 0) | (l.versus ? 16 : 0);
/** The team's rules now, those on their way (the same when none are), the seconds until then, and 1 when no sea of their own is free. Phones offer the rules only after hearing this. */
export const laws = (p, busy = false, now = Date.now()) => { const n = p.next ?? p.laws; return Buffer.from([Out.laws, lawBits(p.laws), p.laws.round, lawBits(n), n.round, p.next ? Math.max(1, Math.ceil((p.nextAt - now) / 1000)) : 0, busy ? 1 : 0]); };
/** The clock of the round and where the king is. Phase 0 is swimming, 1 is the prize giving; king 0 means nobody has earned the crown yet. */
export const round = r => new Writer(16).u8(Out.round).u8(r.over ? 1 : 0).u16(Math.max(0, Math.ceil(r.left * 10))).u16(r.number).u16(r.king?.id ?? 0).pos(r.king?.x ?? 0).pos(r.king?.y ?? 0).done();
/** Who won, and how the reader did: place 0 for somebody who was not in the water when the bell rang. */
export const podium = (p, mine) => { const w = new Writer(160).u8(Out.podium).u16(p.number).u8(p.total).u8(mine?.place ?? 0).u32(mine?.score ?? 0).u32(mine?.best ?? 0).u16(mine?.eaten ?? 0).u8(p.top.length); for (const f of p.top) who(w, f).u32(f.score).text(f.name); return w.done(); };
/** What the two sides of a match weigh together. Fish of the first side carry an even team number, the second side the odd one after it. */
export const sides = s => new Writer(12).u8(Out.sides).u32(s[0]).u32(s[1]).done();
/** Every multiplier floating in the sea, and the one the reader holds: how many times, and tenths of a second left (0 when it is over). */
export const boosts = all => { const w = new Writer(4 + all.length * 7).u8(Out.boosts).u8(all.length); for (const b of all) w.u16(b.id).u8(b.times).pos(b.x).pos(b.y); return w.done(); };
export const boost = f => new Writer(4).u8(Out.boost).u8(f.times).u16(Math.max(0, Math.round(f.timesLeft * 10))).done();
export const scoreOf = f => Math.round(f.mass * 10);

/** What one player can see. Flags: 1 dash, 2 roll, 4 somersault, 8 protected. */
export function snapshot(time, me, near) {
  const w = new Writer(16 + near.length * 13).u8(Out.snapshot).u32(time).u16(me.seq).u8(near.length);
  for (const f of near) w.u16(f.id).pos(f.x).pos(f.y).u16(Math.round(f.size * 1000)).u8(Math.round(f.light * 255)).u8((f.dashT > 0 ? 1 : 0) | (f.leap === 1 ? 2 : 0) | (f.leap === 2 ? 4 : 0) | (f.safe > 0 ? 8 : 0)).u8(Math.round(Math.min(1, f.leapT) * 255));
  return w.done();
}

/** Reads a client message; null for anything malformed. */
export function read(b) {
  if (!Buffer.isBuffer(b) || b.length < 1) return null;
  switch (b[0]) {
    case In.hello: return b.length === 16 ? { t: In.hello, proto: b[1], hero: b[2], skin: b[3], nameA: b[4], nameB: b[5], num: b[6], mode: b[7], code: b.readUInt32LE(8), token: b.readUInt32LE(12) } : null;
    case In.input: return b.length === 6 ? { t: In.input, seq: b.readUInt16LE(1), dx: b.readInt8(3) / 127, dy: b.readInt8(4) / 127, dash: (b[5] & 1) === 1 } : null;
    case In.ping: return b.length === 5 ? { t: In.ping, at: b.readUInt32LE(1) } : null;
    case In.go: return b.length === 1 ? { t: In.go } : null;
    case In.name: return b.length <= 121 ? { t: In.name, name: b.toString('utf8', 1) } : null;
    case In.level: return b.length === 2 ? { t: In.level, level: Math.min(99, b[1]) } : null;
    case In.report: return b.length === 3 ? { t: In.report, id: b.readUInt16LE(1) } : null;
    case In.laws: return b.length === 3 && b[1] < 32 && b[2] < 3 ? { t: In.laws, own: (b[1] & 1) !== 0, friends: (b[1] & 2) !== 0, calm: (b[1] & 4) !== 0, hidden: (b[1] & 8) !== 0, versus: (b[1] & 16) !== 0, round: b[2] } : null;
    case In.side: return b.length === 1 ? { t: In.side } : null;
    case In.bye: return b.length === 1 ? { t: In.bye } : null;
    default: return null;
  }
}
