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
        public string TideLine => tide switch { Tide.Current => "It pulls you both ways", Tide.Murk => "You see only as far as your light", Tide.Shoal => "More food, and more hunters", Tide.Hunted => "One extra hunter", Tide.Thin => "You start with one heart less", Tide.Cold => "Your light returns slowly", Tide.Drift => "Do not touch the jellies", Tide.Giants => "They are bigger here", _ => "" };
        /// <summary>The goal in one line. Counting nouns differ between languages, so they come from Loc.</summary>
        public string Describe() => endless ? Loc.T("Swim as far as you can") : objective switch
        {
            ObjectiveKind.ReachStage => Loc.F("Grow to size {0}", target + 1),
            ObjectiveKind.EatSpecies => Loc.F("Eat {0}", Loc.Fish(target, targetSpecies)),
            ObjectiveKind.BloomCount => Loc.F("Fill the Bloom bar {0}", Loc.Times(target)),
            ObjectiveKind.Chain => Loc.F("Eat {0} in a row", Loc.Fish(target)),
            ObjectiveKind.Survive => Loc.F("Stay alive for {0}", Loc.Seconds(target)),
            ObjectiveKind.Score => Loc.F("Score {0}", Loc.Points(target)),
            _ => Loc.F("Eat the great {0}", Loc.The(targetSpecies))
        };
        /// <summary>How to reach the goal, for a player who has never seen this kind of dive.</summary>
        public string How() => endless ? Loc.T("There is no goal here. Eat, grow and beat your best score.") : objective switch
        {
            ObjectiveKind.ReachStage => Loc.T("Eat fish to fill the blue bar at the top. Each time it fills, you grow one size. You start at size 1."),
            ObjectiveKind.EatSpecies => (StageToEat <= 1 ? Loc.F("Only {0} count. You can eat them right away.", Loc.Many(targetSpecies)) : Loc.F("Only {0} count. Grow to size {1} first, then you can eat them.", Loc.Many(targetSpecies), StageToEat)) + (targetSpecies.brain == BrainKind.Puffer ? " " + Loc.T("Bite them before they puff up.") : targetSpecies.brain == BrainKind.Venom ? " " + Loc.T("Bite them from the front, their backs are poisonous.") : ""),
            ObjectiveKind.BloomCount => Loc.T("Every bite fills the orange bar at the top. When it is full you Bloom, and for a few seconds nothing can hurt you."),
            ObjectiveKind.Chain => Loc.T("Eat the next fish within 2 seconds of the last. If you wait too long or get bitten, the count starts again."),
            ObjectiveKind.Survive => Loc.T("Keep away from fish edged in red until the time runs out."),
            ObjectiveKind.Score => Loc.T("Every fish gives points. Eat quickly, one after another, and each is worth up to 5 times more."),
            _ => Loc.F("It is too big for you now. Eat smaller fish until size {0}, then bite it.", StageToEat)
        };
        /// <summary>First size (1-5) at which an average target fits in the player's mouth.</summary>
        public int StageToEat { get { float k = 1; foreach (var e in spawns) if (e.species == targetSpecies && e.sizeScale > 0) k = e.sizeScale; float bulk = (targetSpecies.sizeMin + targetSpecies.sizeMax) * .5f * targetSpecies.bulk * k; for (int s = 0; s < Rules.Stages; s++) if (Rules.CanEat(Rules.SizeFor(s, 0), bulk)) return s + 1; return Rules.Stages; } }
    }
}
