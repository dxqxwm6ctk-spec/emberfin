using System;
using System.Collections.Generic;

namespace Lumivore
{
    /// <summary>Pure game rules. No Unity objects, so every number here is unit tested.</summary>
    public static class Rules
    {
        public const int Stages = 5;
        public const float EdibleRatio = .95f, ChainWindow = 2.3f, BloomSeconds = 6.5f;
        static readonly float[] StageSizes = { .95f, 1.3f, 1.75f, 2.35f, 3.1f };

        public static float SizeFor(int stage, float progress01)
        {
            stage = Math.Clamp(stage, 0, Stages - 1);
            float a = StageSizes[stage], b = stage < Stages - 1 ? StageSizes[stage + 1] : a * 1.14f;
            // Creep a third of the way during a stage, then leap on evolving.
            return a + (b - a) * .34f * Math.Clamp(progress01, 0, 1);
        }
        public static bool CanEat(float eaterBulk, float preyBulk, float ratio = EdibleRatio) => preyBulk < eaterBulk * ratio;
        public static int ChainMultiplier(int chain) => chain >= 24 ? 5 : chain >= 14 ? 4 : chain >= 7 ? 3 : chain >= 3 ? 2 : 1;
        public static float BloomGain(int points, int chain, float hunger) => (.018f + points * .0011f) * (1 + Math.Min(chain, 24) * .05f) * hunger;

        /// <summary>Growth is worth more the longer a stage drags on, so no stage can go on forever: normal for 20 seconds, then up to three times.</summary>
        public static float GrowthHelp(float secondsInStage) => 1 + Math.Clamp((secondsInStage - 20) / 30f, 0, 2);

        public static int Stars(bool won, int heartsLost, bool third) => !won ? 0 : 1 + (heartsLost == 0 ? 1 : 0) + (third ? 1 : 0);
        public static int Pearls(int score, int stars, int collected, float scale) => (int)Math.Round((score / 90f + stars * 15 + collected) * scale);

        /// <summary>Picks distinct mutations the player can still stack. Epics are rarer and never fill the whole hand.</summary>
        public static List<MutationDef> Draft(IReadOnlyList<MutationDef> pool, IReadOnlyDictionary<MutationId, int> owned, Random rng, int count = 3)
        {
            var open = new List<MutationDef>(); foreach (var m in pool) { owned.TryGetValue(m.id, out int n); if (n < m.maxStacks) open.Add(m); }
            var hand = new List<MutationDef>(); bool epicUsed = false;
            while (hand.Count < count && open.Count > 0)
            {
                float total = 0; foreach (var m in open) total += Weight(m, epicUsed);
                if (total <= 0) break;
                double roll = rng.NextDouble() * total; int pick = open.Count - 1;
                for (int i = 0; i < open.Count; i++) { roll -= Weight(open[i], epicUsed); if (roll < 0) { pick = i; break; } }
                epicUsed |= open[pick].epic; hand.Add(open[pick]); open.RemoveAt(pick);
            }
            return hand;
        }
        static float Weight(MutationDef m, bool epicUsed) => m.epic ? (epicUsed ? 0 : .35f) : 1;

        public static int DailyReward(int streakDay) => new[] { 20, 30, 40, 55, 70, 90, 150 }[Math.Max(0, streakDay) % 7];
        public static int UpgradeCost(int level) => 60 + level * level * 45 + level * 50;
        public const int MaxUpgrade = 5;

        // ---- the player's level: every way to play feeds the same one
        /// <summary>Pearls for watching one ad, and how many of them count in a day: a little help, never the best way to earn.</summary>
        public const int AdPearls = 30, AdsPerDay = 5;
        public static int AdsLeft(int today, int lastDay, int seen) => today != lastDay ? AdsPerDay : Math.Max(0, AdsPerDay - seen);
        public const int MaxLevel = 99;
        /// <summary>Experience between a level and the next.</summary>
        public static int LevelNeed(int level) => 80 + 40 * (level - 1);
        /// <summary>The level, how far into it, and how much it takes.</summary>
        public static (int level, int into, int need) LevelOf(int xp) { int l = 1; while (l < MaxLevel && xp >= LevelNeed(l)) xp -= LevelNeed(l++); return (l, l == MaxLevel ? LevelNeed(l) : xp, LevelNeed(l)); }
        public static int LevelPearls(int level) => Math.Min(150, 30 + level * 5);
        public static int ArenaXp(int best, int eaten, int place) => Math.Min(150, best / 20 + eaten * 10) + (place switch { 0 => 0, 1 => 100, 2 => 60, 3 => 40, _ => 20 });
        public static int DiveXp(bool won, int stars, bool endless, int score) => endless ? Math.Min(80, score / 100) : won ? 30 + 15 * stars : 8;
        public static int DeepXp(int kept, float metres) => Math.Min(150, kept * 20 + (int)(metres / 25));
    }
}
