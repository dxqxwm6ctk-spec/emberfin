using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Random = UnityEngine.Random;

namespace Lumivore
{
    /// <summary>One place: rock, wreck or bell, everything that grows, water, snow, smoke, living glints and food. Zone 0 is the sea down to 1000 metres, zone 1 the trench under it.</summary>
    public sealed class DeepWorld
    {
        [Serializable] class Item { public string n; public float[] p, u; public float r, s; } [Serializable] class Layout { public Item[] items; }
        public static readonly Vector3 Wreck = new(34, -150, -34), Fall = new(-46, -154, -40), Vents = new(69, -150, 9), CaveIn = new(-25, -67, 22), Cave = new(0, -76, 68), Start = new(-22, -7.5f, 60), Crack = new(-8, -158, -4), Iron = new(17, -112, -67), Garden = new(-50, -106, 57), Gate = new(-47.1f, -114, 20);
        public static readonly Vector3 Mouth = new(0, -409, 0), Bell = new(0, -489, -30), City = new(-34, -530, 38), Throat = new(-88, -546, 6), Pit = new(34, -574, 54), Shrine = new(35, -584, 70); const float BellSize = 2.2f;
        /// <summary>Above Safe the sea is kind; below Door the crack carries you into the trench, and above Top it carries you back.</summary>
        public const float Safe = -12.5f, Door = -163, Top = -402.5f;
        public static int Metres(float y) => Mathf.RoundToInt(y > -200 ? 200 - y * 5 : 1000 + (-400 - y) * 16.4f);

        public readonly GameObject Root; public readonly DeepField Field; public readonly int Zone; public float Edge => Zone == 0 ? 84 : 97; public Vector3 Basket { get; private set; }
        readonly Transform sky; readonly List<Vector3> vents = new(); readonly List<(Vector3 p, float back, int seed)> food = new(); readonly MeshFilter sparks; readonly List<(Transform t, Vector3 p)> plants = new(); int cursor;

