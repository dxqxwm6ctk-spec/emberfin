using UnityEngine;

namespace Lumivore
{
    [CreateAssetMenu(menuName = "Lumivore/Level")]
    public sealed class LevelDef : ScriptableObject
    {
        public const int PerSea = 12, SeasPerChart = 9;
        public BiomeDef biome; public Tide tide;
        public int index, seed;
        public ObjectiveKind objective;
        public SpeciesDef targetSpecies;
        public int target;
        [Tooltip("Growth points needed to leave each stage.")] public int[] growth = { 60, 130, 240, 400 };
        public float parSeconds = 150;
        [Tooltip("Survive dives have no clock to beat, so their third star asks for this stage instead.")] public int bonusStage;
        public bool endless;
        public SpawnEntry[] spawns;

        public int Sea => index < 0 ? 0 : index / PerSea; public int Number => index % PerSea + 1;
        public bool EarnsThird(float seconds, int stage) => objective == ObjectiveKind.Survive ? stage >= bonusStage : seconds <= parSeconds;
        public string TideName => tide switch { Tide.Current => "Strong current", Tide.Murk => "Dark water", Tide.Shoal => "Great shoal", Tide.Hunted => "Hunting ground", Tide.Thin => "Thin light", Tide.Cold => "Cold water", Tide.Drift => "Jelly drift", Tide.Giants => "Old hunters", _ => "" };
        public string TideLine => tide switch { Tide.Current => "The current pulls you both ways", Tide.Murk => "Your own light is most of what you see", Tide.Shoal => "More to eat, and more eating it", Tide.Hunted => "An extra hunter is already here", Tide.Thin => "You start one heart short", Tide.Cold => "Your light returns slowly", Tide.Drift => "Moon jellies everywhere. Do not touch", Tide.Giants => "They grew bigger here. Wait your turn", _ => "" };
        public string Describe() => objective switch
        {
            ObjectiveKind.ReachStage => $"Grow to stage {target + 1}",
            ObjectiveKind.EatSpecies => $"Eat {target} {targetSpecies.displayName.ToLowerInvariant()}",
            ObjectiveKind.BloomCount => target == 1 ? "Bloom once" : $"Bloom {target} times",
            ObjectiveKind.Chain => $"Chain {target} bites",
            ObjectiveKind.Survive => $"Last {target} seconds",
            ObjectiveKind.Score => endless ? "Drift as long as your light lasts" : $"Gather {target:N0} light",
            _ => $"Devour the {(targetSpecies.displayName.StartsWith("Great") ? "" : "great ")}{targetSpecies.displayName.ToLowerInvariant()}"
        };
    }
}
