using System.Collections.Generic;
using UnityEngine;

namespace Lumivore
{
    /// <summary>Things that only happen sometimes. Each dive may hold one of them, unseen ones come sooner, and what you saw is written in the book.</summary>
    public sealed class DeepMoments
    {
        public static readonly (string id, string name, string line)[] All = {
            ("battle", "The old war", "A sperm whale and a giant squid, locked together in the dark. Nobody has ever filmed it."), ("migration", "The great rising", "At dusk the lanternfish climb toward the surface in their thousands. It happens every night, in every ocean."),
            ("calf", "Mother and calf", "A blue whale calf drinks some two hundred litres of milk a day, and stays beside its mother for about seven months."), ("answer", "The sea answers", "One flash of light, and everything alive in the trench flashed back."), ("visitors", "The visitors", "Three people behind a thick clear dome. They came a long way down to see someone like you.") };
        public string Plan { get; private set; } public bool Live { get; private set; } readonly DeepDive g; readonly Transform root; float t, wait, storm; DeepBody whale, squid; Vector3 mid, side, fwd; DeepCreature calf; DeepVisitors sub; MeshRenderer swarm; readonly MaterialPropertyBlock mpb = new(); static readonly int Swarm = Shader.PropertyToID("_Swarm"); bool noted;
        public DeepMoments(DeepDive dive, Transform parent) { g = dive; root = parent; }
        static SaveData S => SaveService.Data;
        /// <summary>The fighters are not part of the crowd, but they can be watched and photographed.</summary>
        public void Join(List<(DeepBody b, DeepSpecies d, float len)> to) { if (sub != null && g.Zone == 0) to.Add((sub.Body, sub.Def, sub.Def.length)); if (whale == null || g.Zone == 1) return; var w = g.Cat.Get("whale"); var s = g.Cat.Get("squid"); to.Add((whale, w, w.length * whale.Size)); to.Add((squid, s, s.length * squid.Size)); }

        public void Begin(string force = null)
        {
            Clear(); string[] pool = { "battle", "migration", "calf", "visitors" }; Plan = null; int from = Random.Range(0, 4); for (int i = 0; i < 4 && Plan == null; i++) { var id = pool[(from + i) % 4]; if (Random.value < (S.deepMoments.Contains(id) ? .14f : .28f)) Plan = id; } if (force != null) Plan = force; wait = Random.Range(3f, 9f);
            if (Plan == "calf") { var m = g.All(0).Find(c => c.Def.id == "blue_whale"); calf = new DeepCreature(m.Def, root, m.B.Pos + Vector3.down * 4 + Vector3.right * 12, .36f, m); g.All(0).Add(calf); }
        }
        public void Clear() { if (calf != null) { calf.Gone = true; calf = null; } if (whale != null) { Object.Destroy(whale.Go); Object.Destroy(squid.Go); whale = squid = null; } if (sub != null) { sub.Clear(); sub = null; } if (swarm) swarm.gameObject.SetActive(false); Live = false; t = storm = 0; noted = false; g.Light.Storm = 0; }
        void Note(string id) { if (noted) return; noted = true; int i = System.Array.FindIndex(All, m => m.id == id); bool first = !S.deepMoments.Contains(id); if (first) { S.deepMoments.Add(id); S.pearls += 80; SaveService.Write(); } g.OnMoment(All[i].name, first); }
        bool Sees(Vector3 p, float far) { var v = p - g.CamPos; return v.magnitude < far && Vector3.Dot(v.normalized, g.CamFwd) > .55f; }

