using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Random = UnityEngine.Random;

namespace Lumivore
{
    /// <summary>A small submarine with three people in it who came down to look at you. It crosses, turns its dome toward the hero, stays a while, dips its lamps and goes. Beside the iron ship its light runs along the hull.</summary>
    public sealed class DeepVisitors
    {
        const float Size = 1.15f, Stay = 17; static readonly Vector3 Lamp = new(1.95f, -.42f, 0);
        public readonly DeepBody Body; public readonly DeepSpecies Def; public bool Gone { get; private set; } public bool Gazing => phase == 1; readonly DeepDive g; readonly Transform t; readonly Transform[] screws = new Transform[4]; readonly Rider[] crew; readonly Material pane, beam; readonly AudioSource hum; readonly Vector3 a, way, meet; readonly bool iron; int phase; float time, speed = 3.4f, spin, power; Vector3 lampDir;

        public DeepVisitors(DeepDive dive, Transform root)
        {
            g = dive; var c = g.Cat; iron = (g.Hero.Pos - DeepWorld.Iron).magnitude < 46; Def = new DeepSpecies { id = "visitors", name = "The visitors", length = 5.8f, scale = Size }; Course(out a, out way, out meet);
            Body = new DeepBody(root, c.subHull, c.subSkin, Size) { Pos = a }; Body.Face(way); t = Body.T; Part("Pane", c.subPane, pane = new Material(c.pane), Vector3.zero, Quaternion.identity, 1);
            for (int i = 0; i < 4; i++) { float s = i % 2 == 0 ? 1 : -1; screws[i] = i < 2 ? Part("Screw", c.subScrew, c.screwSkin, new Vector3(-3.32f, -.96f, 1.80f * s), Quaternion.identity, 1) : Part("Screw", c.subScrew, c.screwSkin, new Vector3(-2.05f, .28f, 1.52f * s), Quaternion.Euler(0, 0, 90), .8f); }
            var cone = Cone(); beam = new Material(c.beam); for (int s = -1; s < 2; s += 2) Part("Beam", cone, beam, new Vector3(1.66f, -.44f, 1.80f * s), Quaternion.identity, 1); crew = Array.ConvertAll(c.crew, d => new Rider(d, t));
            hum = Body.Go.AddComponent<AudioSource>(); hum.clip = g.Clip("deep_sub"); hum.loop = true; hum.spatialBlend = 1; hum.rolloffMode = AudioRolloffMode.Linear; hum.minDistance = 5; hum.maxDistance = 48; hum.dopplerLevel = 0; hum.volume = 0; if (hum.clip) hum.Play(); lampDir = way; Move(0);
        }
        Transform Part(string n, Mesh m, Material mat, Vector3 p, Quaternion q, float s) { var o = new GameObject(n); o.transform.SetParent(t, false); o.transform.localPosition = p; o.transform.localRotation = q; o.transform.localScale = Vector3.one * s; o.AddComponent<MeshFilter>().sharedMesh = m; var r = o.AddComponent<MeshRenderer>(); r.sharedMaterial = mat; Plain(r); return o.transform; }
        static void Plain(Renderer r) { r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false; r.lightProbeUsage = LightProbeUsage.Off; r.reflectionProbeUsage = ReflectionProbeUsage.Off; }
        static Mesh shape;
        /// <summary>Lit water in front of a lamp. Red runs out along it.</summary>
        static Mesh Cone()
        {
            if (shape) return shape; const int n = 20, m = 7; var v = new Vector3[(n + 1) * m]; var o = new Vector3[v.Length]; var c = new Color[v.Length]; var f = new int[n * (m - 1) * 6]; for (int j = 0; j < m; j++) for (int i = 0; i <= n; i++) { float k = j / (m - 1f), a = i * Mathf.PI * 2 / n, r = Mathf.Lerp(.16f, 3.7f, k); int q = j * (n + 1) + i; v[q] = new Vector3(k * 15, Mathf.Cos(a) * r, Mathf.Sin(a) * r); o[q] = new Vector3(-.23f, Mathf.Cos(a), Mathf.Sin(a)).normalized; c[q] = new Color(1 - k, 0, 0, 1); }
            int w = 0; for (int j = 0; j < m - 1; j++) for (int i = 0; i < n; i++) { int q = j * (n + 1) + i; f[w++] = q; f[w++] = q + 1; f[w++] = q + n + 1; f[w++] = q + 1; f[w++] = q + n + 2; f[w++] = q + n + 1; } return shape = new Mesh { vertices = v, normals = o, colors = c, triangles = f };
        }
        /// <summary>A straight line through open water that passes in front of the hero. Beside the iron ship it follows her side instead.</summary>
        void Course(out Vector3 from, out Vector3 dir, out Vector3 at)
        {
            var h = g.Hero.Pos; if (iron) { at = new Vector3(Mathf.Clamp(h.x, 0, 40), Mathf.Clamp(h.y, -116, -103), -51.5f); dir = new Vector3(-1, .03f, .04f).normalized; from = at - dir * 40; return; }
            var f = g.CamFwd; f.y = 0; f.Normalize(); float best = -1e9f; from = at = h; dir = f; for (int i = 0; i < 16; i++)
            {
                float turn = (i / 2) * 22 * (i % 2 == 0 ? 1 : -1); var look = Quaternion.Euler(0, turn, 0) * f; var side = Vector3.Cross(Vector3.up, look) * (i % 4 < 2 ? 1 : -1); var m = h + look * 10.5f + Vector3.up * .8f; float room = 99; for (int k = -8; k <= 12; k++) room = Mathf.Min(room, g.World.Field.At(m + side * k * 4.2f)); float score = Mathf.Min(room, 6) * 4 - Mathf.Abs(turn) * .06f; if (score <= best) continue; best = score; at = m; dir = (side + look * .10f).normalized; from = m - dir * 36;
            }
        }
        /// <summary>Iron and thick glass: how far a ball must move to be outside.</summary>
        public Vector3 Push(Vector3 p, float r) { var mid = t.TransformPoint(new Vector3(-.1f, .15f, 0)); var q = Quaternion.Inverse(t.rotation) * (p - mid); var R = new Vector3(3.7f, 2.0f, 2.35f) * Size + Vector3.one * r; float m = new Vector3(q.x / R.x, q.y / R.y, q.z / R.z).magnitude; return m >= 1 ? Vector3.zero : m < .01f ? Vector3.up * R.y : t.rotation * (q * (1 / m - 1)); }
        public void Clear() { if (Body.Go) UnityEngine.Object.Destroy(Body.Go); UnityEngine.Object.Destroy(pane); UnityEngine.Object.Destroy(beam); }

