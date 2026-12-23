using System;
using System.Collections.Generic;
using UnityEngine;

namespace Lumivore
{
    /// <summary>What is food, for whom, and what it is worth. Only what you already know can be eaten, and only once you are big enough; great whales and hunters never are. Growth becomes yours for good in safe water.</summary>
    public static class DeepMeals
    {
        /// <summary>Species: the size a fish must have reached (0 to 5), and how much a meal adds.</summary>
        static readonly Dictionary<string, (int need, int worth)> Table = new()
        {
            ["lanternfish"] = (0, 1), ["hatchetfish"] = (0, 1), ["isopod"] = (1, 2), ["atolla"] = (1, 2), ["sea_cucumber"] = (1, 3), ["grenadier"] = (1, 3), ["yeti_crab"] = (1, 3), ["dumbo_octopus"] = (2, 4), ["vampire_squid"] = (2, 4), ["glass_squid"] = (2, 4), ["tripod_fish"] = (2, 4),
            ["viperfish"] = (3, 6), ["fangtooth"] = (3, 6), ["anglerfish"] = (4, 9), ["gulper"] = (4, 11)
        };
        public static readonly int[] Steps = { 0, 10, 28, 55, 95, 150 }; public const int Top = 5, Descend = 2;
        public static int Level(float grown) { int l = 0; while (l < Top && grown >= Steps[l + 1]) l++; return l; }
        /// <summary>How far along to the next size, 0 to 1.</summary>
        public static float Toward(float grown) { int l = Level(grown); return l >= Top ? 1 : Mathf.InverseLerp(Steps[l], Steps[l + 1], grown); }
        public static float Scale(int level) => 1 + .17f * level;
        public static bool Food(DeepSpecies d) => Table.ContainsKey(d.id); public static int Need(DeepSpecies d) => Table.TryGetValue(d.id, out var t) ? t.need : 99; public static int Worth(DeepSpecies d) => Table.TryGetValue(d.id, out var t) ? t.worth : 0;
    }
}