        public void Tick(float dt)
        {
            t += dt; float y = g.Hero.Pos.y; if (g.Zone == 1) { Answer(dt); return; }
            // the first time you find the iron ship, somebody else has found it too
            if (!Live && Plan != "visitors" && !S.deepMoments.Contains("visitors") && !g.Hunter.Here && (g.Hero.Pos - DeepWorld.Iron).magnitude < 34) { Clear(); Plan = "visitors"; wait = 2.5f; }
            if (Plan == "visitors") { if (!Live && !g.Hunter.Here && y < -45 && y > -122 && (g.World.Field.At(g.Hero.Pos) > 8 || (g.Hero.Pos - DeepWorld.Iron).magnitude < 40) && (wait -= dt) < 0) Arrive(); if (Live) { sub.Tick(dt); if (sub.Gazing && Sees(sub.Body.Pos, 26)) Note("visitors"); if (sub.Gone) { sub.Clear(); sub = null; Live = false; Plan = null; } } }
            else if (Plan == "calf" && calf != null) { if (Sees(calf.B.Pos, 46)) wait -= dt; if (wait < 0) Note("calf"); }
            else if (Plan == "migration") { if (!Live && y < -42 && y > -118 && g.World.Field.At(g.Hero.Pos) > 9 && (wait -= dt) < 0) Rise(); if (Live) Rising(); }
            else if (Plan == "battle") { if (!Live && y < -48 && y > -122 && g.World.Field.At(g.Hero.Pos) > 8 && (wait -= dt) < 0) Meet(); if (Live) Fight(dt); }
        }
        /// <summary>Playtests and the trailer start one at once.</summary>
        public void Now(string id) { Begin(id); wait = -1; if (id == "migration") Rise(); else if (id == "battle") Meet(); else if (id == "visitors") Arrive(); else if (id == "answer") storm = 14; }

        void Arrive() { Live = true; t = 0; noted = false; sub?.Clear(); sub = new DeepVisitors(g, root); }
        /// <summary>Keeps the lamps burning while time stands still, for a picture.</summary>
        public void Shine() => sub?.Shine();
        /// <summary>While people are watching, nothing hunts.</summary>
        public bool Watched => sub != null; public bool Gazing => sub is { Gazing: true }; public Vector3 Push(Vector3 p, float r) => sub == null ? Vector3.zero : sub.Push(p, r);

        // ---- the great rising
        void Rise()
        {
            Live = true; t = 0; if (!swarm) { var o = new GameObject("Rising"); o.transform.SetParent(root); o.AddComponent<MeshFilter>().sharedMesh = g.Cat.rising; swarm = o.AddComponent<MeshRenderer>(); swarm.sharedMaterial = g.Cat.swarm; swarm.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; swarm.receiveShadows = false; } swarm.gameObject.SetActive(true); mid = g.Hero.Pos; g.Say("deep_rise", .9f);
        }
        void Rising()
        {
            mpb.SetVector(Swarm, new Vector4(mid.x, mid.y, mid.z, t)); swarm.SetPropertyBlock(mpb); float k = Mathf.Clamp01((t - 3) * .25f) * Mathf.Clamp01((31 - t) * .25f); for (int i = 0; i < 2; i++) { float a = t * .35f + i * Mathf.PI; g.Light.Lamp(mid + new Vector3(Mathf.Cos(a) * 11, Mathf.Sin(t * .5f + i) * 9, Mathf.Sin(a) * 11), 27, new Color(.20f, .62f, 1.15f) * k * 1.25f); }
            if (t > 9) Note("migration"); if (t > 34) { swarm.gameObject.SetActive(false); Live = false; Plan = null; }
        }