        public void Tick(float dt)
        {
            time += dt; var h = g.Hero.Pos; var to = h - Body.Pos; if (phase == 0 && Vector3.Dot(meet - Body.Pos, way) < 1.5f || phase == 0 && time > 26) { phase = 1; time = 0; } else if (phase == 1 && (time > Stay || to.magnitude > 34)) { phase = 2; time = 0; } else if (phase == 2 && (time > 34 || time > 9 && to.magnitude > 62)) { Gone = true; return; }
            float want = phase == 0 ? Mathf.Clamp(Vector3.Dot(meet - Body.Pos, way) * .42f, 1.1f, 3.4f) : phase == 1 ? .22f : Mathf.Min(4.2f, .4f + time * .9f); speed = Mathf.MoveTowards(speed, want, dt * 1.1f); Body.Vel = way * speed; var p = Body.Pos + Body.Vel * dt; p.y += Mathf.Sin(Time.time * .6f) * .10f * dt; var push = p - h; float near = push.magnitude; if (phase < 2 && near < 5.2f) p += push / Mathf.Max(near, .1f) * (5.2f - near) * dt * .8f; if (g.World.Field.At(p) < 3.4f) p += g.World.Field.Out(p) * dt * 1.5f; Body.Pos = p; Move(dt);
        }
        void Move(float dt)
        {
            var h = g.Hero.Pos; var to = h - Body.Pos; if (phase == 1) { var f = new Vector3(to.x, Mathf.Clamp(to.y, -to.magnitude * .22f, to.magnitude * .22f), to.z); Body.Turn(Vector3.Slerp(way, f.normalized, .82f), 24, dt); } else Body.Turn(way, 20, dt); float sway = Mathf.Sin(Time.time * .7f) * 1.6f; t.SetPositionAndRotation(Body.Pos, Quaternion.LookRotation(Body.Fwd, Vector3.up) * Quaternion.Euler(0, -90, 0) * Quaternion.Euler(sway, 0, sway * .5f)); t.localScale = Vector3.one * Size;
            spin += dt * (180 + speed * 260); for (int i = 0; i < 4; i++) screws[i].localRotation = (i < 2 ? Quaternion.identity : Quaternion.Euler(0, 0, 90)) * Quaternion.Euler(spin * (i % 2 == 0 ? 1 : -1), 0, 0);
            // the lamps look where they are going; they run over the iron on the way in and out, and bow twice when they find you
            float dip = phase == 1 ? Dip(time - 3.2f) + Dip(time - 4.5f) : 0, soft = phase == 1 ? .34f : 1; var goal = iron && phase != 1 ? (Vector3.back * 1.15f + way * .8f + Vector3.down * .10f).normalized : (Body.Fwd + Vector3.down * (.10f + dip * .7f)).normalized; lampDir = Vector3.Slerp(lampDir, goal, 1 - Mathf.Exp(-dt * 1.6f)); float k = soft * (1 - dip * .75f); beam.SetFloat("_Fade", k * .30f); foreach (Transform c in t) if (c.name == "Beam") c.rotation = Quaternion.FromToRotation(Vector3.right, lampDir);
            power = k; Shine(); hum.volume = .55f * SaveService.Data.sfx; hum.pitch = .82f + speed * .05f;
            foreach (var r in crew) r.Tick(dt, this);
        }
        public void Shine() { g.Light.Beam(t.TransformPoint(Lamp), lampDir, 54, 25, new Color(6.2f, 6f, 5.2f) * power); g.Light.Lamp(t.TransformPoint(new Vector3(.95f, .95f, 0)), 5.2f, new Color(1.15f, .86f, .60f)); }
        static float Dip(float x) => x < 0 || x > .9f ? 0 : Mathf.Sin(x / .9f * Mathf.PI);
        /// <summary>What a person in there would be looking at: mostly you, sometimes somebody else who glows.</summary>
        Vector3 Pick()
        {
            if (phase == 1 && Random.value < .74f || Random.value < .3f) return default; Vector3 best = default; float score = 26; foreach (var (b, d, _) in g.Animals) { if (d.id == "visitors" || !b.Go.activeSelf) continue; var v = b.Pos - Body.Pos; float m = v.magnitude * Random.Range(.7f, 1.3f) - Vector3.Dot(v.normalized, Body.Fwd) * 6; if (m < score) { score = m; best = b.Pos; } } return best;
        }

