using UnityEngine;

namespace Lumivore
{
    [CreateAssetMenu(menuName = "Lumivore/Species")]
    public sealed class SpeciesDef : ScriptableObject
    {
        public string id, displayName;
        [TextArea] public string lore;
        public Sprite portrait;
        public Mesh mesh;
        public Material material;
        public BrainKind brain;
        public float sizeMin = 1, sizeMax = 1.2f;
        [Tooltip("Converts length into bulk, so a thin eel compares fairly with a round grouper.")] public float bulk = 1;
        public float speed = 3, burst = 7, sense = 6;
        public int points = 10;
        public float waveFrequency = 4.2f;
        [Tooltip("Dominant hue in degrees; skins rotate from here so a colour looks the same on every fish.")] public float baseHue;
        public Color glow = Color.white;
        public float glowStrength = 1;
        [Tooltip("Radius of light this creature casts on the world; 0 for none.")] public float lightRadius;
        public bool IsPredator => brain is BrainKind.Hunter or BrainKind.Lancer or BrainKind.Ambush;
    }
}
