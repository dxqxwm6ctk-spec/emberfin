using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Lumivore
{
    /// <summary>Pearl balance shown in the corner of every menu.</summary>
    public sealed class Purse
    {
        readonly TextMeshProUGUI t; int shown = -1;
        public Purse(Transform p, float x = -48) { var r = Ui.Box(p, "Purse", Ui.TR, x, -40, 220, 80); r.Paint(Ui.Trench.A(.80f), 40); Ui.Icon(r, Ui.Cat.pearl, Color.white, Ui.CL, 22, 0, 44); t = Ui.Text(r, "", 34, Ui.Glow, Ui.CR, -28, 0, 130, 60, TextAlignmentOptions.Right, true); }
        public void Tick() { int v = SaveService.Data.pearls; if (shown == v) return; shown = shown < 0 ? v : Mathf.Abs(v - shown) < 6 ? v /* a fifth of less than five rounds to nothing */ : (int)Mathf.Lerp(shown, v, .2f); t.text = shown.ToString("N0"); }
    }

    public sealed class HomeScreen : Screen_
    {
        readonly TextMeshProUGUI next, goal; readonly Purse purse; public readonly AdButton Offer; readonly ProfileChip chip; readonly GameObject dot;
        public HomeScreen(App a, Transform p) : base(a, p, "Home")
        {
            purse = new Purse(Root, -164); Offer = new AdButton(Root, Ui.BR, -56, 64, 480, 144, () => Loc.F("+{0} pearls", Rules.AdPearls), () => "Watch an ad", () => app.Alone(this), Ads.Pay, true); chip = new ProfileChip(Root, app); Ui.Round(Root, Cat.gear, Ui.TR, -48, -40, 96, () => app.Open(app.Settings)); var c = Ui.Box(Root, "Column", Ui.CL, 110, -10, 860, 750);
            Ui.Text(c, "Emberfin", 168, Ui.Glow, Ui.TL, -6, 0, 900, 180, TextAlignmentOptions.Left, true); next = Ui.Text(c, "", 44, Ui.Foam, Ui.TL, 0, -214, 860, 56, TextAlignmentOptions.Left, true); goal = Ui.Text(c, "", 32, Ui.Foam, Ui.TL, 0, -274, 860, 44);
            Ui.Button(c, "Dive", Ui.Style.Primary, Ui.TL, 0, -370, 400, 124, () => app.Dive(app.NextLevel)); Ui.Button(c, "The Deep", Ui.Style.Quiet, Ui.TL, 424, -386, 274, 92, () => app.GateDeep()); Ui.Button(c, "Open sea, online", Ui.Style.Quiet, Ui.TL, 0, -520, 698, 92, () => app.GateArena()); Ui.Button(c, "Map", Ui.Style.Quiet, Ui.TL, 0, -638, 200, 92, () => app.Open(app.Map)); Ui.Button(c, "Fish", Ui.Style.Quiet, Ui.TL, 224, -638, 200, 92, () => app.Open(app.Fish));
            var m = Ui.Button(c, "Missions", Ui.Style.Quiet, Ui.TL, 448, -638, 250, 92, () => app.Open(app.Missions)); var d = Ui.Box(m.transform, "New", Ui.TR, 2, 2, 26, 26); d.Paint(Ui.Ember, 0, Cat.disc); dot = d.gameObject;
#if UNITY_STANDALONE
            if (!Ads.Offered) Ui.Button(Root, "Quit", Ui.Style.Quiet, Ui.BR, -56, 64, 240, 92, Desk.Quit); // where phones have the ad
#endif
        }
        public override void Refresh() { Offer.Reset(); chip.Refresh(); var l = app.NextLevel; next.Say(Loc.F("{0}, dive {1}", Loc.T(l.biome.displayName), l.Number)); goal.Say(l.Describe()); dot.SetActive(Missions.AnyClaimable()); }
        public override void Tick() { purse.Tick(); Offer.Tick(); }
    }

    public sealed class MapScreen : Screen_
    {
        readonly RectTransform tabs, path, detail, charts; readonly Purse purse; readonly TextMeshProUGUI name, tag, stars; int biome, level; const int N = LevelDef.PerSea;
        public MapScreen(App a, Transform p) : base(a, p, "Map")
        {
            Ui.Round(Root, Cat.back, Ui.TL, 48, -40, 96, () => app.Home_()); purse = new Purse(Root); name = Ui.Text(Root, "", 72, Ui.Glow, Ui.TL, 176, -34, 1000, 84, TextAlignmentOptions.Left, true); tag = Ui.Text(Root, "", 30, Ui.Foam, Ui.TL, 180, -118, 1000, 40);
            var s = Ui.Box(Root, "Stars", Ui.TR, -292, -40, 200, 80); s.Paint(Ui.Trench.A(.80f), 40); Ui.Icon(s, Cat.star, Ui.Ember, Ui.CL, 24, 0, 42); stars = Ui.Text(s, "", 34, Ui.Glow, Ui.CR, -28, 0, 120, 60, TextAlignmentOptions.Right, true);
            charts = Ui.Box(Root, "Charts", Ui.TR, -520, -40, 436, 80); charts.Paint(Ui.Trench.A(.80f), 40); path = Ui.Box(Root, "Path", Ui.CL, 70, 30, 1160, 560); detail = Panel(Ui.CR, -48, 54, 520, 680); tabs = Ui.Box(Root, "Tabs", Ui.BC, 0, 40, 1824, 204);
        }
        public override void Refresh() { var l = app.NextLevel; level = l.index; biome = l.Sea; stars.text = Save.TotalStars.ToString(); Draw(true); }
        bool Unlocked(int b) => Save.TotalStars >= Cat.biomes[b].starsToUnlock;
        void Draw(bool scene)
        {
            var b = Cat.biomes[biome]; if (scene) app.Backdrop(Cat.levels[biome * N]); name.Say(b.displayName); tag.Say(b.tagline); Ui.Clear(tabs); Ui.Clear(path); Charts(); const int Per = LevelDef.SeasPerChart; int first = biome / Per * Per;
            for (int t = 0; t <= Per; t++)
            {
                int i = first + t, k = i; bool endless = t == Per, on = !endless && i == biome, open = endless ? Save.StarsAt(5) > 0 : Unlocked(i); var r = Ui.Box(tabs, "Tab", Ui.TL, t % 5 * 368, -(t / 5) * 106, 352, 96); r.Paint(on ? Ui.Shelf.A(.96f) : Ui.Trench.A(.80f), 48, null, true);
                float x = 40; if (!open) { Ui.Icon(r, Cat.locked, Ui.Mist, Ui.CL, 34, 0, 36); x = 86; } Ui.Text(r, endless ? "Endless drift" : Cat.biomes[i].displayName, 28, open ? Ui.Foam : Ui.Mist, Ui.CL, x, 16, 260, 40);
                string sub = endless ? open ? Loc.F("Best {0:N0}", Save.bestEndless) : "Clear dive 6" : open ? Loc.F("{0} of {1} stars", Enumerable.Range(i * N, N).Sum(n => Save.StarsAt(n)), N * 3) : Loc.F("Needs {0} stars", Cat.biomes[i].starsToUnlock); Ui.Text(r, sub, 22, Ui.Mist, Ui.CL, x, -20, 260, 32);
                if (open) Ui.Tappable(r, () => { if (endless) { app.Dive(Cat.endless); return; } biome = k; level = biome * N + FirstOpen(biome); Draw(true); });
            }
            // Two rows that snake: left to right, then back.
            Vector2 P(int i) => new(100 + (i < 6 ? i : 11 - i) * 192, (i < 6 ? 424 : 156) + (i % 2 == 0 ? -34 : 34));
            for (int i = 0; i < N - 1; i++) { Vector2 a = P(i), c = P(i + 1); for (int d = 1; d < 8; d++) { float k = d / 8f; var q = Vector2.Lerp(a, c, k); q.y = Mathf.Lerp(a.y, c.y, Mathf.SmoothStep(0, 1, k)); if ((q - a).magnitude < (a.x == c.x ? 124 : 76) || (q - c).magnitude < 76) continue; var s = Ui.Box(path, "Step", Ui.BL, q.x, q.y, 14, 14); s.pivot = Ui.CC; s.Paint(app.IsOpen(biome * N + i + 1) ? Ui.Glow.A(.9f) : Ui.Mist.A(.4f), 0, Cat.disc); } }
            for (int i = 0; i < N; i++)
            {
                int n = biome * N + i; bool open = app.IsOpen(n), sel = n == level; var q = P(i); var r = Ui.Box(path, "Node", Ui.BL, q.x, q.y, 116, 116); r.pivot = Ui.CC; if (sel) { var h = Ui.Box(r, "Ring", Ui.CC, 0, 0, 150, 150); h.Paint(Ui.Glow, 0, Cat.ring); } var disc = Ui.Fill(r, "Disc"); disc.Paint(sel ? Ui.Ember : open ? Ui.Shelf : Ui.Trench.A(.8f), 0, Cat.disc);
                if (open) Ui.Text(r, (i + 1).ToString(), 50, sel ? Ui.Abyss : Ui.Foam, Ui.CC, 0, 2, 140, 80, TextAlignmentOptions.Center, true); else Ui.Icon(r, Cat.locked, Ui.Mist, Ui.CC, 0, 0, 40); if (open) for (int s = 0; s < 3; s++) Ui.Icon(r, Cat.star, s < Save.StarsAt(n) ? Ui.Ember : Ui.Abyss.A(.6f), Ui.BC, (s - 1) * 36, -40 + (s == 1 ? -7 : 0), 34); if (open) Ui.Tappable(r, () => { level = n; Draw(false); });
            }
            Detail();
        }
        /// <summary>Nine seas fit one chart; this switches between the seas by day and after dark.</summary>
        void Charts()
        {
            Ui.Clear(charts); int now = biome / LevelDef.SeasPerChart;
            for (int c = 0; c < 2; c++) { int k = c; bool on = c == now; var r = Ui.Box(charts, "Chart", Ui.CL, 6 + c * 214, 0, 210, 68); if (on) r.Paint(Ui.Shelf.A(.96f), 34, null, true); else r.Paint(Ui.Trench.A(0), 34, null, true); Ui.Text(r, c == 0 ? "By day" : "After dark", 28, on ? Ui.Foam : Ui.Mist, Ui.CC, 0, 0, 200, 40, TextAlignmentOptions.Center); if (!on) Ui.Tappable(r, () => { biome = k * LevelDef.SeasPerChart; for (int b = biome; b < biome + LevelDef.SeasPerChart && Unlocked(b); b++) if (Save.StarsAt(b * N + N - 1) == 0) { biome = b; break; } level = biome * N + (Unlocked(biome) ? FirstOpen(biome) : 0); Draw(true); }); }
        }
        /// <summary>Shows a given sea, for tests and captures.</summary>
        public void Peek(int sea) { biome = sea; level = sea * N; Draw(true); }
        int FirstOpen(int b) { for (int i = 0; i < N; i++) if (Save.StarsAt(b * N + i) == 0) return i; return 0; }
        void Detail()
        {
            Ui.Clear(detail); var l = Cat.levels[level]; Ui.Text(detail, Loc.F("Dive {0}", l.Number), 28, Ui.Mist, Ui.TL, 44, -30, 400, 40); bool pic = l.targetSpecies && l.targetSpecies.portrait; if (pic) Ui.Icon(detail, l.targetSpecies.portrait, Color.white, Ui.TR, -34, -30, 132); Ui.Text(detail, l.Describe(), 42, Ui.Glow, Ui.TL, 44, -70, pic ? 310 : 432, 104, TextAlignmentOptions.TopLeft, true); var how = Ui.Text(detail, l.How(), 25, Ui.Foam, Ui.TL, 44, -180, 432, 148, TextAlignmentOptions.TopLeft); how.enableAutoSizing = true; how.fontSizeMin = 20; how.fontSizeMax = 25;
            Row(-338, "Clear the dive", Save.StarsAt(level) > 0); Row(-378, "Take no bites", Save.StarsAt(level) > 1); Row(-418, l.objective == ObjectiveKind.Survive ? Loc.F("Grow to size {0}", l.bonusStage + 1) : Loc.F("Finish within {0}", Ui.Time(l.parSeconds)), Save.StarsAt(level) > 2); if (l.tide != Tide.Calm) Ui.Text(detail, $"{Loc.T(l.TideName)}. {Loc.T(l.TideLine)}.", 22, Ui.Ember, Ui.TL, 44, -464, 440, 58);
            var b = Ui.Button(detail, "Dive", Ui.Style.Primary, Ui.BC, 0, 36, 432, 104, () => app.Dive(l)); Ui.SetEnabled(b, app.IsOpen(level));
        }
        void Row(float y, string s, bool on) { Ui.Icon(detail, Cat.star, on ? Ui.Ember : Ui.Mist.A(.35f), Ui.TL, 44, y, 32); Ui.Text(detail, s, 26, Ui.Foam, Ui.TL, 92, y + 2, 400, 36); }
        public override void Tick() => purse.Tick();
    }

    public sealed class FishScreen : Screen_
    {
        static readonly (string n, string d)[] Upgrades = { ("Fins", "Swim 3% faster"), ("Lantern", "Light reaches 5% further"), ("Heart", "Light returns 8% sooner"), ("Nose", "Earn 6% more pearls") };
        readonly RectTransform body; readonly Purse purse; public readonly AdButton Offer; int hero, skin; bool growth; int had;
        public FishScreen(App a, Transform p) : base(a, p, "Fish") { Ui.Round(Root, Cat.back, Ui.TL, 48, -40, 96, () => app.Home_()); purse = new Purse(Root); Offer = new AdButton(Root, Ui.TR, -292, -40, 420, 80, () => Loc.F("Watch an ad, +{0}", Rules.AdPearls), null, () => app.Alone(this), Ads.Pay, true); body = Ui.Box(Root, "Body", Ui.TL, 48, -160, 900, 880); }
        public override void Refresh() { Offer.Reset(); hero = Save.hero; skin = Save.skin; growth = false; Draw(); }
        void Tab(string s, float x, bool on, Action go) { var r = Ui.Box(Root, "Tab", Ui.TL, x, -48, 210, 80); r.SetParent(body, true); r.Paint(on ? Ui.Shelf.A(.96f) : Ui.Trench.A(.7f), 40, null, true); Ui.Text(r, s, 30, on ? Ui.Foam : Ui.Mist, Ui.CC, 0, 0, 210, 60, TextAlignmentOptions.Center); Ui.Tappable(r, go); }
        void Draw()
        {
            Ui.Clear(body); Tab("Fish", 176, !growth, () => { growth = false; Draw(); }); Tab("Growth", 402, growth, () => { growth = true; Draw(); }); if (growth) { DrawGrowth(); return; }
            var h = Cat.heroes[hero]; bool owned = Save.heroes.Contains(hero); Ui.Text(body, h.displayName, 104, Ui.Glow, Ui.TL, 0, 0, 800, 120, TextAlignmentOptions.Left, true); Ui.Text(body, h.abilityName, 34, Ui.Lume, Ui.TL, 4, -124, 800, 44); Ui.Text(body, h.ability, 30, Ui.Foam, Ui.TL, 4, -168, 800, 44);
            for (int i = 0; i < Cat.heroes.Length; i++)
            {
                int k = i; bool own = Save.heroes.Contains(i); var r = Ui.Box(body, "Hero", Ui.TL, i * 176, -246, 164, 164); r.Paint(i == hero ? Ui.Shelf : Ui.Trench.A(.80f), 34, null, true); var pic = Ui.Icon(r, Cat.heroes[i].species.portrait, own ? Color.white : new Color(.05f, .1f, .28f, .85f), Ui.CC, 0, 0, 150); if (i == Save.hero) { var d = Ui.Box(r, "On", Ui.TR, -12, -12, 24, 24); d.Paint(Ui.Ember, 0, Cat.disc); } if (!own) Ui.Icon(r, Cat.locked, Ui.Foam, Ui.BR, -12, 12, 34);
                Ui.Tappable(r, () => { hero = k; Game.ShowHero(Cat.heroes[k], Cat.skins[skin]); Draw(); });
            }
            Ui.Text(body, "Colours", 28, Ui.Mist, Ui.TL, 4, -428, 300, 40);
            for (int i = 0; i < Cat.skins.Length; i++) { int k = i; var s = Cat.skins[i]; bool own = Profile.Owns(i); var r = Ui.Box(body, "Skin", Ui.TL, i % 6 * 112, -476 - i / 6 * 106, 88, 88); if (i == skin) { var g = Ui.Box(r, "Ring", Ui.CC, 0, 0, 108, 108); g.Paint(Ui.Glow, 0, Cat.ring); } r.Paint(PlayerFish.GlowOf(h.species, s), 0, Cat.disc, true); if (!own) { if (s.level > 0) ProfileScreen.Badge(r, Ui.BR, 8, -8, 48, s.level); else Ui.Icon(r, Cat.locked, Ui.Abyss, Ui.CC, 0, 0, 34); } Ui.Tappable(r, () => { skin = k; Game.ShowHero(Cat.heroes[hero], s); Draw(); }); }
            bool skinOwned = Profile.Owns(skin); int wait = skinOwned ? 0 : Cat.skins[skin].level; int cost = !owned ? h.price : !skinOwned ? Cat.skins[skin].price : 0; bool worn = hero == Save.hero && skin == Save.skin; string label = wait > 0 && owned ? Loc.F("{0} comes at level {1}", Loc.T(Cat.skins[skin].name), wait) : cost > 0 ? owned ? Loc.F("{0}, {1:N0}", Loc.T(Cat.skins[skin].name), cost) : Loc.F("Unlock {0}, {1:N0}", Loc.T(h.displayName), cost) : worn ? "Swimming now" : Loc.F("Swim as {0}", Loc.T(h.displayName));
            var b = Ui.Button(body, label, wait > 0 && owned ? Ui.Style.Quiet : Ui.Style.Primary, Ui.TL, 0, -692, 560, 112, () => { if (cost > 0) { Save.pearls -= cost; if (!owned) Save.heroes.Add(hero); else Save.skins.Add(skin); AudioDirector.Play("evolve", .7f); } if (Save.heroes.Contains(hero)) Save.hero = hero; if (Profile.Owns(skin)) Save.skin = skin; SaveService.Write(); Draw(); }, cost > 0 ? Cat.pearl : null); Ui.SetEnabled(b, !worn && Save.pearls >= cost || wait > 0 && owned);
            if (Save.pearls < cost) Ui.Text(body, Loc.F("{0:N0} more pearls needed", cost - Save.pearls), 26, Ui.Foam, Ui.TL, 24, -812, 600, 36);
        }
        void DrawGrowth()
        {
            Ui.Text(body, "Growth", 104, Ui.Glow, Ui.TL, 0, 0, 800, 120, TextAlignmentOptions.Left, true); Ui.Text(body, "Permanent, for every fish.", 30, Ui.Foam, Ui.TL, 4, -124, 800, 44);
            for (int i = 0; i < 4; i++)
            {
                int k = i, n = Save.upgrades[i]; var r = Ui.Box(body, "Row", Ui.TL, 0, -200 - i * 148, 880, 132); r.Paint(Ui.Trench.A(.86f), 34); Ui.Text(r, Upgrades[i].n, 38, Ui.Glow, Ui.TL, 36, -20, 300, 46, TextAlignmentOptions.Left, true); Ui.Text(r, Loc.F("{0} per level", Loc.T(Upgrades[i].d)), 26, Ui.Mist, Ui.TL, 36, -72, 480, 36); for (int j = 0; j < Rules.MaxUpgrade; j++) Ui.Box(r, "Pip", Ui.CL, 470 + j * 34, 22, 24, 24).Paint(j < n ? Ui.Lume : Ui.Abyss.A(.6f), 0, Cat.disc);
                if (n >= Rules.MaxUpgrade) { Ui.Text(r, "Full", 32, Ui.Lume, Ui.CR, -50, 0, 180, 50, TextAlignmentOptions.Right); continue; } int cost = Rules.UpgradeCost(n); var b = Ui.Button(r, cost.ToString("N0"), Ui.Style.Quiet, Ui.CR, -24, 0, 200, 88, () => { Save.pearls -= cost; Save.upgrades[k]++; SaveService.Write(); AudioDirector.Play("evolve", .6f); Draw(); }, Cat.pearl); Ui.SetEnabled(b, Save.pearls >= cost);
            }
        }
        public override void Tick() { purse.Tick(); Offer.Tick(); if (Save.pearls > had) Draw(); had = Save.pearls; /* an ad paid: what was too dear may not be now */ }
    }

    /// <summary>Three missions a day, picked from the pool by date; progress is measured against lifetime stats.</summary>
    public static class Missions
    {
        static SaveData D => SaveService.Data; static GameCatalog C => Ui.Cat; static string Today => DateTime.Now.ToString("yyyy-MM-dd");
        public static void Roll() { int day = (DateTime.Now.Date - new DateTime(2025, 1, 1)).Days; if (D.missionSeed == day && D.missions.Count == 3) return; D.missionSeed = day; D.claimed.RemoveAll(x => x.StartsWith("m_")); D.missions.Clear(); D.missionBase.Clear(); var rng = new System.Random(day * 31); foreach (var m in C.missions.OrderBy(_ => rng.Next()).Take(3)) { D.missions.Add(m.id); D.missionBase.Add(D.Stat(m.stat)); } SaveService.Write(); }
        public static IEnumerable<(MissionDef m, int n)> Daily() { for (int i = 0; i < D.missions.Count; i++) { var m = C.missions.FirstOrDefault(x => x.id == D.missions[i]); if (m != null) yield return (m, Mathf.Min(m.target, D.Stat(m.stat) - D.missionBase[i])); } }
        public static bool Done(MissionDef m, int n) => n >= m.target && !D.claimed.Contains(m.id);
        public static bool DailyReady => D.lastDaily != Today; public static int DailyDay { get { bool chain = D.lastDaily == DateTime.Now.AddDays(-1).ToString("yyyy-MM-dd"); return D.lastDaily == Today ? Mathf.Max(0, D.streak - 1) : chain ? D.streak : 0; } }
        public static int ClaimDaily() { int d = DailyDay, r = Rules.DailyReward(d); D.streak = d + 1; D.lastDaily = Today; D.pearls += r; SaveService.Write(); return r; }
        public static bool AnyClaimable() => DailyReady || Daily().Any(x => Done(x.m, x.n)) || C.achievements.Any(m => Done(m, D.Stat(m.stat)));
    }

    public sealed class MissionScreen : Screen_
    {
        readonly RectTransform left, list; readonly Purse purse;
        public MissionScreen(App a, Transform p) : base(a, p, "Missions")
        {
            Ui.Round(Root, Cat.back, Ui.TL, 48, -40, 96, () => app.Home_()); purse = new Purse(Root); Ui.Text(Root, "Missions", 72, Ui.Glow, Ui.TL, 176, -44, 900, 84, TextAlignmentOptions.Left, true); left = Ui.Box(Root, "Today", Ui.TL, 48, -176, 890, 850);
            var view = Ui.Box(Root, "View", Ui.TR, -48, -176, 890, 850); view.gameObject.AddComponent<RectMask2D>(); view.Paint(new Color(0, 0, 0, 0), 0, null, true); list = Ui.Box(view, "List", Ui.TC, 0, 0, 890, 1400); var sr = view.gameObject.AddComponent<ScrollRect>(); sr.content = list; sr.horizontal = false; sr.viewport = view; sr.scrollSensitivity = 40;
        }
        public override void Refresh()
        {
            Ui.Clear(left); Ui.Clear(list); int day = Missions.DailyDay; bool ready = Missions.DailyReady; var d = Ui.Box(left, "Daily", Ui.TL, 0, 0, 890, 262); d.Paint(Ui.Trench.A(.88f), 44); Ui.Text(d, "Daily tide", 40, Ui.Glow, Ui.TL, 40, -30, 500, 50, TextAlignmentOptions.Left, true); Ui.Text(d, ready ? "Come back each day for more." : "Taken. The next one comes tomorrow.", 26, Ui.Mist, Ui.TL, 40, -82, 560, 36);
            for (int i = 0; i < 7; i++) { var c = Ui.Box(d, "Day", Ui.BL, 40 + i * 80, 34, 70, 86); bool past = i < day % 7 || !ready && i == day % 7, now = ready && i == day % 7; c.Paint(now ? Ui.Shelf : Ui.Abyss.A(.5f), 20); Ui.Icon(c, Cat.pearl, past ? Ui.Mist.A(.35f) : Color.white, Ui.TC, 0, -10, 34); Ui.Text(c, Rules.DailyReward(i).ToString(), 22, past ? Ui.Mist : Ui.Foam, Ui.BC, 0, 8, 70, 30, TextAlignmentOptions.Center); }
            var b = Ui.Button(d, ready ? "Collect" : "Collected", ready ? Ui.Style.Primary : Ui.Style.Quiet, Ui.CR, -32, -40, 230, 96, () => { Missions.ClaimDaily(); AudioDirector.Play("pearl"); Refresh(); }); Ui.SetEnabled(b, ready);
            Ui.Text(left, "Today", 28, Ui.Foam, Ui.TL, 40, -290, 400, 40); int y = 0; foreach (var (m, n) in Missions.Daily()) Row(left, m, n, -340 - 156 * y++); y = 0; Ui.Text(list, "Milestones", 28, Ui.Foam, Ui.TL, 40, 0, 400, 40); foreach (var m in Cat.achievements.OrderBy(m => Save.claimed.Contains(m.id) ? 2 : Save.Stat(m.stat) >= m.target ? 0 : 1)) Row(list, m, Mathf.Min(m.target, Save.Stat(m.stat)), -50 - 156 * y++); list.sizeDelta = new Vector2(890, 60 + 156 * y);
        }
        void Row(Transform p, MissionDef m, int n, float y)
        {
            bool got = Save.claimed.Contains(m.id), done = n >= m.target; var r = Ui.Box(p, m.id, Ui.TL, 0, y, 890, 142); r.Paint(Ui.Trench.A(got ? .6f : .88f), 36); Ui.Text(r, m.text, 32, got ? Ui.Mist : Ui.Foam, Ui.TL, 40, -26, 560, 42); var me = new Ui.Meter(r, Ui.BL, 40, 36, 430, 16, done ? Ui.Lume : Ui.Tide); me.Set(n / (float)m.target, true); Ui.Text(r, Loc.F("{0:N0} of {1:N0}", n, m.target), 24, Ui.Mist, Ui.BL, 490, 26, 200, 34);
            if (got) { Ui.Text(r, "Done", 28, Ui.Lume, Ui.CR, -48, 0, 160, 50, TextAlignmentOptions.Right); return; } var b = Ui.Button(r, m.reward.ToString(), Ui.Style.Quiet, Ui.CR, -28, 0, 180, 88, () => { Save.claimed.Add(m.id); Save.pearls += m.reward; SaveService.Write(); AudioDirector.Play("pearl"); Refresh(); }, Cat.pearl); Ui.SetEnabled(b, done);
        }
        public override void Tick() => purse.Tick();
    }

    /// <summary>The notices that come with the fonts and the ad library. Their words are the licence, so they stay in English.</summary>
    public sealed class LicenceScreen : Screen_
    {
        readonly RectTransform list; bool filled;
        public LicenceScreen(App a, Transform p) : base(a, p, "LicencePage") { Scrim(.8f); var c = Panel(Ui.CC, 0, 0, 1400, 940, .99f); Ui.Text(c, "Licences", 56, Ui.Glow, Ui.TL, 60, -40, 700, 70, TextAlignmentOptions.Left, true); Ui.Button(c, "Done", Ui.Style.Primary, Ui.TR, -50, -34, 240, 80, Hide); list = Scroll.Make(c, Ui.TC, 0, -140, 1280, 760); }
        public override void Refresh()
        {
            list.anchoredPosition = Vector2.zero; if (filled) return; filled = true; float y = 0; bool keep = Ui.KeepSides; Ui.KeepSides = true; // one text per part: a single one this long is too much for a mesh
            foreach (var part in Resources.Load<TextAsset>("licences").text.Replace("\r", "").Split("\n====\n")) { var t = Ui.Text(list, "", 22, Ui.Foam, Ui.TL, 10, -y, 1250, 100, TextAlignmentOptions.TopLeft); t.richText = false; t.Say(part.Trim(), true); float h = t.GetPreferredValues(t.text, 1250, 0).y; t.rectTransform.sizeDelta = new Vector2(1250, h); y += h + 44; }
            Ui.KeepSides = keep; list.sizeDelta = new Vector2(1280, y);
        }
    }

    public sealed class SettingsScreen : Screen_
    {
        readonly RectTransform panel; public Action Back; bool failed; public bool Full { get; private set; }
        public SettingsScreen(App a, Transform p) : base(a, p, "Settings") { Scrim(); panel = Panel(Ui.CC, 0, 0, 920, 840, .98f); }
        public override void Refresh()
        {
            bool choice = Ads.CanChoose; if (!choice) Ads.CheckChoice(() => { if (Open) Refresh(); }); panel.sizeDelta = new Vector2(920, choice ? 946 : 840); Ui.Clear(panel); Ui.Text(panel, "Settings", 64, Ui.Glow, Ui.TL, 60, -48, 600, 76, TextAlignmentOptions.Left, true); Slide(-168, "Music", Save.music, v => Save.music = v); Slide(-268, "Sound", Save.sfx, v => Save.sfx = v); 
#if UNITY_STANDALONE
            Full = Desk.Full; Toggle(-368, "Full screen", Full, v => Desk.Full = v); // a computer has nothing to vibrate
#else
            Toggle(-368, "Vibration", Save.haptics, v => Save.haptics = v);
#endif
            Toggle(-468, "Less camera motion", Save.reducedMotion, v => Save.reducedMotion = v); Languages(-576);
            if (choice) { Ui.Text(panel, "Ad privacy choices", 34, Ui.Foam, Ui.TL, 60, -682, 400, 72, TextAlignmentOptions.Left); Ui.Button(panel, failed ? "Try again" : "Change", Ui.Style.Quiet, Ui.TR, -60, -680, 300, 76, () => Ads.Choose(ok => { failed = !ok; if (Open) Refresh(); })); }
            Ui.Button(panel, "Privacy policy", Ui.Style.Quiet, Ui.BC, -286, 52, 270, 92, () => Application.OpenURL("https://dxqxwm6ctk-spec.github.io/emberfin/privacy.html")); Ui.Button(panel, "Licences", Ui.Style.Quiet, Ui.BC, 0, 52, 270, 92, () => app.Licences.Show()); Ui.Button(panel, "Done", Ui.Style.Primary, Ui.BC, 286, 44, 270, 108, () => { SaveService.Write(); Hide(); Back?.Invoke(); });
        }
        /// <summary>Each language is written in itself, so it can be found from the other one.</summary>
        void Languages(float y)
        {
            Ui.Text(panel, "Language", 34, Ui.Foam, Ui.TL, 60, y, 300, 72, TextAlignmentOptions.Left); var r = Ui.Box(panel, "Languages", Ui.TR, -60, y, 480, 76); r.Paint(Ui.Abyss.A(.7f), 38);
            for (int i = 0; i < 2; i++) { bool ar = i == 1, on = ar == Loc.Arabic; var b = Ui.Box(r, "Choice", Ui.CL, 6 + i * 236, 0, 232, 64); b.Paint(on ? Ui.Tide : new Color(0, 0, 0, 0), 32, null, true); Ui.Text(b, "", 30, on ? Ui.Glow : Ui.Mist, Ui.CC, 0, 0, 220, 50, TextAlignmentOptions.Center).Say(ar ? "العربية" : "English", true); if (!on) Ui.Tappable(b, () => app.Speak(ar ? "ar" : "en")); }
        }
        void Slide(float y, string s, float v, Action<float> set)
        {
            Ui.Text(panel, s, 34, Ui.Foam, Ui.TL, 60, y, 300, 60); var r = Ui.Box(panel, "Slider", Ui.TR, -60, y, 480, 60); r.Paint(new Color(0, 0, 0, 0), 0, null, true); var track = Ui.Box(r, "Track", Ui.CC, 0, 0, 480, 18); track.Paint(Ui.Abyss.A(.7f), 9); var fa = Ui.Fill(track, "Area"); var f = Ui.Fill(fa, "Fill"); f.Paint(Ui.Lume, 9); var ha = Ui.Fill(r, "Handles"); ha.offsetMin = new Vector2(24, 0); ha.offsetMax = new Vector2(-24, 0); var h = Ui.Box(ha, "Handle", Ui.CC, 0, 0, 56, 0); h.Paint(Ui.Glow, 0, Cat.disc, true);
            var sl = r.gameObject.AddComponent<Slider>(); sl.fillRect = f; sl.handleRect = h; sl.targetGraphic = h.GetComponent<Image>(); sl.transition = Selectable.Transition.None; if (Ui.Mirror) sl.direction = Slider.Direction.RightToLeft; sl.value = v; sl.onValueChanged.AddListener(x => set(x));
        }
        void Toggle(float y, string s, bool v, Action<bool> set) { Ui.Text(panel, s, 34, Ui.Foam, Ui.TL, 60, y, 500, 60); var r = Ui.Box(panel, "Toggle", Ui.TR, -60, y, 124, 64); r.Paint(v ? Ui.Tide : Ui.Abyss.A(.7f), 32, null, true); Ui.Box(r, "Knob", v ? Ui.CR : Ui.CL, v ? -6 : 6, 0, 52, 52).Paint(v ? Ui.Glow : Ui.Mist, 0, Cat.disc); Ui.Text(panel, v ? "On" : "Off", 26, Ui.Mist, Ui.TR, -200, y, 90, 60, TextAlignmentOptions.Right); Ui.Tappable(r, () => { set(!v); Refresh(); }); }
    }
}
