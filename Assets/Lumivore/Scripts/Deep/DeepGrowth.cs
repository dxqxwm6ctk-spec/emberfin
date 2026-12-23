namespace Lumivore
{
    /// <summary>What pearls can teach a fish about the dark. Levels are kept in SaveData.deepUp, in this order.</summary>
    public static class DeepGrowth
    {
        public static readonly (string name, string line, int[] cost)[] All = {
            ("Lantern", "Your light reaches further", new[] { 150, 300, 600, 1000 }), ("Heart", "One more heart in every dive", new[] { 400, 1200 }),
            ("Quiet fins", "Swim with less noise, dash for less light", new[] { 150, 300, 600, 1000 }), ("Pulse", "Pulses carry further and return sooner", new[] { 150, 300, 600, 1000 }) };
        public static int Level(int i) { var u = SaveService.Data.deepUp; return u != null && i < u.Length ? u[i] : 0; }
        public static float Light => 1 + .11f * Level(0); public static int Hearts => 3 + Level(1); public static float Noise => 1 - .15f * Level(2); public static float DashCost => 1 - .12f * Level(2); public static float PulseReach => 1 + .14f * Level(3); public static float PulseWait => 2.2f - .28f * Level(3);
        public static bool Full(int i) => Level(i) >= All[i].cost.Length; public static int Cost(int i) => All[i].cost[Level(i)]; public static bool Can(int i) => !Full(i) && SaveService.Data.pearls >= Cost(i); public static bool Any { get { for (int i = 0; i < All.Length; i++) if (Can(i)) return true; return false; } }
        public static bool Buy(int i) { if (!Can(i)) return false; var s = SaveService.Data; s.pearls -= Cost(i); if (s.deepUp == null || s.deepUp.Length < All.Length) System.Array.Resize(ref s.deepUp, All.Length); s.deepUp[i]++; SaveService.Write(); return true; }
    }
}