        // ---- the old war
        void Meet()
        {
            Live = true; t = 0; fwd = g.CamFwd; fwd.y = 0; fwd.Normalize(); side = Vector3.Cross(Vector3.up, fwd); mid = g.Hero.Pos + fwd * 27 + Vector3.up * 5; mid.x = Mathf.Clamp(mid.x, -56, 56); mid.z = Mathf.Clamp(mid.z, -56, 8); var w = g.Cat.Get("whale"); var s = g.Cat.Get("squid");
            whale = new DeepBody(root, w.mesh, w.material, w.scale) { Pos = mid - side * 44 + Vector3.up * 9 }; squid = new DeepBody(root, s.mesh, s.material, s.scale * .92f); whale.Face(side); squid.Face(-side); whale.Fade = squid.Fade = 0; g.Voice("deep_whale", whale.Pos, 1);
        }
        void Fight(float dt)
        {
            // they come in rolling, twist in front of you, then the squid tears free and the whale turns down after it
            float grip = Mathf.Clamp01((13.2f - t) * 2), fade = Mathf.Clamp01(t * .6f) * Mathf.Clamp01((21 - t) * .6f); var aim = (side + Vector3.up * (.42f * Mathf.Sin(t * .62f + 2.4f)) + fwd * (.55f * Mathf.Sin(t * .47f))).normalized; if (t > 12) aim = Vector3.Slerp(aim, (Vector3.down * 1.1f + side * .5f + fwd * .55f).normalized, Mathf.Clamp01((t - 12) * .35f));
            float sp = t < 7 ? Mathf.Lerp(7.6f, 3.2f, t / 7) : t < 12 ? 2.7f : Mathf.Lerp(3, 10, (t - 12) / 4); whale.Vel = whale.Fwd * sp; whale.Pos += whale.Vel * dt; whale.Turn(aim, 26, dt); whale.Fade = squid.Fade = fade; whale.Amp = .10f; whale.JawTarget = grip > 0 ? .35f + .35f * Mathf.Sin(t * 2.6f) : .7f; whale.Tick(dt, 3.1f); float roll = Mathf.Sin(t * .8f) * 52 * grip; whale.T.rotation = Quaternion.AngleAxis(roll, whale.Fwd) * whale.T.rotation;
            if (t < 13.2f) { var hold = whale.T.TransformPoint(new Vector3(4.1f + .12f * Mathf.Sin(t * 5), .70f, .35f * Mathf.Sin(t * 1.7f))); var to = -whale.Fwd * .75f + whale.T.up * -.55f; squid.Pos = hold - to.normalized * squid.Size * 1.5f; squid.Fwd = Vector3.Slerp(squid.Fwd, to.normalized, 1 - Mathf.Exp(-dt * 5)); squid.Vel = whale.Vel; squid.Flare = .20f + .10f * Mathf.Sin(t * 3.3f); squid.Reach = .62f + .1f * Mathf.Sin(t * 2.1f); squid.Amp = .22f; squid.GlowScale = 1.8f; squid.Tick(dt, 7); }
            else { squid.Vel = Vector3.MoveTowards(squid.Vel, (Vector3.down * 1.3f + side * .8f + fwd * .7f).normalized * 21, dt * 34); squid.Pos += squid.Vel * dt; squid.Turn(-squid.Vel, 300, dt); squid.Flare = -.12f; squid.Reach = .5f; squid.Amp = .1f; squid.Tick(dt, 9); }
            var eye = Vector3.Lerp(whale.Pos, whale.Local(new Vector3(4, 0, 0)), .7f); g.Light.Lamp(eye + Vector3.up * 15 - fwd * 10, 46, new Color(.34f, .78f, 1.05f) * 2.3f * fade); g.Light.Lamp(eye - fwd * 15 - Vector3.up * 3, 26, new Color(.22f, .42f, .60f) * 1.1f * fade);
            if (wait < 0 && (wait = Random.Range(1.1f, 2.4f)) > 0) g.Voice(Random.value < .55f ? "deep_clicks" : "deep_creak", whale.Pos, 1, Random.Range(.8f, 1.15f)); wait -= dt; if (Mathf.Abs(t - 13.2f) < dt * .6f) { g.Voice("deep_flinch", squid.Pos, 1, .9f); g.Shake(.35f); } if (t > 5 && Sees(whale.Pos, 70)) Note("battle"); if (t > 21) { Object.Destroy(whale.Go); Object.Destroy(squid.Go); whale = squid = null; Live = false; Plan = null; }
        }

        // ---- the sea answers
        public void Pulsed() { if (g.Zone == 1 && storm <= 0 && !g.Sheltered && g.World.Field.At(g.Hero.Pos) > 5 && Random.value < (S.deepMoments.Contains("answer") ? .10f : .24f)) { storm = 14; noted = false; } }
        void Answer(float dt) { if (storm <= 0) { g.Light.Storm = 0; return; } float was = storm; storm -= dt; g.Light.Storm = Mathf.Clamp01((14 - storm) * .7f) * Mathf.Clamp01(storm * .3f); if (was > 13.2f && storm <= 13.2f) g.Say("deep_rise", .7f, 1.3f); if (storm < 10.5f) Note("answer"); }
    }
}
