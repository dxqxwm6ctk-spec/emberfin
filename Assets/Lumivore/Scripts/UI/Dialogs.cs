using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace Lumivore
{
    public sealed class DraftScreen : Screen_
    {
        readonly RectTransform row; public DraftScreen(App a, Transform p) : base(a, p, "Draft") { Scrim(.72f); Ui.Text(Root, "Choose a change", 84, Ui.Glow, Ui.CC, 0, 372, 1300, 100, TextAlignmentOptions.Center, true); row = Ui.Box(Root, "Cards", Ui.CC, 0, -40, 1500, 620); }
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
        public PauseScreen(App a, Transform p) : base(a, p, "Pause")
        {
            Scrim(); var c = Panel(Ui.CC, 0, 0, 640, 720); Ui.Text(c, "Paused", 72, Ui.Glow, Ui.TC, 0, -56, 560, 84, TextAlignmentOptions.Center, true); Ui.Button(c, "Keep swimming", Ui.Style.Primary, Ui.TC, 0, -184, 500, 116, () => { Hide(); Game.Pause(false); }); Ui.Button(c, "Start again", Ui.Style.Quiet, Ui.TC, 0, -330, 500, 92, () => app.Dive(Game.Level));
            Ui.Button(c, "Settings", Ui.Style.Quiet, Ui.TC, 0, -444, 500, 92, () => app.Settings.Show()); Ui.Button(c, "Leave the dive", Ui.Style.Quiet, Ui.TC, 0, -558, 500, 92, () => app.Leave());
        }
    }

    public sealed class ReviveScreen : Screen_
    {
        readonly RectTransform c; public ReviveScreen(App a, Transform p) : base(a, p, "Revive") { Scrim(.78f); c = Panel(Ui.CC, 0, 0, 780, 600); }
        public override void Refresh()
        {
            Ui.Clear(c); Ui.Text(c, "Your light went out", 64, Ui.Glow, Ui.TC, 0, -60, 740, 80, TextAlignmentOptions.Center, true); Ui.Text(c, "Relight here with two hearts and everything you ate.", 30, Ui.Foam, Ui.TC, 0, -148, 640, 80, TextAlignmentOptions.Top); bool pay = Save.pearls >= GameSession.ReviveCost, ad = Services.Ads.IsReady; float y = -256;
            if (pay) { Ui.Button(c, $"Relight, {GameSession.ReviveCost}", Ui.Style.Primary, Ui.TC, 0, y, 520, 112, () => { Save.pearls -= GameSession.ReviveCost; SaveService.Write(); Hide(); Game.AcceptRevive(); }, Cat.pearl); y -= 136; } if (ad) { Ui.Button(c, "Watch an ad to relight", pay ? Ui.Style.Quiet : Ui.Style.Primary, Ui.TC, 0, y, 520, pay ? 88 : 112, () => Services.Ads.Show("revive", ok => { if (!ok) return; Hide(); Game.AcceptRevive(); })); y -= pay ? 104 : 136; } Ui.Button(c, "End the dive", Ui.Style.Bare, Ui.TC, 0, y, 520, 80, () => { Hide(); Game.DeclineRevive(); });
        }
    }

    public sealed class ResultScreen : Screen_
    {
        readonly RectTransform c; public ResultScreen(App a, Transform p) : base(a, p, "Results") { Scrim(.68f); c = Panel(Ui.CC, 0, 0, 1240, 820); }
        public void Fill(bool won, int stars, int pearls, bool best)
        {
            Ui.Clear(c); var g = Game; bool endless = g.Level.endless; Ui.Text(c, won ? "Dive cleared" : endless ? "The drift ends here" : "Your light went out", 84, Ui.Glow, Ui.TC, 0, endless || !won ? -96 : -250, 1140, 100, TextAlignmentOptions.Center, true);
            if (won) for (int i = 0; i < 3; i++) { int k = i; bool on = i < stars; float s = i == 1 ? 190 : 150; var back = Ui.Icon(c, Cat.star, Ui.Abyss.A(.65f), Ui.TC, (i - 1) * 190, i == 1 ? -34 : -70, s); if (!on) continue; var st = Ui.Icon(back.transform, Cat.star, Ui.Ember, Ui.CC, 0, 0, s); st.transform.localScale = Vector3.zero; Tweens.Run(st, .45f, q => { if (st) st.transform.localScale = Vector3.one * Ui.OutBack(q); }, .35f + i * .28f, () => { AudioDirector.Play("chain_" + (k * 2 + 1), .7f); Haptics.Tap(24); }); }
            else Ui.Text(c, endless ? best ? "A new personal best." : $"Your best is {Save.bestEndless:N0}." : Reason(), 34, Ui.Foam, Ui.TC, 0, -206, 1000, 50, TextAlignmentOptions.Center);
            float y = won ? -384 : -310; Stat(0, y, g.Score.ToString("N0"), "Light gathered"); Stat(1, y, g.Eaten.ToString(), "Fish eaten"); Stat(2, y, g.BestChain.ToString(), "Best chain"); Stat(3, y, Ui.Time(g.Elapsed), "Time");
            var pr = Ui.Box(c, "Pearls", Ui.TC, 0, y - 138, 400, 84); pr.Paint(Ui.Abyss.A(.55f), 42); Ui.Icon(pr, Cat.pearl, Color.white, Ui.CL, 96, 0, 50); var pt = Ui.Text(pr, "0", 46, Ui.Glow, Ui.CL, 166, 0, 220, 70, TextAlignmentOptions.Left, true); Tweens.Run(pt, .9f, k => { if (pt) pt.text = "+" + Mathf.RoundToInt(pearls * Ui.Out(k)); }, won ? 1.1f : .3f, () => AudioDirector.Play("pearl", .7f));
            bool next = won && g.Level.index < Cat.levels.Length - 1 && app.IsOpen(g.Level.index + 1); Ui.Button(c, next ? "Next dive" : won ? "Dive again" : "Try again", Ui.Style.Primary, Ui.BC, 0, 52, 380, 116, () => app.Dive(next ? Cat.levels[g.Level.index + 1] : g.Level)); Ui.Button(c, "Map", Ui.Style.Quiet, Ui.BL, 60, 64, 290, 92, () => app.Leave(true));
            if (Services.Ads.IsReady) { UnityEngine.UI.Button b = null; b = Ui.Button(c, "Watch ad, double", Ui.Style.Quiet, Ui.BR, -60, 64, 320, 92, () => Services.Ads.Show("double", ok => { if (!ok) return; Save.pearls += pearls; SaveService.Write(); pt.text = "+" + pearls * 2; Ui.SetEnabled(b, false); AudioDirector.Play("pearl"); })); } else if (next) Ui.Button(c, "Dive again", Ui.Style.Quiet, Ui.BR, -60, 64, 290, 92, () => app.Dive(g.Level));
        }
        string Reason() { var g = Game; int left = g.ObjectiveTarget - g.Objective; return g.Level.objective switch { ObjectiveKind.ReachStage => left <= 1 ? "One stage short." : $"{left} stages short.", ObjectiveKind.EatSpecies => $"{left} {g.Level.targetSpecies.displayName.ToLowerInvariant()} short.", ObjectiveKind.BloomCount => left == 1 ? "One Bloom short." : $"{left} Blooms short.", ObjectiveKind.Score => $"{left:N0} light short.", ObjectiveKind.Chain => $"Best chain {g.BestChain} of {g.ObjectiveTarget}.", ObjectiveKind.Survive => $"{left} seconds short.", _ => "It is still out there." }; }
        void Stat(int i, float y, string v, string n) { Ui.Text(c, v, 56, Ui.Foam, Ui.TC, (i - 1.5f) * 270, y, 260, 66, TextAlignmentOptions.Center, true); Ui.Text(c, n, 26, Ui.Mist, Ui.TC, (i - 1.5f) * 270, y - 66, 260, 36, TextAlignmentOptions.Center); }
    }
}
