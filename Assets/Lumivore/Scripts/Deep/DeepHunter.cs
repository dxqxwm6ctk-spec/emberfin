using UnityEngine;

namespace Lumivore
{
    /// <summary>What the great hunters share, so the display and the camera treat them alike.</summary>
    public abstract class DeepHunter
    {
        public readonly DeepBody B; public readonly DeepSpecies Def; protected float t;
        protected DeepHunter(DeepSpecies d, Transform root) { Def = d; B = new DeepBody(root, d.mesh, d.material, d.scale); B.Go.SetActive(false); }
        /// <summary>In the water at all; after the hero; about to strike.</summary>
        public abstract bool Here { get; } public abstract bool Hunting { get; } public abstract bool Striking { get; }
        public float Near(Vector3 p) => Here ? (B.Pos - p).magnitude : 999; public abstract void Reset(); public abstract void Tick(DeepDive g, float dt);
        /// <summary>A sound reached the water at this place. Loudness 1 carries about sixty units.</summary>
        public virtual void Hear(Vector3 at, float loud) { }
    }

    /// <summary>The Greenland shark. It is all but blind, so light means nothing to it: it goes to the last place it heard something. Drift and it slides past; send a pulse and leave, and it visits the pulse.</summary>
    public sealed class DeepShark : DeepHunter
    {
        public enum Mood { Away, Roam, Listen, Seek, Coil, Strike, Past, Search }
        static readonly Vector3[] Round = { new(-34, -446, -28), new(24, -470, -48), new(48, -516, -4), new(12, -541, 26), new(-46, -536, -2), new(-14, -498, 48), new(32, -474, 36) };
        public Mood State { get; private set; } = Mood.Away; public Vector3 Last { get; private set; } int leg; float quiet = 99, voice; Vector3 dash; bool struck; const float R = 1.7f;
        public DeepShark(DeepSpecies d, Transform root) : base(d, root) { }
        public override bool Here => State != Mood.Away; public override bool Hunting => State is Mood.Listen or Mood.Seek or Mood.Coil or Mood.Strike or Mood.Search; public override bool Striking => State is Mood.Coil or Mood.Strike; public Vector3 Mouth => B.Pos + B.Fwd * Def.length * B.Size * .36f;
        public override void Reset() { State = Mood.Away; B.Go.SetActive(false); quiet = 99; }
        void To(Mood m) { State = m; t = 0; }
        public override void Hear(Vector3 at, float loud)
        {
            if (State == Mood.Away || loud <= .02f) return; float d = (at - B.Pos).magnitude, range = loud * 74; if (d > range) return; Last = at; quiet = 0; if (State is Mood.Roam or Mood.Search && (d < range * .8f || loud > .8f)) To(State == Mood.Search ? Mood.Seek : Mood.Listen);
        }
        /// <summary>Playtests bring it close.</summary>
        public void Call(Vector3 at) { B.Pos = at; State = Mood.Roam; B.Go.SetActive(true); }
        public override void Tick(DeepDive g, float dt)
        {
            t += dt; quiet += dt; voice -= dt; var f = g.World.Field; var hero = g.Hero.Pos; var to = hero - B.Pos; float dist = to.magnitude; var toMouth = hero - Mouth; bool hid = g.Sheltered || f.At(hero) < 2.1f;
            if (State == Mood.Away) { if (!g.Swimming || t < 6) return; int far = 0; float best = 0; for (int i = 0; i < Round.Length; i++) { float d = (Round[i] - hero).magnitude; if (d > best) { best = d; far = i; } } B.Pos = Round[far]; leg = (far + 1) % Round.Length; B.Vel = Vector3.zero; B.Face(Round[leg] - B.Pos); B.Fade = 0; B.Go.SetActive(true); To(Mood.Roam); return; }
            B.Fade = Mathf.MoveTowards(B.Fade, 1, dt * .5f); if (!g.Alive && State != Mood.Past) To(Mood.Past); Vector3 want; float accel = 5, turn = 34, beat = 1.5f; B.JawTarget = .04f; B.GlowScale = 1;
            switch (State)
            {
                case Mood.Roam:
                    var way = Round[leg] - B.Pos; if (way.magnitude < 9) leg = (leg + 1) % Round.Length; want = way.normalized * 2.9f; B.JawTarget = .05f + .05f * Mathf.Sin(t * .7f); if (dist < 2.8f && !hid) Coil(g, to); break;
                case Mood.Listen:
                    // it stops, and turns its head to where the sound was
                    want = B.Fwd * .7f; accel = 4; turn = 70; B.Turn(Last - B.Pos, turn, dt); beat = .6f; if (t < dt * 1.5f) { g.Voice("deep_listen", B.Pos, 1); g.OnHeard(); } if (t > 1.7f) To(Mood.Seek); break;
                case Mood.Seek:
                    var go = Last - B.Pos; want = go.normalized * Mathf.Lerp(3.5f, 6.7f, Mathf.Clamp01(t * .6f)); turn = 62; accel = 7; beat = 2.7f; B.JawTarget = .12f; if (toMouth.magnitude < 9.5f && !hid && (quiet < .5f || toMouth.magnitude < 3.2f) && f.Sees(Mouth, hero)) Coil(g, to); else if (go.magnitude < 3.4f || t > 16) { To(Mood.Search); g.Say("deep_listen", .5f, 1.25f); } break;
                case Mood.Coil:
                    want = B.Fwd * -.4f; accel = 16; turn = 150; B.Turn(to, turn, dt); B.JawTarget = 1; beat = .8f; if (t > .62f) { dash = to.normalized; struck = false; To(Mood.Strike); g.Say("deep_rush", .9f, .8f); } break;
                case Mood.Strike:
                    dash = Vector3.RotateTowards(dash, to.normalized, 26 * Mathf.Deg2Rad * dt, 0); want = dash * 19; accel = 85; B.Turn(dash, 260, dt); beat = 8; B.JawTarget = 1; if (!struck && toMouth.magnitude < 1.9f) { struck = true; B.Jaw = .2f; g.Bite(null, dash, 1, "deep_bitten", "It hunts by sound. Drift, and it cannot find you."); To(Mood.Past); } else if (t > .95f || t > .3f && Vector3.Dot(to, dash) < -2 || f.At(B.Pos + dash * 4) < 1.2f && t > .2f) To(Mood.Past); break;
                case Mood.Past:
                    want = f.Avoid(B.Pos, B.Fwd * 5, 6); accel = 9; if (t > 2.6f) { Last = quiet < 1.2f ? Last : B.Pos; To(quiet < 1.2f ? Mood.Seek : Mood.Search); } break;
                default:
                    // nothing to hear: it circles the place, close enough to touch
                    var c = Last + new Vector3(Mathf.Cos(t * .55f), Mathf.Sin(t * .4f) * .35f, Mathf.Sin(t * .55f)) * 6.5f; want = (c - B.Pos).normalized * 3.1f; turn = 58; B.JawTarget = .10f; if (toMouth.magnitude < 2.3f && !hid) Coil(g, to); else if (t > 8.5f) { To(Mood.Roam); g.OnLost(); } break;
            }
            if (State is not (Mood.Coil or Mood.Strike)) want = f.Avoid(B.Pos, want, 6.5f); B.Vel = Vector3.MoveTowards(B.Vel, want, accel * dt); B.Pos += B.Vel * dt; f.Slide(ref B.Pos, ref B.Vel, State == Mood.Strike ? 1.2f : R); if (State is not (Mood.Listen or Mood.Coil or Mood.Strike)) B.Turn(B.Vel, turn, dt);
            if (Hunting && dist < 34 && voice < 0) { voice = Mathf.Lerp(.62f, 1.25f, dist / 34); g.Say("deep_heart", Mathf.Lerp(.95f, .25f, dist / 34)); } B.Amp = State == Mood.Strike ? .11f : .055f; B.Tick(dt, beat);
        }
        void Coil(DeepDive g, Vector3 to) { To(Mood.Coil); dash = to.normalized; g.Say("deep_warn", .9f, .7f); }
    }
}
