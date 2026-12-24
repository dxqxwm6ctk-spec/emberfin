using TMPro;
using UnityEngine;

namespace Lumivore
{
    /// <summary>Who the player is: level, what it has given and gives next, and the numbers of every way to play.</summary>
    public sealed class ProfileScreen : Screen_
    {
        readonly RectTransform body; readonly Purse purse;
        public ProfileScreen(App a, Transform p) : base(a, p, "Profile") { Scrim(.45f); Ui.Round(Root, Cat.back, Ui.TL, 48, -40, 96, () => app.Home_()); purse = new Purse(Root); Ui.Text(Root, "Your profile", 72, Ui.Glow, Ui.TL, 176, -44, 900, 84, TextAlignmentOptions.Left, true); body = Ui.Box(Root, "Body", Ui.TC, 0, -168, 1824, 872); }
        public override void Refresh()
        {
            Ui.Clear(body); var (level, into, need) = Rules.LevelOf(Save.xp); bool top = level == Rules.MaxLevel; var skin = Cat.skins[Save.skin]; var hero = Cat.heroes[Save.hero];
            var c = Ui.Box(body, "Card", Ui.TL, 0, 0, 520, 872); c.Paint(Ui.Trench.A(.9f), 44); var halo = Ui.Box(c, "Halo", Ui.TC, 0, -36, 280, 280); halo.Paint(PlayerFish.GlowOf(hero.species, skin).A(.22f), 0, Cat.disc); var ring = Ui.Fill(halo, "Ring", -8); ring.Paint(PlayerFish.GlowOf(hero.species, skin), 0, Cat.ring); Ui.Icon(halo, hero.species.portrait, Color.white, Ui.CC, 0, 0, 250); Badge(halo, Ui.BC, 0, -22, 92, level);
            var n = Ui.Text(c, "", 46, Ui.Glow, Ui.TC, 0, -354, 480, 60, TextAlignmentOptions.Center, true); n.enableAutoSizing = true; n.fontSizeMin = 28; n.fontSizeMax = 46; n.textWrappingMode = TextWrappingModes.NoWrap; n.Say(ArenaNames.Mine, true); Ui.Text(c, Profile.Title(level), 32, Ui.Ember, Ui.TC, 0, -418, 480, 44, TextAlignmentOptions.Center);
            new Ui.Meter(c, Ui.TC, 0, -496, 420, 24, Ui.Lume).Set(into / (float)need, true); Ui.Text(c, top ? "Highest level" : Loc.F("{0:N0} of {1:N0} to level {2}", into, need, level + 1), 27, Ui.Foam, Ui.TC, 0, -532, 480, 40, TextAlignmentOptions.Center);
            Ui.Text(c, "Every game gives experience: dives, the deep and the open sea.", 26, Ui.Mist, Ui.TC, 0, -596, 420, 84, TextAlignmentOptions.Center); Ui.Button(c, "Change your look", Ui.Style.Primary, Ui.BC, 0, 40, 420, 108, () => app.Open(app.Fish));
            int row = 0; void Row(string title, params (string v, string n)[] s)
            {
                var r = Ui.Box(body, "Row", Ui.TR, 0, -row++ * 208, 1272, 192); r.Paint(Ui.Trench.A(.86f), 40); Ui.Text(r, title, 30, Ui.Lume, Ui.TL, 36, -18, 600, 40);
                for (int i = 0; i < s.Length; i++) { var b = Ui.Box(r, "Stat", Ui.TL, 18 + i * 206, -62, 206, 120); var v = Ui.Text(b, s[i].v, 46, Ui.Glow, Ui.TC, 0, 0, 200, 60, TextAlignmentOptions.Center, true); v.enableAutoSizing = true; v.fontSizeMin = 26; v.fontSizeMax = 46; Ui.Text(b, s[i].n, 23, Ui.Mist, Ui.TC, 0, -62, 200, 56, TextAlignmentOptions.Top); }
            }
            string N(int v) => v.ToString("N0"); string S(string k) => N(Save.Stat(k)); int mins = Save.Stat("arena_secs") / 60;
            Row("Open sea", (N(Save.arenaCrowns), "Rounds won"), (S("arena_top3"), "Top three"), (N(Save.arenaBest), "Best score"), (S("arena_eaten"), "Rivals eaten"), (S("arena"), "Swims"), (mins < 60 ? Loc.F("{0}m", mins) : Loc.F("{0}h {1}m", mins / 60, mins % 60), "Time in the water"));
            Row("Dives", (S("win"), "Dives cleared"), (N(Save.TotalStars), "Stars"), (S("eat"), "Fish eaten"), (S("predators"), "Hunters eaten"), (S("chain"), "Longest streak"), (S("flawless"), "Without a bite"));
            Row("The Deep", (Save.deepFound.Count.ToString(), "Animals met"), (Loc.F("{0} m", Save.deepBest), "Deepest point"), (Save.deepMoments.Count.ToString(), "Rare moments"), (Save.deepPages.ToString(), "Pages found"), (Save.deepShots.Count.ToString(), "Photos"));
            var u = Ui.Box(body, "Unlocks", Ui.TR, 0, -624, 1272, 248); u.Paint(Ui.Trench.A(.86f), 40); Ui.Text(u, "Yours by level", 30, Ui.Lume, Ui.TL, 36, -18, 600, 40); int k = 0; bool next = false;
            foreach (var (l, name, id) in Profile.Unlocks())
            {
                bool got = level >= l, aim = !got && !next; next |= aim; var b = Ui.Box(u, "Unlock", Ui.TL, 18 + k++ * 137, -66, 137, 170); var d = Ui.Box(b, "Disc", Ui.TC, 0, 0, 88, 88); if (aim) { var g = Ui.Box(d, "Next", Ui.CC, 0, 0, 108, 108); g.Paint(Ui.Glow, 0, Cat.ring); }
                var col = id >= 0 ? Cat.skins[id].glow : id == -1 ? Ui.Foam : id == -2 ? Ui.Lume : Ui.Ember; d.Paint(id >= 0 ? col.A(got ? 1 : .4f) : Ui.Abyss.A(.7f), 0, Cat.disc); if (id < 0) for (int i = 0; i < 4; i++) Ui.Box(d, "Dot", Ui.CC, -24 + i * 16, i % 2 == 0 ? 8 : -8, 10 + i * 4, 10 + i * 4).Paint(col.A((got ? 1 : .4f) * (.4f + i * .2f)), 0, Cat.disc); if (!got) Ui.Icon(d, Cat.locked, Ui.Foam, Ui.BR, 4, -4, 32);
                Ui.Text(b, name, 22, got ? Ui.Foam : Ui.Mist, Ui.TC, 0, -96, 136, 30, TextAlignmentOptions.Center); Ui.Text(b, got ? Loc.T("Yours") : Loc.F("Level {0}", l), 21, got ? Ui.Lume : aim ? Ui.Ember : Ui.Mist, Ui.TC, 0, -126, 136, 30, TextAlignmentOptions.Center);
            }
        }
        public override void Tick() => purse.Tick();
        /// <summary>The level as a small round number, the same everywhere it is shown.</summary>
        public static RectTransform Badge(Transform p, Vector2 corner, float x, float y, float size, int level)
        {
            var b = Ui.Box(p, "Level", corner, x, y, size, size); b.Paint(Ui.Ember, 0, Ui.Cat.disc); var i = Ui.Fill(b, "In", size * .07f); i.Paint(Ui.Abyss, 0, Ui.Cat.disc); Ui.Text(b, level.ToString(), size * .46f, Ui.Glow, Ui.CC, 0, size * .02f, size, size * .7f, TextAlignmentOptions.Center, true); return b;
        }
        /// <summary>One line for an end card: the level, how full it is, and what this game added.</summary>
        public static void Line(Transform p, Vector2 corner, float x, float y, int gain)
        {
            var (level, into, need) = Rules.LevelOf(SaveService.Data.xp); var r = Ui.Box(p, "Experience", corner, x, y, 640, 48); Badge(r, Ui.CL, 0, 0, 48, level); var m = new Ui.Meter(r, Ui.CL, 66, 0, 380, 16, Ui.Lume); float to = into / (float)need, from = Mathf.Max(0, into - gain) / (float)need; m.Set(from, true); Tweens.Run(m.Root, .9f, k => { if (m.Root) m.Set(Mathf.Lerp(from, to, Ui.Out(k)), true); }, .5f);
            Ui.Text(r, Loc.F("+{0} experience", gain), 26, Ui.Lume, Ui.CL, 464, 0, 260, 40);
        }
    }

