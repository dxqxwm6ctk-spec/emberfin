import { World, canEat, DASH_COST } from './rules.js';

/** Seconds a newcomer is left alone by computer fish; other people get no such orders. */
export const MERCY = 20;

/** Computer fish: run from what can eat them, chase what they can eat, otherwise gather light. */
export function think(b, room) {
  const ai = b.ai, r = room.rng; ai.wait = 0.18 + r() * 0.2; ai.age += ai.wait;
  let danger = null, dd = 1e9, prey = null, pd = 1e9;
  for (const o of room.fish.values()) {
    if (o === b || o.leap || o.safe > 0 || b.party && o.party === b.party) continue; const d = Math.hypot(o.x - b.x, o.y - b.y) - (o.size + b.size) * 0.4;
    if (canEat(o.size, b.size)) { if (d < dd) { dd = d; danger = o; } } else if (d < pd && canEat(b.size, o.size) && o.size > b.size * 0.4 && !(o.client && room.time - o.born < MERCY)) { pd = d; prey = o; }
  }
  const go = (x, y) => { const l = Math.hypot(x, y) || 1; b.dx = x / l; b.dy = y / l; };
  if (danger && dd < ai.fear) {
    let x = b.x - danger.x, y = b.y - danger.y; const l = Math.hypot(x, y) || 1; x /= l; y /= l;
    if (b.x < -World.halfWidth + 5 && x < 0) x = 1; if (b.x > World.halfWidth - 5 && x > 0) x = -1; if (b.y < World.bottom + 2 && y < 0) y = 0.4;
    if (b.y > World.top - 5 && b.leapRest <= 0) y = Math.max(y, 1); go(x, y); if (dd < 2.4 && b.light >= DASH_COST && r() < ai.skill) b.wantDash = true; return;
  }
  if (prey && pd < ai.greed && ai.bored <= 0) {
    const t = Math.min(0.5, pd / 9); go(prey.x + prey.vx * t - b.x, prey.y + prey.vy * t - b.y); ai.chase += ai.wait;
    if (pd < 3 && b.light > 0.6 && r() < ai.skill * 0.5) b.wantDash = true; if (ai.chase > 5) { ai.chase = 0; ai.bored = 6; } return;
  }
  ai.bored -= ai.wait; ai.chase = 0; let best = null, bs = 1e9;
  for (const o of room.orbs.values()) { const d = Math.hypot(o.x - b.x, o.y - b.y) - o.v * 1.5; if (d < bs) { bs = d; best = o; } }
  if (best) go(best.x - b.x + (r() - 0.5) * 0.6, best.y - b.y + (r() - 0.5) * 0.6); else go(r() - 0.5, r() - 0.5);
}
export const newMind = r => ({ wait: r(), age: 0, chase: 0, bored: 0, fear: 4 + r() * 4, greed: 5 + r() * 6, skill: 0.2 + r() * 0.5 });
