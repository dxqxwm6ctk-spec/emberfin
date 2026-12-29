import { World, TICK, START_MASS, MAX_MASS, DASH_COST, sizeOf, canEat, clamp, clampX, clampY, move } from './rules.js';
import { randomInt } from 'node:crypto';
import { think, newMind, BOT_GROWTH, SHIELD } from './bots.js';
import { Fry } from './fry.js';
import { Boosts, RIVAL_MAX, worth } from './boosts.js';
import * as wire from './wire.js';
import { LENGTHS } from './laws.js';

export const MAX_HUMANS = 30, FISH_WANTED = 18, HEROES = 5, SKINS = 11, BOUGHT = 5 /* the rest are earned by level, so computer fish never wear them */, SAFE = 2.5, SIGHT = 36, GHOST = 15;
/** Seconds a round lasts, seconds the winners are shown, and how big the first fish must be to wear the crown. */
export const ROUND = LENGTHS[1], PODIUM = 12, CROWN = START_MASS * 2;

/** One sea. Humans send a direction and a dash; everything else is decided here. */
export class Room {
  /** With laws the sea belongs to one team, and their leader's rules hold in it. */
  constructor(id, rng = Math.random, laws = null) {
    this.id = id; this.laws = laws; this.rng = rng; this.world = World; this.biome = Math.floor(rng() * 6); this.seed = Math.floor(rng() * 65535); this.fish = new Map(); this.clients = new Set();
    this.time = 0; this.nextFish = 1; this.gone = []; this.fryIn = 0; this.boardIn = 0; this.empty = 0; this.sizes = []; this.left = this.long; this.over = false; this.number = 1; this.king = null; this.podium = null; this.named = new Map(); // typed names by fish, also of those who just left, so they can be reported
    this.fry = new Fry(this); this.boosts = new Boosts(this); this.fillBots(true);
  }
  get long() { return this.laws ? LENGTHS[this.laws.round] : ROUND; }
  get humans() { return this.clients.size; }
  anyX() { return (this.rng() * 2 - 1) * (World.halfWidth - 2); }
  anyY() { return World.bottom + 1 + this.rng() * (World.top - World.bottom - 2); }

