// Numbers and movement shared with the phone. ArenaRules.cs holds the same values: change both together and raise PROTO.
export const PROTO = 1;
export const TICK = 0.05;
export const World = { halfWidth: 80, bottom: -12.6, top: 15 };
export const START_MASS = 10, MAX_MASS = 1400, EDIBLE = 0.9;
export const DASH_COST = 0.34, DASH_TIME = 0.26, DASH_SPEED = 2.5, LIGHT_REGEN = 0.15;
export const LEAP_ROLL = 1.15, LEAP_FLIP = 1.5, LEAP_REST = 4;

export const sizeOf = m => 0.95 * Math.pow(m / START_MASS, 0.36);
export const speedOf = size => 7.4 / (1 + size * 0.085);
export const accelOf = (size, pushing) => (pushing ? 26 : 11) * Math.max(1, size * 0.6);
export const canEat = (eater, prey) => prey < eater * EDIBLE;
export const clamp = (v, a, b) => v < a ? a : v > b ? b : v;

export const clampX = (x, size) => clamp(x, -World.halfWidth + size * 0.5, World.halfWidth - size * 0.5);
export const clampY = (y, size) => clamp(y, World.bottom + size * 0.25, World.top - size * 0.25);

/** One step of swimming, dashing or leaping. Returns 'dash' or 'leap' when one starts. */
export function move(f, dt) {
  const size = f.size, speed = speedOf(size); let ev = null;
  f.light = Math.min(1, f.light + LIGHT_REGEN * dt); f.leapRest -= dt;
  let dx = f.dx, dy = f.dy; const l = Math.hypot(dx, dy); if (l > 1) { dx /= l; dy /= l; }
  if (f.leap) {
    f.vx += dx * dt * 5; f.x = clampX(f.x + f.vx * dt, size); f.leapT += dt / (f.leap === 2 ? LEAP_FLIP : LEAP_ROLL);
    if (f.leapT >= 1) { f.leap = 0; f.leapT = 0; f.leapRest = LEAP_REST; f.vy = -speed * 0.9; }
    f.wantDash = false; return null;
  }
  if (f.wantDash) {
    f.wantDash = false;
    if (f.dashT <= 0 && f.light >= DASH_COST) { f.light -= DASH_COST; f.dashT = DASH_TIME; if (l > 0.2) { f.ddx = dx / Math.min(l, 1); f.ddy = dy / Math.min(l, 1); } else { f.ddx = f.fx; f.ddy = f.fy; } const n = Math.hypot(f.ddx, f.ddy) || 1; f.ddx /= n; f.ddy /= n; ev = 'dash'; }
  }
  const dashing = f.dashT > 0, up = dashing ? f.ddy : dy, side = dashing ? f.ddx : dx;
  if (up > 0.5 && f.leapRest <= 0 && f.y > World.top - size * 0.25 - 0.2) {
    f.leap = dashing ? 2 : 1; f.leapT = 0; f.dashT = 0; const right = Math.abs(side) > 0.1 ? side > 0 : f.fx >= 0;
    f.vx = Math.max(Math.abs(side) * speed * 0.8, 2.2) * (right ? 1 : -1); f.vy = 0; return 'leap';
  }
  if (dashing) { f.dashT -= dt; f.vx = f.ddx * speed * DASH_SPEED; f.vy = f.ddy * speed * DASH_SPEED; }
  else {
    const wx = dx * speed - f.vx, wy = dy * speed - f.vy, d = Math.hypot(wx, wy), a = accelOf(size, l > 0.1) * dt;
    if (d <= a) { f.vx += wx; f.vy += wy; } else { f.vx += wx / d * a; f.vy += wy / d * a; }
  }
  f.x = clampX(f.x + f.vx * dt, size); f.y = clampY(f.y + f.vy * dt, size);
  const v = Math.hypot(f.vx, f.vy); if (v > 0.4) { f.fx = f.vx / v; f.fy = f.vy / v; }
  return ev;
}
