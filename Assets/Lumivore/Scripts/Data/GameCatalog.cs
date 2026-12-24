using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace Lumivore
{
    /// <summary>Single root for all content. Add a species, biome or level as an asset and list it here; no code changes.</summary>
    [CreateAssetMenu(menuName = "Lumivore/Catalog")]
    public sealed class GameCatalog : ScriptableObject
    {
        public SpeciesDef[] species;
        public HeroDef[] heroes;
        public BiomeDef[] biomes;
        public LevelDef[] levels;
        public LevelDef endless;
        public SkinDef[] skins;
        public MutationDef[] mutations;
        public MissionDef[] missions, achievements;
        [Header("Shared rendering")] public Material backdrop, rays, surface, prop, jelly, moteAdd, bubble, air;
        public Texture2D caustics; [Tooltip("Leap curves baked by Art/src/leap.py")] public TextAsset leap;
        [Header("Interface")] public TMP_FontAsset display, text; public Material displayShade, textShade;
        public Sprite round, disc, ring, vignette, gradient, star, heart, pause, pearl, dash, back, gear, locked, crown;
        [Header("Opening")] public UnityEngine.Video.VideoClip splash;
        [Header("The Deep")] public DeepCatalog deep;
        [Header("Audio")] public AudioClip menuMusic;
        public AudioClip[] sfx;

        public SpeciesDef Species(string id) { foreach (var s in species) if (s.id == id) return s; return null; }
        public MutationDef Mutation(MutationId id) { foreach (var m in mutations) if (m.id == id) return m; return null; }
        public int LevelIndex(LevelDef l) => System.Array.IndexOf(levels, l);
        public IEnumerable<LevelDef> LevelsIn(BiomeDef b) { foreach (var l in levels) if (l.biome == b) yield return l; }
    }
}