  spawn(who, mass = START_MASS) {
    let id = this.nextFish; while (this.fish.has(id) || id === 0) id = (id + 1) & 65535; this.nextFish = (id + 1) & 65535; const size = sizeOf(mass); let x = 0, y = 0, best = -1; const food = who.token ? this.fry.shoals.filter(s => s.kind < 2 && s.left) : []; // people start beside something they can eat
    const mate = who.party && !who.laws?.friends && !who.laws?.hidden ? [...this.fish.values()].find(o => o.party === who.party && !o.ghost) : null;
    for (let i = 0; i < 12; i++) { const by = food.length ? food[Math.floor(this.rng() * food.length)] : null, px = mate ? clampX(mate.x + (this.rng() - 0.5) * 14, size) : by ? clampX(by.x + (this.rng() < 0.5 ? -5 : 5), size) : this.anyX(), py = by && !mate ? clampY(by.y, size) : this.anyY(); let near = 1e9; for (const o of this.fish.values()) if (canEat(o.size, size)) near = Math.min(near, Math.hypot(o.x - px, o.y - py) - o.size); if (near > best) { best = near; x = px; y = py; } }
    const f = { id, hero: who.hero % HEROES, skin: who.skin % SKINS, nameA: who.nameA, nameB: who.nameB, num: who.num % 100, name: who.name ?? '', level: who.level ?? 0, party: who.party ?? 0, laws: who.laws ?? null, token: who.token ?? 0, ghost: 0, x, y, vx: 0, vy: 0, fx: x > 0 ? -1 : 1, fy: 0, dx: 0, dy: 0, ddx: 0, ddy: 0, mass, size, light: 1, dashT: 0, leap: 0, leapT: 0, leapRest: 0, wantDash: false, safe: SAFE, bitten: 0, seq: 0, eaten: 0, times: 1, timesLeft: 0, best: mass, born: this.time, ai: null, client: null };
    this.fish.set(id, f); this.named.delete(id); if (f.name) { this.named.set(id, f.name); if (this.named.size > 200) this.named.delete(this.named.keys().next().value); } return f;
  }
  fillBots(first = false) {
    const want = Math.max(this.humans < MAX_HUMANS ? 3 : 0, FISH_WANTED - this.humans); let have = 0, last = null; for (const f of this.fish.values()) if (f.ai && !f.ghost) { have++; if (!last || f.mass < last.mass) last = f; }
    const r = this.rng, byte = () => Math.floor(r() * 256);
    while (have < want) { const b = this.spawn({ hero: byte(), skin: byte() % BOUGHT, nameA: byte(), nameB: byte(), num: byte() }, first ? this.botMass() : START_MASS * (0.6 + r() * 0.6)); b.bot = true; b.ai = newMind(r); have++; if (!first) this.cast(wire.join(b)); if (!first) break; }
    if (have > want + 1 && last) this.remove(last, true);
  }
  enter(client, who) {
    client.room = this; this.clients.add(client); let f = who.token ? [...this.fish.values()].find(o => o.ghost > 0 && o.token === who.token) : null;
    if (f) { f.ghost = 0; f.ai = null; f.dx = f.dy = 0; f.safe = SAFE; } else { f = this.spawn({ ...who, token: randomInt(1, 2 ** 32) }); this.cast(wire.join(f), client); if (f.name) this.cast(wire.names([f]), client); if (f.level) this.cast(wire.levels([f]), client); }
    f.client = client; client.fish = f; client.send(wire.welcome(this, f, client.proto)); const named = [...this.fish.values()].filter(x => x.name); if (named.length) client.send(wire.names(named)); const high = [...this.fish.values()].filter(x => x.level); if (high.length) client.send(wire.levels(high)); client.send(wire.boosts(this.boosts.all)); if (f.times > 1) client.send(wire.boost(f)); if (this.over) client.send(wire.podium(this.podium, this.podium.of.get(f.id))); this.boardIn = 0; return f;
  }
  /** Takes typed names away; the phones go back to the name they make themselves. */
  unname(bad) { const hit = []; for (const f of this.fish.values()) if (f.name && bad(f.name)) { f.name = ''; hit.push(f); } if (hit.length) this.cast(wire.names(hit)); for (const f of this.podium?.top ?? []) if (bad(f.name)) f.name = ''; }
  /** Tells a player about the multiplier they hold. */
  boosted(f) { f.client?.send(wire.boost(f)); }
  /** Somebody went up a level while swimming. */
  ranked(f, level) { f.level = level; this.cast(wire.levels([f])); }
  /** A line that drops leaves the fish swimming by itself for a while, so its owner can come back to it. */
  exit(client, dropped = false) { this.clients.delete(client); const f = client.fish; if (f) { f.client = null; if (dropped) { f.ghost = GHOST; f.ai = newMind(this.rng); } else this.remove(f, true); } client.fish = null; client.room = null; }
  remove(f, burst) { if (!this.fish.delete(f.id)) return; if (burst) this.fry.burst(f.x, f.y, f.mass * 0.5, f.size * 0.4); this.cast(wire.leave(f)); }
  cast(msg, except) { for (const c of this.clients) if (c !== except) c.send(msg); }
  /** Computer fish grow slowly and each stops at its own size, so the top of the board is there for people to take. */
  grow(f, m) { if (this.over) return; if (f.bot && m > 0) m = f.mass > f.ai.full ? 0 : m * BOT_GROWTH; f.mass = clamp(f.mass + m, START_MASS * 0.6, MAX_MASS); f.best = Math.max(f.best, f.mass); }

