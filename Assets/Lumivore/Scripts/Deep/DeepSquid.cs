using UnityEngine;

namespace Lumivore
{
    /// <summary>The giant squid. It notices light, keeps its distance while it makes up its mind, turns its arms toward you, and comes. It cannot follow into tight rock and it hates being dazzled.</summary>
    public sealed class DeepSquid : DeepHunter
    {
        public enum Mood { Away, Stalk, Turn, Charge, Past, Flee }
        public Mood State { get; private set; } = Mood.Away; public float Danger { get; private set; } float side = 1, curl, wantCurl, hidden, charges, reach = .55f; Vector3 dash; bool struck; const float R = 2.6f;
        public DeepSquid(DeepSpecies d, Transform root) : base(d, root) { }
        public override bool Here => State != Mood.Away; public override bool Striking => State is Mood.Turn or Mood.Charge; public override bool Hunting => State is Mood.Stalk or Mood.Turn or Mood.Charge or Mood.Past; public Vector3 Crown => B.Pos + B.Fwd * B.Size * 1.6f;
        public override void Reset() { State = Mood.Away; Danger = 0; B.Go.SetActive(false); }
        public void Provoke(float a) => Danger += a;
        void To(Mood m) { State = m; t = 0; }
        public override void Tick(DeepDive g, float dt)
        {
            t += dt; var f = g.World.Field; var hero = g.Hero.Pos; var to = hero - B.Pos; float dist = to.magnitude; bool deep = hero.y < -56; float room = g.Sheltered ? 0 : f.At(hero);
            if (State == Mood.Away)
            {
                Danger += deep && g.Swimming ? dt * (.024f + .026f * g.HeroLight) : -dt * .05f; Danger = Mathf.Clamp(Danger, 0, g.Moments.Watched ? .6f : 1.2f); if (Danger < 1 || room < 4.5f || !g.Swimming) return;
                for (int i = 0; i < 24; i++) { var d = Random.onUnitSphere; d.y = -Mathf.Abs(d.y) * .5f + .1f; if (i < 14) d = (d - g.CamFwd * -.9f).normalized; var p = hero + d.normalized * 50; if (Mathf.Abs(p.x) > 92 || Mathf.Abs(p.z) > 92 || p.y < -150 || f.At(p) < 5) continue; B.Pos = p; B.Vel = Vector3.zero; B.Face(-(hero - p)); B.Fade = 0; B.Go.SetActive(true); charges = 0; hidden = 0; side = Random.value < .5f ? 1 : -1; To(Mood.Stalk); g.Say("deep_dread", .9f); g.OnStalked(); break; } return;
            }
            B.Fade = Mathf.MoveTowards(B.Fade, 1, dt * .8f); hidden = room < 3.4f ? hidden + dt : Mathf.Max(0, hidden - dt * 2); if ((!deep && hero.y > -44 || hidden > 5 || g.Sheltered || !g.Alive) && State != Mood.Flee) { To(Mood.Flee); Danger = .25f; if (hidden > 5) g.Hint("deep_hid", "It cannot reach you in tight rock. It has lost you."); }
            if (g.PulseHits(B.Pos) && dist < 30 && State != Mood.Flee) { B.Hit = 1; Danger = .1f; To(Mood.Flee); g.Say("deep_flinch", 1); g.OnDazzled(); }
            Vector3 want; float accel = 14, turn = 90, beat = 3;
            switch (State)
            {
                case Mood.Stalk:
                {
                    // mantle first, circling at the edge of sight
                    float keep = Mathf.Lerp(34, 19, t / 7); var tan = Vector3.Cross(Vector3.up, to.normalized) * side; want = tan * 6.5f + to.normalized * (dist - keep) * .9f + Vector3.up * Mathf.Sin(t * .7f) * 1.5f; want = Vector3.ClampMagnitude(want, 13); want = f.Avoid(B.Pos, want, 7); B.Turn(-B.Vel, 70, dt); wantCurl = -.05f; reach = Mathf.Lerp(reach, .5f, dt * 2); if (t > 6.5f && dist < 30 && f.Sees(B.Pos, hero) && !g.HeroSafe) { To(Mood.Turn); g.Say("deep_warn", 1); } break;
                }
                case Mood.Turn: want = -to.normalized * 2.4f; turn = 210; B.Turn(to, turn, dt); wantCurl = Mathf.SmoothStep(0, .62f, t / .9f); reach = Mathf.Lerp(reach, .42f, dt * 5); accel = 20; if (t > 1.15f) { To(Mood.Charge); struck = false; dash = to.normalized; g.Say("deep_rush", 1); } break;
                case Mood.Charge:
                {
                    dash = Vector3.RotateTowards(dash, to.normalized, (t < .7f ? 62 : 24) * Mathf.Deg2Rad * dt, 0); want = dash * 23; accel = 60; B.Turn(dash, 200, dt); wantCurl = dist < 13 ? .50f : .22f; reach = Mathf.Lerp(reach, dist < 17 ? 1.12f : .5f, dt * 9); beat = 9;
                    if (!struck && (hero - Crown).magnitude < 2.5f) { struck = true; wantCurl = -.2f; if (g.Bite(null, dash, 1, "deep_squid", "The squid. Dash aside when it turns its arms to you, or dazzle it with your light.")) { Danger = .2f; } To(Mood.Past); } else if (t > 2.3f || t > .4f && Vector3.Dot(to, dash) < -3) To(Mood.Past); if (f.At(B.Pos + dash * 5) < 1.5f && t > .3f) To(Mood.Past); break;
                }
                case Mood.Past: want = Vector3.ClampMagnitude(B.Vel, 12) * .8f + Vector3.up * 1; want = f.Avoid(B.Pos, want, 6); accel = 10; wantCurl = -.06f; reach = Mathf.Lerp(reach, .5f, dt * 2); B.Turn(t > 1 ? -B.Vel : B.Fwd, 120, dt); if (t > 3) { charges++; if (charges >= 3) { To(Mood.Flee); Danger = .15f; } else { side = -side; To(Mood.Stalk); t = 3.2f; } } break;
                default: want = (-to.normalized + Vector3.down * .25f) * 25; want = f.Avoid(B.Pos, want, 6); accel = 48; turn = 260; B.Turn(-B.Vel, turn, dt); wantCurl = -.14f; reach = Mathf.Lerp(reach, .45f, dt * 4); beat = 8; if (t > 1.6f) B.Fade = Mathf.MoveTowards(B.Fade, 0, dt * 1.7f); if (dist > 62 || t > 3) { State = Mood.Away; B.Go.SetActive(false); } break;
            }
            B.Vel = Vector3.MoveTowards(B.Vel, want, accel * dt); B.Pos += B.Vel * dt; f.Slide(ref B.Pos, ref B.Vel, State == Mood.Charge ? 1.7f : R); curl = Mathf.Lerp(curl, wantCurl, 1 - Mathf.Exp(-dt * 6)); B.Flare = curl; B.Reach = reach; B.Amp = State == Mood.Charge ? .05f : .15f; B.GlowScale = State is Mood.Turn or Mood.Charge ? 2.2f : 1; B.Tick(dt, beat);
        }
    }
}
