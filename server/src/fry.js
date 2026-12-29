import { World, canEat, clamp, clampX, clampY } from './rules.js';

/** The ordinary little fish everyone feeds on. The order and sizes are the same in ArenaRules.Fry. "shoals" x "count" is how many of each live in a sea. */
export const KINDS = [
  { name: 'sprat', lo: 0.52, hi: 0.68, mass: 0.7, cruise: 1.9, flee: 3.6, shoals: 22, count: 9, spread: 1.9 },
  { name: 'lumi', lo: 0.68, hi: 0.8, mass: 1.1, cruise: 1.3, flee: 3.3, shoals: 36, count: 2, spread: 2.4 },
  { name: 'moonfin', lo: 0.95, hi: 1.12, mass: 2.5, cruise: 1.7, flee: 4.2, shoals: 25, count: 2, spread: 2.2 },
  { name: 'mackerel', lo: 1.5, hi: 1.72, mass: 6, cruise: 2.3, flee: 4.6, shoals: 8, count: 5, spread: 2.8 },
];
export const FRY_WANTED = KINDS.reduce((n, k) => n + k.shoals * k.count, 0), FRY_MAX = 640, CELL = 4;
/** From this size on a player's fish draws the little ones to its mouth, from further away the bigger it is. */
export const PULL_SIZE = 1.9, pullOf = size => Math.min(6, 1.5 + size);
const CELLS = Math.ceil(World.halfWidth * 2 / CELL), cell = x => clamp(Math.floor((x + World.halfWidth) / CELL), 0, CELLS - 1);
export const fryScale = (kind, id) => KINDS[kind].lo + (id % 8) / 7 * (KINDS[kind].hi - KINDS[kind].lo);

