import { World, TICK, START_MASS, MAX_MASS, DASH_COST, sizeOf, canEat, clamp, clampX, clampY, move } from './rules.js';
import { randomInt } from 'node:crypto';
import { think, newMind } from './bots.js';
import * as wire from './wire.js';

export const MAX_HUMANS = 30, FISH_WANTED = 18, ORBS_WANTED = 260, ORBS_MAX = 900, HEROES = 5, SKINS = 5, SAFE = 2.5, SIGHT = 36, GHOST = 15;

/** One sea. Humans send a direction and a dash; everything else is decided here. */
export class Room {
  constructor(id, rng = Math.random) {
    this.id = id; this.rng = rng; this.world = World; this.biome = Math.floor(rng() * 6); this.seed = Math.floor(rng() * 65535); this.fish = new Map(); this.orbs = new Map(); this.clients = new Set();
    this.time = 0; this.nextFish = 1; this.nextOrb = 1; this.fresh = []; this.gone = []; this.boardIn = 0; this.empty = 0; this.sizes = [];
    while (this.orbs.size < ORBS_WANTED) this.addOrb(this.anyX(), this.anyY(), 0.5 + rng() * 0.6); this.fillBots(true); this.fresh = []; this.gone = [];
  }
  get humans() { return this.clients.size; }
  anyX() { return (this.rng() * 2 - 1) * (World.halfWidth - 2); }
  anyY() { return World.bottom + 1 + this.rng() * (World.top - World.bottom - 2); }

  addOrb(x, y, v) {
    if (this.orbs.size >= ORBS_MAX) return; let id = this.nextOrb; while (this.orbs.has(id) || id === 0) id = (id + 1) & 65535; this.nextOrb = (id + 1) & 65535;
    const o = { id, x: clampX(x, 0.5), y: clampY(y, 0.5), v }; this.orbs.set(id, o); this.fresh.push(o);
  }
  spill(f, mass, spread, max = 26) { if (mass <= 0) return; const n = clamp(Math.ceil(mass / 1.5), 1, max); for (let i = 0; i < n; i++) { const a = this.rng() * 6.283, r = Math.sqrt(this.rng()) * spread; this.addOrb(f.x + Math.cos(a) * r, f.y + Math.sin(a) * r, mass / n); } }

  spawn(who, mass = START_MASS) {
    let id = this.nextFish; while (this.fish.has(id) || id === 0) id = (id + 1) & 65535; this.nextFish = (id + 1) & 65535; const size = sizeOf(mass); let x = 0, y = 0, best = -1; const mate = who.party ? [...this.fish.values()].find(o => o.party === who.party && !o.ghost) : null;
    for (let i = 0; i < 12; i++) { const px = mate ? clampX(mate.x + (this.rng() - 0.5) * 14, size) : this.anyX(), py = this.anyY(); let near = 1e9; for (const o of this.fish.values()) if (canEat(o.size, size)) near = Math.min(near, Math.hypot(o.x - px, o.y - py) - o.size); if (near > best) { best = near; x = px; y = py; } }
    const f = { id, hero: who.hero % HEROES, skin: who.skin % SKINS, nameA: who.nameA, nameB: who.nameB, num: who.num % 100, party: who.party ?? 0, token: who.token ?? 0, ghost: 0, x, y, vx: 0, vy: 0, fx: x > 0 ? -1 : 1, fy: 0, dx: 0, dy: 0, ddx: 0, ddy: 0, mass, size, light: 1, dashT: 0, leap: 0, leapT: 0, leapRest: 0, wantDash: false, safe: SAFE, bitten: 0, seq: 0, eaten: 0, best: mass, born: this.time, ai: null, client: null };
    this.fish.set(id, f); return f;
  }
  fillBots(first = false) {
    const want = Math.max(this.humans < MAX_HUMANS ? 3 : 0, FISH_WANTED - this.humans); let have = 0, last = null; for (const f of this.fish.values()) if (f.ai && !f.ghost) { have++; if (!last || f.mass < last.mass) last = f; }
    const r = this.rng, byte = () => Math.floor(r() * 256);
    while (have < want) { const b = this.spawn({ hero: byte(), skin: byte(), nameA: byte(), nameB: byte(), num: byte() }, first ? START_MASS * (1 + Math.pow(r(), 3) * 14) : START_MASS * (1 + r())); b.ai = newMind(r); have++; if (!first) this.cast(wire.join(b)); if (!first) break; }
    if (have > want + 1 && last) this.remove(last, true);
  }
  enter(client, who) {
    client.room = this; this.clients.add(client); let f = who.token ? [...this.fish.values()].find(o => o.ghost > 0 && o.token === who.token) : null;
    if (f) { f.ghost = 0; f.ai = null; f.dx = f.dy = 0; f.safe = SAFE; } else { f = this.spawn({ ...who, token: randomInt(1, 2 ** 32) }); this.cast(wire.join(f), client); }
    f.client = client; client.fish = f; this.flushOrbs(client); client.send(wire.welcome(this, f, client.proto)); this.boardIn = 0; return f;
  }
  /** A line that drops leaves the fish swimming by itself for a while, so its owner can come back to it. */
  exit(client, dropped = false) { this.clients.delete(client); const f = client.fish; if (f) { f.client = null; if (dropped) { f.ghost = GHOST; f.ai = newMind(this.rng); } else this.remove(f, true); } client.fish = null; client.room = null; }
  remove(f, burst) { if (!this.fish.delete(f.id)) return; if (burst) this.spill(f, f.mass * 0.6, f.size * 0.7); this.cast(wire.leave(f)); }
  cast(msg, except) { for (const c of this.clients) if (c !== except) c.send(msg); }
  /** Everyone already here must hear about pending light before a newcomer gets the full list. */
  flushOrbs(newcomer) { if (this.fresh.length) { this.cast(wire.orbs(this.fresh), newcomer); this.fresh = []; } if (this.gone.length) { this.cast(wire.eaten(this.gone), newcomer); this.gone = []; } }

