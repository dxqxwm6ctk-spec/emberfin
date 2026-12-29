import { World, clamp } from './rules.js';

/** The floating multipliers: the higher the number, the rarer it is and the sooner it runs out. "odds" are out of 100. */
export const BOOSTS = [{ times: 2, odds: 52, secs: 20 }, { times: 3, odds: 28, secs: 14 }, { times: 5, odds: 14, secs: 9 }, { times: 10, odds: 6, secs: 6 }];
/** How many float in a sea at once, seconds between new ones, how long one waits to be found, and the most a multiplier does for a swallowed rival. */
export const FLOATING = 7, EVERY = 2.5, WAITS = 40, RIVAL_MAX = 3;
/** What a held multiplier is really worth: all of it to a small fish, less and less to one already big, so it helps people catch up. */
export const FADES = 60, worth = (f, times = f.times) => 1 + (times - 1) * Math.min(1, FADES / f.mass);

export class Boosts {
  constructor(room) { this.room = room; this.all = []; this.next = 1; this.wait = 0; this.fresh = true; while (this.all.length < FLOATING) this.add(); }
  pick() { let r = this.room.rng() * 100; for (const b of BOOSTS) if ((r -= b.odds) < 0) return b; return BOOSTS[0]; }
  add(kind = this.pick(), x = this.room.anyX() * 0.95, y = clamp(this.room.anyY(), World.bottom + 2, World.top - 3)) { const b = { id: this.next, times: kind.times, secs: kind.secs, x, y, left: WAITS * (0.6 + this.room.rng() * 0.8) }; this.next = this.next % 65535 + 1; this.all.push(b); this.fresh = true; return b; }
  /** Only people pick them up, and a small number never replaces a bigger one. True when somebody took one. */
  step(dt, fish) {
    const kept = []; for (const b of this.all) {
      b.left -= dt; let by = null; for (const f of fish) if (!f.bot && !f.ghost && !f.leap && this.room.fish.has(f.id) && b.times >= f.times && Math.hypot(f.x - b.x, f.y - b.y) < f.size * 0.4 + 0.9) { by = f; break; }
      if (by) { by.times = b.times; by.timesLeft = b.secs; this.room.boosted(by); } if (by || b.left <= 0) this.fresh = true; else kept.push(b);
    }
    this.all = kept; if ((this.wait -= dt) <= 0) { this.wait = EVERY; if (this.all.length < FLOATING) this.add(); }
  }
}
