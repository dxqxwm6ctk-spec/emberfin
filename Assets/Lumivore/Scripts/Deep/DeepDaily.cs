using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Lumivore
{
    /// <summary>One task a day for The Deep, the same all day, chosen from what this player can already reach. Every task is finished inside a single dive.</summary>
    public static class DeepDaily
    {
        public enum Kind { Photo, Depth, Sparks, Escape, Whale, Places, Finds }
        public const int Reward = 120; public static Kind Is { get; private set; } public static string Who { get; private set; } public static int Goal { get; private set; } public static float Now { get; private set; } public static bool Done => SaveService.Data.deepDayDone;
        /** Playtests choose the day. */ public static int Force; static int Day => Force > 0 ? Force : PlaytestBot.Active && int.TryParse(PlaytestBot.Arg("day"), out int d) ? d : (DateTime.Now.Date - new DateTime(2025, 1, 1)).Days; static readonly HashSet<string> seen = new();
        /// <summary>Called whenever the gate opens and before a dive, so midnight never catches anyone out.</summary>
        public static void Roll(DeepCatalog c)
        {
            var s = SaveService.Data; int day = Day; if (s.deepDay != day) { s.deepDay = day; s.deepDayDone = false; SaveService.Write(); } var rng = new System.Random(day * 7919); bool trench = s.deepBest > 1000; int unknown = c.species.Count(x => !s.deepFound.Contains(x.id) && (trench || x.zone == 0));
            var able = new List<Kind> { Kind.Photo, Kind.Photo, Kind.Depth, Kind.Sparks, Kind.Escape, Kind.Whale, Kind.Places }; if (unknown > 5) able.Add(Kind.Finds); Is = able[rng.Next(able.Count)]; Who = null;
            switch (Is) { case Kind.Photo: var pool = c.species.Where(x => (trench || x.zone == 0) && x.way is not (DeepWay.Hunt or DeepWay.Pass)).ToArray(); Who = pool[rng.Next(pool.Length)].id; Goal = 1; break; case Kind.Depth: Goal = trench ? new[] { 1500, 2000, 2500, 3000 }[rng.Next(4)] : new[] { 600, 700, 800, 900 }[rng.Next(4)]; break; case Kind.Sparks: Goal = 8 + rng.Next(3) * 2; break; case Kind.Whale: Goal = 20; break; case Kind.Places: Goal = 3; break; case Kind.Finds: Goal = 3; break; default: Goal = 1; break; } Begin();
        }
        /// <summary>A new dive starts the count again.</summary>
        public static void Begin() { Now = 0; seen.Clear(); }
        public static string Text(DeepCatalog c) => Is switch { Kind.Photo => Loc.F("Photograph this animal: {0}", Loc.T(c.Get(Who).name)), Kind.Depth => Loc.F("Reach {0} metres without being bitten", Goal), Kind.Sparks => Loc.F("Eat {0} clusters of green sparks in one dive", Goal), Kind.Escape => Loc.T("Lose a hunter without being bitten"), Kind.Whale => Loc.F("Swim beside a great whale for {0} seconds", Goal), Kind.Places => Loc.F("Visit {0} named places in one dive", Goal), _ => Loc.F("Bring back {0} finds in one dive", Goal) };
        static bool Reach(float n) { if (Done) return false; Now = Mathf.Max(Now, n); if (Now < Goal) return false; var s = SaveService.Data; s.deepDayDone = true; s.pearls += Reward; SaveService.Write(); return true; }
        // each returns true at the moment the task is finished
        public static bool Shot(IEnumerable<string> ids) => Is == Kind.Photo && ids.Contains(Who) && Reach(1); public static bool Deep(int metres, bool bitten) => Is == Kind.Depth && !bitten && Reach(metres); public static bool Ate(int n) => Is == Kind.Sparks && Reach(Now + n); public static bool Lost() => Is == Kind.Escape && Reach(1); public static bool Beside(float dt) => Is == Kind.Whale && Reach(Now + dt); public static bool Kept(int n) => Is == Kind.Finds && Reach(n);
        public static bool Came(string place) => Is == Kind.Places && seen.Add(place) && Reach(seen.Count);
    }
}
