import { World, canEat, DASH_COST } from './rules.js';

/** Seconds a newcomer is left alone by computer fish; other people get no such orders. */
export const MERCY = 40, SHIELD = 20;
/** What a computer fish keeps of everything it eats. */
export const BOT_GROWTH = 0.8;

/** Computer fish: run from what can eat them, chase what they can eat, otherwise feed on little fish. They swim slower than people do, and only one at a time goes after the same person. */
export function think(b, room) {
  const ai = b.ai, r = room.rng; ai.wait = 0.18 + r() * 0.2; ai.age += ai.wait;
  const busy = o => { for (const x of room.fish.values()) if (x !== b && x.ai?.after === o.id) return true; return false; };
  ai.after = 0; let danger = null, dd = 1e9, prey = null, pd = 1e9;
  for (const o of room.fish.values()) {
    if (o === b || o.leap || o.safe > 0 || b.party && o.party === b.party) continue; const d = Math.hypot(o.x - b.x, o.y - b.y) - (o.size + b.size) * 0.4;
    if (canEat(o.size, b.size)) { if (d < dd) { dd = d; danger = o; } } else if (d < pd && canEat(b.size, o.size) && o.size > b.size * 0.4 && !(o.client && (room.time - o.born < MERCY || busy(o))) && !(room.laws?.calm && !o.bot)) { pd = d; prey = o; }
  }
  const go = (x, y, pace = ai.pace) => { const l = Math.hypot(x, y) || 1; b.dx = x / l * pace; b.dy = y / l * pace; };
  if (danger && dd < ai.fear) {
    let x = b.x - danger.x, y = b.y - danger.y; const l = Math.hypot(x, y) || 1; x /= l; y /= l;
    if (b.x < -World.halfWidth + 5 && x < 0) x = 1; if (b.x > World.halfWidth - 5 && x > 0) x = -1; if (b.y < World.bottom + 2 && y < 0) y = 0.4;
    if (b.y > World.top - 5 && b.leapRest <= 0) y = Math.max(y, 1); go(x, y); if (dd < 2.4 && b.light >= DASH_COST && r() < ai.skill) b.wantDash = true; return;
  }
  if (prey && pd < ai.greed && ai.bored <= 0) {
    const t = Math.min(0.5, pd / 9); go(prey.x + prey.vx * t - b.x, prey.y + prey.vy * t - b.y); ai.chase += ai.wait; if (prey.client) ai.after = prey.id;
    if (pd < 3 && b.light > 0.6 && r() < ai.skill * (prey.client ? 0.12 : 0.5)) b.wantDash = true; if (ai.chase > (prey.client ? 2.5 : 5)) { ai.chase = 0; ai.bored = 9; } return;
  }
  ai.bored -= ai.wait; ai.chase = 0; let best = null, bs = 1e9;
  if (!b.bot || b.mass <= ai.full) for (const o of room.fry.all.values()) { if (!canEat(b.size, o.size)) continue; const d = Math.hypot(o.x - b.x, o.y - b.y) - o.mass * 0.4; if (d < bs) { bs = d; best = o; } }
  if (best) go(best.x - b.x + (r() - 0.5), best.y - b.y + (r() - 0.5)); else { if (r() < 0.06 || Math.abs(b.x) > World.halfWidth - 6 && b.x * ai.way > 0) ai.way = -ai.way; go(ai.way, Math.sin(ai.age * 0.7) * 0.5 - b.y * 0.02, ai.pace * 0.6); }
}
export const newMind = r => ({ wait: r(), age: 0, chase: 0, bored: 0, fear: 2.5 + r() * 3, greed: 3.5 + r() * 3.5, skill: 0.1 + r() * 0.35, pace: 0.62 + r() * 0.2, full: 16 + Math.pow(r(), 3) * 520, after: 0, way: r() < 0.5 ? -1 : 1 });
