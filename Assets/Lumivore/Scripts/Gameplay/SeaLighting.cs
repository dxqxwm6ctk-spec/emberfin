using System.Collections.Generic;
using UnityEngine;

namespace Lumivore
{
    /// <summary>Owns the global shader state: water colour, sun, the player's light and up to four creature lures.</summary>
    public sealed class SeaLighting
    {
        static readonly int Top = Shader.PropertyToID("_SeaTop"), Mid = Shader.PropertyToID("_SeaMid"), Deep = Shader.PropertyToID("_SeaDeep"), Sun = Shader.PropertyToID("_SunColor"), Rim = Shader.PropertyToID("_SeaRim"), Bounds = Shader.PropertyToID("_SeaBounds"), LPos = Shader.PropertyToID("_LumiPos"), LCol = Shader.PropertyToID("_LumiColor"), LurePos = Shader.PropertyToID("_LurePos"), LureCol = Shader.PropertyToID("_LureColor"), Bloom = Shader.PropertyToID("_Bloom01"), Night = Shader.PropertyToID("_Night"), Splash = Shader.PropertyToID("_Splash"); float splashX, splashAt = -99, splashK;
        readonly Vector4[] lp = new Vector4[4], lc = new Vector4[4]; int lures; BiomeDef biome; float dim = 1; public float Bloom01;
        public SeaLighting(GameCatalog c) => Shader.SetGlobalTexture("_CausticTex", c.caustics);
        public void Apply(BiomeDef b, bool murk = false) { biome = b; dim = murk ? .42f : 1; }
        /// <summary>Sends a ripple along the waterline.</summary>
        public void Ripple(float x, float strength) { splashX = x; splashAt = Time.time; splashK = strength; }
        public void AddLure(Vector3 p, float radius, Color c) { if (lures < 4) { lp[lures] = new Vector4(p.x, p.y, p.z, radius); lc[lures++] = c; } }
        public void Commit(Vector3 player, float radius, Color light, float intensity)
        {
            if (!biome) return; float k = Bloom01, d = Mathf.Lerp(dim, 1, k * .5f); Color warm = new(1f, .72f, .38f);
            Shader.SetGlobalColor(Top, Color.Lerp(biome.top, biome.top * .92f + warm * .05f, k) * d); Shader.SetGlobalColor(Mid, Color.Lerp(biome.mid, biome.mid * .95f + warm * .045f, k) * d); Shader.SetGlobalColor(Deep, Color.Lerp(biome.deep, biome.deep * 1.1f + warm * .03f, k) * d);
            Shader.SetGlobalColor(Sun, Color.Lerp(biome.sun, biome.sun * .95f + warm * .14f, k) * d); Shader.SetGlobalColor(Rim, biome.rim);
            Shader.SetGlobalVector(Bounds, new Vector4(World.Bottom - 3, World.Top, biome.fog * (1 - .3f * k), biome.caustics)); Shader.SetGlobalVector(LPos, new Vector4(player.x, player.y, player.z, radius * (1 + k)));
            var c = light; c.a = intensity * (1 + k * .8f); Shader.SetGlobalVector(LCol, c); Shader.SetGlobalFloat(Bloom, k); Shader.SetGlobalFloat(Night, biome.id.StartsWith("n_") || biome.darkness >= .5f ? 1 : 0); Shader.SetGlobalVector(Splash, new Vector4(splashX, Time.time - splashAt, splashK));
            for (int i = lures; i < 4; i++) { lp[i] = Vector4.zero; lc[i] = Vector4.zero; }
            Shader.SetGlobalVectorArray(LurePos, lp); Shader.SetGlobalVectorArray(LureCol, lc); lures = 0;
        }
    }

    public static class World { public const float Reef = 37; /* the open sea is wider */ public static float HalfWidth = Reef; public const float Bottom = -12.6f, Top = 15f, /* where water meets air */ Line = Top + 1.6f; public static Vector2 Clamp(Vector2 p, float pad) => new(Mathf.Clamp(p.x, -HalfWidth + pad, HalfWidth - pad), Mathf.Clamp(p.y, Bottom + pad * .5f, Top - pad * .5f)); }
}