  /** The bell: the biggest fish wins, everybody sees the winners, and nobody can be eaten until the next round. */
  finish() {
    const all = [...this.fish.values()].sort((a, b) => b.mass - a.mass), of = new Map(); all.forEach((f, i) => of.set(f.id, { place: i + 1, score: wire.scoreOf(f), best: Math.round(f.best * 10), eaten: f.eaten }));
    this.over = true; this.left = PODIUM; this.king = all[0] ?? null; this.podium = { number: this.number, total: all.length, of, top: all.slice(0, 3).map(f => ({ ...f, score: wire.scoreOf(f) })) };
    if (this.laws?.versus) this.cast(wire.sides(this.sides = this.weigh()));
    for (const c of this.clients) c.send(wire.podium(this.podium, c.fish && of.get(c.fish.id))); this.boardIn = 0;
  }
  /** Everyone starts small again where they are, so the next round is open to all. */
  restart() {
    this.over = false; this.left = this.long; this.number = this.number % 65535 + 1; this.king = null; this.podium = null; this.boardIn = 0;
    for (const f of this.fish.values()) { f.mass = f.bot ? this.botMass() : START_MASS; f.best = f.mass; f.eaten = 0; if (f.times > 1) { f.times = 1; f.timesLeft = 0; this.boosted(f); } f.born = this.time; f.safe = SAFE; f.bitten = 0; f.light = 1; if (f.bot) f.ai = newMind(this.rng); }
  }
  botMass() { return START_MASS * (0.6 + Math.pow(this.rng(), 3) * 8); }

  step(dt = TICK) {
    this.time += dt; if ((this.left -= dt) <= 0) { if (this.over) this.restart(); else this.finish(); }
    const all = [...this.fish.values()];
    for (const f of all) {
      if (f.ghost > 0 && (f.ghost -= dt) <= 0) { this.remove(f, true); continue; }
      if (f.ai && (f.ai.wait -= dt) <= 0) think(f, this); f.safe -= dt; f.bitten -= dt; if (f.times > 1 && !this.over && (f.timesLeft -= dt) <= 0) { f.times = 1; f.timesLeft = 0; this.boosted(f); } if (f.mass > 150) f.mass -= f.mass * 0.004 * dt; f.size += (sizeOf(f.mass) - f.size) * (1 - Math.exp(-dt * 5));
      if (move(f, dt) === 'dash') { const lost = f.mass * 0.03; if (f.mass - lost > START_MASS) f.mass -= lost; }
    }
    this.fry.step(dt, all);
    for (const f of all) if (!f.leap && this.fish.has(f.id)) { const mx = f.x + f.fx * f.size * 0.4, my = f.y + f.fy * f.size * 0.4; this.fry.near(mx, f.size * 0.36 + 0.7, o => { if (o.eaten || !canEat(f.size, o.size)) return; const ox = o.x - mx, oy = o.y - my, r = f.size * 0.36 + o.size * 0.3 + 0.12; if (ox * ox + oy * oy < r * r) { this.fry.eat(o); this.gone.push([o.id, f.id]); this.grow(f, o.mass * worth(f)); f.light = Math.min(1, f.light + 0.05); } }); }
    for (const f of all) for (const o of all) if (f !== o && this.fish.has(f.id) && this.fish.has(o.id)) this.contact(f, o);
    if (!this.over) this.boosts.step(dt, all); if (this.boosts.fresh) { this.boosts.fresh = false; this.cast(wire.boosts(this.boosts.all)); }
    this.fillBots(); while (this.gone.length) this.cast(wire.gulp(this.gone.splice(0, 250))); this.report(dt);
  }

