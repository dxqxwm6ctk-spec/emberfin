using UnityEngine;

namespace Lumivore
{
    [CreateAssetMenu(menuName = "Lumivore/Biome")]
    public sealed class BiomeDef : ScriptableObject
    {
        public string id, displayName, tagline;
        [ColorUsage(false, true)] public Color top, mid, deep, sun, rim;
        public float fog = .035f, caustics = 1, rays = .5f;
        [Range(0, 1), Tooltip("How much the player relies on their own light.")] public float darkness;
        public Color moteColor = Color.white;
        public Texture2D bed; [Tooltip("The seabed texture lights itself.")] public bool glowingBed;
        public PropRef[] landmarks, clusters, plants, foreground;
        public AudioClip music;
        public int starsToUnlock;
    }
}
