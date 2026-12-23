using UnityEngine;

namespace Lumivore
{
    /// <summary>One animal and its habits. Each way of living is a few lines; what they share is that rock is solid and the hero's light matters.</summary>
    public sealed class DeepCreature
    {
        public readonly DeepSpecies Def; public readonly DeepBody B; public Vector3 Home; public bool Gone; public bool Eaten => away > 0; float away, gulp, full; float t, seed, cool, mood, orbit, rx, rz, speed; Vector3 aim, slot; DeepCreature lead, heir; int state;
        public float Radius => Def.length * B.Size * .5f; public bool Giant => Def.length * B.Size > 12;
        public DeepCreature(DeepSpecies d, Transform root, Vector3 at, float size = 1, DeepCreature leader = null)
        {
            Def = d; B = new DeepBody(root, d.mesh, d.material, d.scale * size) { Pos = at }; Home = at; full = B.Size; seed = Random.value * 100; lead = leader; speed = d.speed * Random.Range(.88f, 1.12f); slot = Random.insideUnitSphere * 3.4f; slot.y *= .55f; aim = at; var f = Random.onUnitSphere; f.y *= .2f; B.Face(f); B.Tick(0, 0); cool = Random.value * 2;
        }
        /// <summary>In the mood for a somersault, as soon as there is room.</summary>
        public void Play() => mood = -1;
        /// <summary>One gulp, and another of its kind drifts in later, out of sight.</summary>
        public void Swallow() { away = 45; gulp = .17f; }
        /// <summary>True while it is being eaten or missing.</summary>
        bool Missing(DeepDive g, float dt)
        {
            if (away <= 0) return false; away -= dt; var b = B; if (gulp > 0) { gulp -= dt; b.Pos = Vector3.Lerp(b.Pos, g.Mouth, 1 - Mathf.Exp(-dt * 24)); b.Size = full * Mathf.Clamp01(gulp / .17f); b.Tick(dt, 24); if (gulp <= 0) b.Go.SetActive(false); away = Mathf.Max(away, .01f); return true; }
            b.Pos = Home; b.Vel = Vector3.zero; if (b.Go.activeSelf) b.Go.SetActive(false); if (away > 0) return true; if ((g.Hero.Pos - Home).magnitude < 24) { away = 4; return true; } b.Size = full; state = 0; cool = 2; return false;
        }
        /// <summary>Great whales are solid: how far a ball must move to be outside this one.</summary>
        public Vector3 Push(Vector3 p, float r) { float L = Def.length * B.Size, along = Mathf.Clamp(Vector3.Dot(p - B.Pos, B.Fwd), -L * .5f, L * .46f), t01 = Mathf.Clamp01((along / L + .5f) * 1.7f); var d = p - B.Pos - B.Fwd * along; float w = L * .088f * Mathf.Lerp(.25f, 1, t01) + r, m = d.magnitude; return m >= w ? Vector3.zero : (m > .01f ? d / m : Vector3.up) * (w - m); }
        public DeepCreature Ring(float x, float z, float phase) { rx = x; rz = z; orbit = phase; return this; }
        public DeepCreature Path(Vector3 from, Vector3 to) { B.Pos = from; aim = to; B.Face(to - from); return this; }
        public void Tick(DeepDive g, float dt)
        {
            t += dt; cool -= dt; var b = B; var hero = g.Hero.Pos; var to = hero - b.Pos; float dist = to.magnitude; if (Def.way == DeepWay.Hunt || Missing(g, dt)) return; if (dist > 95 && Def.way is not (DeepWay.Orbit or DeepWay.Pass) && !(Def.way == DeepWay.School && lead == null)) { if (b.Go.activeSelf) b.Go.SetActive(false); return; } if (!b.Go.activeSelf) b.Go.SetActive(true);
            switch (Def.way)
            {
                case DeepWay.School:
                {
                    // when the one in front is eaten, the next one leads until it comes back; a school never waits for a ghost
                    var front = lead; if (lead != null) { if (!lead.Eaten) lead.heir = null; else { if (lead.heir == null || lead.heir.Eaten) lead.heir = this; front = lead.heir == this ? null : lead.heir; } }
                    Vector3 want; if (front == null) { if ((aim - b.Pos).sqrMagnitude < 9 || cool < 0) { cool = 9; for (int i = 0; i < 12; i++) { aim = Home + Vector3.Scale(Random.insideUnitSphere, new Vector3(20, 7, 20)); if (g.World.Field.At(aim) > 3.5f) break; } } want = (aim - b.Pos).normalized * speed; } else { var s = front.B.Pos + front.B.T.rotation * slot + new Vector3(Mathf.Sin(t * .9f + seed), Mathf.Sin(t * .7f + seed * 2), Mathf.Cos(t * .8f + seed)) * .5f; want = (s - b.Pos) * 1.7f + front.B.Vel * .8f; }
                    if (dist < 3.8f && g.Swimming) { want -= to / Mathf.Max(dist, .3f) * (3.8f - dist) * 5.5f; mood = 1; } mood = Mathf.MoveTowards(mood, 0, dt * .7f); want = Vector3.ClampMagnitude(g.World.Field.Avoid(b.Pos, want, 2.2f), speed * (1.6f + mood * .7f)); /* quicker than a cruise, slower than a dash */ b.Vel = Vector3.MoveTowards(b.Vel, want, dt * (7 + mood * 8)); Go(g, dt, .4f); b.Turn(b.Vel, 320 + mood * 400, dt); float sp = b.Vel.magnitude; b.Amp = Mathf.Lerp(.05f, .13f, sp / 7); b.Tick(dt, 5 + sp * 3); break;
                }
                case DeepWay.Drift:
                {
                    bool bell = Def.id == "atolla", ghost = Def.id == "phantom_jelly"; float pump = Mathf.Sin(b.Phase); var path = Home + new Vector3(Mathf.Sin(t * .05f + seed) * 9, Mathf.Sin(t * .07f + seed * 2) * 5, Mathf.Cos(t * .043f + seed) * 9); var want = (path - b.Pos) * .25f; want = Vector3.ClampMagnitude(g.World.Field.Avoid(b.Pos, want, bell ? 2 : 4), speed);
                    if (bell) { b.Vel = Vector3.Lerp(b.Vel, want + b.Fwd * Mathf.Max(0, pump) * .8f, 1 - Mathf.Exp(-dt * 1.4f)); b.Turn(Vector3.up * 1.3f + want, 14, dt); b.Flare = -.10f - .16f * Mathf.Max(0, pump) + .06f; b.Amp = .10f; b.GlowScale = .55f + .45f * Mathf.Sin(t * .9f + seed); if (g.PulseHits(b.Pos)) mood = 3; if ((mood -= dt) > 0) b.GlowScale = .8f + 1.6f * Mathf.Max(0, Mathf.Sin(t * 14)); Go(g, dt, 1.2f); b.Tick(dt, 2.1f); }
                    else { b.Vel = Vector3.Lerp(b.Vel, b.Fwd * speed, 1 - Mathf.Exp(-dt)); b.Turn(want, 5, dt); b.Amp = ghost ? .10f : .055f; b.Flare = ghost ? -.02f + .03f * Mathf.Sin(t * .5f) : 0; b.GlowScale = .75f + .25f * Mathf.Sin(t * .6f); b.Bank = 0; Go(g, dt, 2.4f); b.Tick(dt, .9f); }
                    break;
                }
                case DeepWay.Hover:
                {
                    // squid and octopus travel fins first and hang in the water between strokes; each holds itself its own way
                    if (cool < 0) { cool = Random.Range(3f, 7f); aim = Home + Vector3.Scale(Random.insideUnitSphere, new Vector3(9, 3.5f, 9)); } var want = Vector3.ClampMagnitude((aim - b.Pos) * .4f, speed); if (dist < 5 && g.Swimming && g.Hero.Vel.magnitude > 8) { want = -to.normalized * speed * 4; mood = 1.6f; } mood = Mathf.MoveTowards(mood, 0, dt); want = g.World.Field.Avoid(b.Pos, want, 2.2f); b.Vel = Vector3.Lerp(b.Vel, want, 1 - Mathf.Exp(-dt * (1.2f + mood * 3))); Go(g, dt, 1.1f); b.Turn(b.Vel * Def.pose.x + Vector3.up * Def.pose.y, (Mathf.Abs(Def.pose.y) > 1 ? 22 : 55) + mood * 120, dt); float s = Mathf.Sin(b.Phase * .5f); b.Flare = (mood > 0 ? -.16f : .10f + .14f * s); b.Amp = .13f; b.GlowScale = .8f + mood * .8f; b.Tick(dt, 2.6f + b.Vel.magnitude * 1.2f + mood * 5); break;
                }
                case DeepWay.Orbit:
                {
                    if (lead != null) { Calf(g, dt); break; }
                    // the great whales: one slow ring through open water, all day
                    orbit += dt * speed / Mathf.Max(rx, rz); Vector3 P(float a) => Home + new Vector3(Mathf.Cos(a) * rx, Mathf.Sin(a * 2.1f) * 2.4f, Mathf.Sin(a) * rz); var next = P(orbit); if (dt > 0) b.Vel = (next - b.Pos) / dt; b.Pos = next; b.Fwd = Vector3.Slerp(b.Fwd, (P(orbit + .06f) - next).normalized, 1 - Mathf.Exp(-dt * 2)); b.Amp = .075f; b.Tick(dt, 1.15f * speed / 3.4f); if (cool < 0) { cool = Random.Range(17f, 30f); if (dist < 110) g.Voice(Def.id == "blue_whale" ? "deep_blue" : "deep_song", b.Local(new Vector3(3, 0, 0)), .9f); } break;
                }
                case DeepWay.Pass:
                {
                    var d = aim - b.Pos; b.Vel = Vector3.Lerp(b.Vel, d.normalized * speed, 1 - Mathf.Exp(-dt)); b.Pos += b.Vel * dt; b.Turn(d, 10, dt); b.Amp = .07f; b.JawTarget = Mathf.Sin(t * .5f) * .5f > .3f ? .35f : 0; b.Tick(dt, 1.5f); if (cool < 0) { cool = Random.Range(3.2f, 5); g.Voice("deep_clicks", b.Local(new Vector3(4, 0, 0)), 1); } if (d.magnitude < 6) Gone = true; break;
                }
                case DeepWay.Lurk:
                {
                    // 0 wait, 1 warn, 2 lunge, 3 go home
                    var mouth = b.Pos + b.Fwd * Radius * .8f; bool light = g.HeroLight > .25f, prey = g.Edible(Def); float notice = (Def.id == "gulper" ? 9 : 7.5f) * (light ? 1 : .55f);
                    if (state == 0) { aim = Home + new Vector3(Mathf.Sin(t * .23f + seed), Mathf.Sin(t * .31f + seed) * .5f, Mathf.Cos(t * .19f + seed)) * 2.4f; var w = Vector3.ClampMagnitude((aim - b.Pos) * .5f, speed); b.Vel = Vector3.Lerp(b.Vel, w, 1 - Mathf.Exp(-dt * 1.5f)); b.Turn(dist < 16 ? to : (b.Vel.sqrMagnitude > .02f ? b.Vel : b.Fwd), 40, dt); b.JawTarget = .12f + .06f * Mathf.Sin(t * .8f + seed); if (prey && g.Swimming && dist < 6.5f) { state = 3; cool = 2.2f; b.Vel = -to.normalized * speed * 5; } else if (cool < 0 && !prey && g.Swimming && dist < notice && !g.HeroSafe && g.World.Field.Sees(b.Pos, hero)) { state = 1; cool = .75f; g.Voice("deep_bite", b.Pos, .45f, 1.5f); } }
                    else if (state == 1) { b.Vel = Vector3.Lerp(b.Vel, -to.normalized * .7f, 1 - Mathf.Exp(-dt * 6)); b.Turn(to, 240, dt); b.JawTarget = 1; b.GlowScale = 1.7f; if (cool < 0) { state = 2; cool = .62f; b.Vel = to.normalized * speed * 6.2f; } }
                    else if (state == 2) { b.Turn(b.Vel, 200, dt); b.JawTarget = 1; if ((hero - mouth).magnitude < Radius * .55f + .45f) { g.Bite(this, b.Fwd, 1); b.JawTarget = 0; b.Jaw = .2f; state = 3; cool = 4; } if (cool < 0) { state = 3; cool = 3.5f; } }
                    else { b.JawTarget = 0; b.GlowScale = 1; var w = Vector3.ClampMagnitude((Home - b.Pos) * .6f, speed * 1.6f); b.Vel = Vector3.Lerp(b.Vel, w, 1 - Mathf.Exp(-dt * 2)); b.Turn(b.Vel, 90, dt); if (cool < 0) { state = 0; cool = 2.5f; } }
                    if (g.PulseHits(b.Pos) && state < 3) { state = 3; cool = 5; b.Hit = .5f; b.Vel = -to.normalized * 7; }
                    Go(g, dt, Radius * .55f); float sp = b.Vel.magnitude; b.Amp = Mathf.Lerp(.045f, .14f, sp / 8); b.Tick(dt, 2.4f + sp * 1.5f); break;
                }
                case DeepWay.Stand:
                {
                    // three stilts on the mud, feelers up, face to the current; it hops when crowded
                    var f = g.World.Field; float high = 1.0f * B.Size, off = f.At(b.Pos) - high; if (state == 0) { b.Vel = Vector3.up * -off * 2.5f; b.Turn(new Vector3(Mathf.Sin(t * .06f + seed), 0, Mathf.Cos(t * .05f + seed)), 9, dt); b.Amp = .02f; if (dist < 3.4f && g.Swimming && g.Hero.Vel.magnitude > 4.5f && cool < 0) { state = 1; cool = 1.5f; var a = -to; a.y = 0; b.Vel = a.normalized * 2.2f + Vector3.up * 2.6f; } }
                    else { b.Vel = Vector3.MoveTowards(b.Vel, Vector3.down * .9f + b.Fwd * .5f, dt * 2.4f); b.Turn(new Vector3(b.Vel.x, 0, b.Vel.z), 60, dt); b.Amp = .06f; if (cool < 0 && off < .05f) { state = 0; cool = 4; } } b.Pos += b.Vel * dt; b.Bank = 0; b.Tick(dt, state == 0 ? 1.2f : 7); break;
                }
                case DeepWay.Glide:
                {
                    // 0 wander, 1 somersault, 2 up for air; strokes come in runs with long glides between
                    bool turtle = Def.id is "loggerhead" or "leatherback", ray = Def.id == "manta"; var f = g.World.Field; Vector3? up = null; float ease = dist < Radius + 7 ? .62f : 1;
                    if (state == 1) { orbit += dt * 58; b.Fwd = Quaternion.AngleAxis(-58 * dt, slot) * b.Fwd; up = Vector3.Cross(b.Fwd, slot); if (orbit >= 360) { state = 0; cool = Random.Range(8f, 14f); mood = Random.Range(24f, 40f); } }
                    else
                    {
                        mood -= dt; bool there = (aim - b.Pos).sqrMagnitude < 12; if (there || cool < 0) { state = 0; cool = 16; if (turtle && !there && mood < 0 && Home.y > -20) { state = 2; mood = Random.Range(35f, 60f); aim = new Vector3(b.Pos.x, -4, b.Pos.z) + b.Fwd * 9; } else for (int i = 0; i < 12; i++) { aim = Home + Vector3.Scale(Random.insideUnitSphere, new Vector3(19, 6, 19)); if (f.At(aim) > Radius + 2.5f) break; } }
                        var w = f.Avoid(b.Pos, (aim - b.Pos).normalized * speed, Radius + 2); w.y *= .6f; b.Turn(w, ray ? 24 : 20, dt); if (ray && mood < 0 && dist < 34 && f.At(b.Pos) > 6 && b.Pos.y < -16 && Mathf.Abs(b.Fwd.y) < .35f) { state = 1; orbit = 0; slot = Vector3.Cross(Vector3.up, b.Fwd).normalized; }
                    }
                    float stroke = state != 0 ? 1 : Mathf.SmoothStep(.12f, 1, Mathf.Sin(t * .55f + seed) * 1.6f + .7f); full = Mathf.Lerp(full, stroke, 1 - Mathf.Exp(-dt * 1.6f)); b.Vel = Vector3.Lerp(b.Vel, b.Fwd * speed * ease * (.72f + .34f * full), 1 - Mathf.Exp(-dt * 2)); Go(g, dt, Radius * .7f); b.Amp = Def.id == "sunfish" ? .02f : (ray ? .56f : .74f) * Mathf.Lerp(.10f, 1, full); b.Tick(dt, (ray ? 1.9f : 2.3f) * (.55f + .45f * full), up);
                    if (turtle && dist < Radius + 3.4f) g.Wake(dt); break;
                }
                case DeepWay.Crawl:
                {
                    var f = g.World.Field; if (cool < 0) { cool = Random.Range(2f, 6f); mood = Random.value < .4f ? 0 : 1; aim = Home + new Vector3(Random.Range(-5f, 5f), 0, Random.Range(-5f, 5f)); } var up = f.Out(b.Pos); var w = Vector3.ProjectOnPlane(aim - b.Pos, up).normalized; b.Turn(w, 60 * mood, dt); b.Fwd = Vector3.ProjectOnPlane(b.Fwd, up).normalized; b.Pos += b.Fwd * speed * mood * dt; b.Pos -= up * (f.At(b.Pos) - .24f * B.Size) * Mathf.Min(1, dt * 8); b.Amp = 0; b.Bank = 0; b.Tick(dt, mood * 16 + 1, up); break;
                }
            }
            if (Def.lampRadius > 0) g.Light.Lamp(b.Local(Def.lampAt), Def.lampRadius, Def.lamp * Mathf.Clamp(b.GlowScale, 0, 1.6f));
        }
        /// <summary>A blue whale calf keeps to its mother's side, drops back, hurries, and calls higher than she does.</summary>
        void Calf(DeepDive g, float dt)
        {
            var b = B; var m = lead.B; var side = Vector3.Cross(Vector3.up, m.Fwd).normalized; var at = m.Pos + side * (11.5f + 2.5f * Mathf.Sin(t * .21f)) - m.Fwd * (3 + 7 * Mathf.Sin(t * .13f)) + Vector3.up * (-2.5f + 3 * Mathf.Sin(t * .29f)); b.Vel = Vector3.Lerp(b.Vel, m.Vel + Vector3.ClampMagnitude((at - b.Pos) * .35f, 3.2f), 1 - Mathf.Exp(-dt * 1.6f)); b.Pos += b.Vel * dt; b.Turn(b.Vel.sqrMagnitude > .1f ? b.Vel : m.Fwd, 26, dt); b.Amp = .085f; b.Tick(dt, 2.3f);
            if (cool < 0) { cool = Random.Range(8f, 15f); if ((g.Hero.Pos - b.Pos).magnitude < 90) g.Voice("deep_blue", b.Pos, .6f, 1.9f); }
        }
        void Go(DeepDive g, float dt, float r) { B.Pos += B.Vel * dt; g.World.Field.Slide(ref B.Pos, ref B.Vel, r); if (B.Pos.y > -3) B.Pos.y = -3; }
    }
}
