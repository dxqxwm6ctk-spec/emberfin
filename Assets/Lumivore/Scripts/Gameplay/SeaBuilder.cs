using System.Collections.Generic;
using UnityEngine;

namespace Lumivore
{
    /// <summary>Composes a biome from its asset lists: seabed rows, landmarks, reefs, plants and soft foreground, from far haze to lens.</summary>
    public sealed class SeaBuilder
    {
        readonly GameCatalog cat; readonly Transform root; readonly List<Object> owned = new(); Transform backdrop; readonly Mesh strip = PropMeshes.Quad(12, true), quad = PropMeshes.Quad(1, false); System.Random rng;
        public SeaBuilder(GameCatalog c, Transform parent) { cat = c; root = new GameObject("Sea").transform; root.SetParent(parent); }
        float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);

        public void Build(BiomeDef b, int seed)
        {
            for (int i = root.childCount - 1; i >= 0; i--) Object.Destroy(root.GetChild(i).gameObject); foreach (var o in owned) Object.Destroy(o); owned.Clear(); rng = new System.Random(seed * 7919 + b.id.GetHashCode() % 997);
            float wide = Mathf.Max(1, World.HalfWidth / World.Reef); backdrop = Plane("Backdrop", cat.backdrop, new Vector3(0, 0, 60), new Vector3(260, 150, 1), quad, -200).transform;
            var surf = Plane("Surface", cat.surface, new Vector3(0, World.Top + 1.6f, 26), new Vector3(200 * wide, 72, 1), Grid(), -150); surf.transform.rotation = Quaternion.Euler(-90, 0, 0);
            Plane("Air", cat.air, new Vector3(0, World.Line + 19, 3), new Vector3(200 * wide, 42, 1), quad, Order(3));
            for (int i = 0; i < 3; i++) { var m = new Material(cat.rays); owned.Add(m); m.SetFloat("_Strength", b.rays * (i == 0 ? .9f : i == 1 ? .55f : .28f)); m.SetFloat("_Seed", i * .37f); Plane("Rays", m, new Vector3(0, 2, i == 0 ? 16 : i == 1 ? 4 : -2.5f), new Vector3(170 * wide, 44, 1), quad, i == 0 ? -105 : i == 1 ? -42 : 30); }
            // Seabed rows. Each is wider and higher the further back it sits.
            Bed(b, 1.2f, 1.6f, World.Bottom - 5.0f, 0, 0); Bed(b, 8f, 2.6f, World.Bottom - 8.0f, .1f, 5); Bed(b, 20f, 4.4f, World.Bottom - 13.4f, .5f, 11); Bed(b, 38f, 7f, World.Bottom - 21f, 1f, 3);
            float w = World.HalfWidth;
            Row(b.landmarks, -w * 1.7f, w * 1.7f, 17, 30, 40, 2.6f, 3.8f, World.Bottom - 2.5f, 1.2f); Row(b.landmarks, -w * 1.35f, w * 1.35f, 21, 15, 20, 1.6f, 2.5f, World.Bottom - 2.2f, .5f);
            Row(b.clusters, -w * 1.25f, w * 1.25f, 9, 9.5f, 13, 1.5f, 2.3f, World.Bottom - 1.8f, .2f); Row(b.clusters, -w * 1.1f, w * 1.1f, 9.5f, 2.6f, 5.5f, 1.0f, 1.65f, World.Bottom - 1.6f, 0); Row(b.plants, -w * 1.2f, w * 1.2f, 5.2f, 6, 12, 1.1f, 2f, World.Bottom - 1.6f, .3f); Row(b.plants, -w * 1.08f, w * 1.08f, 5.0f, 1.4f, 2.4f, .8f, 1.35f, World.Bottom - 1.7f, 0);
            for (float x = -w; x < w; x += R(9, 17)) if (b.foreground.Length > 0) { var p = b.foreground[rng.Next(b.foreground.Length)]; Prop(p, new Vector3(x, World.Bottom - 4.3f, R(-4.6f, -3.4f)), R(.9f, 1.3f), new Color(.16f, .2f, .26f, 1), 3.4f, -.05f); }
        }
        void Bed(BiomeDef b, float z, float s, float y, float bias, float off)
        {
            float w = 12 * s, h = 3.75f * s; var m = Mat(b.bed, new Color(.84f, .84f, .86f), 0, z > 15 ? 1.2f : 0, b.glowingBed ? 1 : 0, bias); float span = World.HalfWidth * 1.3f + z * 1.4f; int i = 0;
            for (float x = -span + off; x < span + w; x += w, i++) { var t = Plane("Bed", m, new Vector3(x, y, z), new Vector3(w * 1.002f, h, 1), strip, Order(z)); }
        }
        void Row(PropRef[] set, float x0, float x1, float gap, float z0, float z1, float s0, float s1, float y, float bias) { if (set.Length == 0) return; int last = -1; for (float x = x0 + R(0, gap); x < x1; x += gap * R(.65f, 1.4f)) { int i = rng.Next(set.Length); if (i == last) i = (i + 1) % set.Length; last = i; float z = R(z0, z1); Prop(set[i], new Vector3(x, y - z * .02f, z), R(s0, s1), Color.Lerp(Color.white, new Color(.82f, .9f, 1), R(0, 1)), z > 24 ? 1.6f : z > 12 ? .8f : 0, bias); } }
        void Prop(PropRef p, Vector3 at, float s, Color tint, float blur, float bias) { var m = Mat(p.texture, tint, p.sway * R(.8f, 1.2f), blur, p.glow, bias); m.SetVector("_Sway", new Vector4(p.sway * R(.8f, 1.2f), R(.7f, 1.1f), R(0, 6), blur)); var g = Plane(p.texture.name, m, at, new Vector3(p.size.x * s * (rng.Next(2) == 0 ? 1 : -1), p.size.y * s, 1), strip, Order(at.z)); }
        static int Order(float z) => Mathf.RoundToInt(-z * 3);
        Material Mat(Texture t, Color c, float sway, float blur, float glow, float bias) { var m = new Material(cat.prop) { mainTexture = t }; owned.Add(m); m.SetColor("_Tint", c); m.SetVector("_Sway", new Vector4(sway, 1, 0, blur)); m.SetVector("_Lit", new Vector4(1, glow, bias * 6, .55f)); return m; }
        static GameObject Plane(string n, Material m, Vector3 p, Vector3 s, Mesh mesh, int order, Transform parent) { var g = new GameObject(n); g.transform.SetParent(parent); g.transform.position = p; g.transform.localScale = s; g.AddComponent<MeshFilter>().sharedMesh = mesh; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = m; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false; r.sortingOrder = order; return g; }
        GameObject Plane(string n, Material m, Vector3 p, Vector3 s, Mesh mesh, int order) => Plane(n, m, p, s, mesh, order, root);
        Mesh Grid() { const int N = 40; var v = new Vector3[(N + 1) * (N + 1)]; var t = new int[N * N * 6]; for (int y = 0, i = 0; y <= N; y++) for (int x = 0; x <= N; x++, i++) v[i] = new Vector3(x / (float)N - .5f, y / (float)N - .5f); for (int y = 0, k = 0; y < N; y++) for (int x = 0; x < N; x++, k += 6) { int a = y * (N + 1) + x; t[k] = a; t[k + 1] = a + N + 1; t[k + 2] = a + 1; t[k + 3] = a + 1; t[k + 4] = a + N + 1; t[k + 5] = a + N + 2; } var m = new Mesh { vertices = v, triangles = t }; m.RecalculateBounds(); owned.Add(m); return m; }
        public void Follow(Vector3 cam) { if (backdrop) backdrop.position = new Vector3(cam.x, cam.y, 60); }
    }
}
