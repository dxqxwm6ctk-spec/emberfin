using System.Collections.Generic;

namespace Lumivore
{
    /// <summary>The player's level. It lives in the save like everything else, so there is no account behind it; the server only passes the number on for others to see. It never makes a fish stronger.</summary>
    public static class Profile
    {
        static SaveData D => SaveService.Data;
        public static int Level => Rules.LevelOf(D.xp).level;
        /// <summary>What the last game was worth, for its end card.</summary>
        public static int LastGain { get; private set; }
        /// <summary>Levels reached and not yet announced.</summary>
        public static readonly Queue<(int level, int pearls, string unlocked)> News = new();

        static readonly (int level, string name)[] Titles = { (1, "Little fry"), (5, "Reef swimmer"), (10, "Hunter"), (15, "Deep diver"), (20, "Captain"), (30, "Sea lord"), (50, "Legend") };
        public static string Title(int level) { string t = ""; foreach (var (l, n) in Titles) if (level >= l) t = n; return t; }
        public static readonly (int level, string name)[] Trails = { (5, "Bubble trail"), (12, "Light trail"), (25, "Gold trail") };
        public static int TrailOf(int level) => level >= Trails[2].level ? 3 : level >= Trails[1].level ? 2 : level >= Trails[0].level ? 1 : 0;

        public static bool Owns(int skin) => Ui.Cat.skins[skin].level > 0 ? Level >= Ui.Cat.skins[skin].level : D.skins.Contains(skin);
        /// <summary>Everything a level gives, in order: a colour (its number) or a trail (-1, -2, -3).</summary>
        public static List<(int level, string name, int skin)> Unlocks()
        {
            var l = new List<(int level, string name, int skin)>(); for (int i = 0; i < Ui.Cat.skins.Length; i++) if (Ui.Cat.skins[i].level > 0) l.Add((Ui.Cat.skins[i].level, Ui.Cat.skins[i].name, i)); for (int i = 0; i < Trails.Length; i++) l.Add((Trails[i].level, Trails[i].name, -1 - i)); l.Sort((a, b) => a.level.CompareTo(b.level)); return l;
        }

        /// <summary>Players from before levels start where their past games put them, without a shower of rewards.</summary>
        public static void Start() { var d = D; if (d.ranked) return; d.ranked = true; d.xp = d.Stat("win") * 45 + d.Stat("arena") * 40 + d.arenaCrowns * 100 + d.deepFound.Count * 20; d.levelPaid = Level; SaveService.Write(); }
        /// <summary>Adds experience and pays for every new level. The caller writes the save.</summary>
        public static void Gain(int xp)
        {
            LastGain = xp; if (xp <= 0) return; var d = D; d.xp += xp; int now = Level;
            while (d.levelPaid < now) { int l = ++d.levelPaid, p = Rules.LevelPearls(l); d.pearls += p; string got = null; foreach (var u in Unlocks()) if (u.level == l) got = u.name; News.Enqueue((l, p, got)); }
        }
    }
}