/** Shoals drift about; each fish keeps its place in one and bolts from any mouth it fits in. */
export class Fry {
  constructor(room) { this.room = room; this.all = new Map(); this.shoals = []; this.next = 1; this.refill = 0; this.grid = Array.from({ length: CELLS }, () => []); KINDS.forEach((k, kind) => { for (let i = 0; i < k.shoals; i++) { const s = this.shoal(kind, room.anyX(), room.anyY()); this.shoals.push(s); for (let n = 0; n < k.count; n++) this.add(s); } }); }
  shoal(kind, x, y) { const a = this.room.rng() * 6.283; return { kind, x, y, dx: Math.cos(a), dy: Math.sin(a) * 0.35, turn: this.room.rng() * 6, left: 0 }; }
  add(s, x, y) {
    if (this.all.size >= FRY_MAX) return null; let id = this.next; while (id === 0 || this.all.has(id)) id = (id + 1) & 65535; this.next = (id + 1) & 65535; const r = this.room.rng, k = KINDS[s.kind], a = r() * 6.283, d = Math.sqrt(r()) * k.spread, ox = Math.cos(a) * d * 1.4, oy = Math.sin(a) * d * 0.7, size = fryScale(s.kind, id);
    const f = { id, kind: s.kind, size, mass: k.mass, shoal: s, ox, oy, x: clampX(x ?? s.x + ox, size), y: clampY(y ?? s.y + oy, size), vx: 0, vy: 0, scare: 0 }; s.left++; this.all.set(id, f); return f;
  }
  /** Calls back with every little fish whose column is within reach of x. */
  near(x, reach, f) { for (let i = cell(x - reach), e = cell(x + reach); i <= e; i++) for (const o of this.grid[i]) f(o); }
  eat(f) { f.eaten = true; this.all.delete(f.id); f.shoal.left--; }
  /** A fish that is eaten or bitten bursts into small fish that scatter from the spot. */
  burst(x, y, mass, spread, max = 10) {
    const r = this.room.rng; for (let n = 0; mass > 0.5 && n < max; n++) { const kind = mass > 50 ? 3 : mass > 16 ? 2 : mass > 1 ? 1 : 0; let s = null, near = 1e9; for (const o of this.shoals) if (o.kind === kind) { const d = Math.hypot(o.x - x, o.y - y); if (d < near) { near = d; s = o; } } const a = r() * 6.283, f = this.add(s, x + Math.cos(a) * spread, y + Math.sin(a) * spread); if (!f) return; f.vx = Math.cos(a) * 6; f.vy = Math.sin(a) * 6; f.scare = 0.5; mass -= f.mass; }
  }
  step(dt, eaters) {
    const r = this.room.rng, ease = 1 - Math.exp(-dt * 5);
    for (const s of this.shoals) {
      const k = KINDS[s.kind]; if ((s.turn -= dt) <= 0) { s.turn = 4 + r() * 6; const a = r() * 6.283; s.dx = Math.cos(a); s.dy = Math.sin(a) * 0.35; }
      s.x += s.dx * k.cruise * 0.7 * dt; s.y += s.dy * k.cruise * 0.7 * dt; if (Math.abs(s.x) > World.halfWidth - 5) s.dx = -Math.sign(s.x) * Math.abs(s.dx); if (s.y > World.top - 2.5) s.dy = -Math.abs(s.dy); if (s.y < World.bottom + 2.5) s.dy = Math.abs(s.dy);
    }
    for (const g of this.grid) g.length = 0; for (const f of this.all.values()) { f.from = null; f.near = 1e9; this.grid[cell(f.x)].push(f); }
    for (const o of eaters) { if (o.leap) continue; const mx = o.x + o.fx * o.size * 0.4, my = o.y + o.fy * o.size * 0.4, pull = o.pulls = !o.bot && !o.ghost && o.size >= PULL_SIZE ? pullOf(o.size) : 0, reach = pull || 1.5 + o.size * 0.6; this.near(mx, reach, f => { const d = Math.hypot(mx - f.x, my - f.y); if (d < reach && d < f.near && canEat(o.size, f.size)) { f.near = d; f.from = o; } }); }
    for (const f of this.all.values()) {
      const k = KINDS[f.kind]; let wx = f.shoal.x + f.ox - f.x, wy = f.shoal.y + f.oy - f.y, l = Math.hypot(wx, wy) || 1, v = Math.min(k.cruise * 1.25, l * 0.9); wx = wx / l * v; wy = wy / l * v;
      if (f.scare > 0) { f.scare -= dt; wx = f.vx; wy = f.vy; }
      else if (f.from?.pulls) { const o = f.from, ax = o.x + o.fx * o.size * 0.4 - f.x, ay = o.y + o.fy * o.size * 0.4 - f.y, al = Math.hypot(ax, ay) || 1, v = 3.5 + o.size + 4 * (1 - al / o.pulls); wx = ax / al * v; wy = ay / al * v; }
      else if (f.from) { const ax = f.x - f.from.x, ay = f.y - f.from.y, al = Math.hypot(ax, ay) || 1; wx = ax / al * k.flee; wy = ay / al * k.flee; }
      f.vx += (wx - f.vx) * ease; f.vy += (wy - f.vy) * ease; f.x = clampX(f.x + f.vx * dt, f.size); f.y = clamp(f.y + f.vy * dt, World.bottom + 0.6, World.top - 0.9);
    }
    // Eaten fish come back a few at a time, out of everyone's sight.
    const more = 1 + this.room.humans / 60; // a full sea holds half as much again
    if ((this.refill -= dt) > 0 || this.all.size >= FRY_WANTED * more) return; this.refill = 0.05; const thin = this.shoals.filter(s => s.left < Math.ceil(KINDS[s.kind].count * more)); if (!thin.length) return; const s = thin[Math.floor(r() * thin.length)], seen = x => [...this.room.clients].some(c => c.fish && Math.abs(c.fish.x - x) < 6 + c.fish.size * 4);
    if (seen(s.x)) { if (s.left) return; for (let i = 0; i < 8; i++) { const x = this.room.anyX(); if (!seen(x)) { s.x = x; s.y = this.room.anyY(); break; } } if (seen(s.x) && this.all.size > FRY_WANTED * 0.6) return; } this.add(s);
  }
}
