using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace Lumivore
{
    /// <summary>All particles and world-space text, pooled in a handful of systems.</summary>
    public sealed class Fx
    {
        readonly ParticleSystem motes, bubbles, snow, ambient, drops, wake; readonly List<(Transform t, MeshRenderer r, float age, float life, float size, Color c)> rings = new(); readonly List<(TextMeshPro t, float age)> texts = new(); readonly GameCatalog cat; readonly Transform root; readonly Queue<TextMeshPro> free = new(); readonly Material ringMat; MaterialPropertyBlock mpb = new(); readonly Mesh quad; readonly ParticleSystem.Particle[] buf = new ParticleSystem.Particle[400];
        public Fx(GameCatalog c, Transform parent)
        {
            cat = c; root = new GameObject("Fx").transform; root.SetParent(parent); quad = PropMeshes.Quad(1, false);
            motes = Make("Motes", c.moteAdd, 400, 8); bubbles = Make("Bubbles", c.bubble, 260, 7); snow = Make("Snow", c.moteAdd, 260, 6); ambient = Make("Rising", c.bubble, 60, 5);
            var wet = new Material(c.moteAdd); wet.SetFloat("_Add", .1f); wet.SetFloat("_Boost", 1); wet.SetFloat("_Side", -1); drops = Make("Drops", wet, 220, 9); var dm = drops.main; dm.gravityModifier = 1.15f; var dr = drops.GetComponent<ParticleSystemRenderer>(); dr.renderMode = ParticleSystemRenderMode.Stretch; dr.velocityScale = .045f; dr.lengthScale = 1.2f;
            wake = Make("Wake", c.moteAdd, 500, 4); var fade = wake.colorOverLifetime; fade.enabled = true; fade.color = Fade();
            ringMat = new Material(c.moteAdd) { mainTexture = c.ring.texture };
            var m = snow.main; m.startLifetime = new ParticleSystem.MinMaxCurve(6, 11); m.startSize = new ParticleSystem.MinMaxCurve(.03f, .12f); m.startSpeed = 0; var e = snow.emission; e.rateOverTime = 26; var s = snow.shape; s.enabled = true; s.shapeType = ParticleSystemShapeType.Box; s.scale = new Vector3(46, 26, 12); s.position = new Vector3(0, 0, 2); var n = snow.noise; n.enabled = true; n.strength = .35f; n.frequency = .18f; var col = snow.colorOverLifetime; col.enabled = true; col.color = Fade();
            m = ambient.main; m.startLifetime = 7; m.startSize = new ParticleSystem.MinMaxCurve(.06f, .28f); m.startSpeed = 0; e = ambient.emission; e.rateOverTime = 2.2f; e.SetBursts(new[] { new ParticleSystem.Burst(1, 4, 9, 0, 5.5f) }); s = ambient.shape; s.enabled = true; s.shapeType = ParticleSystemShapeType.Box; s.scale = new Vector3(34, 1, 7); s.position = new Vector3(0, -9, 2); var v = ambient.velocityOverLifetime; v.enabled = true; v.space = ParticleSystemSimulationSpace.World; v.x = new ParticleSystem.MinMaxCurve(-.2f, .2f); v.y = new ParticleSystem.MinMaxCurve(1.2f, 2.4f); v.z = new ParticleSystem.MinMaxCurve(0, 0); n = ambient.noise; n.enabled = true; n.strength = .5f; n.frequency = .6f; col = ambient.colorOverLifetime; col.enabled = true; col.color = Fade();
            v = bubbles.velocityOverLifetime; v.enabled = true; v.space = ParticleSystemSimulationSpace.World; v.x = new ParticleSystem.MinMaxCurve(0, 0); v.y = new ParticleSystem.MinMaxCurve(.8f, 2.2f); v.z = new ParticleSystem.MinMaxCurve(0, 0); col = bubbles.colorOverLifetime; col.enabled = true; col.color = Fade(); col = motes.colorOverLifetime; col.enabled = true; col.color = Fade(); snow.Play(); ambient.Play();
        }
        static ParticleSystem.MinMaxGradient Fade() { var g = new Gradient(); g.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) }, new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(1, .15f), new GradientAlphaKey(1, .6f), new GradientAlphaKey(0, 1) }); return g; }
        ParticleSystem Make(string n, Material mat, int max, int order)
        {
            var g = new GameObject(n); g.transform.SetParent(root); var p = g.AddComponent<ParticleSystem>(); p.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear); var m = p.main; m.simulationSpace = ParticleSystemSimulationSpace.World; m.maxParticles = max; m.playOnAwake = false; m.loop = true; m.startSpeed = 0; var e = p.emission; e.rateOverTime = 0; var s = p.shape; s.enabled = false; var r = g.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = mat; r.sortingOrder = order; r.maxParticleSize = 4; p.Play(); return p;
        }
        public void Biome(BiomeDef b) { var m = snow.main; m.startColor = b.moteColor; snow.Clear(); snow.Simulate(6, true, true); snow.Play(); }
        /// <summary>Drifting snow shows which way the water is pulling.</summary>
        public void Flow(float x) { var v = snow.velocityOverLifetime; v.enabled = x != 0; v.space = ParticleSystemSimulationSpace.World; v.x = new ParticleSystem.MinMaxCurve(x); v.y = new ParticleSystem.MinMaxCurve(0); v.z = new ParticleSystem.MinMaxCurve(0); }
        public void Follow(Vector3 cam) { snow.transform.position = new Vector3(cam.x, cam.y, 0); ambient.transform.position = new Vector3(cam.x, cam.y, 0); }
        public void Bubbles(Vector2 at, int n) { for (int i = 0; i < n; i++) { var p = new ParticleSystem.EmitParams { position = at + Random.insideUnitCircle * .35f, velocity = Random.insideUnitCircle * 1.4f, startSize = Random.Range(.05f, .22f), startLifetime = Random.Range(.6f, 1.5f), startColor = new Color(.85f, 1, 1, .8f) }; bubbles.Emit(p, 1); } }
        /// <summary>A crown of water thrown up where something crosses the waterline.</summary>
        public void Splash(float x, float size, float k)
        {
            int n = (int)(46 * k); for (int i = 0; i < n; i++) { float s = Random.Range(-1f, 1f), up = Random.Range(3.2f, 9.5f) * (1 - .45f * Mathf.Abs(s)) * Mathf.Sqrt(k); var p = new ParticleSystem.EmitParams { position = new Vector3(x + s * size * .32f, World.Line - .05f, Random.Range(-.4f, .4f)), velocity = new Vector3(s * 3.6f * k, up), startSize = Random.Range(.14f, .36f) * Mathf.Lerp(.9f, 1.6f, size / 4), startLifetime = Random.Range(.8f, 1.7f), startColor = new Color(.72f, .93f, 1, .95f) }; drops.Emit(p, 1); }
        }
        public void Motes(Vector2 at, int n, Color c, float speed = 4, float size = .2f) { for (int i = 0; i < n; i++) { var p = new ParticleSystem.EmitParams { position = at, velocity = Random.insideUnitCircle * speed, startSize = size * Random.Range(.5f, 1.4f), startLifetime = Random.Range(.4f, .95f), startColor = c }; motes.Emit(p, 1); } }
        /// <summary>What a high level leaves behind it: 1 bubbles, 2 sparks of its own light, 3 gold dust.</summary>
        public void Trail(Vector2 at, float speed, float size, int kind, Color c, float dt)
        {
            if (kind == 0 || speed < 1.5f || Random.value > dt * (kind == 1 ? 9 : 20)) return; at += Random.insideUnitCircle * size * .12f; if (kind == 1) { Bubbles(at, 1); return; }
            wake.Emit(new ParticleSystem.EmitParams { position = new Vector3(at.x, at.y, .1f), velocity = Random.insideUnitCircle * .5f, startSize = Random.Range(.10f, .26f) * Mathf.Lerp(.9f, 1.8f, size / 5), startLifetime = Random.Range(.7f, 1.5f), startColor = kind == 3 ? new Color(1, Random.Range(.66f, .86f), .26f) : c }, 1);
        }
        public void Ring(Vector2 at, float size, Color c, float life = .5f) { var g = new GameObject("Ring"); g.transform.SetParent(root); g.transform.position = new Vector3(at.x, at.y, -.4f); g.AddComponent<MeshFilter>().sharedMesh = quad; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = new Material(ringMat); r.sortingOrder = 9; c.a = 1; r.sharedMaterial.SetColor("_Tint", c); rings.Add((g.transform, r, 0, life, size, c)); }
        public void Text(Vector2 at, string s, Color c, float size)
        {
            if (texts.Count > 14) return; var t = free.Count > 0 ? free.Dequeue() : new GameObject("Pop").AddComponent<TextMeshPro>(); t.gameObject.SetActive(true); t.transform.SetParent(root); t.font = cat.display; t.alignment = TextAlignmentOptions.Center; t.Say(s); t.color = c; t.fontSize = size; t.transform.position = new Vector3(at.x, at.y, -1); t.GetComponent<MeshRenderer>().sortingOrder = 20; texts.Add((t, 0));
        }
        /// <summary>Motes home in on the player, so every meal visibly becomes their light.</summary>
        public void Tick(float dt, Vector2 player)
        {
            int n = motes.GetParticles(buf); for (int i = 0; i < n; i++) { float k = 1 - buf[i].remainingLifetime / buf[i].startLifetime; if (k > .25f) buf[i].velocity = Vector3.Lerp(buf[i].velocity, ((Vector3)player - buf[i].position) * 7, dt * 9 * k); } motes.SetParticles(buf, n);
            for (int i = rings.Count - 1; i >= 0; i--) { var r = rings[i]; r.age += dt; float k = r.age / r.life; if (k >= 1) { Object.Destroy(r.r.sharedMaterial); Object.Destroy(r.t.gameObject); rings.RemoveAt(i); continue; } r.t.localScale = Vector3.one * r.size * (1 - (1 - k) * (1 - k) * (1 - k)) * 2; r.r.sharedMaterial.SetFloat("_Boost", .75f * (1 - k) * (1 - k)); rings[i] = r; }
            for (int i = texts.Count - 1; i >= 0; i--) { var (t, age) = texts[i]; age += dt; t.transform.position += Vector3.up * dt * 1.3f; float s = Mathf.Min(1, age * 9); t.transform.localScale = Vector3.one * (s + Mathf.Max(0, .3f - age) * .8f); t.alpha = Mathf.Clamp01((.85f - age) * 4); if (age > .9f) { t.gameObject.SetActive(false); free.Enqueue(t); texts.RemoveAt(i); } else texts[i] = (t, age); }
        }
    }
}