        public DeepWorld(DeepCatalog c, Transform parent, int zone)
        {
            Zone = zone; var here = c.places[zone]; Root = new GameObject(zone == 0 ? "DeepWorld" : "DeepTrench"); Root.transform.SetParent(parent); Field = new DeepField(here.field); Shader.SetGlobalTexture("_CausticTex", c.caustics); var none = Quaternion.identity;
            foreach (var m in here.terrain) Put("Rock", m, here.rock, Vector3.zero, none, 1);
            if (zone == 0) { Put("Wreck", c.wreck, c.wood, Vector3.zero, none, 1); Put("WreckIron", c.wreckIron, c.iron, Vector3.zero, none, 1); Put("WhaleFall", c.whaleFall, c.bone, new Vector3(-46, -153.9f, -40), Quaternion.Euler(0, 35, 0), 1); Put("IronShip", c.ironShip, c.rust, Vector3.zero, none, 1); Put("IronChain", c.ironChain, c.chain, Vector3.zero, none, 1); Petals(c.Prop("gate_petal")); }
            else { var b = c.Prop("diving_bell"); Put("Bell", b.mesh, b.material, Bell, none, BellSize); }
            foreach (var i in JsonUtility.FromJson<Layout>(here.layout.text).items)
            {
                var d = c.Prop(i.n); if (d == null) continue; var p = new Vector3(i.p[0], i.p[1], i.p[2]); var t = Put(i.n, d.mesh, d.material, p, Quaternion.FromToRotation(Vector3.up, new Vector3(i.u[0], i.u[1], i.u[2])) * Quaternion.Euler(0, i.r, 0), i.s);
                if (i.n == "chimney") vents.Add(p + Vector3.up * 5.6f * i.s); else if (i.n == "flower_basket") Basket = p; else plants.Add((t, p));
            }
            sky = Put("Sky", Dome(), c.sky, Vector3.zero, none, 110); Put("Snow", Cards(Application.isMobilePlatform ? 2200 : 4200, i => new Vector3(Random.value, Random.value, Random.value), 1e5f), c.snow, Vector3.zero, none, 1);
            int per = 22; Put("Smoke", Cards(vents.Count * per, i => vents[i / per], 40, i => new Vector2(i % per / (float)per, i / per)), c.smoke, Vector3.zero, none, 1);
            // food drifts in open water at every depth
            Random.InitState(77 + zone); Vector3 lo = zone == 0 ? new(-70, -150, -70) : new(-72, -566, -80), hi = zone == 0 ? new(80, -22, 62) : new(72, -418, 84); for (int i = 0; i < 1400 && food.Count < 64; i++) { var p = Any(lo, hi); float h = Field.At(p); if (h > 2.4f && h < (zone == 0 ? 15 : 24)) food.Add((p, 0, food.Count)); } sparks = Put("Food", new Mesh(), c.spark, Vector3.zero, none, 1).GetComponent<MeshFilter>(); Feed();
            if (zone == 1) { var at = new List<Vector3>(); for (int i = 0; i < 5000 && at.Count < 1100; i++) { var p = Any(new(-88, -588, -94), new(88, -404, 94)); if (Field.At(p) > 1.5f) at.Add(p); } Put("Glints", Cards(at.Count, i => at[i], 4), c.glint, Vector3.zero, none, 1); }
        }
        /// <summary>The garden's door: ten petals rooted in a ring. They fold back against the rock for whoever knows enough of the sea.</summary>
        void Petals(DeepProp d) { for (int i = 0; i < 10; i++) { float a = i * 36; petals.Add(Put("Petal", d.mesh, d.material, Gate, Quaternion.identity, 1.05f)); } Fold(0); }
        void Fold(float open) { for (int i = 0; i < petals.Count; i++) { float a = (i * 36 + (i % 2) * 6) * Mathf.Deg2Rad; var rim = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0); float lean = Mathf.Lerp(0, 104, Mathf.Clamp01(open * 1.25f - (i % 3) * .1f)) + 2 * Mathf.Sin(Time.time * .8f + i * 1.7f); var up = Quaternion.AngleAxis(lean, Vector3.Cross(-rim, Vector3.forward)) * -rim; petals[i].SetPositionAndRotation(Gate + rim * 4.2f + Vector3.back * (i % 2 * .35f), Quaternion.LookRotation(Vector3.Cross(up, Vector3.Cross(Vector3.forward, rim)), up) * Quaternion.Euler(0, 90, 0)); } }
        readonly List<Transform> petals = new(); float folded; public float Open => folded;
        public bool InGarden(Vector3 p) => Zone == 0 && (p - Garden).sqrMagnitude < 19 * 19;
        /// <summary>Opens the door for a guest who comes near, and keeps everyone else outside it.</summary>
        public bool Gatekeep(ref Vector3 p, bool guest, float dt) { if (Zone != 0) return false; float d = (p - Gate).magnitude; if (d < 60) { folded = Mathf.MoveTowards(folded, guest && d < 17 ? 1 : 0, dt * .55f); Fold(Ui.Out(folded)); } if (folded > .7f || d > 9 || p.z > Gate.z + 1.2f || p.z < Gate.z - 2.4f) return false; p.z = Gate.z - 2.4f; return !guest; }
        static Vector3 Any(Vector3 a, Vector3 b) => new(Random.Range(a.x, b.x), Random.Range(a.y, b.y), Random.Range(a.z, b.z));
        Transform Put(string n, Mesh m, Material mat, Vector3 p, Quaternion q, float s) { var g = new GameObject(n); g.transform.SetParent(Root.transform); g.transform.SetPositionAndRotation(p, q); g.transform.localScale = Vector3.one * s; g.AddComponent<MeshFilter>().sharedMesh = m; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = mat; r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false; r.lightProbeUsage = LightProbeUsage.Off; r.reflectionProbeUsage = ReflectionProbeUsage.Off; return g.transform; }
        static Mesh Dome() { var g = GameObject.CreatePrimitive(PrimitiveType.Sphere); var m = g.GetComponent<MeshFilter>().sharedMesh; UnityEngine.Object.Destroy(g); return m; }
        static Mesh Cards(int n, Func<int, Vector3> at, float bounds, Func<int, Vector2> seed = null)
        {
            var v = new Vector3[n * 4]; var uv = new Vector2[n * 4]; var r = new Vector2[n * 4]; var t = new int[n * 6]; var lo = Vector3.one * 1e6f; var hi = -lo;
            for (int i = 0; i < n; i++) { var p = at(i); lo = Vector3.Min(lo, p); hi = Vector3.Max(hi, p); var s = seed != null ? seed(i) : new Vector2(Random.value, Random.value); for (int k = 0; k < 4; k++) { v[i * 4 + k] = p; uv[i * 4 + k] = new Vector2(k & 1, k >> 1); r[i * 4 + k] = s; } int a = i * 4, b = i * 6; t[b] = a; t[b + 1] = a + 2; t[b + 2] = a + 1; t[b + 3] = a + 1; t[b + 4] = a + 2; t[b + 5] = a + 3; }
            var m = new Mesh { indexFormat = n > 16000 ? IndexFormat.UInt32 : IndexFormat.UInt16, vertices = v, uv = uv, uv2 = r, triangles = t }; m.bounds = n == 0 ? new Bounds() : new Bounds((lo + hi) * .5f, hi - lo + Vector3.one * bounds); return m;
        }
        void Feed() { var live = food.FindAll(f => f.back <= 0); if (sparks.sharedMesh) UnityEngine.Object.Destroy(sparks.sharedMesh); sparks.sharedMesh = Cards(live.Count * 5, i => live[i / 5].p + new Vector3(Mathf.Sin(i * 2.4f + live[i / 5].seed), Mathf.Sin(i * 1.7f), Mathf.Cos(i * 2.9f)) * .34f, 3, i => new Vector2(Mathf.Repeat(i * .618f, 1), Mathf.Repeat(i * .377f, 1))); }
        /// <summary>Returns how many sparks clusters the fish took this frame.</summary>
        public int Eat(Vector3 p, float dt, out Vector3 at) { int n = 0; bool dirty = false; at = p; for (int i = 0; i < food.Count; i++) { var f = food[i]; if (f.back > 0) { f.back -= dt; food[i] = f; if (f.back <= 0) dirty = true; } else if ((f.p - p).sqrMagnitude < 1.9f) { at = f.p; f.back = 45; food[i] = f; n++; dirty = true; } } if (dirty) Feed(); return n; }
        public Vector3? NearestFood(Vector3 p, float r) { Vector3? b = null; float d = r * r; foreach (var f in food) if (f.back <= 0 && (f.p - p).sqrMagnitude < d) { d = (f.p - p).sqrMagnitude; b = f.p; } return b; }
        /// <summary>Inside the captain's bell: the one safe place in the trench.</summary>
        public bool InBell(Vector3 p) { if (Zone == 0) return false; var q = (p - Bell) / BellSize; return q.y > -1.75f && q.y < 1.8f && q.x * q.x + q.z * q.z < 1.96f; }
        /// <summary>Moves a wished-for point out of the rock until a ball of this size fits.</summary>
        public Vector3 Clear(Vector3 p, float r) { for (int i = 0; i < 60 && Field.At(p) < r; i++) p += Field.Out(p) * .4f; return p; }
        public void Tick(Vector3 cam, DeepLight light)
        {
            sky.position = cam; float t = Time.time; foreach (var v in vents) light.Lamp(v + Vector3.up * .6f, 11, new Color(1.5f, .52f, .16f) * (.85f + .15f * Mathf.Sin(t * 5 + v.x)));
            if (Zone == 0 && (cam - Gate).sqrMagnitude < 5500) { light.Lamp(Gate + Vector3.back * 4, 15, new Color(.85f, .34f, .40f) * (.8f + .2f * Mathf.Sin(t * .9f))); if ((cam - Garden).sqrMagnitude < 1600) { light.Lamp(Garden + new Vector3(0, -4, 4), 24, new Color(1.9f, 1.15f, .55f)); light.Lamp(Garden + new Vector3(-9, 3, -2), 15, new Color(.35f, 1.1f, 1.2f)); light.Lamp(Garden + new Vector3(9, 1, 3), 15, new Color(1.05f, .42f, 1.0f)); } }
            if (Zone == 0) light.Lamp(new Vector3(49.5f, -146.8f, -26f), 24, new Color(2.6f, 1.6f, .72f) * (.88f + .12f * Mathf.PerlinNoise(t * 2.2f, 0)));
            else { light.Lamp(Bell + Vector3.up * 1.1f, 17, new Color(.92f, .54f, .23f) * (.9f + .1f * Mathf.PerlinNoise(t * 1.8f, 3))); light.Lamp(Bell + Vector3.down * 5.5f, 13, new Color(1.3f, .76f, .34f)); light.Lamp(Basket + Vector3.up * 5, 30, new Color(2.0f, 1.15f, .48f) * (.92f + .08f * Mathf.Sin(t * .8f))); }
            var near = NearestFood(cam, 22); if (near.HasValue) light.Lamp(near.Value, 4.5f, new Color(.30f, 1.0f, .72f) * .9f);
            // small plants far off are hidden by the water anyway; switch them off a few at a time
            for (int i = 0; i < 40 && plants.Count > 0; i++) { cursor = (cursor + 1) % plants.Count; var q = plants[cursor]; bool on = (q.p - cam).sqrMagnitude < 62 * 62; if (q.t.gameObject.activeSelf != on) q.t.gameObject.SetActive(on); }
        }
    }
}