  grow(f, m) { f.mass = clamp(f.mass + m, START_MASS * 0.6, MAX_MASS); f.best = Math.max(f.best, f.mass); }

  step(dt = TICK) {
    this.time += dt; const all = [...this.fish.values()];
    for (const f of all) {
      if (f.ghost > 0 && (f.ghost -= dt) <= 0) { this.remove(f, true); continue; }
      if (f.ai && (f.ai.wait -= dt) <= 0) think(f, this); f.safe -= dt; f.bitten -= dt; if (f.mass > 150) f.mass -= f.mass * 0.004 * dt; f.size += (sizeOf(f.mass) - f.size) * (1 - Math.exp(-dt * 5));
      if (move(f, dt) === 'dash') { const lost = f.mass * 0.03; if (f.mass - lost > START_MASS) { f.mass -= lost; this.trail(f, lost); } }
    }
    for (const f of all) if (!f.leap && this.fish.has(f.id)) { const mx = f.x + f.fx * f.size * 0.4, my = f.y + f.fy * f.size * 0.4, r = f.size * 0.42 + 0.3, r2 = r * r; for (const o of this.orbs.values()) { const ox = o.x - mx, oy = o.y - my; if (ox * ox + oy * oy < r2) { this.orbs.delete(o.id); this.gone.push([o.id, f.id]); this.grow(f, o.v); f.light = Math.min(1, f.light + 0.035); } } }
    for (const f of all) for (const o of all) if (f !== o && this.fish.has(f.id) && this.fish.has(o.id)) this.contact(f, o);
    while (this.orbs.size < ORBS_WANTED) this.addOrb(this.anyX(), this.anyY(), 0.5 + this.rng() * 0.6); this.fillBots();
    this.flushOrbs(); this.report(dt);
  }
  trail(f, mass) { for (let i = 0; i < 3; i++) this.addOrb(f.x - f.ddx * f.size * (0.7 + i * 0.45), f.y - f.ddy * f.size * (0.7 + i * 0.45), mass / 3); }

  contact(f, o) {
    if (f.leap || o.leap || f.safe > 0 || o.safe > 0 || f.party && f.party === o.party) return; const mx = f.x + f.fx * f.size * 0.4, my = f.y + f.fy * f.size * 0.4;
    if (canEat(f.size, o.size)) { if (Math.hypot(o.x - mx, o.y - my) < f.size * 0.3 + o.size * 0.26) this.swallow(f, o); return; }
    // A small fish that dashes into a big one's tail tears light out of it.
    if (f.dashT <= 0 || o.bitten > 0) return; const tx = o.x - o.fx * o.size * 0.36, ty = o.y - o.fy * o.size * 0.36; if (Math.hypot(tx - mx, ty - my) > f.size * 0.3 + o.size * 0.2) return;
    const lost = Math.min(o.mass * 0.14, Math.max(0, o.mass - START_MASS)); o.bitten = 1.6; o.mass -= lost; this.grow(f, lost * 0.4); this.spill({ x: tx, y: ty }, lost * 0.6, o.size * 0.5, 12); f.dashT = 0; f.vx = -f.fx * 7; f.vy = -f.fy * 7; f.light = Math.min(1, f.light + DASH_COST); this.cast(wire.bite(o.id, f.id, tx, ty));
  }
  swallow(f, o) {
    const rank = this.rankOf(o); this.fish.delete(o.id); this.grow(f, o.mass * 0.5); f.eaten++; f.light = 1; this.spill(o, o.mass * 0.45, o.size * 0.8); this.cast(wire.kill(o.id, f.id, o.x, o.y));
    if (o.client) { const c = o.client; c.fish = null; c.send(wire.dead({ killer: f.id, rank, best: Math.round(o.best * 10), eaten: o.eaten, seconds: Math.min(65535, Math.round(this.time - o.born)) })); }
  }
  rankOf(f) { let n = 1; for (const o of this.fish.values()) if (o.mass > f.mass) n++; return Math.min(255, n); }

  report(dt) {
    if (!this.clients.size) return; const ms = Math.round(this.time * 1000);
    for (const c of this.clients) { const me = c.fish; if (me) { c.lastX = me.x; } const x = c.lastX ?? 0, sight = SIGHT + (me ? me.size * 2 : 0), near = []; for (const f of this.fish.values()) if (f === me || Math.abs(f.x - x) < sight || c.party && f.party === c.party.id) near.push(f); c.send(wire.snapshot(ms, me ?? { seq: 0 }, near.slice(0, 255)), true); }
    if ((this.boardIn -= dt) > 0) return; this.boardIn = 0.5; const top = [...this.fish.values()].sort((a, b) => b.mass - a.mass); for (const c of this.clients) c.send(wire.board(this.humans, this.fish.size, c.fish ? top.indexOf(c.fish) + 1 : 0, top.slice(0, 5)));
  }
}
