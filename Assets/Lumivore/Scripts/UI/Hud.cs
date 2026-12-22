using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Lumivore
{
    public sealed class Hud : Screen_
    {
        readonly RectTransform goalPill, hearts, chainBox, threat, stick, knob, banner, hintBox; readonly Ui.Meter growth, bloom, chainTime; readonly Image[] pips = new Image[Rules.Stages]; readonly Image lightRing, flash, dashIcon, targetPic; readonly TextMeshProUGUI objective, score, chain, title, sub, hint, stage; readonly CanvasGroup bannerG, hintG; int shownHearts = -1, shownMax = -1, shownScore; float hintT; string hintKey; readonly RectTransform canvas, body; readonly CanvasGroup bodyG;
        public Hud(App a, Transform p, RectTransform canvasRoot) : base(a, p, "Hud")
        {
            Ui.KeepSides = true; canvas = canvasRoot; body = Ui.Fill(Root, "Body"); bodyG = body.gameObject.AddComponent<CanvasGroup>(); var fr = Ui.Fill(body, "Flash", -300); flash = fr.Paint(Ui.Threat.A(0), 0, Cat.vignette); flash.preserveAspect = false;
            var sh = Ui.Box(body, "Shade", Ui.TC, 0, 60, 3200, 330); var shi = sh.Paint(Ui.Abyss.A(.80f), 0, Cat.gradient); shi.preserveAspect = false; stick = Ui.Box(body, "Stick", Ui.BL, 0, 0, 270, 270); stick.pivot = Ui.CC; stick.Paint(Ui.Foam.A(.20f), 0, Cat.ring); knob = Ui.Box(stick, "Knob", Ui.CC, 0, 0, 104, 104); knob.Paint(Ui.Foam.A(.42f), 0, Cat.disc);
            hearts = Ui.Box(body, "Hearts", Ui.TL, 48, -40, 400, 56);
            score = Ui.Text(body, "0", 46, Ui.Glow, Ui.TR, -172, -44, 420, 60, TextAlignmentOptions.Right, true); Ui.Round(body, Cat.pause, Ui.TR, -48, -30, 96, () => app.PauseGame());
            var top = Ui.Box(body, "Top", Ui.TC, 0, -40, 700, 130); stage = Ui.Text(top, "", 24, Ui.Foam, Ui.TL, 0, 0, 200, 30); growth = new Ui.Meter(top, Ui.TC, 0, -34, 700, 22, Ui.Lume); bloom = new Ui.Meter(top, Ui.TC, 0, -62, 700, 12, Ui.Ember);
            goalPill = Ui.Box(top, "Goal", Ui.TC, 0, -84, 400, 64); goalPill.Paint(Ui.Abyss.A(.86f), 32); targetPic = Ui.Icon(top, Cat.star, Color.white, Ui.TC, 0, -86, 62); objective = Ui.Text(top, "", 32, Ui.Glow, Ui.TC, 0, -92, 1100, 48, TextAlignmentOptions.Center); Shade(score); Shade(stage);
            for (int i = 0; i < pips.Length; i++) pips[i] = Ui.Box(top, "Pip", Ui.TR, -(pips.Length - 1 - i) * 26, -4, 18, 18).Paint(Ui.Mist.A(.4f), 0, Cat.disc);
            chainBox = Ui.Box(body, "Chain", Ui.TR, -48, -160, 260, 110); chain = Ui.Text(chainBox, "", 60, Ui.Ember, Ui.TR, 0, 0, 260, 70, TextAlignmentOptions.Right, true); chainTime = new Ui.Meter(chainBox, Ui.TR, 0, -76, 150, 8, Ui.Ember); Shade(chain);
            var d = Ui.Box(body, "Dash", Ui.BR, -76, 70, 204, 204); d.Paint(Ui.Trench.A(.55f), 0, Cat.disc, true); var lr = Ui.Fill(d, "Light", -6); lightRing = lr.Paint(Ui.Lume, 0, Cat.ring); lightRing.type = Image.Type.Filled; lightRing.fillMethod = Image.FillMethod.Radial360; lightRing.fillOrigin = 2; dashIcon = Ui.Icon(d, Cat.dash, Ui.Foam, Ui.CC, 0, 0, 92);
            var press = d.gameObject.AddComponent<DownButton>(); press.Down = () => Game.Input.PressDash(); d.gameObject.AddComponent<PressFeel>();
            threat = Ui.Box(body, "Threat", Ui.BL, 0, 0, 92, 92); threat.pivot = Ui.CC; threat.Paint(Ui.Threat, 0, Cat.disc); var arrow = Ui.Text(threat, "!", 60, Ui.Glow, Ui.CC, 0, 2, 80, 80, TextAlignmentOptions.Center, true);
            banner = Ui.Box(body, "Banner", Ui.CC, 0, 210, 1300, 220); bannerG = banner.gameObject.AddComponent<CanvasGroup>(); title = Ui.Text(banner, "", 104, Ui.Glow, Ui.TC, 0, 0, 1300, 120, TextAlignmentOptions.Center, true); sub = Ui.Text(banner, "", 34, Ui.Foam, Ui.TC, 0, -122, 1300, 50, TextAlignmentOptions.Center); Shade(title); Shade(sub); bannerG.alpha = 0;
            var h = hintBox = Ui.Box(body, "Hint", Ui.BC, 0, 64, 860, 84); h.Paint(Ui.Abyss.A(.72f), 42); hintG = h.gameObject.AddComponent<CanvasGroup>(); hint = Ui.Text(h, "", 30, Ui.Foam, Ui.CC, 0, 0, 840, 80, TextAlignmentOptions.Center); hintG.alpha = 0;
            Game.Hurt += () => { flash.color = Ui.Threat.A(.75f); }; Game.BloomStarted += () => Banner("Bloom", "Nothing can hurt you. Eat what you can.", 1.5f); Game.Evolved += () => Banner(Loc.F("Size {0}", Game.Stage + 1), "You are bigger. More fish are now food.", 1.3f); Game.Ate += pts => Tweens.Run(chain, .22f, k => chain.transform.localScale = Vector3.one * (1 + .28f * (1 - k))); Ui.KeepSides = false;
        }
        void Shade(TextMeshProUGUI t) { t.fontSharedMaterial = t.font == Cat.display ? Cat.displayShade : Cat.textShade; t.UpdateMeshPadding(); }
        public void Banner(string a, string b, float hold) { title.Say(a); sub.Say(b); float total = hold + .6f; Tweens.Run(banner, total, k => { float t = k * total; bannerG.alpha = Mathf.Min(Mathf.Clamp01(t * 5), Mathf.Clamp01((total - t) * 3)); banner.localScale = Vector3.one * Mathf.Lerp(.82f, 1, Ui.OutBack(Mathf.Clamp01(t * 3.2f))); }); }
        public void Hint(string key, string text, float hold = 5) { if (key != null) { if (Save.seenHints.Contains(key) || hintT > 0) return; Save.seenHints.Add(key); } hintKey = key; hint.Say(text); var want = hint.GetPreferredValues(hint.text, 1060, 0); hint.rectTransform.sizeDelta = new Vector2(1080, want.y + 20); hintBox.sizeDelta = new Vector2(Mathf.Min(1060, want.x) + 84, Mathf.Max(84, want.y + 40)); hintT = hold; }
        public void Quiet() { hintT = 0; hintG.alpha = 0; Tweens.Run(banner, .01f, _ => bannerG.alpha = 0); }

        public override void Refresh() { shownHearts = shownMax = -1; shownScore = 0; goalLine = null; nudges = 0; hintT = 0; hintG.alpha = 0; bannerG.alpha = 0; flash.color = Ui.Threat.A(0); var lv = Game.Level; bool pic = lv.targetSpecies && lv.targetSpecies.portrait; targetPic.gameObject.SetActive(pic); if (pic) targetPic.sprite = lv.targetSpecies.portrait; growth.Set(0, true); bloom.Set(0, true); }
        public override void Tick()
        {
            var g = Game; var p = g.Player; float dt = Time.unscaledDeltaTime; bodyG.alpha = Mathf.MoveTowards(bodyG.alpha, app.DialogOpen ? 0 : 1, dt * 6); if (g.Level == null) return; Ui.KeepSides = true;
            if (shownHearts != p.Hearts || shownMax != p.MaxHearts) { bool lost = shownHearts > p.Hearts; shownHearts = p.Hearts; shownMax = p.MaxHearts; Ui.Clear(hearts); for (int i = 0; i < p.MaxHearts; i++) { var h = Ui.Icon(hearts, Cat.heart, i < p.Hearts ? Ui.Threat : Ui.Abyss.A(.5f), Ui.CL, 26 + i * 60, 0, 50); h.rectTransform.pivot = Ui.CC; if (lost && i == p.Hearts) Tweens.Run(h, .4f, k => { if (h) h.transform.localScale = Vector3.one * (1 + .7f * (1 - k)); }); } }
            growth.Set(g.StageProgress); bloom.Set(g.Blooming ? g.BloomLeft / (Rules.BloomSeconds * p.Hero.bloomTime + 2.5f * p.Has(MutationId.LongBloom)) : g.BloomMeter); bloom.Fill.color = g.Blooming ? Color.Lerp(Ui.Ember, Ui.Glow, .5f + .5f * Mathf.Sin(Time.unscaledTime * 12)) : Ui.Ember; stage.Say(Loc.F("Size {0}", g.Stage + 1)); for (int i = 0; i < pips.Length; i++) pips[i].color = i <= g.Stage ? Ui.Lume : Ui.Mist.A(.35f);
            string line = GoalLine(g); if (line != goalLine) { goalLine = line; objective.Say(line); float w = objective.preferredWidth; bool pic = targetPic.gameObject.activeSelf; float side = Loc.Arabic ? -1 : 1; objective.rectTransform.anchoredPosition = new Vector2(pic ? 36 * side : 0, -92); targetPic.rectTransform.anchoredPosition = new Vector2(side * (36 - w * .5f - 44), -86); goalPill.sizeDelta = new Vector2(w + (pic ? 144 : 72), 64); }
            // Someone who has made no headway for a while gets told how, twice at most.
            if (g.State == SessionState.Playing && g.Level.objective != ObjectiveKind.Survive && !g.Level.endless && nudges < 2 && g.GoalIdle > 30 + nudges * 40 && hintT <= 0) { nudges++; Hint(null, g.Level.How(), 7); }
            if (shownScore != g.Score) { shownScore = Mathf.CeilToInt(Mathf.Lerp(shownScore, g.Score, 1 - Mathf.Exp(-dt * 12))); score.text = shownScore.ToString("N0"); } else if (g.Score == 0) score.text = "0";
            chainBox.gameObject.SetActive(g.Chain > 2); if (g.Chain > 2) { chain.text = $"x{Rules.ChainMultiplier(g.Chain)} <size=34>{g.Chain}</size>"; chainTime.Set(g.ChainLeft / (Rules.ChainWindow + .9f * p.Has(MutationId.Echo)), true); }
            lightRing.fillAmount = p.Light01; bool can = p.Light01 >= p.DashCost || g.Blooming; lightRing.color = can ? Ui.Lume : Ui.Mist.A(.6f); dashIcon.color = Ui.Foam.A(can ? 1 : .35f); flash.color = flash.color.A(Mathf.MoveTowards(flash.color.a, p.Hearts == 1 && p.Alive ? .22f + .10f * Mathf.Sin(Time.unscaledTime * 5) : 0, dt * 1.6f));
            stick.gameObject.SetActive(g.Input.StickActive); if (g.Input.StickActive) { float s = canvas.rect.height / Screen.height; var off = Root.InverseTransformPoint(Vector3.zero); stick.position = g.Input.Origin; knob.anchoredPosition = Vector2.ClampMagnitude((g.Input.Knob - g.Input.Origin) * s, 100); }
            Warn(); Ui.KeepSides = false; hintT -= dt; hintG.alpha = Mathf.MoveTowards(hintG.alpha, hintT > 0 ? 1 : 0, dt * 4);
        }
        string goalLine; int nudges;
        /// <summary>The goal with live progress, always saying what to do next.</summary>
        string GoalLine(GameSession g)
        {
            var l = g.Level; int n = Mathf.Min(g.Objective, g.ObjectiveTarget), of = g.ObjectiveTarget; bool small = l.targetSpecies && g.Stage + 1 < l.StageToEat;
            return l.endless ? Loc.F("Best {0:N0}", Save.bestEndless) : l.objective switch
            {
                ObjectiveKind.ReachStage => Loc.F("Size {0} of {1}: eat to fill the blue bar", n + 1, of + 1),
                ObjectiveKind.Score => Loc.F("{0:N0} of {1:N0} points", n, of),
                ObjectiveKind.EatSpecies => small ? Loc.F("{0}: grow to size {1} first", Loc.Cap(Loc.Many(l.targetSpecies)), l.StageToEat) : Loc.F("{0}: {1} of {2}", Loc.Cap(Loc.Many(l.targetSpecies)), n, of),
                ObjectiveKind.BloomCount => Loc.F("Bloom {0} of {1}: fill the orange bar", n, of),
                ObjectiveKind.Chain => n > g.Chain ? Loc.F("{0} of {1} in a row, best {2}", g.Chain, of, n) : Loc.F("{0} of {1} in a row", Mathf.Min(g.Chain, of), of),
                ObjectiveKind.Survive => Loc.F("Stay alive: {0} left", Loc.Seconds(Mathf.Max(0, of - (int)g.Elapsed))),
                _ => small ? Loc.F("{0}: grow to size {1} first", l.Describe(), l.StageToEat) : Loc.F("Now eat the great {0}", Loc.The(l.targetSpecies))
            };
        }
        void Warn()
        {
            var t = Game.Threat; if (t == null || !t.Hunting) { threat.gameObject.SetActive(false); return; } var v = Game.Rig.Cam.WorldToViewportPoint(t.Body.transform.position); if (v.x is > .02f and < .98f && v.y is > .02f and < .98f) { threat.gameObject.SetActive(false); return; }
            threat.gameObject.SetActive(true); var r = Root.rect; threat.anchoredPosition = new Vector2(Mathf.Clamp(v.x * r.width, 90, r.width - 90), Mathf.Clamp(v.y * r.height, 90, r.height - 180)); threat.localScale = Vector3.one * (1 + .12f * Mathf.Sin(Time.unscaledTime * 14));
        }
    }

    public sealed class DownButton : MonoBehaviour, UnityEngine.EventSystems.IPointerDownHandler { public System.Action Down; public void OnPointerDown(UnityEngine.EventSystems.PointerEventData e) => Down?.Invoke(); }
}