    /// <summary>The way into the profile, in the corner of Home.</summary>
    public sealed class ProfileChip
    {
        readonly RectTransform box, seat; readonly TextMeshProUGUI name; readonly Ui.Meter meter;
        public ProfileChip(Transform p, App app)
        {
            box = Ui.Box(p, "Profile", Ui.TL, 110, -36, 430, 100); box.Paint(Ui.Trench.A(.80f), 50, null, true); Ui.Tappable(box, () => app.Open(app.Profile)); seat = Ui.Box(box, "Seat", Ui.CL, 8, 0, 84, 84);
            name = Ui.Text(box, "", 30, Ui.Glow, Ui.TL, 108, -16, 296, 40); name.textWrappingMode = TextWrappingModes.NoWrap; name.enableAutoSizing = true; name.fontSizeMin = 20; name.fontSizeMax = 30; meter = new Ui.Meter(box, Ui.BL, 108, 22, 290, 14, Ui.Lume);
        }
        public void Refresh() { var (level, into, need) = Rules.LevelOf(SaveService.Data.xp); Ui.Clear(seat); ProfileScreen.Badge(seat, Ui.CC, 0, 0, 84, level); name.Say(ArenaNames.Mine, true); meter.Set(into / (float)need, true); }
    }

    /// <summary>Says that a level was reached, over whatever screen is open, and leaves by itself.</summary>
    public sealed class LevelToast
    {
        readonly RectTransform box, seat; readonly CanvasGroup g; readonly TextMeshProUGUI head, line; float t = -1;
        public LevelToast(Transform canvas)
        {
            box = Ui.Box(canvas, "LevelUp", Ui.TC, 0, -24, 720, 132); box.Paint(Ui.Shelf, 60); g = box.gameObject.AddComponent<CanvasGroup>(); g.blocksRaycasts = false; g.alpha = 0; seat = Ui.Box(box, "Seat", Ui.CL, 16, 0, 100, 100);
            head = Ui.Text(box, "", 42, Ui.Glow, Ui.TL, 138, -18, 560, 54, TextAlignmentOptions.Left, true); line = Ui.Text(box, "", 28, Ui.Lume, Ui.TL, 138, -74, 560, 40);
        }
        public void Tick(bool ready)
        {
            if (t < 0)
            {
                if (!ready || Profile.News.Count == 0) return; int level = 0, pearls = 0; string got = null; while (Profile.News.Count > 0) { var n = Profile.News.Dequeue(); level = n.level; pearls += n.pearls; got = n.unlocked ?? got; } // several at once are one piece of news
                t = 0; Ui.Clear(seat); ProfileScreen.Badge(seat, Ui.CC, 0, 0, 100, level); head.Say(Loc.F("You reached level {0}", level)); line.Say(got == null ? Loc.F("+{0} pearls", pearls) : Loc.F("+{0} pearls, and now yours: {1}", pearls, Loc.T(got))); AudioDirector.Play("evolve", .8f); Haptics.Tap(40);
            }
            t += Time.unscaledDeltaTime; float k = Mathf.Clamp01(t / .35f) * Mathf.Clamp01((4.4f - t) / .3f); g.alpha = k; box.localScale = Vector3.one * Mathf.Lerp(.9f, 1, Ui.Out(k)); if (t > 4.4f) { t = -1; g.alpha = 0; }
        }
    }
}