        /// <summary>One passenger. The eyes find something first, the head follows, then an arm: pointing, waving, or resting.</summary>
        sealed class Rider
        {
            readonly DeepCrew d; readonly Transform[] b; readonly Quaternion[] rest; readonly bool boy; readonly float seed; Vector3 aim; bool hero = true; bool left; float yaw, pitch, eyeX, eyeY, next, blink, blinkT, jaw, arm, armWant, awe; const float Up = .98f;
            public Rider(DeepCrew crew, Transform sub)
            {
                d = crew; boy = d.id == "boy"; seed = Random.value * 9; var o = new GameObject(d.id); o.transform.SetParent(sub, false); int n = d.p.Length; b = new Transform[n]; rest = new Quaternion[n]; for (int i = 0; i < n; i++) { var j = new GameObject("b" + i).transform; j.SetParent(o.transform, false); rest[i] = Quaternion.LookRotation(d.d[i], d.u[i]); j.localPosition = d.p[i]; j.localRotation = rest[i]; b[i] = j; }
                var r = o.AddComponent<SkinnedMeshRenderer>(); r.sharedMesh = d.mesh; r.sharedMaterial = d.material; r.bones = b; r.rootBone = o.transform; var box = d.mesh.bounds; box.Expand(1.2f); r.localBounds = box; r.quality = SkinQuality.Bone4; Plain(r); blinkT = Random.Range(.5f, 3); next = Random.Range(0, 1.2f);
            }
            void Set(int i, Vector3 p, Quaternion q) { b[i].localPosition = p; b[i].localRotation = q; }
            static float Ease(float x) => x * x * (3 - 2 * x);
            public void Tick(float dt, DeepVisitors v)
            {
                bool gaze = v.phase == 1; if ((next -= dt) < 0) { next = Random.Range(2.6f, 5.2f); var q = v.Pick(); hero = q == default; if (!hero) aim = q; armWant = Random.value < (gaze ? .62f : .28f) ? 1 : 0; if (hero && gaze && awe < .1f && Random.value < .75f) awe = Random.Range(1.4f, 2.8f); }
                if (hero) aim = v.g.Hero.Pos; awe = Mathf.Max(0, awe - dt); var look = v.t.InverseTransformPoint(aim); float now = Time.time + seed; float K(float r) => 1 - Mathf.Exp(-dt * r);
                // where the face should turn, seen from its own seat
                var way = look - d.p[2]; var fwd = d.d[1]; float wy = Mathf.Clamp(Vector3.SignedAngle(new Vector3(fwd.x, 0, fwd.z), new Vector3(way.x, 0, way.z), Vector3.up), -74, 74), wp = Mathf.Clamp(-Mathf.Atan2(way.y, new Vector2(way.x, way.z).magnitude) * Mathf.Rad2Deg, -38, 34); yaw = Mathf.Lerp(yaw, wy * .86f, K(3.1f)); pitch = Mathf.Lerp(pitch, wp * .8f, K(3.1f)); eyeX = Mathf.Lerp(eyeX, Mathf.Clamp(wy - yaw, -24, 24), K(16)); eyeY = Mathf.Lerp(eyeY, Mathf.Clamp(wp - pitch, -13, 13), K(16));
                var side = Vector3.Cross(Vector3.up, fwd); var lean = Quaternion.AngleAxis(yaw * .20f, Vector3.up) * Quaternion.AngleAxis(Mathf.Sin(now * 1.3f) * .7f + (awe > 0 ? 5 : 1.5f) * Mathf.Clamp01(Mathf.Abs(wy) < 50 ? 1 : .3f), side); Vector3 At(Vector3 p) => d.p[1] + lean * (p - d.p[1]); Set(1, d.p[1], lean * rest[1]);
                var turn = Quaternion.AngleAxis(yaw + Mathf.Sin(now * .9f) * 1.1f, Vector3.up) * Quaternion.AngleAxis(pitch + Mathf.Sin(now * 1.7f) * .6f, side) * Quaternion.AngleAxis(Mathf.Sin(now * .5f) * 3.2f, fwd); var neck = At(d.p[2]); Vector3 On(int i) => neck + turn * (d.p[i] - d.p[2]); Set(2, neck, turn * rest[2]); var eye = turn * Quaternion.AngleAxis(eyeX, Vector3.up) * Quaternion.AngleAxis(eyeY, side); Set(9, On(9), eye * rest[9]); Set(10, On(10), eye * rest[10]);
                if ((blinkT -= dt) < 0) { blinkT = Random.Range(1.8f, 5.5f); blink = 1; } blink = Mathf.MoveTowards(blink, 0, dt * 6.5f); float shut = Mathf.Sin(Mathf.Clamp01(blink) * Mathf.PI); Set(11, On(11), turn * Quaternion.AngleAxis(shut * 25 + eyeY * .45f - (awe > 0 ? 3 : 0), side) * rest[11]); jaw = Mathf.Lerp(jaw, awe > 0 ? 7.5f + 1.5f * Mathf.Sin(now * 5) : 0, K(5)); Set(12, On(12), turn * Quaternion.AngleAxis(jaw, side) * rest[12]);
                arm = Mathf.MoveTowards(arm, armWant, dt * (boy ? 1.7f : 1.25f)); if (arm < .02f) left = boy || look.z > d.p[1].z; /* the near arm, so nobody points across their own face */ float e = Ease(arm); Limb(3, left ? 0 : e, look, -side, false, now, At); Limb(6, left ? e : 0, look, side, boy, now, At);
            }
            /// <summary>Two bones and a hand. raise 0 leaves the hand in the lap, 1 points at what is seen, or waves.</summary>
            void Limb(int i, float raise, Vector3 look, Vector3 outward, bool wave, float now, Func<Vector3, Vector3> at)
            {
                Vector3 s = at(d.p[i]), h0 = at(d.p[i + 2]), e0 = at(d.p[i + 1]); float a = (d.p[i + 1] - d.p[i]).magnitude, c = (d.p[i + 2] - d.p[i + 1]).magnitude; var dir = look - s; dir.Normalize(); if (dir.x < .35f) { dir.x = .35f; dir.Normalize(); } var h1 = wave ? s + new Vector3(.62f, .34f, 0) + outward * (.24f + .07f * Mathf.Sin(now * 7)) : s + dir * (a + c) * .86f + Vector3.down * .16f; float tip = .34f; var point = wave ? (Vector3.up + outward * .42f * Mathf.Sin(now * 7)).normalized : dir;
                for (int k = 0; k < 8 && (h1 + point * tip).magnitude > 1.50f; k++) h1 = Vector3.Lerp(h1, s + Vector3.right * .30f, .16f); var h = Vector3.Lerp(h0, h1, raise) + Vector3.up * Mathf.Sin(raise * Mathf.PI) * .05f; var line = h - s; float l = Mathf.Clamp(line.magnitude, .12f, (a + c) * .985f); line = line.normalized; h = s + line * l; float along = (a * a - c * c + l * l) / (2 * l), high = Mathf.Sqrt(Mathf.Max(0, a * a - along * along)); var pole = Vector3.Slerp((e0 - s).normalized, (Vector3.down * 1.1f + outward * .55f).normalized, raise); pole = (pole - line * Vector3.Dot(pole, line)).normalized; var elbow = s + line * along + pole * high;
                var n = -Vector3.Cross(elbow - s, h - elbow); if (n.sqrMagnitude < 1e-6f) n = d.u[i]; if (Vector3.Dot(n, d.u[i]) < 0) n = -n; Set(i, s, Quaternion.LookRotation(elbow - s, n)); var fore = Quaternion.LookRotation(h - elbow, n); Set(i + 1, elbow, fore); var idle = fore * Quaternion.Inverse(rest[i + 1]) * rest[i + 2]; var shown = wave ? Quaternion.LookRotation(point, Vector3.right) : Quaternion.LookRotation(point, Vector3.down); Set(i + 2, h, Quaternion.Slerp(idle, shown, raise));
            }
        }
    }
}
