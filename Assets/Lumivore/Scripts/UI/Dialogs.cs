using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace Lumivore
{
    public sealed class DraftScreen : Screen_
    {
        readonly RectTransform row; public DraftScreen(App a, Transform p) : base(a, p, "Draft") { Scrim(.72f); Ui.Text(Root, "Choose a new power", 84, Ui.Glow, Ui.CC, 0, 372, 1300, 100, TextAlignmentOptions.Center, true); row = Ui.Box(Root, "Cards", Ui.CC, 0, -40, 1500, 620); }
        public void Deal(List<MutationDef> hand)
        {
            Ui.Clear(row); bool taken = false;
            for (int i = 0; i < hand.Count; i++)
            {
                var m = hand[i]; int has = Game.Player.Has(m.id); float x = (i - (hand.Count - 1) * .5f) * 470; var c = Ui.Box(row, m.name, Ui.CC, x, 0, 430, 560); c.Paint(Ui.Trench.A(.96f), 44, null, true); var tone = m.epic ? Ui.Violet : Ui.Lume; var head = Ui.Box(c, "Head", Ui.TC, 0, -50, 172, 172); head.Paint(tone.A(.10f), 0, Cat.disc); Ui.Icon(head, Glyph(m.id), tone, Ui.CC, 0, 0, 88);
                Ui.Text(c, m.name, 48, Ui.Glow, Ui.TC, 0, -252, 390, 60, TextAlignmentOptions.Center, true); Ui.Text(c, m.description, 30, Ui.Foam, Ui.TC, 0, -322, 350, 120, TextAlignmentOptions.Top); if (m.epic) Ui.Text(c, "Rare", 26, Ui.Violet, Ui.BC, 0, 44, 300, 36, TextAlignmentOptions.Center); else for (int k = 0; k < m.maxStacks; k++) Ui.Box(c, "Pip", Ui.BC, (k - (m.maxStacks - 1) * .5f) * 36, 52, 22, 22).Paint(k < has ? Ui.Lume : k == has ? Ui.Glow : Ui.Abyss.A(.7f), 0, Cat.disc);
                Ui.Tappable(c, () => { if (taken) return; taken = true; Tweens.Run(c, .24f, k => c.localScale = Vector3.one * (1 + .10f * Mathf.Sin(k * 3.14f)), 0, () => { Hide(); Game.Take(m); }); }, "evolve"); c.localScale = Vector3.zero; Tweens.Run(c, .42f, k => c.localScale = Vector3.one * Ui.OutBack(k), .06f + i * .08f);
            }
        }
        Sprite Glyph(MutationId m) => m switch { MutationId.QuickFins or MutationId.Surge or MutationId.Stagger => Cat.dash, MutationId.ThickScales or MutationId.Renewal or MutationId.SecondLight => Cat.heart, MutationId.PearlSense => Cat.pearl, MutationId.Lantern or MutationId.Flash => Cat.disc, MutationId.WideMaw or MutationId.Echo => Cat.ring, _ => Cat.star };
    }

    public sealed class PauseScreen : Screen_
    {
        readonly TextMeshProUGUI goal, how;
        public PauseScreen(App a, Transform p) : base(a, p, "Pause")
        {
            Scrim(); var c = Panel(Ui.CC, 0, 0, 760, 830, .98f); Ui.Text(c, "Paused", 60, Ui.Glow, Ui.TC, 0, -36, 660, 74, TextAlignmentOptions.Center, true); goal = Ui.Text(c, "", 36, Ui.Ember, Ui.TC, 0, -116, 680, 50, TextAlignmentOptions.Center, true); how = Ui.Text(c, "", 26, Ui.Foam, Ui.TC, 0, -168, 660, 130, TextAlignmentOptions.Top);
            Ui.Button(c, "Keep swimming", Ui.Style.Primary, Ui.TC, 0, -312, 540, 116, () => { Hide(); Game.Pause(false); }); Ui.Button(c, "Start again", Ui.Style.Quiet, Ui.TC, 0, -450, 540, 92, () => app.Dive(Game.Level)); Ui.Button(c, "Settings", Ui.Style.Quiet, Ui.TC, 0, -562, 540, 92, () => app.Settings.Show()); Ui.Button(c, "Leave the dive", Ui.Style.Quiet, Ui.TC, 0, -674, 540, 92, () => app.Leave());
        }
        public override void Refresh() { goal.Say(Game.Level.Describe()); how.Say(Game.Level.How()); }
    }

    /// <summary>Shown before a dive: what to do, how to do it, and what the third star asks for.</summary>
    public sealed class BriefScreen : Screen_
    {
        readonly RectTransform c; System.Action go; public BriefScreen(App a, Transform p) : base(a, p, "Brief") { Scrim(.60f); c = Panel(Ui.CC, 0, 0, 1040, 700, .98f); }
        public void For(LevelDef l, System.Action start)
        {
            go = start; Show(); Ui.Clear(c); float y = -40; void Line(string s, float size, Color col, float h, bool display = false) { var t = Ui.Text(c, s, size, col, Ui.TC, 0, y, 900, h, TextAlignmentOptions.Top, display); t.ForceMeshUpdate(); y -= t.preferredHeight; }
            Line("Your goal", 30, Ui.Mist, 40); y -= 10; y -= Picture(l, y);
            Line(l.Describe(), 66, Ui.Glow, 90, true); y -= 20; Line(l.How(), 34, Ui.Foam, 140); y -= 26; if (l.tide != Tide.Calm) { Line($"{Loc.T(l.TideName)}. {Loc.T(l.TideLine)}.", 28, Ui.Ember, 40); y -= 14; }
            if (!l.endless) { Line(l.objective == ObjectiveKind.Survive ? Loc.F("Third star: reach size {0} before the time runs out", l.bonusStage + 1) : Loc.F("Third star: finish within {0}", Ui.Time(l.parSeconds)), 26, Ui.Mist, 40); y -= 20; }
            y -= 14; Ui.Button(c, "Start", Ui.Style.Primary, Ui.TC, 0, y, 420, 116, Go); c.sizeDelta = new Vector2(1040, -y + 116 + 44);
        }
        /// <summary>The goal as a picture: the fish to eat, the sizes to grow through, or the bar to fill. Returns the height it took.</summary>
        float Picture(LevelDef l, float y)
        {
            if (l.targetSpecies && l.targetSpecies.portrait) { Ui.Icon(c, l.targetSpecies.portrait, Color.white, Ui.TC, 0, y + 6, 190); return 184; }
            if (l.objective == ObjectiveKind.BloomCount && !l.endless) { new Ui.Meter(c, Ui.TC, 0, y - 16, 460, 22, Ui.Ember).Set(.8f, true); return 62; }
            if (l.objective != ObjectiveKind.ReachStage) return 0;
            var fish = Cat.heroes[Save.hero].species.portrait; int n = l.target + 1; float Wide(int i) => 64 + i * 27; float total = 0; for (int i = 0; i < n; i++) total += Wide(i) + 22; float x = -total * .5f;
            for (int i = 0; i < n; i++) { bool goal = i == n - 1; float w = Wide(i), at = x + (w + 22) * .5f; x += w + 22; var f = Ui.Icon(c, fish, Color.white.A(goal ? 1 : .5f), Ui.TC, at, y - 80 + w * .5f, w); if (Ui.Mirror) f.transform.localScale = new Vector3(-1, 1, 1); Ui.Text(c, (i + 1).ToString(), goal ? 34 : 26, goal ? Ui.Glow : Ui.Mist, Ui.TC, at, y - 136, 80, 40, TextAlignmentOptions.Center, goal); }
            return 184;
        }
        public void Go() { if (!Open) return; Hide(); go?.Invoke(); }
    }

    public sealed class ReviveScreen : Screen_
    {
        readonly RectTransform c; public AdButton Offer { get; private set; } public ReviveScreen(App a, Transform p) : base(a, p, "Revive") { Scrim(.78f); c = Panel(Ui.CC, 0, 0, 780, 600, .98f); }
        public override void Tick() => Offer?.Tick();
        public override void Refresh()
        {
            Ui.Clear(c); Ui.Text(c, "Your light went out", 64, Ui.Glow, Ui.TC, 0, -60, 740, 80, TextAlignmentOptions.Center, true); Ui.Text(c, "Keep going from here with two hearts and everything you ate.", 30, Ui.Foam, Ui.TC, 0, -148, 640, 80, TextAlignmentOptions.Top); bool pay = Save.pearls >= GameSession.ReviveCost, ad = Ads.Offered; float y = -256; c.sizeDelta = new Vector2(780, ad && pay ? 680 : 600);
            Offer = new AdButton(c, Ui.TC, 0, y, 600, 144, () => "Keep going", () => "Watch a short ad", () => Open, () => { if (!Open) return; Hide(); Game.AcceptRevive(); }); if (ad) y -= 168;
            if (pay) { Ui.Button(c, Loc.F("Keep going, {0}", GameSession.ReviveCost), ad ? Ui.Style.Quiet : Ui.Style.Primary, Ui.TC, 0, y, ad ? 600 : 520, ad ? 92 : 112, () => { Save.pearls -= GameSession.ReviveCost; SaveService.Write(); Hide(); Game.AcceptRevive(); }, Cat.pearl); y -= ad ? 108 : 136; } Ui.Button(c, "End the dive", Ui.Style.Bare, Ui.TC, 0, y, 520, 80, () => { Hide(); Game.DeclineRevive(); });
        }
    }

    public sealed class ResultScreen : Screen_
    {
        readonly RectTransform c; public AdButton Offer { get; private set; } public override void Tick() => Offer?.Tick(); public ResultScreen(App a, Transform p) : base(a, p, "Results") { Scrim(.68f); c = Panel(Ui.CC, 0, 0, 1240, 820, .98f); }
        public void Fill(bool won, int stars, int pearls, bool best)
        {
            Ui.Clear(c); var g = Game; bool endless = g.Level.endless; Ui.Text(c, won ? "Dive cleared" : endless ? "The drift ends here" : "Your light went out", 84, Ui.Glow, Ui.TC, 0, endless || !won ? -96 : -250, 1140, 100, TextAlignmentOptions.Center, true);
            if (won) for (int i = 0; i < 3; i++) { int k = i; bool on = i < stars; float s = i == 1 ? 190 : 150; var back = Ui.Icon(c, Cat.star, Ui.Abyss.A(.65f), Ui.TC, (i - 1) * 190, i == 1 ? -34 : -70, s); if (!on) continue; var st = Ui.Icon(back.transform, Cat.star, Ui.Ember, Ui.CC, 0, 0, s); st.transform.localScale = Vector3.zero; Tweens.Run(st, .45f, q => { if (st) st.transform.localScale = Vector3.one * Ui.OutBack(q); }, .35f + i * .28f, () => { AudioDirector.Play("chain_" + (k * 2 + 1), .7f); Haptics.Tap(24); }); }
            else Ui.Text(c, endless ? best ? "A new personal best." : Loc.F("Your best is {0:N0}.", Save.bestEndless) : Reason(), 34, Ui.Foam, Ui.TC, 0, -206, 1000, 50, TextAlignmentOptions.Center);
            float y = won ? -384 : -310; Stat(0, y, g.Score.ToString("N0"), "Points"); Stat(1, y, g.Eaten.ToString(), "Fish eaten"); Stat(2, y, g.BestChain.ToString(), "Longest streak"); Stat(3, y, Ui.Time(g.Elapsed), "Time");
            var pr = Ui.Box(c, "Pearls", Ui.TC, 0, y - 122, 400, 76); pr.Paint(Ui.Abyss.A(.55f), 42); Ui.Icon(pr, Cat.pearl, Color.white, Ui.CL, 96, 0, 50); var pt = Ui.Text(pr, "0", 46, Ui.Glow, Ui.CL, 166, 0, 220, 70, TextAlignmentOptions.Left, true); Tweens.Run(pt, .9f, k => { if (pt) pt.text = "+" + Mathf.RoundToInt(pearls * Ui.Out(k)); }, won ? 1.1f : .3f, () => AudioDirector.Play("pearl", .7f));
            ProfileScreen.Line(c, Ui.TC, 0, y - 210, Profile.LastGain); bool next = won && g.Level.index < Cat.levels.Length - 1 && app.IsOpen(g.Level.index + 1); Ui.Button(c, next ? "Next dive" : won ? "Dive again" : "Try again", Ui.Style.Primary, Ui.BC, 0, 52, 380, 116, () => app.Dive(next ? Cat.levels[g.Level.index + 1] : g.Level)); Ui.Button(c, "Map", Ui.Style.Quiet, Ui.BL, 60, 64, 290, 92, () => app.Leave(true));
            Offer = pearls <= 0 ? null : new AdButton(c, Ui.TC, 410, y - 116, 360, 88, () => "Watch ad, double", null, () => Open, () => { Save.pearls += pearls; SaveService.Write(); if (pt) { pt.text = "+" + pearls * 2; Tweens.Run(pt, .4f, k => { if (pt) pt.transform.localScale = Vector3.one * (1 + .25f * Mathf.Sin(k * Mathf.PI)); }); } AudioDirector.Play("evolve", .7f); });
            if (next) Ui.Button(c, "Dive again", Ui.Style.Quiet, Ui.BR, -60, 64, 290, 92, () => app.Dive(g.Level));
        }
        string Reason() { var g = Game; int n = g.Objective, of = g.ObjectiveTarget; return g.Level.objective switch { ObjectiveKind.ReachStage => Loc.F("You reached size {0} of {1}.", n + 1, of + 1), ObjectiveKind.EatSpecies => Loc.F("You ate {0} of {1}.", n, Loc.Fish(of, g.Level.targetSpecies)), ObjectiveKind.BloomCount => Loc.F("You bloomed {0} of {1} times.", n, of), ObjectiveKind.Score => Loc.F("You scored {0:N0} of {1:N0} points.", n, of), ObjectiveKind.Chain => Loc.F("You ate {0} of {1} in a row.", n, Loc.Fish(of)), ObjectiveKind.Survive => Loc.F("You needed {0} more.", Loc.Seconds(of - n)), _ => Loc.F("The great {0} is still out there.", Loc.The(g.Level.targetSpecies)) }; }
        void Stat(int i, float y, string v, string n) { Ui.Text(c, v, 56, Ui.Foam, Ui.TC, (i - 1.5f) * 270, y, 260, 66, TextAlignmentOptions.Center, true); Ui.Text(c, n, 26, Ui.Mist, Ui.TC, (i - 1.5f) * 270, y - 66, 260, 36, TextAlignmentOptions.Center); }
    }
}
