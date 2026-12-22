using UnityEngine;

namespace Lumivore
{
    [CreateAssetMenu(menuName = "Lumivore/Hero")]
    public sealed class HeroDef : ScriptableObject
    {
        public SpeciesDef species;
        public string displayName, abilityName;
        [TextArea] public string ability;
        public int price;
        public float speed = 1, dashCost = 1, dashPower = 1, bloomTime = 1, lightRadius = 1, attract;
        public int extraHearts;
        [Tooltip("Seconds between free blocks of one bite; 0 for none.")] public float shieldEvery;
    }
}