  contact(f, o) {
    if (this.over || f.leap || o.leap || f.safe > 0 || o.safe > 0 || f.party && f.party === o.party && !f.laws?.friends || this.laws?.calm && f.bot && !o.bot) return; const mx = f.x + f.fx * f.size * 0.4, my = f.y + f.fy * f.size * 0.4;
    // The mouth itself has to be on the other fish; being near is not enough, however big the eater.
    if (canEat(f.size, o.size)) { if (f.bot && o.client && this.time - o.born < SHIELD) return; if (Math.hypot(o.x - mx, o.y - my) < f.size * 0.17 + o.size * 0.24) this.swallow(f, o); return; }
    // A small fish that dashes into a big one's tail tears a bite out of it.
    if (f.dashT <= 0 || o.bitten > 0) return; const tx = o.x - o.fx * o.size * 0.36, ty = o.y - o.fy * o.size * 0.36; if (Math.hypot(tx - mx, ty - my) > f.size * 0.3 + o.size * 0.2) return;
    const lost = Math.min(o.mass * 0.14, Math.max(0, o.mass - START_MASS)); o.bitten = 1.6; o.mass -= lost; this.grow(f, lost * 0.4); this.fry.burst(tx, ty, lost * 0.6, o.size * 0.3, 5); f.dashT = 0; f.vx = -f.fx * 7; f.vy = -f.fy * 7; f.light = Math.min(1, f.light + DASH_COST); this.cast(wire.bite(o.id, f.id, tx, ty));
  }
  swallow(f, o) {
    const rank = this.rankOf(o); this.fish.delete(o.id); this.grow(f, o.mass * 0.5 * worth(f, Math.min(f.times, RIVAL_MAX))); f.eaten++; f.light = 1; this.fry.burst(o.x, o.y, o.mass * 0.45, o.size * 0.4); this.cast(wire.kill(o.id, f.id, o.x, o.y));
    if (o.client) { const c = o.client; c.fish = null; c.send(wire.dead({ killer: f.id, rank, best: Math.round(o.best * 10), eaten: o.eaten, seconds: Math.min(65535, Math.round(this.time - o.born)) })); }
  }
  /** A match is won by the side that weighs more at the bell. */
  weigh() { const s = [0, 0]; for (const f of this.fish.values()) if (f.party) s[f.party & 1] += wire.scoreOf(f); return s; }
  rankOf(f) { let n = 1; for (const o of this.fish.values()) if (o.mass > f.mass) n++; return Math.min(255, n); }

  report(dt) {
    if (!this.clients.size) return; const ms = Math.round(this.time * 1000);
    for (const c of this.clients) { const me = c.fish; if (me) { c.lastX = me.x; } const x = c.lastX ?? 0, sight = SIGHT + (me ? me.size * 2 : 0), near = []; for (const f of this.fish.values()) if (f === me || Math.abs(f.x - x) < sight || c.party && f.party === (me?.party ?? c.party.id + (this.laws?.versus ? c.side : 0))) near.push(f); c.send(wire.snapshot(ms, me ?? { seq: 0 }, near.slice(0, 255)), true); }
    if ((this.fryIn -= dt) <= 0) { this.fryIn += 0.2; for (const c of this.clients) { const x = c.lastX ?? 0, y = c.fish?.y ?? 0, tall = c.fish ? 8 + c.fish.size * 3 : 28, sight = c.fish ? 13 + c.fish.size * 4.5 : 28, near = []; this.fry.near(x, sight, f => { if (!f.eaten && Math.abs(f.y - y) < tall) near.push(f); }); c.send(wire.fry(ms, near.slice(0, 255)), true); } }
    if ((this.boardIn -= dt) > 0) return; this.boardIn = 0.5; const top = [...this.fish.values()].sort((a, b) => b.mass - a.mass); for (const c of this.clients) c.send(wire.board(this.humans, this.fish.size, c.fish ? top.indexOf(c.fish) + 1 : 0, top.slice(0, 5)));
    if (!this.over) this.king = top[0]?.mass >= CROWN ? top[0] : null; this.cast(wire.round(this)); if (this.laws?.versus) this.cast(wire.sides(this.over ? this.sides : this.weigh()));
  }
}
