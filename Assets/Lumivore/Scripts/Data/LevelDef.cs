using UnityEngine;

namespace Lumivore
{
    [CreateAssetMenu(menuName = "Lumivore/Level")]
    public sealed class LevelDef : ScriptableObject
    {
        public BiomeDef biome;
        public int index, seed;
        public ObjectiveKind objective;
        public SpeciesDef targetSpecies;
        public int target;
        [Tooltip("Growth points needed to leave each stage.")] public int[] growth = { 60, 130, 240, 400 };
        public float parSeconds = 150;
        public bool endless;
        public SpawnEntry[] spawns;

        public string Describe() => objective switch
        {
            ObjectiveKind.ReachStage => $"Grow to stage {target + 1}",
            ObjectiveKind.EatSpecies => $"Eat {target} {targetSpecies.displayName.ToLowerInvariant()}",
            ObjectiveKind.BloomCount => target == 1 ? "Bloom once" : $"Bloom {target} times",
            ObjectiveKind.Score => endless ? "Drift as long as your light lasts" : $"Gather {target:N0} light",
            _ => $"Devour the {(targetSpecies.displayName.StartsWith("Great") ? "" : "great ")}{targetSpecies.displayName.ToLowerInvariant()}"
        };
    }
}
