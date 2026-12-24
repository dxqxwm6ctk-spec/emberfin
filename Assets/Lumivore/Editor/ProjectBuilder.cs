using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Lumivore.EditorTools
{
    /// <summary>Generates every derived asset (meshes, materials, content, scene) from the art folder and the tables below. Safe to run again: assets are updated in place.</summary>
    public static partial class ProjectBuilder
    {
        const string A = "Assets/Lumivore/", Gen = A + "Data/", Set = A + "Settings/";
        static readonly Dictionary<string, SpeciesDef> sp = new();

        [MenuItem("Lumivore/Rebuild project content")]
        public static void Run()
        {
            Directory.CreateDirectory(Gen); Directory.CreateDirectory(Set); Directory.CreateDirectory(A + "Scenes"); AssetDatabase.Refresh();
            var volume = Pipeline(); var cat = Asset<GameCatalog>(Gen + "Catalog.asset"); Shared(cat); Species(cat); Biomes(cat); Levels(cat); Progression(cat); Fonts(cat); Interface(cat); TheDeep(cat);
            EditorUtility.SetDirty(cat); AssetDatabase.SaveAssets(); Scene(cat, volume); Player(); AssetDatabase.SaveAssets();
            // A dive without a sea crashes on start; never ship one.
            foreach (var l in Load<GameCatalog>(Gen + "Catalog.asset").levels) if (!File.ReadAllText(AssetDatabase.GetAssetPath(l)).Contains("biome: {fileID: 11400000")) throw new Exception(l.name + " was saved empty");
            Debug.Log("[Lumivore] content rebuilt");
        }

        // ---------- helpers
        static T Asset<T>(string path) where T : ScriptableObject { var a = AssetDatabase.LoadAssetAtPath<T>(path); if (a) return a; a = ScriptableObject.CreateInstance<T>(); AssetDatabase.CreateAsset(a, path); return a; }
        static T Load<T>(string path) where T : UnityEngine.Object { var a = AssetDatabase.LoadAssetAtPath<T>(path); if (!a) throw new FileNotFoundException(path); return a; }
        static Material Mat(string name, string shader) { string p = Gen + name + ".mat"; var s = Shader.Find("Lumivore/" + shader); if (!s) throw new Exception("shader " + shader); var m = AssetDatabase.LoadAssetAtPath<Material>(p); if (!m) { m = new Material(s); AssetDatabase.CreateAsset(m, p); } m.shader = s; EditorUtility.SetDirty(m); return m; }
        static Color C(string hex, float k = 1) { ColorUtility.TryParseHtmlString("#" + hex, out var c); return new Color(c.r * k, c.g * k, c.b * k, 1); }
        static Texture2D Tex(string n) => Load<Texture2D>(A + "Art/Tex/" + n + ".png");
        static Sprite Spr(string n) => Load<Sprite>(A + "Art/Tex/" + n + ".png");

        // ---------- rendering
        static VolumeProfile Pipeline()
        {
            var rd = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(Set + "Renderer.asset");
            if (!rd) { rd = ScriptableObject.CreateInstance<UniversalRendererData>(); AssetDatabase.CreateAsset(rd, Set + "Renderer.asset"); }
            rd.postProcessData = AssetDatabase.LoadAssetAtPath<PostProcessData>("Packages/com.unity.render-pipelines.universal/Runtime/Data/PostProcessData.asset"); EditorUtility.SetDirty(rd);
            var rp = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(Set + "Pipeline.asset");
            if (!rp) { rp = UniversalRenderPipelineAsset.Create(rd); AssetDatabase.CreateAsset(rp, Set + "Pipeline.asset"); }
            rp.supportsHDR = true; rp.msaaSampleCount = 2; rp.renderScale = 1; rp.supportsCameraDepthTexture = false; rp.supportsCameraOpaqueTexture = false; rp.shadowDistance = 0; rp.useSRPBatcher = true; rp.colorGradingMode = ColorGradingMode.LowDynamicRange; EditorUtility.SetDirty(rp);
            GraphicsSettings.defaultRenderPipeline = rp; int keep = QualitySettings.GetQualityLevel(); for (int i = 0; i < QualitySettings.names.Length; i++) { QualitySettings.SetQualityLevel(i, false); QualitySettings.renderPipeline = rp; QualitySettings.vSyncCount = 0; QualitySettings.anisotropicFiltering = AnisotropicFiltering.Enable; QualitySettings.globalTextureMipmapLimit = 0; } QualitySettings.SetQualityLevel(keep, false);
            var vp = AssetDatabase.LoadAssetAtPath<VolumeProfile>(Set + "Grade.asset"); if (!vp) { vp = ScriptableObject.CreateInstance<VolumeProfile>(); AssetDatabase.CreateAsset(vp, Set + "Grade.asset"); }
            var bloom = Fx<Bloom>(vp); bloom.threshold.Override(1.05f); bloom.intensity.Override(.6f); bloom.scatter.Override(.68f); bloom.highQualityFiltering.Override(false); bloom.maxIterations.Override(5); bloom.clamp.Override(6); /* one broken pixel on a phone or tablet GPU must never bloom into a white disc */
            var vig = Fx<Vignette>(vp); vig.intensity.Override(.3f); vig.smoothness.Override(.5f); vig.color.Override(new Color(.01f, .02f, .1f));
            Fx<ChromaticAberration>(vp).intensity.Override(0); var g = Fx<ColorAdjustments>(vp); g.contrast.Override(20); g.saturation.Override(18); g.postExposure.Override(0); Fx<Tonemapping>(vp).mode.Override(TonemappingMode.None); EditorUtility.SetDirty(vp); return vp;
        }
        static T Fx<T>(VolumeProfile p) where T : VolumeComponent { if (p.TryGet<T>(out var c)) return c; c = p.Add<T>(true); c.name = typeof(T).Name; c.hideFlags = HideFlags.HideInHierarchy; AssetDatabase.AddObjectToAsset(c, p); return c; }

        static void Shared(GameCatalog c)
        {
            c.caustics = Tex("caustics"); c.backdrop = Mat("Backdrop", "Backdrop"); c.backdrop.SetTexture("_NoiseTex", Tex("noise")); c.rays = Mat("Rays", "Rays"); c.rays.SetTexture("_NoiseTex", Tex("noise")); c.surface = Mat("Surface", "Surface"); c.prop = Mat("Prop", "Prop"); c.jelly = Mat("Jelly", "Jelly"); c.jelly.enableInstancing = true;
            c.moteAdd = Mat("Mote", "Particle"); c.moteAdd.mainTexture = Tex("dot"); c.moteAdd.SetFloat("_Add", 1); c.moteAdd.SetFloat("_Boost", 1.4f); c.bubble = Mat("Bubble", "Particle"); c.bubble.mainTexture = Tex("bubble"); c.bubble.SetFloat("_Add", .6f); c.bubble.SetFloat("_Boost", 1);
            c.air = Mat("Air", "Air"); c.air.SetTexture("_NoiseTex", Tex("noise")); foreach (var (slot, file) in new[] { ("_ShoreSun", "shore_sun"), ("_ShoreSky", "shore_sky"), ("_ShoreFar", "shore_far") }) c.air.SetTexture(slot, Tex(file)); c.leap = Load<TextAsset>(A + "Art/Fish/leap.json");
        }

        // ---------- species
        static Mesh ReadMesh(string id, out Vector2 hinge)
        {
            using var r = new BinaryReader(File.OpenRead(A + "Art/Fish/" + id + ".bytes")); int n = r.ReadInt32(), t = r.ReadInt32(); hinge = new Vector2(r.ReadSingle(), r.ReadSingle());
            var v = new Vector3[n]; var nr = new Vector3[n]; var uv = new Vector2[n]; var c = new Color[n]; var tri = new int[t * 3];
            for (int i = 0; i < n; i++) v[i] = new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle()); for (int i = 0; i < n; i++) nr[i] = new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle()); for (int i = 0; i < n; i++) uv[i] = new Vector2(r.ReadSingle(), r.ReadSingle()); for (int i = 0; i < n; i++) c[i] = new Color(r.ReadSingle(), r.ReadSingle(), r.ReadSingle(), r.ReadSingle()); for (int i = 0; i < tri.Length; i++) tri[i] = r.ReadInt32();
            string p = Gen + "Mesh_" + id + ".asset"; var m = AssetDatabase.LoadAssetAtPath<Mesh>(p); bool fresh = !m; if (fresh) m = new Mesh(); m.Clear(); m.name = id; m.vertices = v; m.normals = nr; m.uv = uv; m.colors = c; m.triangles = tri; MeshUtility.Optimize(m); m.RecalculateBounds(); var b = m.bounds; b.Expand(new Vector3(.3f, .3f, .6f)); m.bounds = b; MeshUtility.SetMeshCompression(m, ModelImporterMeshCompression.Medium);
            if (fresh) AssetDatabase.CreateAsset(m, p); else EditorUtility.SetDirty(m); return m;
        }
        static SpeciesDef S(string id, string name, BrainKind brain, float a, float b, float bulk, float speed, float burst, float sense, int pts, string glow, float gs, float light, float wave, string lore)
        {
            var s = Asset<SpeciesDef>(Gen + "Species_" + id + ".asset"); string file = id == "greatjelly" ? "jelly" : id; s.id = id; s.displayName = name; s.lore = lore; s.brain = brain; s.sizeMin = a; s.sizeMax = b; s.bulk = bulk; s.speed = speed; s.burst = burst; s.sense = sense; s.points = pts; s.glow = C(glow); s.glowStrength = gs; s.lightRadius = light; s.waveFrequency = wave;
            if (brain != BrainKind.Jelly) s.portrait = Load<Sprite>(A + "Art/Portraits/" + id + ".png"); s.mesh = ReadMesh(file, out var h); if (brain == BrainKind.Jelly) s.material = Mat("Jelly", "Jelly");
            else { var m = Mat("Fish_" + id, "Fish"); m.SetTexture("_MainTex", Load<Texture2D>(A + "Art/Fish/" + id + "_c.png")); m.SetTexture("_NormTex", Load<Texture2D>(A + "Art/Fish/" + id + "_n.png")); m.SetVector("_Hinge", h); m.SetFloat("_Freq", wave); m.enableInstancing = true; s.material = m; }
            s.baseHue = id switch { "ember" => 24, "lumi" => 185, "puffer" => 45, "barracuda" => 205, "angler" => 262, _ => 0 }; EditorUtility.SetDirty(s); sp[id] = s; return s;
        }
        static void Species(GameCatalog c)
        {
            sp.Clear(); c.species = new[] {
                S("lumi", "Glimmer", BrainKind.Wander, .72f, .88f, 1, 2.5f, 6, 3.4f, 10, "7dffe6", 1, 0, 4.2f, "Bright, brief and slightly salty."),
                S("sprat", "Sprat", BrainKind.School, .52f, .68f, .75f, 3.1f, 6.5f, 3.2f, 6, "a8f4ff", .6f, 0, 5, "Travels in crowds and hopes you are full."),
                S("ember", "Emberfin", BrainKind.Wander, 1, 1, 1, 4, 11, 5, 10, "ffb45a", .7f, 0, 4.2f, "The last warm light in the sea."),
                S("moonfin", "Moonfin", BrainKind.Skittish, .95f, 1.12f, 1.08f, 3.1f, 8, 4.6f, 16, "fff0b0", .6f, 0, 3.6f, "Quick to leave, quicker to return."),
                S("mackerel", "Mackerel", BrainKind.School, 1.5f, 1.72f, .8f, 4.1f, 9, 4, 20, "9ad8ff", .5f, 0, 5, "Never alone, never still."),
                S("puffer", "Pufferfish", BrainKind.Puffer, 1.25f, 1.45f, 1.1f, 1.9f, 5, 3.6f, 28, "ffe08a", .6f, 0, 3.4f, "Soft until it decides not to be."),
                S("lionfish", "Lionfish", BrainKind.Venom, 1.65f, 1.85f, 1.05f, 1.7f, 5, 3, 36, "ff9a7a", .7f, 0, 3.6f, "Its back is armed. Its face is not."),
                S("grouper", "Grouper", BrainKind.Hunter, 2.2f, 2.55f, 1.1f, 4.1f, 8.5f, 7, 60, "c8b48a", .4f, 0, 3.6f, "Slow to start. Worse once it has."),
                S("barracuda", "Barracuda", BrainKind.Lancer, 2.7f, 3.1f, .68f, 3.6f, 19, 9.5f, 48, "c0e8ff", .5f, 0, 5.4f, "Holds perfectly still, then does not."),
                S("angler", "Anglerfish", BrainKind.Ambush, 2.5f, 2.85f, 1.1f, 1.8f, 17, 6.4f, 80, "7dffe6", 1, 2.1f, 3.4f, "A kind light in a very dark room."),
                S("eel", "Moray eel", BrainKind.Hunter, 3.5f, 4, .62f, 4.7f, 9.5f, 6.6f, 60, "b8ff9a", .6f, 0, 7.5f, "All throat."),
                S("shark", "Great shark", BrainKind.Hunter, 4.5f, 4.9f, .84f, 5.3f, 11, 10.5f, 150, "a8d8ff", .4f, 0, 4.2f, "The reason the reef sleeps lightly."),
                S("jelly", "Moon jelly", BrainKind.Jelly, 1.1f, 1.7f, 1, .6f, 2, 0, 0, "c79bff", 1, 1.6f, 1, "Beautiful. Do not touch.") };
        }

        // ---------- places
        static PropRef P(string n, float glow = 0, float sway = 0) { var j = File.ReadAllText(A + "Art/Env/" + n + ".json"); float N(string k) { int i = j.IndexOf("\"" + k + "\":") + k.Length + 3, e = i; while (e < j.Length && ("0123456789. -".IndexOf(j[e]) >= 0)) e++; return float.Parse(j[i..e], System.Globalization.CultureInfo.InvariantCulture); } return new PropRef { texture = Load<Texture2D>(A + "Art/Env/" + n + ".png"), size = new Vector2(N("w"), N("h")), glow = glow, sway = sway }; }
        static BiomeDef Biome(string id, string name, string tag, string top, string mid, string deep, Color sun, Color rim, float fog, float caustics, float rays, float dark, string mote, int stars, PropRef[] land, PropRef[] clus, PropRef[] plants, PropRef[] fore, string bed = null)
        {
            var b = Asset<BiomeDef>(Gen + "Biome_" + id + ".asset"); b.id = id; b.displayName = name; b.tagline = tag; b.top = C(top); b.mid = C(mid); b.deep = C(deep); b.sun = sun; b.rim = rim; b.fog = fog; b.caustics = caustics; b.rays = rays; b.darkness = dark; b.moteColor = C(mote); b.starsToUnlock = stars; b.landmarks = land; b.clusters = clus; b.plants = plants; b.foreground = fore; b.bed = Load<Texture2D>(A + "Art/Env/bed_" + (bed ?? id) + ".png"); b.glowingBed = (bed ?? id) is "abyss" or "vent" or "crystal"; b.music = Load<AudioClip>(A + "Audio/mus_" + id + ".ogg"); EditorUtility.SetDirty(b); return b;
        }
        static void Biomes(GameCatalog c)
        {
            c.biomes = new[] {
                Biome("reef", "Sunlit Reef", "Where the light began", "36c9dd", "0f7cc0", "0b3a90", C("fff0cc"), C("a8fbff"), .034f, .9f, .30f, 0, "e8ffff", 0, new[] { P("reef_arch"), P("reef_b"), P("ruin") }, new[] { P("reef_a"), P("reef_b"), P("reef_c") }, new[] { P("coral_branch", 0, .05f), P("coral_fan", 0, .16f), P("coral_table"), P("sponge"), P("anemone", 0, .12f) }, new[] { P("coral_branch", 0, .05f), P("coral_fan", 0, .1f) }),
                Biome("kelp", "Kelp Cathedral", "Tall, green and watchful", "6cc48c", "18716f", "052f3a", C("ffe39a"), C("c8ffd0"), .042f, .7f, .36f, .15f, "f4ffd0", 14, new[] { P("krock_a"), P("kelp_a", 0, .5f), P("kelp_b", 0, .5f), P("ruin") }, new[] { P("krock_a"), P("krock_b"), P("kelp_a", 0, .5f), P("kelp_b", 0, .5f) }, new[] { P("grass", 0, .22f), P("kelp_a", 0, .5f), P("anemone", 0, .12f), P("sponge") }, new[] { P("grass", 0, .2f), P("coral_fan", 0, .1f) }),
                Biome("dusk", "Dusk Gardens", "The warm hour, all day long", "ea8266", "93406f", "2f1d58", C("ffd6a0"), C("ffc4a4"), .036f, .7f, .34f, .05f, "ffe2bc", 32, new[] { P("dusk_fan"), P("dusk_a"), P("dusk_fan") }, new[] { P("dusk_a"), P("dusk_b"), P("dusk_fan") }, new[] { P("coral_branch", 0, .05f), P("anemone", 0, .12f), P("sponge"), P("coral_fan", 0, .16f) }, new[] { P("coral_branch", 0, .05f), P("coral_fan", 0, .1f) }),
                Biome("city", "Sunken City", "Someone lived here once", "62bfa6", "1f6876", "0a2844", C("f2ffd4"), C("b8ffe0"), .042f, .55f, .42f, .2f, "e0ffe8", 50, new[] { P("city_arch"), P("ruin"), P("city_tower") }, new[] { P("city_jars"), P("krock_b"), P("city_tower"), P("krock_a") }, new[] { P("grass", 0, .22f), P("sponge"), P("coral_table"), P("anemone", 0, .12f) }, new[] { P("grass", 0, .2f), P("coral_fan", 0, .1f) }),
                Biome("ice", "Frostlight Shelf", "Clear, still and very cold", "8fcdea", "3f8cc2", "173f80", C("e8f6ff", .8f), C("d2f2ff"), .036f, .5f, .2f, 0, "ffffff", 70, new[] { P("ice_arch"), P("ice_spire"), P("ice_a") }, new[] { P("ice_a"), P("ice_b"), P("ice_spire") }, new[] { P("ice_b"), P("coral_table"), P("anemone", 0, .1f) }, new[] { P("coral_fan", 0, .1f) }),
                Biome("abyss", "Midnight Trench", "Not every light is food", "123a88", "081a50", "030822", C("7fa8ff", .42f), C("8a90ff"), .030f, .12f, .16f, .85f, "8affea", 92, new[] { P("ribs"), P("abyss_a", 1.2f), P("abyss_b", 1.2f) }, new[] { P("abyss_a", 1.2f), P("abyss_b", 1.2f) }, new[] { P("glowpoly", 1.6f, .06f), P("coral_fan", .3f, .12f), P("anemone", 1, .12f) }, new[] { P("coral_fan", 0, .1f) }),
                Biome("crystal", "Crystal Hollow", "Light with nothing behind it", "4a3392", "21155a", "0b0728", C("b896ff", .5f), C("cfa8ff"), .032f, .2f, .18f, .7f, "d4b4ff", 114, new[] { P("crystal_arch", .8f), P("crystal_a", .7f), P("ribs") }, new[] { P("crystal_a", .7f), P("crystal_b", .7f) }, new[] { P("glowpoly", 1.3f, .06f), P("crystal_b", .7f), P("anemone", .5f, .12f) }, new[] { P("coral_fan", 0, .1f) }),
                Biome("vent", "Ember Vents", "The sea has a pulse here", "5c1f38", "320f2a", "120518", C("ff9a5a", .55f), C("ffb48a"), .036f, .15f, .14f, .6f, "ffb46a", 138, new[] { P("lava_arch", 1.3f), P("vent", 1.2f), P("ribs") }, new[] { P("lava_a", 1.4f), P("vent", 1.2f) }, new[] { P("glowpoly", 1, .06f), P("sponge"), P("coral_fan", 0, .12f) }, new[] { P("coral_fan", 0, .1f) }),
                Biome("dawn", "Dawn Shallows", "The light came back", "d39a55", "2b7f8c", "0d3f63", C("ffe6b4", .72f), C("ffdca6"), .032f, .7f, .17f, .05f, "ffeec4", 164, new[] { P("dawn_arch"), P("dawn_naut"), P("dawn_clam") }, new[] { P("dawn_a"), P("dawn_b"), P("dawn_clam") }, new[] { P("dawn_bush", 0, .05f), P("anemone", 0, .12f), P("coral_table"), P("dawn_b") }, new[] { P("dawn_bush", 0, .05f) }),
                // After dark: the same nine waters at night, each with a landmark of its own.
                Biome("n_reef", "Moonlit Reef", "The reef keeps a night shift", "1f4688", "0c2c60", "06143c", C("c4d8ff", .46f), C("9cc4ff"), .032f, .55f, .26f, .4f, "cfe4ff", 190, new[] { P("n_table", .9f), P("reef_arch"), P("reef_b") }, new[] { P("reef_c"), P("abyss_b", 1), P("reef_a") }, new[] { P("glowpoly", 1.2f, .06f), P("coral_fan", 0, .16f), P("anemone", .5f, .12f), P("coral_table") }, new[] { P("coral_fan", 0, .1f) }, "reef"),
                Biome("n_kelp", "Lantern Forest", "The kelp hangs out its lamps", "2f7a5a", "0f463c", "04211f", C("d8ff9a", .5f), C("c4ffa8"), .036f, .3f, .22f, .5f, "dcff8a", 216, new[] { P("n_lamp", .55f), P("kelp_a", 0, .5f), P("krock_a") }, new[] { P("krock_b"), P("kelp_b", 0, .5f), P("n_lamp", .55f), P("krock_a") }, new[] { P("grass", 0, .22f), P("kelp_a", 0, .5f), P("anemone", .5f, .12f) }, new[] { P("grass", 0, .2f) }, "kelp"),
                Biome("n_dusk", "Violet Hour", "Everything soft comes out", "583690", "2d1e62", "120d3a", C("f0b4ff", .42f), C("ffb0ec"), .034f, .45f, .26f, .35f, "ffc4f4", 242, new[] { P("n_cap", .9f), P("dusk_fan"), P("dusk_b") }, new[] { P("dusk_a"), P("n_cap", .9f), P("dusk_b") }, new[] { P("glowpoly", 1, .06f), P("anemone", .3f, .12f), P("coral_fan", 0, .16f), P("coral_branch", 0, .05f) }, new[] { P("coral_fan", 0, .1f) }, "dusk"),
                Biome("n_city", "Wreck Harbour", "The lamps never went out", "3f7484", "1a4154", "08192e", C("ffd49a", .6f), C("ffdca8"), .036f, .3f, .3f, .4f, "ffdc9a", 268, new[] { P("n_wreck", 1.1f), P("city_arch"), P("ruin"), P("n_wreck", 1.1f) }, new[] { P("city_jars"), P("krock_b"), P("city_tower") }, new[] { P("grass", 0, .22f), P("sponge"), P("anemone", .3f, .12f) }, new[] { P("grass", 0, .2f) }, "city"),
                Biome("n_ice", "Aurora Shelf", "The sky leaks through the ice", "2a8478", "164670", "0c1a48", C("a8ffdc", .48f), C("a8ffe4"), .034f, .45f, .34f, .25f, "c8fff0", 294, new[] { P("n_berg", .9f), P("ice_arch"), P("ice_spire") }, new[] { P("ice_a"), P("n_berg", .9f), P("ice_b") }, new[] { P("ice_b"), P("glowpoly", .8f, .06f), P("anemone", 0, .1f) }, new[] { P("coral_fan", 0, .1f) }, "ice"),
                Biome("n_abyss", "Giants' Graveyard", "Bigger things swam here", "1c5a5c", "0b3238", "041418", C("a0ffd8", .42f), C("a4ffd4"), .030f, .12f, .18f, .75f, "a8ffd0", 320, new[] { P("n_tusk", 1.1f), P("ribs"), P("n_tusk", 1.1f) }, new[] { P("abyss_a", 1.2f), P("abyss_b", 1.2f), P("ribs") }, new[] { P("glowpoly", 1.6f, .06f), P("anemone", 1, .12f), P("coral_fan", .3f, .12f) }, new[] { P("coral_fan", 0, .1f) }, "abyss"),
                Biome("n_crystal", "Rose Caverns", "Something here is still growing", "762e5e", "3e1642", "180926", C("ffa8dc", .5f), C("ffb4e0"), .032f, .2f, .18f, .6f, "ffc0e8", 346, new[] { P("n_geode", .8f), P("crystal_arch", .8f), P("crystal_a", .7f) }, new[] { P("crystal_b", .7f), P("n_geode", .8f), P("crystal_a", .7f) }, new[] { P("crystal_b", .7f), P("glowpoly", 1.2f, .06f), P("anemone", .5f, .12f) }, new[] { P("coral_fan", 0, .1f) }, "crystal"),
                Biome("n_vent", "Cinder Steps", "Stairs the fire left behind", "8a5030", "422426", "180c14", C("ffc07a", .55f), C("ffc898"), .036f, .15f, .16f, .5f, "ffc27a", 372, new[] { P("n_steps", 1.2f), P("lava_arch", 1.3f), P("vent", 1.2f) }, new[] { P("lava_a", 1.4f), P("n_steps", 1.2f) }, new[] { P("sponge"), P("glowpoly", 1, .06f), P("coral_fan", 0, .12f) }, new[] { P("coral_fan", 0, .1f) }, "vent"),
                Biome("n_dawn", "Starfall Shallows", "Every light you gathered, home", "2a387e", "14205a", "070c30", C("ffe4b0", .44f), C("ffe0b4"), .030f, .4f, .24f, .45f, "ffe6a8", 396, new[] { P("n_star", 1.1f), P("dawn_naut"), P("dawn_arch"), P("dawn_clam") }, new[] { P("dawn_a"), P("n_star", 1.1f), P("dawn_b") }, new[] { P("dawn_bush", 0, .05f), P("glowpoly", 1.1f, .06f), P("anemone", .3f, .12f) }, new[] { P("dawn_bush", 0, .05f) }, "dawn") };
        }

        // ---------- levels
        static SpawnEntry E(string id, int from, int to, int count, int group = 1, float scale = 1) => new() { species = sp[id], fromStage = from, toStage = to, count = count, group = group, sizeScale = scale };
        static SpawnEntry[] Pop(string biome, int i, Tide tide = Tide.Calm)
        {
            // i is 0-5 through the sea: later dives add hunters and thin out the easy food.
            float shoal = tide == Tide.Shoal ? 1.45f : 1; int N(float n) => Mathf.RoundToInt(n * shoal);
            var l = new List<SpawnEntry> { E("sprat", 0, 2, N(24 - i), 6), E("lumi", 0, 3, 13 - i / 2), E("moonfin", 0, 4, N(9)), E("mackerel", 1, 4, N(12), 5) }; string hunter = "grouper";
            switch (biome)
            {
                case "reef": l.Add(E("puffer", i > 0 ? 0 : 2, 4, 2 + i / 2)); l.Add(E("grouper", i < 3 ? 1 : 0, 4, 1 + i / 4)); if (i > 1) l.Add(E("lionfish", 1, 4, 2)); if (i > 2) l.Add(E("barracuda", 1, 4, 1)); if (i > 4) l.Add(E("shark", 2, 4, 1)); break;
                case "kelp": l.Add(E("lionfish", 0, 4, 2 + i / 3)); l.Add(E("eel", 0, 4, 1)); l.Add(E("barracuda", 1, 4, 1 + i / 3)); l.Add(E("puffer", 1, 4, 3)); l.Add(E("grouper", 2, 4, 1)); if (i > 2) l.Add(E("shark", 2, 4, 1)); break;
                case "dusk": l.Add(E("puffer", 0, 4, 3 + i / 2)); l.Add(E("lionfish", 0, 4, 3)); l.Add(E("grouper", 0, 4, 1 + i / 3)); l.Add(E("barracuda", 1, 4, 1 + i / 4)); if (i > 2) l.Add(E("eel", 2, 4, 1)); break;
                case "city": l.Add(E("eel", 0, 4, 1 + i / 4)); l.Add(E("grouper", 1, 4, 2)); l.Add(E("lionfish", 0, 4, 3)); l.Add(E("angler", 1, 4, 1)); l.Add(E("barracuda", 2, 4, 1)); if (i > 3) l.Add(E("shark", 3, 4, 1)); break;
                case "ice": l.Add(E("barracuda", 0, 4, 1 + i / 2)); l.Add(E("jelly", 0, 4, 3)); l.Add(E("puffer", 1, 4, 2)); l.Add(E("grouper", 2, 4, 1)); l.Add(E("shark", i > 2 ? 1 : 2, 4, 1)); hunter = "barracuda"; break;
                case "abyss": l.Add(E("angler", 0, 4, 1 + i / 2)); l.Add(E("jelly", 0, 4, 4 + i / 2)); l.Add(E("eel", 1, 4, 1)); l.Add(E("grouper", 2, 4, 1)); l.Add(E("lionfish", 2, 4, 2)); if (i > 2) l.Add(E("shark", 2, 4, 1)); hunter = "eel"; break;
                case "crystal": l.Add(E("angler", 0, 4, 1 + i / 3)); l.Add(E("jelly", 0, 4, 5 + i / 2)); l.Add(E("puffer", 0, 4, 4)); l.Add(E("eel", 1, 4, 1)); l.Add(E("barracuda", 1, 4, 1)); l.Add(E("shark", 2, 4, 1)); hunter = "eel"; break;
                case "dawn": l.Add(E("puffer", 0, 4, 3 + i / 2)); l.Add(E("lionfish", 0, 4, 2 + i / 3)); l.Add(E("barracuda", 0, 4, 1)); l.Add(E("grouper", 1, 4, 1 + i / 3)); l.Add(E("eel", 1, 4, 1)); l.Add(E("jelly", 0, 4, 2)); l.Add(E("shark", i > 2 ? 1 : 2, 4, 1)); break;
                case "n_reef": l.Add(E("puffer", 0, 4, 4)); l.Add(E("jelly", 0, 4, 2)); l.Add(E("grouper", 0, 4, 1 + i / 3)); l.Add(E("lionfish", 0, 4, 2)); l.Add(E("eel", 1, 4, 1)); l.Add(E("barracuda", 1, 4, 1)); if (i > 1) l.Add(E("shark", 2, 4, 1)); break;
                case "n_kelp": l.Add(E("eel", 0, 4, 1)); l.Add(E("lionfish", 0, 4, 3 + i / 3)); l.Add(E("angler", 1, 4, 1)); l.Add(E("puffer", 0, 4, 3)); l.Add(E("grouper", 1, 4, 1)); l.Add(E("barracuda", 1, 4, 1 + i / 4)); if (i > 2) l.Add(E("shark", 2, 4, 1)); hunter = "eel"; break;
                case "n_dusk": l.Add(E("puffer", 0, 4, 4 + i / 2)); l.Add(E("jelly", 0, 4, 4)); l.Add(E("lionfish", 0, 4, 3)); l.Add(E("grouper", 0, 4, 1 + i / 4)); l.Add(E("angler", 1, 4, 1)); if (i > 2) l.Add(E("barracuda", 1, 4, 1)); break;
                case "n_city": l.Add(E("eel", 0, 4, 1)); l.Add(E("angler", 1, 4, 1)); l.Add(E("grouper", 1, 4, 2)); l.Add(E("lionfish", 0, 4, 3)); l.Add(E("puffer", 1, 4, 3)); l.Add(E("barracuda", 1, 4, 1)); if (i > 2) l.Add(E("shark", 2, 4, 1)); hunter = "eel"; break;
                case "n_ice": l.Add(E("barracuda", 0, 4, 1 + i / 2)); l.Add(E("jelly", 0, 4, 4)); l.Add(E("puffer", 0, 4, 3)); l.Add(E("lionfish", 1, 4, 2)); l.Add(E("grouper", 1, 4, 1)); l.Add(E("shark", i > 2 ? 1 : 2, 4, 1)); hunter = "barracuda"; break;
                case "n_abyss": l.Add(E("angler", 0, 4, 1 + i / 2)); l.Add(E("jelly", 0, 4, 3)); l.Add(E("eel", 1, 4, 1)); l.Add(E("lionfish", 1, 4, 3)); l.Add(E("grouper", 1, 4, 1)); l.Add(E("shark", 2, 4, 1)); hunter = "eel"; break;
                case "n_crystal": l.Add(E("puffer", 0, 4, 5)); l.Add(E("jelly", 0, 4, 4 + i / 3)); l.Add(E("angler", 0, 4, 1 + i / 3)); l.Add(E("lionfish", 1, 4, 2)); l.Add(E("barracuda", 1, 4, 1 + i / 4)); l.Add(E("eel", 2, 4, 1)); l.Add(E("shark", 2, 4, 1)); hunter = "barracuda"; break;
                case "n_vent": l.Add(E("lionfish", 0, 4, 2 + i / 3)); l.Add(E("barracuda", 0, 4, 1 + i / 3)); l.Add(E("puffer", 0, 4, 4)); l.Add(E("grouper", 1, 4, 2)); l.Add(E("angler", 1, 4, 1)); l.Add(E("eel", 1, 4, 1)); l.Add(E("shark", i > 3 ? 1 : 2, 4, 1)); hunter = "barracuda"; break;
                case "n_dawn": l.Add(E("puffer", 0, 4, 4)); l.Add(E("jelly", 0, 4, 3)); l.Add(E("lionfish", 0, 4, 3)); l.Add(E("grouper", 0, 4, i > 3 ? 2 : 1)); l.Add(E("barracuda", 1, 4, 1)); l.Add(E("angler", 1, 4, 1)); l.Add(E("eel", 1, 4, 1)); l.Add(E("shark", i > 3 ? 1 : 2, 4, 1)); break;
                default: l.Add(E("lionfish", 0, 4, 2 + i / 3)); l.Add(E("barracuda", 0, 4, 1 + i / 3)); l.Add(E("angler", 1, 4, 1)); l.Add(E("jelly", 0, 4, 3)); l.Add(E("grouper", 2, 4, 1)); l.Add(E("puffer", 1, 4, 4)); l.Add(E("shark", 2, 4, 1)); hunter = "barracuda"; break;
            }
            if (tide == Tide.Hunted) l.Add(E(hunter, biome[0] == 'n' ? 1 : 0, 4, 1)); if (tide == Tide.Shoal) l.Add(E(hunter, 1, 4, 1)); if (tide == Tide.Drift) l.Add(E("jelly", 0, 4, 5)); if (tide == Tide.Giants) for (int k = 0; k < l.Count; k++) if (l[k].species.id is "grouper" or "barracuda" or "lionfish") { var e = l[k]; e.sizeScale = 1.18f; l[k] = e; }
            return l.ToArray();
        }

        // One line per sea, twelve dives each. stage N | eat SPECIES N | bloom N | light N | chain N | last SECONDS STAGE | devour SPECIES, then @seconds for the third star and ~tide.
        static readonly string[] Dives = {
            "stage 3 @60 | eat moonfin 12 @65 | bloom 2 @75 | stage 4 @50 | light 5000 @65 | chain 10 @60 | eat sprat 30 @45 ~Shoal | eat puffer 4 @75 | last 75 3 | stage 4 @55 ~Current | bloom 4 @120 ~Shoal | devour grouper @105",
            "stage 4 @45 | eat mackerel 18 @70 | eat lionfish 5 @80 | chain 16 @45 | bloom 4 @110 | light 9000 @85 ~Current | last 90 3 | eat moonfin 18 @60 ~Murk | stage 4 @55 ~Hunted | eat puffer 6 @105 | bloom 4 @125 ~Current | devour eel @105",
            "light 7000 @80 ~Shoal | eat moonfin 20 @100 | stage 5 @85 | chain 20 @50 | eat lionfish 6 @85 | bloom 4 @105 ~Thin | eat mackerel 24 @55 ~Current | last 100 3 ~Hunted | light 10000 @105 | eat puffer 7 @95 | bloom 5 @150 ~Shoal | devour barracuda @90",
            "stage 4 @70 ~Murk | eat mackerel 22 @70 | chain 24 @70 | light 10000 @80 | eat grouper 2 @60 | bloom 5 @150 | last 110 3 ~Thin | eat lionfish 7 @115 ~Current | stage 5 @125 | light 12000 @125 ~Hunted | bloom 5 @150 ~Murk | devour eel @140",
            "stage 4 @60 ~Cold | eat moonfin 22 @80 | bloom 4 @140 ~Cold | chain 26 @55 | eat barracuda 2 @80 ~Cold | light 11000 @110 ~Current | last 110 3 ~Cold | stage 5 @125 ~Hunted | eat mackerel 28 @90 ~Cold | bloom 3 @95 ~Thin | light 13000 @145 ~Cold | devour shark @105",
            "stage 4 @70 | eat moonfin 22 @85 | bloom 4 @130 | light 11000 @90 | chain 28 @50 | eat grouper 2 @100 | stage 5 @115 ~Cold | last 100 4 | eat lionfish 7 @150 | bloom 6 @175 | light 14000 @175 | devour angler @115",
            "light 12000 @130 | eat puffer 8 @105 | chain 30 @145 | stage 5 @100 ~Thin | bloom 5 @160 ~Current | eat mackerel 28 @80 ~Shoal | last 110 4 ~Murk | eat angler 2 @90 | light 14000 @120 ~Cold | eat moonfin 18 @125 ~Current | bloom 6 @180 | devour shark @175 ~Murk",
            "eat puffer 5 @105 | stage 5 @100 | light 14000 @125 | eat barracuda 4 @150 | chain 34 @65 | bloom 6 @180 | last 130 4 ~Hunted | eat lionfish 8 @105 ~Current | stage 5 @140 ~Thin | light 12000 @130 ~Cold | bloom 7 @205 ~Hunted | devour shark @180 ~Hunted",
            "stage 4 @50 ~Shoal | eat moonfin 24 @90 | chain 30 @70 | light 14000 @130 | eat puffer 8 @110 ~Current | bloom 5 @135 | last 120 4 ~Shoal | eat grouper 3 @100 | stage 5 @85 ~Hunted | eat mackerel 32 @80 | bloom 7 @200 ~Current | devour shark @180 ~Thin",
            // after dark
            "stage 4 @55 | eat puffer 7 @90 | bloom 4 @110 ~Drift | chain 26 @60 | light 11000 @110 | eat moonfin 24 @90 ~Murk | last 110 4 | stage 5 @110 ~Giants | eat mackerel 28 @80 ~Shoal | bloom 4 @125 | light 13000 @130 ~Drift | devour grouper @110 ~Murk",
            "eat mackerel 24 @75 | stage 4 @55 ~Murk | chain 28 @70 ~Shoal | eat lionfish 7 @110 | bloom 5 @140 | light 11000 @110 ~Current | eat angler 2 @110 | last 110 4 ~Hunted | stage 5 @115 | eat moonfin 26 @110 ~Cold | bloom 6 @165 ~Murk | devour eel @65",
            "chain 26 @60 | eat puffer 9 @110 | stage 4 @60 ~Drift | light 12000 @115 | bloom 5 @140 ~Shoal | eat lionfish 7 @110 ~Giants | last 115 4 | eat sprat 45 @70 ~Current | stage 5 @110 ~Thin | light 14000 @140 ~Murk | bloom 6 @165 ~Drift | devour barracuda @90",
            "stage 4 @60 ~Hunted | light 12000 @120 | eat grouper 3 @110 | bloom 5 @145 ~Murk | chain 30 @80 | eat mackerel 30 @90 ~Current | last 115 4 ~Giants | eat angler 2 @110 | stage 5 @115 ~Shoal | light 14000 @140 ~Thin | bloom 6 @170 | devour shark @95 ~Murk",
            "eat barracuda 3 @120 | stage 5 @115 ~Cold | bloom 5 @145 | chain 32 @80 ~Shoal | eat moonfin 26 @100 ~Drift | light 13000 @130 ~Cold | last 120 4 | eat puffer 8 @110 ~Giants | stage 5 @110 ~Current | eat mackerel 32 @90 ~Cold | bloom 7 @190 | devour shark @165 ~Cold",
            "light 12000 @125 | eat lionfish 8 @125 | stage 5 @115 ~Murk | bloom 5 @155 ~Drift | eat angler 3 @130 | chain 32 @85 | last 120 4 ~Murk | eat grouper 3 @175 ~Giants | light 15000 @150 | stage 5 @115 ~Hunted | bloom 7 @190 ~Shoal | devour eel @145 ~Murk",
            "eat puffer 9 @105 ~Drift | chain 34 @85 | stage 5 @110 | bloom 6 @165 ~Current | light 14000 @140 | eat mackerel 32 @125 ~Drift | last 120 4 ~Thin | eat barracuda 3 @130 | bloom 6 @175 ~Murk | stage 5 @115 ~Giants | light 16000 @155 ~Shoal | devour angler @90 ~Drift",
            "stage 5 @110 ~Giants | eat lionfish 8 @120 | light 14000 @140 ~Hunted | chain 34 @85 ~Shoal | bloom 6 @165 | eat grouper 4 @130 | last 125 4 ~Current | eat moonfin 22 @95 ~Thin | stage 5 @110 ~Cold | light 16000 @155 ~Giants | bloom 7 @195 ~Hunted | devour shark @120 ~Current",
            "stage 5 @105 ~Shoal | eat mackerel 36 @95 | bloom 6 @165 ~Drift | chain 36 @90 | eat angler 3 @230 ~Murk | light 16000 @155 | last 130 4 ~Giants | eat barracuda 3 @130 ~Current | stage 5 @110 ~Hunted | light 18000 @95 ~Shoal | bloom 8 @215 | devour shark @180 ~Giants" };
        static void Levels(GameCatalog c)
        {
            c.levels = new LevelDef[Dives.Length * LevelDef.PerSea];
            for (int i = 0; i < c.levels.Length; i++)
            {
                var b = c.biomes[i / LevelDef.PerSea]; int n = i % LevelDef.PerSea; var l = c.levels[i] = Asset<LevelDef>($"{Gen}Level_{i + 1:00}.asset"); var w = Dives[i / LevelDef.PerSea].Split('|')[n].Trim().Split(' '); int arg = 1; string Next() => w[arg++];
                l.biome = b; l.index = i; l.seed = 11 + i * 17; l.endless = false; l.targetSpecies = null; l.bonusStage = 0; l.parSeconds = 0; l.tide = Tide.Calm;
                l.objective = w[0] switch { "stage" => ObjectiveKind.ReachStage, "eat" => ObjectiveKind.EatSpecies, "bloom" => ObjectiveKind.BloomCount, "light" => ObjectiveKind.Score, "chain" => ObjectiveKind.Chain, "last" => ObjectiveKind.Survive, "devour" => ObjectiveKind.DevourApex, _ => throw new Exception("dive " + w[0]) };
                if (w[0] is "eat" or "devour") l.targetSpecies = sp[Next()]; l.target = w[0] == "devour" ? 1 : int.Parse(Next()); if (w[0] == "last") l.bonusStage = int.Parse(Next()) - 1;
                foreach (var t in w) { if (t[0] == '@') l.parSeconds = float.Parse(t[1..]); if (t[0] == '~') l.tide = Enum.Parse<Tide>(t[1..]); }
                if (l.objective == ObjectiveKind.ReachStage) { l.target--; if (l.parSeconds >= 85) l.parSeconds = Mathf.Round(l.parSeconds * .16f) * 5; } float g = i < 108 ? 1 + i * .002f : 1.1f + (i - 108) * .001f; /* the night seas start a little easier than dawn ends */ l.growth = new[] { Mathf.RoundToInt(60 * g), Mathf.RoundToInt(130 * g), Mathf.RoundToInt(210 * g), Mathf.RoundToInt(300 * g) }; l.spawns = Pop(b.id, n / 2, l.tide); for (int k = 0; k < l.spawns.Length; k++) if (l.spawns[k].species == l.targetSpecies) l.spawns[k].toStage = Rules.Stages - 1; /* the fish a goal asks for never stops coming, however big the player grows */ EditorUtility.SetDirty(l);
            }
            var e = c.endless = Asset<LevelDef>(Gen + "Level_Endless.asset"); e.biome = c.biomes[0]; e.index = -1; e.seed = 404; e.endless = true; e.objective = ObjectiveKind.Score; e.target = 0; e.growth = new[] { 60, 130, 210, 300 }; e.spawns = Pop("reef", 5).Concat(new[] { E("eel", 2, 4, 1), E("shark", 3, 4, 1) }).ToArray(); EditorUtility.SetDirty(e);
        }

        // ---------- progression
        static HeroDef Hero(string id, string name, string ab, string text, int price, Action<HeroDef> tune) { var h = Asset<HeroDef>(Gen + "Hero_" + id + ".asset"); h.species = sp[id]; h.displayName = name; h.abilityName = ab; h.ability = text; h.price = price; h.speed = h.dashCost = h.dashPower = h.bloomTime = h.lightRadius = 1; h.attract = 0; h.extraHearts = 0; h.shieldEvery = 0; tune(h); EditorUtility.SetDirty(h); return h; }
        static MutationDef M(MutationId id, string n, string d, int stacks = 3, bool epic = false) => new() { id = id, name = n, description = d, maxStacks = stacks, epic = epic };
        static MissionDef Q(string id, string text, string stat, int target, int reward) => new() { id = id, text = text, stat = stat, target = target, reward = reward };
        static void Progression(GameCatalog c)
        {
            c.heroes = new[] {
                Hero("ember", "Ember", "Slow burn", "Bloom lasts a quarter longer.", 0, h => h.bloomTime = 1.25f),
                Hero("lumi", "Lumi", "Bright heart", "Sees further, and light returns sooner.", 400, h => { h.lightRadius = 1.3f; h.dashCost = .88f; }),
                Hero("puffer", "Bristle", "Spare spines", "Shrugs off one bite every 20 seconds.", 750, h => { h.shieldEvery = 20; h.speed = .93f; }),
                Hero("barracuda", "Lance", "First strike", "Dashes further and for less light.", 1200, h => { h.dashPower = 1.35f; h.dashCost = .75f; h.speed = 1.06f; }),
                Hero("angler", "Hollow", "False comfort", "Small fish drift toward you.", 1800, h => { h.attract = 4.5f; h.speed = .95f; h.extraHearts = 1; }) };
            c.skins = new[] {
                new SkinDef { name = "Natural", hue = -1, saturation = 1, value = 1, glow = C("ffb45a"), price = 0 }, new SkinDef { name = "Rose", hue = 335, saturation = 1.05f, value = 1.02f, glow = C("ff9ac0"), price = 150 }, new SkinDef { name = "Royal", hue = 268, saturation = 1.05f, value = 1.05f, glow = C("b79bff"), price = 200 }, new SkinDef { name = "Moss", hue = 105, saturation = .95f, value = .98f, glow = C("c8ff8a"), price = 200 }, new SkinDef { name = "Ghost", hue = -1, saturation = .12f, value = 1.3f, glow = C("e8f7fb"), price = 350 },
                // earned by level; only ever add at the end, the server and old saves know them by number (SKINS in room.js)
                new SkinDef { name = "Coral", hue = 12, saturation = 1.15f, value = 1.05f, glow = C("ff8a6b"), level = 3, spin = 0 }, new SkinDef { name = "Lagoon", hue = 186, saturation = 1.15f, value = 1.05f, glow = C("6ff0ea"), level = 6, spin = 0 }, new SkinDef { name = "Golden", hue = 46, saturation = 1.3f, value = 1.2f, glow = C("ffd75a"), level = 10, spin = 0 }, new SkinDef { name = "Midnight", hue = 228, saturation = 1.2f, value = 0.62f, glow = C("7fb2ff"), level = 15, spin = 0 }, new SkinDef { name = "Ruby", hue = 354, saturation = 1.35f, value = 0.92f, glow = C("ff5a6e"), level = 20, spin = 0 }, new SkinDef { name = "Aurora", hue = 160, saturation = 1.15f, value = 1.1f, glow = C("9affd8"), level = 30, spin = 40 } };
            c.mutations = new[] {
                M(MutationId.QuickFins, "Quick fins", "Swim 12% faster"), M(MutationId.Lantern, "Lantern", "Light reaches 28% further and draws small fish in"), M(MutationId.WideMaw, "Wide maw", "Bite from 25% further away"), M(MutationId.IronJaw, "Iron jaw", "Eat fish closer to your own size", 2), M(MutationId.Surge, "Surge", "Dashing costs 22% less light"), M(MutationId.Stagger, "Stagger", "Dashing into a hunter stuns it", 1, true), M(MutationId.SecondLight, "Second light", "Come back once with one heart", 1, true),
                M(MutationId.ThickScales, "Thick scales", "One more heart", 2), M(MutationId.Hunger, "Hunger", "Bloom fills 30% faster"), M(MutationId.LongBloom, "Long bloom", "Bloom lasts 2.5 seconds longer", 2), M(MutationId.PearlSense, "Pearl sense", "Find 60% more pearls", 2), M(MutationId.Echo, "Echo", "More time between bites in a row", 2), M(MutationId.Renewal, "Renewal", "Every new size heals one heart", 1), M(MutationId.Flash, "Flash", "Getting bitten stuns everything nearby", 1, true) };
            c.missions = new[] {
                Q("m_eat", "Eat 80 fish", "eat", 80, 40), Q("m_sprat", "Eat 40 sprats", "eat_sprat", 40, 35), Q("m_moon", "Eat 20 moonfins", "eat_moonfin", 20, 45), Q("m_mack", "Eat 25 mackerel", "eat_mackerel", 25, 50), Q("m_bloom", "Bloom 4 times", "bloom", 4, 50), Q("m_grow", "Grow 8 sizes", "evolve", 8, 45), Q("m_pred", "Eat 2 hunters", "predators", 2, 70), Q("m_win", "Clear 3 dives", "win", 3, 60), Q("m_flawless", "Clear a dive without a bite", "flawless", 1, 60) };
            c.achievements = new[] {
                Q("a_first", "First meal", "eat", 1, 20), Q("a_500", "Eat 500 fish", "eat", 500, 120), Q("a_3000", "Eat 3,000 fish", "eat", 3000, 400), Q("a_chain", "Eat 15 fish in a row", "chain", 15, 80), Q("a_chain2", "Eat 30 fish in a row", "chain", 30, 200), Q("a_bloom", "Bloom 25 times", "bloom", 25, 150), Q("a_hunter", "Eat 20 hunters", "predators", 20, 200), Q("a_shark", "Eat a great shark", "eat_shark", 1, 300), Q("a_flawless", "Clear 10 dives without a bite", "flawless", 10, 250), Q("a_reef", "Clear 6 dives", "win", 6, 100) };
        }

        // ---------- interface
        static TMP_FontAsset FontAsset(string file, bool arabic = false)
        {
            string p = Gen + file + " SDF.asset"; var f = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(p); if (f) return f;
            f = TMP_FontAsset.CreateFontAsset(Load<Font>(A + "Art/Fonts/" + file + ".ttf"), 80, 9, UnityEngine.TextCore.LowLevel.GlyphRenderMode.SDFAA, 1024, 1024, AtlasPopulationMode.Dynamic, true);
            f.name = file + " SDF"; string set = arabic ? "،؟" : "×–—’“”…•"; if (arabic) for (int ch = 0xFE80; ch <= 0xFEFC; ch++) set += (char)ch; else for (char ch = ' '; ch <= '~'; ch++) set += ch; f.TryAddCharacters(set); AssetDatabase.CreateAsset(f, p); f.material.name = file + " Material"; AssetDatabase.AddObjectToAsset(f.material, f); foreach (var t in f.atlasTextures) { t.name = file + " Atlas"; AssetDatabase.AddObjectToAsset(t, f); } EditorUtility.SetDirty(f); return f;
        }
        static Material Shade(TMP_FontAsset f) { string p = Gen + f.name + " Shade.mat"; var m = AssetDatabase.LoadAssetAtPath<Material>(p); if (!m) { m = new Material(f.material); AssetDatabase.CreateAsset(m, p); } m.EnableKeyword("UNDERLAY_ON"); m.SetColor("_UnderlayColor", C("050a33") * new Color(1, 1, 1, .9f)); m.SetFloat("_UnderlayOffsetY", -.12f); m.SetFloat("_UnderlaySoftness", .6f); m.SetFloat("_UnderlayDilate", .3f); EditorUtility.SetDirty(m); return m; }
        static void Fonts(GameCatalog c) { c.display = FontAsset("Lumivore-Display"); c.text = FontAsset("Lumivore-Text"); c.display.fallbackFontAssetTable = new List<TMP_FontAsset> { FontAsset("Lumivore-Arabic-Display", true) }; c.text.fallbackFontAssetTable = new List<TMP_FontAsset> { FontAsset("Lumivore-Arabic-Text", true) }; EditorUtility.SetDirty(c.display); EditorUtility.SetDirty(c.text); c.displayShade = Shade(c.display); c.textShade = Shade(c.text); var st = Load<TMP_Settings>("Assets/TextMesh Pro/Resources/TMP Settings.asset"); var so = new SerializedObject(st); so.FindProperty("m_defaultFontAsset").objectReferenceValue = c.text; so.ApplyModifiedProperties(); }
        static void Interface(GameCatalog c)
        {
            c.round = Spr("round"); c.disc = Spr("disc"); c.ring = Spr("ring"); c.vignette = Spr("vign"); c.gradient = Spr("grad"); c.star = Spr("ic_star"); c.heart = Spr("ic_heart"); c.pause = Spr("ic_pause"); c.pearl = Spr("ic_pearl"); c.dash = Spr("ic_dash"); c.back = Spr("ic_back"); c.gear = Spr("ic_gear"); c.locked = Spr("ic_lock"); c.crown = Spr("ic_crown");
            c.splash = Load<UnityEngine.Video.VideoClip>(A + "Art/splash.mp4"); c.menuMusic = Load<AudioClip>(A + "Audio/mus_menu.ogg"); c.sfx = Directory.GetFiles(A + "Audio", "*.wav").Select(f => Load<AudioClip>(f.Replace('\\', '/'))).ToArray();
        }

        static void Scene(GameCatalog cat, VolumeProfile vp)
        {
            var s = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single); cat = Load<GameCatalog>(Gen + "Catalog.asset"); vp = Load<VolumeProfile>(Set + "Grade.asset"); /* opening a scene unloads assets */ RenderSettings.skybox = null; RenderSettings.ambientMode = AmbientMode.Flat; RenderSettings.fog = false;
            var cg = new GameObject("Camera") { tag = "MainCamera" }; var cam = cg.AddComponent<Camera>(); cam.fieldOfView = 42; cam.nearClipPlane = .3f; cam.farClipPlane = 140; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = C("050a33"); cg.AddComponent<AudioListener>(); cg.transform.position = new Vector3(0, 0, -15); var cd = cg.AddComponent<UniversalAdditionalCameraData>(); cd.renderPostProcessing = true; cd.antialiasing = AntialiasingMode.None;
            var vg = new GameObject("Grade"); var v = vg.AddComponent<Volume>(); v.isGlobal = true; v.sharedProfile = vp;
            var gg = new GameObject("Game"); var gs = gg.AddComponent<GameSession>(); var app = gg.AddComponent<App>(); var so = new SerializedObject(gs); so.FindProperty("catalog").objectReferenceValue = cat; so.FindProperty("cam").objectReferenceValue = cam; so.FindProperty("volume").objectReferenceValue = v; so.ApplyModifiedPropertiesWithoutUndo();
            if (!so.FindProperty("catalog").objectReferenceValue) throw new Exception("catalog not wired"); string p = A + "Scenes/Main.unity"; EditorSceneManager.SaveScene(s, p); EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(p, true) };
        }

        static void Player()
        {
            PlayerSettings.SplashScreen.backgroundColor = Splash.Dark; PlayerSettings.companyName = "Emberfin"; PlayerSettings.productName = "Emberfin"; PlayerSettings.bundleVersion = "1.4.1"; PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation; PlayerSettings.allowedAutorotateToLandscapeLeft = PlayerSettings.allowedAutorotateToLandscapeRight = true; PlayerSettings.allowedAutorotateToPortrait = PlayerSettings.allowedAutorotateToPortraitUpsideDown = false; PlayerSettings.runInBackground = false; PlayerSettings.colorSpace = ColorSpace.Linear; PlayerSettings.SplashScreen.backgroundColor = C("050a33"); PlayerSettings.SplashScreen.showUnityLogo = false; PlayerSettings.SplashScreen.show = false;
            var icon = Load<Texture2D>(A + "Art/Icon/icon.png");
            foreach (var t in new[] { UnityEditor.Build.NamedBuildTarget.Android, UnityEditor.Build.NamedBuildTarget.iOS }) { PlayerSettings.SetApplicationIdentifier(t, "com.alhasan.emberfin"); PlayerSettings.SetScriptingBackend(t, ScriptingImplementation.IL2CPP); PlayerSettings.SetManagedStrippingLevel(t, ManagedStrippingLevel.Medium); }
            PlayerSettings.SetIcons(UnityEditor.Build.NamedBuildTarget.Unknown, new[] { icon }, IconKind.Any);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64; PlayerSettings.Android.minSdkVersion = (AndroidSdkVersions)26; PlayerSettings.iOS.targetOSVersionString = "15.0"; PlayerSettings.iOS.appleEnableAutomaticSigning = true; PlayerSettings.Android.renderOutsideSafeArea = true; PlayerSettings.Android.forceInternetPermission = true; /* the open sea */
        }
    }
}
