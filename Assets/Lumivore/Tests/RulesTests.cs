using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Lumivore.Tests
{
    public sealed class RulesTests
    {
        [Test] public void SizeGrowsEveryStageAndNeverShrinks() { float last = 0; for (int s = 0; s < Rules.Stages; s++) for (float p = 0; p <= 1; p += .25f) { float v = Rules.SizeFor(s, p); Assert.Greater(v, last - 1e-5f); last = v; } }
        [Test] public void EqualFishCannotEatEachOther() { Assert.IsFalse(Rules.CanEat(1, 1)); Assert.IsTrue(Rules.CanEat(1, .9f)); }
        [TestCase(0, 1)] [TestCase(2, 1)] [TestCase(3, 2)] [TestCase(7, 3)] [TestCase(14, 4)] [TestCase(24, 5)] [TestCase(99, 5)] public void ChainMultiplier(int chain, int x) => Assert.AreEqual(x, Rules.ChainMultiplier(chain));
        [Test] public void LevelsNeedMoreEachTimeAndStopAtTheTop()
        {
            Assert.AreEqual((1, 0, 80), Rules.LevelOf(0)); Assert.AreEqual((1, 79, 80), Rules.LevelOf(79)); Assert.AreEqual((2, 0, 120), Rules.LevelOf(80)); int last = 1; for (int xp = 0; xp < 250000; xp += 37) { var (l, into, need) = Rules.LevelOf(xp); Assert.GreaterOrEqual(l, last); Assert.LessOrEqual(into, need); last = l; } Assert.AreEqual(Rules.MaxLevel, last);
            Assert.Greater(Rules.ArenaXp(400, 2, 1), Rules.ArenaXp(400, 2, 4)); Assert.Greater(Rules.ArenaXp(400, 2, 9), Rules.ArenaXp(400, 2, 0)); Assert.LessOrEqual(Rules.ArenaXp(100, 0, 0), 5, "a life thrown away is worth nothing");
        }
        [Test] public void Stars() { Assert.AreEqual(0, Rules.Stars(false, 0, true)); Assert.AreEqual(3, Rules.Stars(true, 0, true)); Assert.AreEqual(1, Rules.Stars(true, 2, false)); }
        [Test] public void DraftIsDistinctRespectsStacksAndHoldsOneEpicAtMost()
        {
            var pool = new List<MutationDef>(); for (int i = 0; i < 14; i++) pool.Add(new MutationDef { id = (MutationId)i, maxStacks = 2, epic = i % 3 == 0 }); var owned = new Dictionary<MutationId, int> { [MutationId.Lantern] = 2 };
            for (int seed = 0; seed < 300; seed++) { var h = Rules.Draft(pool, owned, new System.Random(seed)); Assert.AreEqual(3, h.Count); Assert.AreEqual(3, h.Select(m => m.id).Distinct().Count()); Assert.LessOrEqual(h.Count(m => m.epic), 1); Assert.IsFalse(h.Any(m => m.id == MutationId.Lantern)); }
        }
        [Test] public void DraftSurvivesAnEmptyPool() => Assert.AreEqual(0, Rules.Draft(new List<MutationDef>(), new Dictionary<MutationId, int>(), new System.Random(1)).Count);
        [Test] public void SaveRoundTrips() { var s = new SaveData(); s.SetStars(5, 2); s.SetStars(5, 1); s.AddStat("eat", 3); s.MaxStat("chain", 9); s.MaxStat("chain", 4); var r = JsonUtility.FromJson<SaveData>(JsonUtility.ToJson(s)); Assert.AreEqual(2, r.StarsAt(5)); Assert.AreEqual(2, r.TotalStars); Assert.AreEqual(3, r.Stat("eat")); Assert.AreEqual(9, r.Stat("chain")); Assert.AreEqual(0, r.StarsAt(23)); }
        [Test] public void ALongStageGetsEasierButNeverRunsAway() { Assert.AreEqual(1, Rules.GrowthHelp(0)); Assert.AreEqual(1, Rules.GrowthHelp(20)); Assert.AreEqual(2, Rules.GrowthHelp(50), 1e-4f); Assert.AreEqual(3, Rules.GrowthHelp(500)); }
        [Test] public void ArabicLettersJoin()
        {
            Assert.AreEqual("\uFE91\uFEA4\uFEAE", Loc.Shape("بحر")); Assert.AreEqual("\uFEB3\uFEFC\uFEE1", Loc.Shape("سلام")); Assert.AreEqual("\uFE8D\uFEDF\uFE98\uFEEC\uFEE2 21", Loc.Shape("التهم 12")); Assert.AreEqual("000,21 \uFEE3\uFEE6", Loc.Shape("12,000 من"));
        }
        [TestCase("leap")] [TestCase("flip")] public void LeapsStartAndEndInTheWaterNoseFirst(string name)
        {
            var c = LeapClip.Find(LeapClip.Read(AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/Lumivore/Art/Fish/leap.json").text), name); var a = c.Sample(0); var m = c.Sample(.5f); var z = c.Sample(1);
            Assert.AreEqual(0, a.height, .01f); Assert.AreEqual(1, m.height, .02f); Assert.AreEqual(0, z.height, .01f); Assert.AreEqual(1, z.travel, .01f); Assert.Greater(Mathf.DeltaAngle(0, a.pitch), 45); Assert.Less(Mathf.DeltaAngle(0, z.pitch), -45); Assert.AreEqual(0, Mathf.DeltaAngle(0, z.roll), 1); Assert.AreEqual(0, z.arch, .05f);
        }
        [Test] public void DailyRewardCyclesWeekly() { Assert.AreEqual(Rules.DailyReward(0), Rules.DailyReward(7)); Assert.Greater(Rules.DailyReward(6), Rules.DailyReward(0)); }
    }

    /// <summary>Checks the shipped content itself, so a bad table edit fails before anyone plays it.</summary>
    public sealed class ContentTests
    {
        static GameCatalog Cat => AssetDatabase.LoadAssetAtPath<GameCatalog>("Assets/Lumivore/Data/Catalog.asset");
        static float Bulk(SpeciesDef s, float scale) => s.sizeMin * s.bulk * (scale <= 0 ? 1 : scale);
        [Test] public void EveryLevelHasFoodAtEveryStage() { foreach (var l in Cat.levels.Append(Cat.endless)) for (int s = 0; s < Rules.Stages; s++) { int n = l.spawns.Where(e => s >= e.fromStage && s <= e.toStage && e.species.brain != BrainKind.Jelly && Rules.CanEat(Rules.SizeFor(s, 0), Bulk(e.species, e.sizeScale))).Sum(e => e.count); Assert.GreaterOrEqual(n, 8, $"{l.name} stage {s}"); } }
        [Test] public void EveryTargetSpawnsAndCanBeEatenByTheLastStage() { foreach (var l in Cat.levels.Where(l => l.targetSpecies)) { Assert.IsTrue(l.spawns.Any(e => e.species == l.targetSpecies), l.name); Assert.IsTrue(Rules.CanEat(Rules.SizeFor(4, 1), Bulk(l.targetSpecies, 1), Rules.EdibleRatio * 1.38f), l.name); } }
        [Test] public void EverythingIsWired() { var c = Cat; Assert.AreEqual(216, c.levels.Length); Assert.AreEqual(c.biomes.Length * LevelDef.PerSea, c.levels.Length); Assert.IsTrue(c.levels.All(l => l && l.biome == c.biomes[l.Sea])); foreach (var s in c.species) { Assert.IsNotNull(s.mesh, s.id); Assert.IsNotNull(s.material, s.id); } foreach (var b in c.biomes) { Assert.IsNotNull(b.bed); Assert.IsNotNull(b.music); Assert.IsTrue(b.landmarks.Concat(b.clusters).Concat(b.plants).All(p => p.texture && p.size.x > 0)); } Assert.IsTrue(c.heroes.All(h => h.species.portrait)); }
        [Test] public void BiomesUnlockWithinReach() { for (int i = 1; i < Cat.biomes.Length; i++) Assert.LessOrEqual(Cat.biomes[i].starsToUnlock, i * LevelDef.PerSea * 3 * .65f); }
        [Test] public void TheFishAGoalAsksForNeverStopsComing() { foreach (var l in Cat.levels.Where(l => l.targetSpecies)) Assert.IsTrue(l.spawns.Any(e => e.species == l.targetSpecies && e.toStage == Rules.Stages - 1), l.name); }
        [Test] public void SurviveDivesAskForAReachableStage() { foreach (var l in Cat.levels.Where(l => l.objective == ObjectiveKind.Survive)) { Assert.IsFalse(l.EarnsThird(0, 0), l.name); Assert.That(l.bonusStage, Is.InRange(1, 4), l.name); } }
        [Test] public void NoTwoNeighbouringDivesAreTheSame() { var c = Cat.levels; for (int i = 1; i < c.Length; i++) Assert.IsFalse(c[i].objective == c[i - 1].objective && c[i].targetSpecies == c[i - 1].targetSpecies && c[i].tide == c[i - 1].tide, c[i].name); }
        [Test] public void EveryGoalSaysWhatAndHowInBothLanguages()
        {
            try { foreach (var lang in new[] { "en", "ar" }) { Loc.Apply(lang); Loc.Missing.Clear(); foreach (var l in Cat.levels.Append(Cat.endless)) { foreach (var t in new[] { l.Describe(), l.How() }) { Assert.IsNotEmpty(t, l.name); Assert.IsFalse(t.Contains("{"), t); Assert.AreEqual(lang == "ar", Loc.IsArabic(t), t); Assert.IsFalse(lang == "ar" && t.Any(c => c is >= 'a' and <= 'z'), t); } } Assert.IsEmpty(Loc.Missing); } }
            finally { Loc.Apply("en"); }
        }
        [Test] public void AllContentHasArabic()
        {
            var c = Cat; var all = c.species.Select(x => x.displayName).Concat(c.biomes.SelectMany(b => new[] { b.displayName, b.tagline })).Concat(c.heroes.SelectMany(h => new[] { h.displayName, h.abilityName, h.ability })).Concat(c.skins.Select(k => k.name)).Concat(c.mutations.SelectMany(m => new[] { m.name, m.description })).Concat(c.missions.Concat(c.achievements).Select(m => m.text)).Concat(c.levels.SelectMany(l => new[] { l.TideName, l.TideLine }));
            try { Loc.Apply("ar"); Loc.Missing.Clear(); foreach (var t in all) Loc.T(t); Assert.IsEmpty(Loc.Missing); } finally { Loc.Apply("en"); }
        }
        [Test] public void OpenSeaFishStayInTheWaterAndComeBackFromALeap()
        {
            var f = new Swimmer { Pos = new UnityEngine.Vector2(0, World.Top - 1), Stick = new UnityEngine.Vector2(.4f, 1) }; bool leapt = false; for (int i = 0; i < 600; i++) { ArenaRules.Move(f, 1 / 60f); leapt |= f.Leap != 0; Assert.LessOrEqual(UnityEngine.Mathf.Abs(f.Pos.x), World.HalfWidth); Assert.LessOrEqual(f.Pos.y, World.Top); } Assert.IsTrue(leapt); Assert.AreEqual(100, ArenaRules.ScoreOf(ArenaRules.SizeOf(10)));
            var d = new Swimmer { WantDash = true, Stick = UnityEngine.Vector2.right }; Assert.AreEqual(1, ArenaRules.Move(d, .016f)); Assert.Less(d.Light, .7f); d.DashT = 0; d.Light = .2f; d.WantDash = true; Assert.AreEqual(0, ArenaRules.Move(d, .016f));
        }
        [Test] public void OpenSeaRulesMatchTheServer()
        {
            var js = System.IO.File.ReadAllText("server/src/rules.js"); float N(string k) { var m = System.Text.RegularExpressions.Regex.Match(js, @"\b" + k + @"\s*[=:]\s*(-?[\d.]+)"); Assert.IsTrue(m.Success, k); return float.Parse(m.Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture); }
            Assert.AreEqual(ArenaRules.Proto, N("PROTO")); Assert.AreEqual(ArenaRules.StartMass, N("START_MASS")); Assert.AreEqual(ArenaRules.Edible, N("EDIBLE")); Assert.AreEqual(ArenaRules.DashCost, N("DASH_COST")); Assert.AreEqual(ArenaRules.DashTime, N("DASH_TIME")); Assert.AreEqual(ArenaRules.DashSpeed, N("DASH_SPEED")); Assert.AreEqual(ArenaRules.LightRegen, N("LIGHT_REGEN")); Assert.AreEqual(ArenaRules.Roll, N("LEAP_ROLL")); Assert.AreEqual(ArenaRules.Flip, N("LEAP_FLIP")); Assert.AreEqual(ArenaRules.LeapRest, N("LEAP_REST")); Assert.AreEqual(World.Top, N("top")); Assert.AreEqual(World.Bottom, N("bottom"));
            var room = System.IO.File.ReadAllText("server/src/room.js"); StringAssert.Contains($"HEROES = {Cat.heroes.Length}, SKINS = {Cat.skins.Length}", room);
        }
        [Test] public void AdsStopAfterADaysWorthAndComeBackTomorrow() { Assert.AreEqual(Rules.AdsPerDay, Rules.AdsLeft(10, 0, 0)); Assert.AreEqual(Rules.AdsPerDay - 2, Rules.AdsLeft(10, 10, 2)); Assert.AreEqual(0, Rules.AdsLeft(10, 10, 99)); Assert.AreEqual(Rules.AdsPerDay, Rules.AdsLeft(11, 10, 99)); }
        [Test] public void MutationsCoverEveryId() => Assert.AreEqual(System.Enum.GetValues(typeof(MutationId)).Length, Cat.mutations.Select(m => m.id).Distinct().Count());
    }
}
