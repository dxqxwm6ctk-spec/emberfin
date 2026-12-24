using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Lumivore
{
    /// <summary>The door to The Deep: the place itself behind, where to go in front, and what today asks for at the side.</summary>
    public sealed class DeepGate : Screen_
    {
        readonly TextMeshProUGUI best, task, reward, pages, lead; readonly GameObject bell, spark; readonly Image pearl, tick;
        public DeepGate(App a, Transform p) : base(a, p, "DeepGate")
        {
            Ui.Round(Root, Cat.back, Ui.TL, 48, -40, 96, () => app.LeaveDeep()); var c = Ui.Box(Root, "Column", Ui.CL, 110, -20, 860, 740); Ui.Text(c, "The Deep", 150, Ui.Glow, Ui.TL, -4, 0, 900, 170, TextAlignmentOptions.Left, true);
            Ui.Text(c, "Swim down. Stay close to strange animals until you know them, then bring what you learned back up.", 34, Ui.Foam, Ui.TL, 0, -196, 780, 140, TextAlignmentOptions.TopLeft); best = Ui.Text(c, "", 32, Ui.Lume, Ui.TL, 0, -330, 860, 44);
            Ui.Button(c, "Dive", Ui.Style.Primary, Ui.TL, 0, -414, 400, 124, () => app.DiveDeep()); Ui.Button(c, "Book of the Deep", Ui.Style.Quiet, Ui.TL, 428, -430, 360, 92, () => app.OpenBook(this));
            var up = Ui.Button(c, "Upgrades", Ui.Style.Quiet, Ui.TL, 0, -564, 400, 92, () => app.Open(app.DeepShop)); var s = Ui.Box((RectTransform)up.transform, "Ready", Ui.TR, -10, 4, 26, 26); s.Paint(Ui.Ember, 0, Cat.disc); spark = s.gameObject; bell = Ui.Button(c, "Start in the bell", Ui.Style.Quiet, Ui.TL, 428, -564, 360, 92, () => app.DiveDeep(true)).gameObject;
            var t = Ui.Box(Root, "Task", Ui.BR, -64, 356, 600, 176); t.Paint(Ui.Abyss.A(.64f), 40); Ui.Text(t, "Today's task", 26, Ui.Lume, Ui.TL, 36, -22, 340, 36); reward = Ui.Text(t, "", 30, Ui.Glow, Ui.TR, -76, -20, 160, 40, TextAlignmentOptions.Right, true); pearl = Ui.Icon(t, Cat.pearl, Color.white, Ui.TR, -32, -22, 34); tick = Ui.Icon(t, app.DeepCat.check, Ui.Lume, Ui.TR, -32, -22, 36); task = Ui.Text(t, "", 32, Ui.Foam, Ui.TL, 36, -68, 530, 90, TextAlignmentOptions.TopLeft);
            var l = Ui.Box(Root, "Log", Ui.BR, -64, 64, 600, 272); l.Paint(Ui.Abyss.A(.64f), 40); Ui.Text(l, "The captain's log", 26, Ui.Ember, Ui.TL, 36, -22, 360, 36); pages = Ui.Text(l, "", 26, Ui.Mist, Ui.TR, -32, -22, 200, 36, TextAlignmentOptions.Right); lead = Ui.Text(l, "", 30, Ui.Foam, Ui.TL, 36, -68, 530, 180, TextAlignmentOptions.TopLeft);
        }
        public override void Refresh()
        {
            int n = Save.deepFound.Count, of = app.Deep.Cat.species.Length; best.Say(Save.deepBest > 0 ? Loc.F("{0} of {1} found, deepest {2} m", n, of, Save.deepBest) : Loc.F("{0} of {1} found", n, of)); DeepDaily.Roll(app.DeepCat); bool done = DeepDaily.Done; task.Say(DeepDaily.Text(app.DeepCat)); task.color = done ? Ui.Mist : Ui.Foam; reward.Say(done ? "" : DeepDaily.Reward.ToString()); pearl.enabled = !done; tick.enabled = done;
            pages.Say(Loc.F("{0} of {1} pages", DeepStory.Found, DeepStory.Pages.Length)); lead.Say(DeepStory.Lead); bell.SetActive(Save.deepBell); spark.SetActive(DeepGrowth.Any);
        }
    }

    /// <summary>Pearls for a brighter lamp, another heart, quieter fins or a longer pulse.</summary>
    public sealed class DeepShop : Screen_
    {
        readonly RectTransform body; readonly Purse purse;
        public DeepShop(App a, Transform p) : base(a, p, "DeepShop") { Ui.Round(Root, Cat.back, Ui.TL, 48, -40, 96, () => app.Open(app.DeepGate)); purse = new Purse(Root); body = Ui.Box(Root, "Body", Ui.TL, 110, -150, 1000, 900); }
        public override void Refresh()
        {
            Ui.Clear(body); Ui.Text(body, "Upgrades", 104, Ui.Glow, Ui.TL, 0, 0, 900, 120, TextAlignmentOptions.Left, true); Ui.Text(body, "Only in The Deep, for every fish.", 30, Ui.Foam, Ui.TL, 4, -124, 900, 44); int most = DeepGrowth.All.Max(u => u.cost.Length);
            for (int i = 0; i < DeepGrowth.All.Length; i++)
            {
                int k = i, n = DeepGrowth.Level(i); var u = DeepGrowth.All[i]; var r = Ui.Box(body, "Row", Ui.TL, 0, -200 - i * 156, 1000, 138); r.Paint(Ui.Trench.A(.80f), 36); Ui.Text(r, u.name, 40, Ui.Glow, Ui.TL, 38, -20, 380, 50, TextAlignmentOptions.Left, true); Ui.Text(r, u.line, 27, Ui.Mist, Ui.TL, 38, -78, 700, 38); for (int j = 0; j < u.cost.Length; j++) Ui.Box(r, "Pip", Ui.TL, 446 + j * 36, -34, 26, 26).Paint(j < n ? Ui.Lume : Ui.Abyss.A(.6f), 0, Cat.disc);
                if (DeepGrowth.Full(i)) { Ui.Text(r, "Full", 34, Ui.Lume, Ui.CR, -54, 0, 180, 50, TextAlignmentOptions.Right); continue; } var b = Ui.Button(r, DeepGrowth.Cost(i).ToString("N0"), Ui.Style.Quiet, Ui.CR, -26, 0, 210, 92, () => { if (DeepGrowth.Buy(k)) AudioDirector.Play("evolve", .6f); Refresh(); }, Cat.pearl); Ui.SetEnabled(b, DeepGrowth.Can(i));
            }
        }
        public override void Tick() => purse.Tick();
    }

    public sealed class DeepHud : Screen_
    {
        readonly RectTransform canvas, stick, knob, hearts, ring, card, hintBox, threat; readonly Image ringFill, dashRing, dashIcon, pulseIcon; readonly CanvasGroup ringG, cardG, bannerG, hintG, noiseG; readonly TextMeshProUGUI depth, finds, ringText, cardHead, cardName, cardFact, title, sub, hint, noiseText; readonly RectTransform banner; readonly Ui.Meter light, noise, grown; readonly TextMeshProUGUI sizeText; int shownSize = -1; readonly Queue<DeepSpecies> queue = new(); int shownHearts = -1, shownDepth = -1; float cardT, hintT, ringA; bool heard; string findsNow;
        DeepDive D => app.Deep;
        public DeepHud(App a, Transform p, RectTransform canvasRoot) : base(a, p, "DeepHud")
        {
            Ui.KeepSides = true; canvas = canvasRoot; stick = Ui.Box(Root, "Stick", Ui.BL, 0, 0, 270, 270); stick.pivot = Ui.CC; stick.Paint(Ui.Foam.A(.16f), 0, Cat.ring); knob = Ui.Box(stick, "Knob", Ui.CC, 0, 0, 104, 104); knob.Paint(Ui.Foam.A(.34f), 0, Cat.disc);
            hearts = Ui.Box(Root, "Hearts", Ui.TL, 48, -40, 340, 50); light = new Ui.Meter(Root, Ui.TL, 50, -104, 250, 14, Ui.Ember); grown = new Ui.Meter(Root, Ui.TL, 50, -136, 250, 14, Ui.Glow); sizeText = Ui.Text(Root, "", 24, Ui.Foam, Ui.TL, 316, -126, 200, 34); Shade(sizeText); var nb = Ui.Box(Root, "Noise", Ui.TL, 50, -164, 420, 34); noiseG = nb.gameObject.AddComponent<CanvasGroup>(); noise = new Ui.Meter(nb, Ui.TL, 0, -4, 250, 14, Ui.Lume); noiseText = Ui.Text(nb, "Noise", 24, Ui.Foam, Ui.TL, 266, 6, 160, 34); Shade(noiseText);
            depth = Ui.Text(Root, "", 62, Ui.Foam, Ui.TC, 0, -34, 500, 76, TextAlignmentOptions.Center, true); finds = Ui.Text(Root, "", 28, Ui.Mist, Ui.TC, 0, -108, 800, 40, TextAlignmentOptions.Center); Shade(depth); Shade(finds); Ui.Round(Root, Cat.pause, Ui.TR, -48, -30, 96, () => app.PauseDeep()); Ui.Round(Root, app.DeepCat.camera, Ui.TR, -164, -30, 96, () => app.PhotoDeep()).name = "Camera";
            RectTransform Key(string n, float x, float y, float size, Sprite icon, System.Action down, out Image im) { var d = Ui.Box(Root, n, Ui.BR, x, y, size, size); d.Paint(Ui.Trench.A(.42f), 0, Cat.disc, true); im = Ui.Icon(d, icon, Ui.Foam, Ui.CC, 0, 0, size * .46f); d.gameObject.AddComponent<DownButton>().Down = down; d.gameObject.AddComponent<PressFeel>(); return d; }
            var k = Key("Dash", -76, 70, 190, Cat.dash, () => D.Input.PressDash(), out dashIcon); var lr = Ui.Fill(k, "Light", -6); dashRing = lr.Paint(Ui.Ember, 0, Cat.ring); dashRing.type = Image.Type.Filled; dashRing.fillMethod = Image.FillMethod.Radial360; dashRing.fillOrigin = 2; Key("Pulse", -286, 58, 140, app.DeepCat.pulse, () => D.Input.PressPulse(), out pulseIcon);
            ring = Ui.Box(Root, "Ring", Ui.CC, 0, 0, 176, 176); ringG = ring.gameObject.AddComponent<CanvasGroup>(); ring.Paint(Ui.Foam.A(.16f), 0, Cat.ring); var rf = Ui.Fill(ring, "Fill"); ringFill = rf.Paint(Ui.Lume, 0, Cat.ring); ringFill.type = Image.Type.Filled; ringFill.fillMethod = Image.FillMethod.Radial360; ringFill.fillOrigin = 2; ringText = Ui.Text(ring, "Stay close", 26, Ui.Foam, Ui.BC, 0, -44, 400, 36, TextAlignmentOptions.Center); Shade(ringText);
            threat = Ui.Box(Root, "Threat", Ui.CC, 0, 0, 84, 84); threat.Paint(Ui.Threat, 0, Cat.disc); Ui.Text(threat, "!", 56, Ui.Glow, Ui.CC, 0, 2, 80, 80, TextAlignmentOptions.Center, true); Ui.KeepSides = false;
            card = Ui.Box(Root, "Card", Ui.BC, -40, 56, 860, 210); card.Paint(Ui.Abyss.A(.78f), 40); cardG = card.gameObject.AddComponent<CanvasGroup>(); cardHead = Ui.Text(card, "New species", 24, Ui.Lume, Ui.TL, 40, -24, 780, 34); cardName = Ui.Text(card, "", 48, Ui.Glow, Ui.TL, 40, -56, 780, 60, TextAlignmentOptions.Left, true); cardFact = Ui.Text(card, "", 27, Ui.Foam, Ui.TL, 40, -120, 780, 80, TextAlignmentOptions.TopLeft); cardG.alpha = 0;
            banner = Ui.Box(Root, "Banner", Ui.CC, 0, 230, 1500, 200); bannerG = banner.gameObject.AddComponent<CanvasGroup>(); title = Ui.Text(banner, "", 88, Ui.Glow, Ui.TC, 0, 0, 1500, 110, TextAlignmentOptions.Center, true); sub = Ui.Text(banner, "", 33, Ui.Foam, Ui.TC, 0, -108, 1300, 90, TextAlignmentOptions.Top); Shade(title); Shade(sub); bannerG.alpha = 0;
            hintBox = Ui.Box(Root, "Hint", Ui.BC, -40, 64, 860, 84); hintBox.Paint(Ui.Abyss.A(.70f), 42); hintG = hintBox.gameObject.AddComponent<CanvasGroup>(); hint = Ui.Text(hintBox, "", 30, Ui.Foam, Ui.CC, 0, 0, 840, 80, TextAlignmentOptions.Center); hintG.alpha = 0;
        }
        void Shade(TextMeshProUGUI t) { t.fontSharedMaterial = t.font == Cat.display ? Cat.displayShade : Cat.textShade; t.UpdateMeshPadding(); }
        public override void Refresh() { shownHearts = shownDepth = shownSize = -1; findsNow = null; queue.Clear(); cardT = hintT = 0; cardG.alpha = hintG.alpha = bannerG.alpha = ringA = 0; }
        public void Found(DeepSpecies s) { queue.Enqueue(s); }
        public void Warn(string s) => Hint(null, s, 3.2f);
        public void Banner(string a, string b, float total = 3.8f) { title.Say(a); sub.Say(b); Tweens.Run(banner, total, k => { float t = k * total; bannerG.alpha = Mathf.Min(Mathf.Clamp01(t * 2), Mathf.Clamp01((total - t) * 1.6f)); banner.localScale = Vector3.one * Mathf.Lerp(.96f, 1, Ui.Out(Mathf.Clamp01(t))); }); }
        public void Hint(string key, string text, float hold = 5) { if (key != null) { if (Save.seenHints.Contains(key) || hintT > 0) return; Save.seenHints.Add(key); } else if (hintT > 1) return; hint.Say(text); var want = hint.GetPreferredValues(hint.text, 860, 0); hint.rectTransform.sizeDelta = new Vector2(880, want.y + 20); hintBox.sizeDelta = new Vector2(Mathf.Min(860, want.x) + 84, Mathf.Max(80, want.y + 38)); hintT = hold; }
        public override void Tick()
        {
            float dt = Time.unscaledDeltaTime; var d = D; Ui.KeepSides = true; if (shownHearts != d.Hearts * 10 + d.MaxHearts) { shownHearts = d.Hearts * 10 + d.MaxHearts; Ui.Clear(hearts); for (int i = 0; i < d.MaxHearts; i++) Ui.Icon(hearts, Cat.heart, i < d.Hearts ? Ui.Threat : Ui.Abyss.A(.55f), Ui.CL, i * 58, 0, 46); } Ui.KeepSides = false;
            light.Set(d.HeroLight); light.Fill.color = d.HeroLight < .2f ? Color.Lerp(Ui.Threat, Ui.Ember, .5f + .5f * Mathf.Sin(Time.unscaledTime * 6)) : Ui.Ember; int m = d.Metres; if (m != shownDepth) { shownDepth = m; depth.Say(Loc.F("{0} m", m)); }
            grown.Set(DeepMeals.Toward(d.Grown)); if (d.Size != shownSize) { shownSize = d.Size; sizeText.Say(Loc.F("Size {0}", shownSize + 1)); }
            string f = d.Carried.Count > 0 ? Loc.F(d.Zone == 0 ? "Carrying {0}. Safe above 260 m" : "Carrying {0}. Safe in the bell, 2460 m", d.Carried.Count) : Loc.F("{0} of {1} found", Save.deepFound.Count, d.Cat.species.Length); if (f != findsNow) finds.Say(findsNow = f); dashRing.fillAmount = d.HeroLight; dashIcon.color = Ui.Foam.A(d.HeroLight > .06f ? 1 : .35f); pulseIcon.color = Ui.Foam.A(d.HeroLight > .12f ? 1 : .35f);
            noiseG.alpha = Mathf.MoveTowards(noiseG.alpha, d.Zone == 1 ? 1 : 0, dt * 3); noise.Set(d.Noise); noise.Fill.color = d.Noise > .5f ? Color.Lerp(Ui.Ember, Ui.Threat, d.Noise * 2 - 1) : Color.Lerp(Ui.Lume, Ui.Ember, d.Noise * 2); bool now = d.Zone == 1 && d.Hunter.Hunting; if (now != heard) { heard = now; noiseText.Say(now ? "It hears you" : "Noise"); noiseText.color = now ? Ui.Threat : Ui.Foam; }
            stick.gameObject.SetActive(d.Input.StickActive); if (d.Input.StickActive) { stick.position = d.Input.Origin; knob.anchoredPosition = Vector2.ClampMagnitude((d.Input.Knob - d.Input.Origin) * (canvas.rect.height / Screen.height), 100); }
            var cam = Camera.main; bool on = d.WatchDef != null && d.WatchProgress > .02f && d.State == DeepState.Diving; if (on) { var v = cam.WorldToScreenPoint(d.WatchAt); if (v.z > 0) { ring.position = new Vector3(Mathf.Clamp(v.x, Screen.width * .12f, Screen.width * (v.y < Screen.height * .36f ? .68f : .87f)), Mathf.Clamp(v.y, Screen.height * .2f, Screen.height * .78f), 0); ringFill.fillAmount = d.WatchProgress; } } ringA = Mathf.MoveTowards(ringA, on ? 1 : 0, dt * 5); ringG.alpha = ringA;
            if (cardT <= 0 && queue.Count > 0) { var s = queue.Dequeue(); cardName.Say(s.name); cardFact.Say(s.fact); cardT = 6.4f; hintT = Mathf.Min(hintT, .2f); } cardT -= dt; cardG.alpha = Mathf.MoveTowards(cardG.alpha, cardT > .4f ? 1 : 0, dt * 4); card.anchoredPosition = new Vector2(card.anchoredPosition.x, Mathf.Lerp(30, 56, cardG.alpha)); if (cardT < 0) hintT -= dt; hintG.alpha = Mathf.MoveTowards(hintG.alpha, hintT > 0 && cardG.alpha < .05f ? 1 : 0, dt * 4);
            var q = d.Hunter; bool warn = q.Striking && d.Swimming; if (warn) { var l = cam.transform.InverseTransformPoint(q.B.Pos); var v = cam.WorldToViewportPoint(q.B.Pos); bool seen = v.z > 0 && v.x > .06f && v.x < .94f && v.y > .06f && v.y < .94f; warn = !seen; if (warn) { var dir = new Vector2(l.x, l.y).normalized; if (dir == Vector2.zero) dir = Vector2.down; var h = canvas.rect.size * .5f - new Vector2(150, 110); float s = Mathf.Min(h.x / Mathf.Max(.01f, Mathf.Abs(dir.x)), h.y / Mathf.Max(.01f, Mathf.Abs(dir.y))); threat.anchoredPosition = dir * s; threat.localScale = Vector3.one * (1 + .14f * Mathf.Sin(Time.unscaledTime * 14)); } } threat.gameObject.SetActive(warn);
        }
    }

    public sealed class DeepPause : Screen_
    {
        readonly TextMeshProUGUI note, lead;
        public DeepPause(App a, Transform p) : base(a, p, "DeepPause")
        {
            Scrim(.66f); var b = Panel(Ui.CC, 0, 0, 720, 800, .95f); Ui.Text(b, "Paused", 74, Ui.Glow, Ui.TC, 0, -44, 640, 90, TextAlignmentOptions.Center, true); note = Ui.Text(b, "", 27, Ui.Mist, Ui.TC, 0, -140, 620, 70, TextAlignmentOptions.Center); Ui.Button(b, "Keep swimming", Ui.Style.Primary, Ui.TC, 0, -226, 500, 112, Resume); Ui.Button(b, "Settings", Ui.Style.Quiet, Ui.TC, 0, -362, 500, 92, () => app.Open(app.Settings)); Ui.Button(b, "End the dive", Ui.Style.Quiet, Ui.TC, 0, -474, 500, 92, () => { Hide(); Time.timeScale = 1; app.Deep.Finish(); });
            Ui.Box(b, "Rule", Ui.TC, 0, -598, 620, 2).Paint(Ui.Mist.A(.25f)); Ui.Icon(b, app.DeepCat.page, Ui.Ember, Ui.TL, 50, -628, 44); lead = Ui.Text(b, "", 27, Ui.Foam, Ui.TL, 116, -620, 560, 140, TextAlignmentOptions.TopLeft);
        }
        public void Resume() { Hide(); app.Deep.Pause(false); }
        public override void Refresh() { note.Say(app.Deep.Carried.Count == 0 && app.Deep.Meal <= 0 ? "" : app.Deep.InSafeWater ? "You are in safe water. Your finds will be kept." : "End now and the finds you carry are lost."); lead.Say(DeepStory.Lead); }
    }

    /// <summary>A page of the captain's log, held up to your own light.</summary>
    public sealed class DeepPage : Screen_
    {
        readonly RectTransform sheet; DeepStory.Page page;
        public DeepPage(App a, Transform p) : base(a, p, "DeepPage") { Scrim(.58f); sheet = Ui.Box(Root, "Sheet", Ui.CC, 0, 40, 1120, 780); Ui.Button(Root, "Keep swimming", Ui.Style.Primary, Ui.BC, 0, 44, 460, 108, Close); }
        public void For(DeepStory.Page p) { page = p; app.DeepHud.Hide(); Show(); }
        public void Close() { Hide(); app.DeepHud.Show(); app.Deep.Done(); }
        public override void Refresh() { if (page != null) Draw(sheet, page, System.Array.IndexOf(DeepStory.Pages, page)); }
        /// <summary>The book shows the same sheet.</summary>
        public static void Draw(RectTransform on, DeepStory.Page p, int i)
        {
            Ui.Clear(on); float w = on.sizeDelta.x; var paper = Ui.Fill(on, "Paper"); paper.Paint(new Color(.955f, .890f, .735f), 26); var ink = new Color(.16f, .10f, .07f); Ui.Text(on, Loc.T(p.date), 28, ink.A(.62f), Ui.TL, 64, -46, w * .5f, 40); Ui.Text(on, Loc.F("Page {0} of {1}", i + 1, DeepStory.Pages.Length), 28, ink.A(.62f), Ui.TR, -64, -46, w * .4f, 40, TextAlignmentOptions.Right); Ui.Text(on, p.title, 66, ink, Ui.TL, 62, -92, w - 124, 90, TextAlignmentOptions.Left, true);
            var t = Ui.Text(on, p.text, 36, ink, Ui.TL, 64, -200, w - 128, 380, TextAlignmentOptions.TopLeft); t.lineSpacing = 12; t.enableAutoSizing = true; t.fontSizeMin = 26; t.fontSizeMax = 36; Ui.Box(on, "Rule", Ui.BC, 0, 172, w - 128, 2).Paint(ink.A(.25f)); Ui.Icon(on, Ui.Cat.deep.page, new Color(.62f, .25f, .08f), Ui.BL, 64, 88, 48); Ui.Text(on, p.next, 30, new Color(.50f, .20f, .07f), Ui.BL, 134, 40, w - 210, 122, TextAlignmentOptions.Left);
        }
    }

    public sealed class DeepEnd : Screen_
    {
        readonly TextMeshProUGUI head, line, list; readonly RectTransform xp;
        public DeepEnd(App a, Transform p) : base(a, p, "DeepEnd") { Scrim(.62f); var b = Panel(Ui.CC, 0, 0, 900, 720, .94f); head = Ui.Text(b, "", 78, Ui.Glow, Ui.TC, 0, -52, 840, 96, TextAlignmentOptions.Center, true); line = Ui.Text(b, "", 31, Ui.Foam, Ui.TC, 0, -160, 800, 90, TextAlignmentOptions.Center); list = Ui.Text(b, "", 36, Ui.Lume, Ui.TC, 0, -256, 800, 180, TextAlignmentOptions.Center); xp = Ui.Box(b, "Gain", Ui.TC, 0, -460, 640, 48); list.enableAutoSizing = true; list.fontSizeMin = 24; list.fontSizeMax = 36; Ui.Button(b, "Dive again", Ui.Style.Primary, Ui.BC, -216, 60, 400, 116, () => app.DiveDeep()); Ui.Button(b, "Book of the Deep", Ui.Style.Quiet, Ui.BC, 216, 72, 380, 92, () => app.OpenBook(app.DeepGate)); Ui.Round(Root, Cat.back, Ui.TL, 48, -40, 96, () => app.GateDeep()); }
        public void Fill(bool caught) { Ui.Clear(xp); ProfileScreen.Line(xp, Ui.CC, 0, 0, Profile.LastGain); var d = app.Deep; head.Say(caught ? "The dark kept you" : "Back to the light"); int lost = d.Carried.Count(x => !Save.deepFound.Contains(x)); string deep = Loc.F("Deepest point: {0} m", (int)d.Deepest); line.Say(lost > 0 ? deep + "\n" + Loc.F("Finds lost: {0}. They are still down there.", lost) : deep); list.Say(d.Kept.Count > 0 ? string.Join(Loc.Arabic ? "، " : ", ", d.Kept.Distinct().Select(x => Loc.T(d.Cat.Get(x).name))) : ""); }
    }
}
