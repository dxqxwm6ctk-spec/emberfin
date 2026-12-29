using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Lumivore
{
    /// <summary>The door to the open sea: alone, with a new team, or with a friend's code.</summary>
    public sealed class ArenaGate : Screen_
    {
        readonly TextMeshProUGUI name, best, crowns, note, writeText; readonly RectTransform crownBox; readonly GameObject another; string typed; bool typing; TouchScreenKeyboard touch; readonly GameObject noteBox; public string Note;
        public ArenaGate(App a, Transform p) : base(a, p, "ArenaGate")
        {
            Ui.Round(Root, Cat.back, Ui.TL, 48, -40, 96, () => { Write(false); app.Home_(); }); var c = Ui.Box(Root, "Column", Ui.CL, 110, -20, 860, 760); Ui.Text(c, "Open sea", 150, Ui.Glow, Ui.TL, -4, 0, 960, 170, TextAlignmentOptions.Left, true);
            Ui.Text(c, "Every fish here is someone. Eat the small, flee the big, and leap out of the water when nothing else will save you.", 34, Ui.Foam, Ui.TL, 0, -196, 800, 140, TextAlignmentOptions.TopLeft);
            var n = Ui.Box(c, "Name", Ui.TL, 0, -338, 788, 92); n.Paint(Ui.Abyss.A(.64f), 46, null, true); Ui.Tappable(n, () => Write(true)); Ui.Text(n, "Your name", 24, Ui.Lume, Ui.TL, 40, -12, 300, 32); name = Ui.Text(n, "", 34, Ui.Glow, Ui.TL, 40, -42, 390, 44, TextAlignmentOptions.Left, true); name.textWrappingMode = TextWrappingModes.NoWrap; another = Ui.Button(n, "Another", Ui.Style.Quiet, Ui.CR, -10, 0, 170, 72, () => { ArenaNames.Roll(); Refresh(); }).gameObject; writeText = Ui.Button(n, "Write", Ui.Style.Quiet, Ui.CR, -190, 0, 150, 72, () => Write(!typing)).GetComponentInChildren<TextMeshProUGUI>();
            Ui.Button(c, "Swim", Ui.Style.Primary, Ui.TL, 0, -458, 400, 124, () => { Write(false); app.JoinArena(ArenaMode.Solo); }); best = Ui.Text(c, "", 30, Ui.Lume, Ui.TL, 428, -500, 420, 44); crownBox = Ui.Box(c, "Crowns", Ui.TL, 428, -520, 300, 60); Ui.Icon(crownBox, Cat.crown, Color.white, Ui.CL, 0, 2, 60); crowns = Ui.Text(crownBox, "", 36, Ui.Ember, Ui.CL, 74, 0, 200, 50, TextAlignmentOptions.Left, true);
            Ui.Button(c, "Make a team", Ui.Style.Quiet, Ui.TL, 0, -608, 380, 92, () => { Write(false); app.JoinArena(ArenaMode.Create); }); Ui.Button(c, "I have a code", Ui.Style.Quiet, Ui.TL, 408, -608, 380, 92, () => { Write(false); app.Open(app.ArenaCode); });
            var b = Ui.Box(Root, "Note", Ui.BR, -64, 64, 640, 150); b.Paint(Ui.Abyss.A(.82f), 40); note = Ui.Text(b, "", 32, Ui.Ember, Ui.CC, 0, 0, 570, 130, TextAlignmentOptions.Center); noteBox = b.gameObject;
        }
        /// <summary>Starts or ends typing. A phone brings up its own keyboard; a computer types straight into the box.</summary>
        void Write(bool on, bool keep = true)
        {
            if (on == typing) return; typing = Controls.Typing = on;
            if (on) { typed = Save.arenaName ?? ""; if (Application.isMobilePlatform) touch = TouchScreenKeyboard.Open(typed, TouchScreenKeyboardType.Default, false, false, false, false, Loc.T("Your name"), ArenaNames.Max); else if (UnityEngine.InputSystem.Keyboard.current != null) UnityEngine.InputSystem.Keyboard.current.onTextInput += Letter; }
            else { if (UnityEngine.InputSystem.Keyboard.current != null) UnityEngine.InputSystem.Keyboard.current.onTextInput -= Letter; if (touch != null) { touch.active = false; touch = null; } Controls.Use(); if (keep) ArenaNames.Type(typed); }
            another.SetActive(!on); writeText.Say(on ? "Done" : "Write"); Refresh();
        }
        void Letter(char c) { if (!char.IsControl(c)) typed = ArenaNames.Clean(typed + c, true); }
        public override void Tick()
        {
            if (!typing) return; var kb = UnityEngine.InputSystem.Keyboard.current;
            if (touch != null) { typed = ArenaNames.Clean(touch.text, true); if (touch.status != TouchScreenKeyboard.Status.Visible) { Write(false, touch.status != TouchScreenKeyboard.Status.Canceled); return; } }
            else if (kb != null) { if (kb.backspaceKey.wasPressedThisFrame && typed.Length > 0) typed = typed[..^1]; if (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame) { Write(false); return; } if (kb.escapeKey.wasPressedThisFrame) { Write(false, false); return; } }
            name.Say(typed + (Time.unscaledTime % 1 < .55f ? "_" : " "), true);
        }
        public override void Refresh() { name.Say(ArenaNames.Mine, true); best.Say(Save.arenaBest > 0 ? Loc.F("Best {0:N0}", Save.arenaBest) : ""); bool won = Save.arenaCrowns > 0; best.rectTransform.anchoredPosition = new Vector2(best.rectTransform.anchoredPosition.x, won ? -472 : -500); crownBox.gameObject.SetActive(won); crowns.Say(Save.arenaCrowns.ToString()); noteBox.SetActive(!string.IsNullOrEmpty(Note)); if (noteBox.activeSelf) note.Say(Note); }
    }

    /// <summary>Five digits on big keys. The fifth one joins.</summary>
    public sealed class ArenaCode : Screen_
    {
        readonly TextMeshProUGUI[] slots = new TextMeshProUGUI[5]; string typed = "";
        public ArenaCode(App a, Transform p) : base(a, p, "ArenaCode")
        {
            Scrim(.62f); Ui.Round(Root, Cat.back, Ui.TL, 48, -40, 96, () => app.GateArena()); Ui.Text(Root, "Your friend's code", 72, Ui.Glow, Ui.TC, 0, -64, 1200, 90, TextAlignmentOptions.Center, true); Ui.KeepSides = true;
            for (int i = 0; i < 5; i++) { var b = Ui.Box(Root, "Slot", Ui.TC, (i - 2) * 142, -186, 124, 150); b.Paint(Ui.Abyss.A(.78f), 32); slots[i] = Ui.Text(b, "", 92, Ui.Glow, Ui.CC, 0, 0, 120, 120, TextAlignmentOptions.Center, true); }
            for (int i = 0; i < 12; i++) { if (i == 9) continue; string k = i == 10 ? "0" : i == 11 ? "" : (i + 1).ToString(); var b = Ui.Button(Root, k, Ui.Style.Quiet, Ui.TC, (i % 3 - 1) * 236, -386 - i / 3 * 146, 216, 126, () => Press(k)); if (i == 11) Ui.Icon(b.transform, Cat.back, Ui.Foam, Ui.CC, 0, 0, 52); else { var t = b.GetComponentInChildren<TextMeshProUGUI>(); t.fontSize = 60; t.font = Cat.display; } } Ui.KeepSides = false;
        }
        public void Press(string k) { if (k == "") { if (typed.Length > 0) typed = typed[..^1]; } else if (typed.Length < 5) typed += k; Draw(); if (typed.Length == 5) app.JoinArena(ArenaMode.Join, int.Parse(typed)); }
        void Draw() { for (int i = 0; i < 5; i++) slots[i].text = i < typed.Length ? typed[i].ToString() : ""; }
        public override void Refresh() { typed = ""; Draw(); }
        public override void Tick() { var kb = UnityEngine.InputSystem.Keyboard.current; if (kb == null) return; for (int i = 0; i < 10; i++) if (kb[UnityEngine.InputSystem.Key.Digit1 + i].wasPressedThisFrame || kb[UnityEngine.InputSystem.Key.Numpad0 + (i + 1) % 10].wasPressedThisFrame) { Press(((i + 1) % 10).ToString()); return; } if (kb.backspaceKey.wasPressedThisFrame) Press(""); }
    }

    /// <summary>Shown while the line opens. A free server sleeps when the sea is empty, so the wait says what it is.</summary>
    public sealed class ArenaWait : Screen_
    {
        readonly TextMeshProUGUI head, line; readonly RectTransform ring;
        public ArenaWait(App a, Transform p) : base(a, p, "ArenaWait") { Scrim(.62f); ring = Ui.Box(Root, "Ring", Ui.CC, 0, 170, 190, 190); var i = ring.Paint(Ui.Ember, 0, Cat.ring); i.type = Image.Type.Filled; i.fillMethod = Image.FillMethod.Radial360; i.fillAmount = .28f; Ui.Icon(Root, Cat.dash, Ui.Glow, Ui.CC, 0, 170, 84); head = Ui.Text(Root, "", 64, Ui.Glow, Ui.CC, 0, 0, 1400, 84, TextAlignmentOptions.Center, true); line = Ui.Text(Root, "", 34, Ui.Foam, Ui.CC, 0, -96, 1000, 100, TextAlignmentOptions.Center); Ui.Button(Root, "Cancel", Ui.Style.Quiet, Ui.CC, 0, -240, 320, 92, () => app.LeaveArena()); }
        public override void Tick() { ring.Rotate(0, 0, -Time.unscaledDeltaTime * 210); float t = Time.unscaledTime - app.Arena.Since; bool slow = t > 5; head.Say(slow ? "Waking the sea" : "Swimming out"); line.Say(slow ? Loc.F("The first one in waits a little, up to a minute. {0}", Ui.Time(t)) : ""); }
        public override void Refresh() => Tick();
    }

    /// <summary>The waiting room of a team: the code to pass on, who has come, and the leader's button that takes everyone in together.</summary>
    public sealed class ArenaTeam : Screen_
    {
        readonly TextMeshProUGUI code, line; readonly RectTransform seats; readonly Button go, copy; readonly TextMeshProUGUI copyText; readonly GameObject laws; readonly Button match; const int Seats = 6;
        public ArenaTeam(App a, Transform p) : base(a, p, "ArenaTeam")
        {
            Scrim(.5f); Ui.Round(Root, Cat.back, Ui.TL, 48, -40, 96, () => app.LeaveArena()); Ui.Text(Root, "Your team", 64, Ui.Glow, Ui.TC, 0, -50, 900, 84, TextAlignmentOptions.Center, true);
            var b = Ui.Box(Root, "Code", Ui.TC, 0, -154, 860, 230); b.Paint(Ui.Abyss.A(.80f), 48); Ui.Text(b, "Send this code to your friends", 30, Ui.Lume, Ui.TC, 0, -22, 800, 40, TextAlignmentOptions.Center); code = Ui.Text(b, "", 124, Ui.Ember, Ui.CC, -110, -26, 560, 140, TextAlignmentOptions.Center, true); copy = Ui.Button(b, "Copy", Ui.Style.Quiet, Ui.CR, -44, -26, 210, 92, () => { GUIUtility.systemCopyBuffer = app.Arena.Code.ToString(); copyText.Say("Copied"); Tweens.Run("copied", 1.6f, _ => { }, 0, () => { if (copyText) copyText.Say("Copy"); }); }); copyText = copy.GetComponentInChildren<TextMeshProUGUI>(); laws = Ui.Button(Root, "Sea rules", Ui.Style.Quiet, Ui.TR, -48, -44, 300, 88, () => app.ArenaLawBook.Show()).gameObject;
            match = Ui.Button(Root, "Team against team", Ui.Style.Quiet, Ui.BL, 48, 124, 400, 104, () => { var l = app.Arena.NextLaws; l.versus = !l.versus; l.own = l.versus; app.Arena.Ask(l); });
            seats = Ui.Box(Root, "Seats", Ui.TC, 0, -424, 1500, 330); go = Ui.Button(Root, "Everyone in", Ui.Style.Primary, Ui.BC, 0, 118, 460, 124, () => app.Arena.Go()); line = Ui.Text(Root, "", 32, Ui.Foam, Ui.BC, 0, 52, 1200, 46, TextAlignmentOptions.Center);
        }
        public override void Refresh()
        {
            var s = app.Arena; if (!s) return; code.Say(s.Code.ToString()); bool may = s.Leader || s.TeamStarted; go.gameObject.SetActive(may); laws.SetActive(s.HasLaws); bool vs = s.Laws.versus && s.HasLaws, dry = !s.TeamStarted; match.gameObject.SetActive(s.HasLaws && s.Leader && dry); match.GetComponentInChildren<TextMeshProUGUI>().Say(vs ? "All on one team" : "Team against team"); line.Say(s.OwnFull ? "Every private sea is taken. Try again soon, or swim with everyone." : vs && dry ? "Two sides, 2 v 2 or 3 v 3. Tap a free place to change sides." : s.Laws.friends && !s.TeamStarted && s.Mates.Count > 1 ? "Careful: friends can eat each other." : s.Leader && !s.TeamStarted ? s.Mates.Count > 1 ? "You all dive together and never eat each other." : "You can wait for them, or they can follow you in." : s.TeamStarted ? "Your team is already swimming." : "The leader takes everyone in."); go.GetComponentInChildren<TextMeshProUGUI>().Say(s.TeamStarted ? "Swim" : "Everyone in");
            Ui.Clear(seats); bool red = false; foreach (var x in s.Mates) if (x.me) red = x.red; var who = new int[Seats]; for (int i = 0; i < Seats; i++) who[i] = vs || i >= s.Mates.Count ? -1 : i; if (vs) { int a = 0, z = Seats / 2; for (int i = 0; i < s.Mates.Count; i++) if (s.Mates[i].red != red ? z < Seats : a < Seats / 2) who[s.Mates[i].red != red ? z++ : a++] = i; } // your own side is always the blue one, here and in the water
            for (int i = 0; i < Seats; i++)
            {
                var r = Ui.Box(seats, "Seat", Ui.TL, vs ? i * 246 + (i < Seats / 2 ? -14 : 14) : i * 252, 0, 240, 300); bool on = who[i] >= 0, there = i >= Seats / 2, cross = vs && dry && !on && there; var tint = vs ? Color.Lerp(Ui.Trench, there ? Ui.Threat : Ui.Tide, .5f) : Ui.Trench; r.Paint(tint.A(on ? .88f : .42f), 36, null, cross); if (cross) Ui.Tappable(r, () => s.Cross()); if (!on) { Ui.Text(r, "+", 90, Ui.Mist.A(.6f), Ui.CC, 0, 0, 200, 120, TextAlignmentOptions.Center); continue; }
                var m = s.Mates[who[i]]; if (m.level > 0) ProfileScreen.Badge(r, Ui.TR, -12, -12, 58, m.level); Ui.Icon(r, Cat.heroes[m.hero].species.portrait, Color.white, Ui.TC, 0, -18, 160); Ui.Text(r, "", 27, m.me ? Ui.Lume : Ui.Glow, Ui.TC, 0, -180, 220, 72, TextAlignmentOptions.Center).Say(m.name, true); Ui.Text(r, m.leader ? "Leader" : m.swimming ? "Swimming" : "Ready", 24, m.leader ? Ui.Ember : Ui.Mist, Ui.BC, 0, 14, 220, 34, TextAlignmentOptions.Center);
            }
        }
    }

    public sealed class ArenaHud : Screen_
    {
        readonly RectTransform canvas, stick, knob, board, hintBox, sayBox, lostBox; readonly TextMeshProUGUI score, place, clock, hint, say, lost, team; readonly RectTransform placeBox, clockBox, radar, kingDot, sidesBox, boostBox; readonly Image boostRing; readonly TextMeshProUGUI boostText; readonly TextMeshProUGUI ours, theirs; readonly Image kingGlow, radarRim; readonly TextMeshProUGUI away; Vector2 kingAt; int kingWas; readonly Image[] crowns = new Image[6]; int ticked; readonly TextMeshProUGUI[] names = new TextMeshProUGUI[6], scores = new TextMeshProUGUI[6]; readonly GameObject[] rows = new GameObject[6]; readonly CanvasGroup hintG, sayG, lostG; readonly Image lightRing, dashIcon, flash; readonly List<(RectTransform r, Image face)> arrows = new(); float hintT, sayT; int shown; readonly Queue<(string key, string text)> hints = new(); readonly Queue<string> news = new();
        public ArenaHud(App a, Transform p, RectTransform canvasRoot) : base(a, p, "ArenaHud")
        {
            Ui.KeepSides = true; canvas = canvasRoot; var fr = Ui.Fill(Root, "Flash", -300); flash = fr.Paint(Ui.Threat.A(0), 0, Cat.vignette); flash.preserveAspect = false; stick = Ui.Box(Root, "Stick", Ui.BL, 0, 0, 270, 270); stick.pivot = Ui.CC; stick.Paint(Ui.Foam.A(.20f), 0, Cat.ring); knob = Ui.Box(stick, "Knob", Ui.CC, 0, 0, 104, 104); knob.Paint(Ui.Foam.A(.42f), 0, Cat.disc);
            score = Ui.Text(Root, "0", 76, Ui.Glow, Ui.TC, 0, -26, 600, 90, TextAlignmentOptions.Center, true); var pb = Ui.Box(Root, "Place", Ui.TC, 0, -112, 190, 46); pb.Paint(Ui.Abyss.A(.6f), 23); place = Ui.Text(pb, "", 28, Ui.Foam, Ui.CC, 0, 0, 190, 40, TextAlignmentOptions.Center); Shade(score); Shade(place); placeBox = pb; clockBox = Ui.Box(Root, "Clock", Ui.TC, -106, -112, 170, 46); clockBox.Paint(Ui.Abyss.A(.6f), 23); clock = Ui.Text(clockBox, "", 30, Ui.Glow, Ui.CC, 0, 0, 170, 40, TextAlignmentOptions.Center); Shade(clock); Ui.Round(Root, Cat.pause, Ui.TL, 48, -30, 96, () => app.ArenaLeave.Show()); team = Ui.Text(Root, "", 28, Ui.Lume, Ui.TL, 166, -58, 420, 40); Shade(team);
            board = Ui.Box(Root, "Board", Ui.TR, -48, -30, 400, 250); board.Paint(Ui.Abyss.A(.50f), 32); for (int i = 0; i < 6; i++) { var r = Ui.Box(board, "Row", Ui.TL, 0, -14 - i * 37, 400, 36); rows[i] = r.gameObject; crowns[i] = Ui.Icon(r, Cat.crown, Color.white, Ui.TL, 12, -3, 30); names[i] = Ui.Text(r, "", 24, Ui.Foam, Ui.TL, 48, 0, 240, 36); names[i].textWrappingMode = TextWrappingModes.NoWrap; scores[i] = Ui.Text(r, "", 24, Ui.Foam, Ui.TR, -24, 0, 120, 36, TextAlignmentOptions.Right); }
            var d = Ui.Box(Root, "Dash", Ui.BR, -76, 70, 204, 204); d.Paint(Ui.Trench.A(.55f), 0, Cat.disc, true); var lr = Ui.Fill(d, "Light", -6); lightRing = lr.Paint(Ui.Lume, 0, Cat.ring); lightRing.type = Image.Type.Filled; lightRing.fillMethod = Image.FillMethod.Radial360; lightRing.fillOrigin = 2; dashIcon = Ui.Icon(d, Cat.dash, Ui.Foam, Ui.CC, 0, 0, 92); d.gameObject.AddComponent<DownButton>().Down = () => Game.Input.PressDash(); d.gameObject.AddComponent<PressFeel>();
            for (int i = 0; i < 5; i++) { var r = Ui.Box(Root, "Mate", Ui.CC, 0, 0, 92, 92); r.Paint(Ui.Lume.A(.85f), 0, Cat.disc); var inner = Ui.Fill(r, "In", 6); inner.Paint(Ui.Trench, 0, Cat.disc); arrows.Add((r, Ui.Icon(r, Cat.star, Color.white, Ui.CC, 0, 0, 72))); r.gameObject.SetActive(false); }
            radar = Ui.Box(Root, "Radar", Ui.BC, 0, 50, 184, 184); radar.Paint(Ui.Abyss.A(.62f), 0, Cat.disc); radarRim = Ui.Fill(radar, "Rim", -4).Paint(Ui.Ember.A(.8f), 0, Cat.ring); Ui.Box(radar, "Mid", Ui.CC, 0, 0, 100, 100).Paint(Ui.Foam.A(.16f), 0, Cat.ring); Ui.Box(radar, "Me", Ui.CC, 0, 0, 16, 16).Paint(Ui.Lume, 0, Cat.disc);
            kingDot = Ui.Box(radar, "King", Ui.CC, 0, 0, 50, 50); kingGlow = Ui.Fill(kingDot, "Glow", 0).Paint(Ui.Ember, 0, Cat.disc); Ui.Icon(kingDot, Cat.crown, Color.white, Ui.CC, 0, 1, 36); var ab = Ui.Box(radar, "Away", Ui.BC, 0, -26, 116, 44); ab.Paint(Ui.Abyss.A(.92f), 22); away = Ui.Text(ab, "", 28, Ui.Glow, Ui.CC, 0, 0, 116, 40, TextAlignmentOptions.Center); radar.gameObject.SetActive(false);
            boostBox = Ui.Box(Root, "Boost", Ui.BR, -108, 300, 140, 140); boostBox.Paint(Ui.Abyss.A(.7f), 0, Cat.disc); boostRing = Ui.Fill(boostBox, "Left", -5).Paint(Ui.Lume, 0, Cat.ring); boostRing.type = Image.Type.Filled; boostRing.fillMethod = Image.FillMethod.Radial360; boostRing.fillOrigin = 2; boostText = Ui.Text(boostBox, "", 54, Ui.Glow, Ui.CC, 0, 0, 130, 70, TextAlignmentOptions.Center, true); boostBox.gameObject.SetActive(false);
            sidesBox = Ui.Box(Root, "Sides", Ui.TC, 0, -168, 404, 58); sidesBox.Paint(Ui.Abyss.A(.7f), 29); var ob = Ui.Box(sidesBox, "Ours", Ui.CL, 5, 0, 194, 48); ob.Paint(Ui.Tide, 24); ours = Ui.Text(ob, "", 32, Ui.Glow, Ui.CC, 0, 0, 180, 44, TextAlignmentOptions.Center, true); var tb = Ui.Box(sidesBox, "Theirs", Ui.CR, -5, 0, 194, 48); tb.Paint(Color.Lerp(Ui.Threat, Ui.Abyss, .25f), 24); theirs = Ui.Text(tb, "", 32, Ui.Glow, Ui.CC, 0, 0, 180, 44, TextAlignmentOptions.Center, true); sidesBox.gameObject.SetActive(false);
            hintBox = Ui.Box(Root, "Hint", Ui.BC, 0, 252, 860, 84); hintBox.Paint(Ui.Abyss.A(.72f), 42); hintG = hintBox.gameObject.AddComponent<CanvasGroup>(); hint = Ui.Text(hintBox, "", 30, Ui.Foam, Ui.CC, 0, 0, 1020, 80, TextAlignmentOptions.Center); sayBox = Ui.Box(Root, "Say", Ui.TC, 0, -172, 900, 60); sayG = sayBox.gameObject.AddComponent<CanvasGroup>(); say = Ui.Text(sayBox, "", 36, Ui.Ember, Ui.CC, 0, 0, 900, 60, TextAlignmentOptions.Center, true); Shade(say);
            lostBox = Ui.Box(Root, "Lost", Ui.CC, 0, 150, 760, 90); lostBox.Paint(Ui.Abyss.A(.84f), 45); lostG = lostBox.gameObject.AddComponent<CanvasGroup>(); lost = Ui.Text(lostBox, "", 34, Ui.Ember, Ui.CC, 0, 0, 720, 80, TextAlignmentOptions.Center); hintG.alpha = sayG.alpha = lostG.alpha = 0; Ui.KeepSides = false;
        }
        void Shade(TextMeshProUGUI t) { t.fontSharedMaterial = t.font == Cat.display ? Cat.displayShade : Cat.textShade; t.UpdateMeshPadding(); }
        public void Flash() => flash.color = Ui.Threat.A(.7f);
        public void Say(string s) { if (news.Count < 3) news.Enqueue(s); }
        void Teach(string key, string text) { if (!Save.seenHints.Contains(key)) hints.Enqueue((key, text)); }
        public override void Refresh()
        {
            shown = 0; hintT = sayT = 0; hintG.alpha = sayG.alpha = lostG.alpha = 0; hints.Clear(); news.Clear(); flash.color = Ui.Threat.A(0); Teach("arena_1", "Eat the small fish to grow. Teal is food, red is danger."); Teach("arena_5", "Be the biggest fish when the clock runs out and you win the round."); Teach("arena_6", "The ring below shows how far away the king is. The king has no ring."); Teach("arena_7", "Swim into a floating x2, x3, x5 or x10 and you grow faster for a while."); Teach("arena_2", "A dash uses your light and shrinks you a little."); Teach("arena_3", "Push up at the surface to leap. Nothing can touch you in the air."); Teach("arena_4", "Dash into a big fish's tail to take a bite out of it.");
        }
        public override void Tick()
        {
            var s = app.Arena; float dt = Time.unscaledDeltaTime; if (!s) return; shown = Mathf.CeilToInt(Mathf.Lerp(shown, s.Score, 1 - Mathf.Exp(-dt * 10))); if (s.Me != null) score.text = shown.ToString("N0"); place.Say(s.Rank > 0 ? Loc.F("{0} of {1}", s.Rank, s.Total) : ""); team.Say(s.Code > 0 ? Loc.F("Team {0}", s.Code) : "");
            var bo = s.Boosts; bool up = bo.Times > 1 && bo.Left > 0; if (boostBox.gameObject.activeSelf != up) boostBox.gameObject.SetActive(up); if (up) { var c = ArenaBoosts.Tint(bo.Times); boostRing.color = c; boostRing.fillAmount = bo.Share; boostText.text = "x" + bo.Times; boostText.color = Color.Lerp(c, Color.white, .5f); boostBox.localScale = Vector3.one * (bo.Left < 3 ? 1 + .08f * Mathf.Sin(Time.unscaledTime * 12) : 1); }
            bool vs = s.Laws.versus; if (sidesBox.gameObject.activeSelf != vs) { sidesBox.gameObject.SetActive(vs); sayBox.anchoredPosition = new Vector2(0, vs ? -240 : -172); } if (vs) { ours.text = s.Ours.ToString("N0"); theirs.text = s.Theirs.ToString("N0"); }
            float left = s.Left; bool timed = s.HasRounds && !s.Bell; clockBox.gameObject.SetActive(timed); placeBox.anchoredPosition = new Vector2(timed ? 96 : 0, -112); if (timed) { int sec = Mathf.CeilToInt(left); clock.text = Ui.Time(sec); bool hot = sec <= 30; clock.color = hot ? Ui.Ember : Ui.Glow; clockBox.localScale = Vector3.one * (hot ? 1 + .14f * Mathf.Repeat(left, 1) : 1); if (sec != ticked) { if (ticked > sec) { if (sec == 60) Say(Loc.T("One minute left")); if (sec == 30) Say(Loc.T("Thirty seconds left")); if (sec is > 0 and <= 10) AudioDirector.Play("tap", .7f, sec <= 3 ? 1.5f : 1.1f); } ticked = sec; } }
            bool inTop = false; for (int i = 0; i < 6; i++) { bool own = i == 5 && !inTop && s.Rank > 5 && s.Me != null, on = i < s.Top.Count || own; rows[i].SetActive(on); if (!on) continue; int id = own ? s.Me.id : s.Top[i].id; s.All.TryGetValue(id, out var f); bool me = s.Me != null && id == s.Me.id; inTop |= me; crowns[i].enabled = id == s.King; string n = f?.name ?? ""; names[i].Say(n == "" ? "" : $"{(own ? s.Rank : i + 1)}. {n}", true); scores[i].text = (own ? s.Score : s.Top[i].score).ToString("N0"); names[i].color = scores[i].color = me ? Ui.Ember : s.Seen(f) ? Ui.Lume : s.Foe(f) ? Ui.Threat : Ui.Foam; } board.sizeDelta = new Vector2(400, 28 + 37 * (Mathf.Min(5, s.Top.Count) + (rows[5].activeSelf ? 1 : 0)));
            float light = s.Self.Light; lightRing.fillAmount = light; bool can = light >= ArenaRules.DashCost; lightRing.color = can ? Ui.Lume : Ui.Mist.A(.6f); dashIcon.color = Ui.Foam.A(can ? 1 : .35f); flash.color = flash.color.A(Mathf.MoveTowards(flash.color.a, 0, dt * 1.6f));
            var inp = Game.Input; bool st = inp.StickActive && !app.ArenaBusy; stick.gameObject.SetActive(st); if (st) { float k = canvas.rect.height / Screen.height; stick.position = inp.Origin; knob.anchoredPosition = Vector2.ClampMagnitude((inp.Knob - inp.Origin) * k, 100); }
            Point(s); hintT -= dt; if (hintT < -1.5f && hints.Count > 0) { var (key, text) = hints.Dequeue(); Save.seenHints.Add(key); hint.Say(text); var want = hint.GetPreferredValues(hint.text, 1000, 0); hintBox.sizeDelta = new Vector2(Mathf.Min(1000, want.x) + 84, Mathf.Max(84, want.y + 40)); hintT = 5.5f; } hintG.alpha = Mathf.MoveTowards(hintG.alpha, hintT > 0 ? 1 : 0, dt * 4);
            sayT -= dt; if (sayT <= 0 && news.Count > 0) { say.Say(news.Dequeue(), true); sayT = 1.9f; } sayG.alpha = Mathf.MoveTowards(sayG.alpha, sayT > .25f ? 1 : 0, dt * 5); if (s.Lost) lost.Say("Lost the line. Finding your fish again"); lostG.alpha = Mathf.MoveTowards(lostG.alpha, s.Lost ? 1 : 0, dt * 4);
        }
        /// <summary>Team mates out of sight show as their faces at the edge of the screen. The king is shown nobody.</summary>
        void Point(ArenaSession s)
        {
            int n = 0; var cam = Game.Cam; float w = Root.rect.width * .5f - 80, h = Root.rect.height * .5f - 80; if (s.Me != null && s.King != s.Me.id) foreach (var f in s.All.Values)
            {
                if (n >= arrows.Count || f.id == s.King || !s.Seen(f) || f.body == null) continue; var v = cam.WorldToViewportPoint(new Vector3(f.pos.x, f.pos.y, 0)); if (v.x is > .02f and < .98f && v.y is > .02f and < .98f) continue; var (r, face) = arrows[n++]; r.gameObject.SetActive(true); face.sprite = Cat.heroes[f.hero].species.portrait; r.anchoredPosition = new Vector2(Mathf.Clamp((v.x - .5f) * Root.rect.width, -w, w), Mathf.Clamp((v.y - .5f) * Root.rect.height, v.x > .5f ? -h + 270 : -h + 60, h - 260));
            }
            for (; n < arrows.Count; n++) arrows[n].r.gameObject.SetActive(false);
            Radar(s);
        }
        /// <summary>How far off the king is, and which way: everyone else has it, the king does not. Near distances get more room than far ones.</summary>
        void Radar(ArenaSession s)
        {
            bool on = s.Me != null && !s.Bell && s.King != 0 && s.King != s.Me.id; if (radar.gameObject.activeSelf != on) radar.gameObject.SetActive(on); if (!on) { kingWas = 0; return; }
            var at = s.All.TryGetValue(s.King, out var k) && k.shown ? k.pos : s.KingAt; if (kingWas != s.King) { kingWas = s.King; kingAt = at; } kingAt = Vector2.Lerp(kingAt, at, 1 - Mathf.Exp(-Time.unscaledDeltaTime * 5));
            var to = kingAt - s.Me.pos; float d = to.magnitude; bool near = d < 18 && (k == null || s.Fair(k, true)); kingDot.anchoredPosition = to.normalized * (70 * Mathf.Pow(Mathf.Clamp01(d / 90), .6f)); away.Say(Loc.F("{0} m", Mathf.RoundToInt(d))); var c = near ? Ui.Threat : Ui.Ember; away.color = near ? Ui.Threat : Ui.Glow; radarRim.color = c.A(near ? .65f + .35f * Mathf.Sin(Time.unscaledTime * 9) : .8f); kingGlow.color = c;
        }
    }

    public sealed class ArenaLeave : Screen_
    {
        readonly TextMeshProUGUI code; readonly RectTransform c; readonly GameObject laws; public ArenaLeave(App a, Transform p) : base(a, p, "ArenaLeave") { Scrim(.45f); c = Panel(Ui.CC, 0, 0, 760, 756, .98f); Ui.Text(c, "The sea does not pause", 52, Ui.Glow, Ui.TC, 0, -40, 700, 70, TextAlignmentOptions.Center, true); code = Ui.Text(c, "", 32, Ui.Ember, Ui.TC, 0, -118, 660, 44, TextAlignmentOptions.Center); Ui.Button(c, "Keep swimming", Ui.Style.Primary, Ui.TC, 0, -196, 540, 116, Hide); Ui.Button(c, "Settings", Ui.Style.Quiet, Ui.TC, 0, -342, 540, 92, () => app.Settings.Show()); laws = Ui.Button(c, "Sea rules", Ui.Style.Quiet, Ui.TC, 0, -574, 540, 92, () => app.ArenaLawBook.Show()).gameObject; Ui.Button(c, "Leave the sea", Ui.Style.Quiet, Ui.BC, 0, 90, 540, 92, () => app.LeaveArena()); Ui.Button(c, "Players here", Ui.Style.Quiet, Ui.TC, 0, -458, 540, 92, () => app.ArenaPlayers.Show()); }
        public override void Refresh() { bool on = app.Arena && app.Arena.Code > 0 && app.Arena.HasLaws; laws.SetActive(on); c.sizeDelta = new Vector2(760, on ? 872 : 756); code.Say(app.Arena && app.Arena.Code > 0 ? Loc.F("Team code {0}", app.Arena.Code) : "Others can still eat you"); }
    }

    public sealed class ArenaEnd : Screen_
    {
        readonly RectTransform c; public ArenaEnd(App a, Transform p) : base(a, p, "ArenaEnd") { Scrim(.55f); c = Panel(Ui.CC, 0, 0, 1240, 720, .97f); }
        public override void Refresh()
        {
            var s = app.Arena; Ui.Clear(c); if (!s) return; Ui.Text(c, s.EndBy == null ? "You were eaten" : Loc.F("{0} ate you", s.EndBy), 68, Ui.Glow, Ui.TC, 0, -64, 1160, 90, TextAlignmentOptions.Center, true); Ui.Text(c, s.Laws.own ? "No crowns or records in a private sea." : s.EndRecord ? "A new personal best." : Loc.F("Your best is {0:N0}.", Save.arenaBest), 34, Ui.Foam, Ui.TC, 0, -164, 1000, 50, TextAlignmentOptions.Center);
            Stat(0, s.EndBest.ToString("N0"), "Best score"); Stat(1, s.EndRank.ToString(), "Place"); Stat(2, s.EndEaten.ToString(), "Fish eaten"); Stat(3, Ui.Time(s.EndSeconds), "Time"); var r = Ui.Box(c, "Pearls", Ui.TC, 0, -404, 260, 64); Ui.Icon(r, Cat.pearl, Color.white, Ui.CL, 30, 0, 48); Ui.Text(r, "+" + s.EndPearls, 44, Ui.Glow, Ui.CR, -24, 0, 150, 60, TextAlignmentOptions.Right, true);
            ProfileScreen.Line(c, Ui.TC, 0, -480, s.EndXp); Ui.Button(c, s.Code > 0 ? "Back to the team" : "Swim again", Ui.Style.Primary, Ui.BC, 0, 56, 500, 124, () => s.Go()); Ui.Button(c, "Leave", Ui.Style.Quiet, Ui.BL, 60, 72, 260, 92, () => app.LeaveArena()); Ui.Button(c, "Players here", Ui.Style.Quiet, Ui.BR, -60, 72, 260, 92, () => app.ArenaPlayers.Show());
        }
        void Stat(int i, string v, string n) { float x = (i - 1.5f) * 280; Ui.Text(c, v, 64, Ui.Ember, Ui.TC, x, -246, 270, 80, TextAlignmentOptions.Center, true); Ui.Text(c, n, 28, Ui.Mist, Ui.TC, x, -330, 270, 40, TextAlignmentOptions.Center); }
    }

    /// <summary>The rules of a team's sea. The leader changes them here; everyone else reads them. Nothing counts until the server says so.</summary>
    public sealed class ArenaLawBook : Screen_
    {
        readonly RectTransform c; TextMeshProUGUI note; public ArenaLawBook(App a, Transform p) : base(a, p, "ArenaLawBook") { Scrim(.6f); c = Panel(Ui.CC, 0, 0, 1180, 946, .99f); }
        public override void Refresh()
        {
            Ui.Clear(c); note = null; var s = app.Arena; if (!s) return; var l = s.NextLaws; bool may = s.Leader, dry = !s.TeamStarted; Ui.Text(c, "Sea rules", 56, Ui.Glow, Ui.TL, 60, -40, 700, 70, TextAlignmentOptions.Left, true); Ui.Button(c, "Done", Ui.Style.Primary, Ui.TR, -50, -34, 240, 80, Hide); note = Ui.Text(c, "", 28, Ui.Mist, Ui.TL, 60, -122, 1060, 44, TextAlignmentOptions.Left); Tick();
            Row(0, "Friends eat each other", "Team mates can eat and bite one another.", l.friends, may, v => { l.friends = v; s.Ask(l); });
            Row(2, "A sea of our own", dry ? "Only your team and computer fish. No crowns here." : "This is settled before the team dives.", l.own, may && dry, v => { l.own = v; if (!v) l.versus = false; s.Ask(l); });
            Row(4, "Computer fish hunt you", l.own ? "Turn it off and they leave your team alone." : "Only in a sea of your own.", !l.calm, may && l.own, v => { l.calm = !v; s.Ask(l); });
            var r = Line(5, "Round length", l.own ? "Counts from the next round." : "Only in a sea of your own.", may && l.own); var b = Ui.Box(r, "Lengths", Ui.CR, -28, 0, 456, 76); b.Paint(Ui.Abyss.A(.7f), 38);
            for (int i = 0; i < 3; i++) { int n = i; bool on = l.round == i; var k = Ui.Box(b, "Choice", Ui.CL, 6 + i * 148, 0, 148, 64); k.Paint(on ? Ui.Tide : new Color(0, 0, 0, 0), 32, null, true); Ui.Text(k, Loc.F("{0} min", i == 0 ? 3 : i == 1 ? 5 : 10), 28, on ? Ui.Glow : Ui.Mist, Ui.CC, 0, 0, 146, 50, TextAlignmentOptions.Center); if (!on && may && l.own) Ui.Tappable(k, () => { l.round = n; s.Ask(l); }); }
            Row(1, "See your friends", "Arrows point to them and their names glow.", !l.hidden, may, v => { l.hidden = !v; s.Ask(l); });
            Row(3, "Team against team", dry ? "Split up, 2 v 2 or 3 v 3. The bigger side wins." : "This is settled before the team dives.", l.versus, may && dry, v => { l.versus = v; if (v) l.own = true; s.Ask(l); });
        }
        RectTransform Line(int i, string name, string what, bool on) { var r = Ui.Box(c, "Row", Ui.TC, 0, -186 - i * 124, 1080, 114); r.Paint(Ui.Abyss.A(.55f), 40); Ui.Text(r, name, 36, on ? Ui.Foam : Ui.Mist, Ui.TL, 40, -10, 540, 50); Ui.Text(r, what, 26, Ui.Mist, Ui.TL, 40, -62, i == 5 ? 520 : 780, 40); return r; }
        void Row(int i, string name, string what, bool v, bool on, System.Action<bool> set)
        {
            var r = Line(i, name, what, on); var t = Ui.Box(r, "Toggle", Ui.CR, -36, 0, 124, 64); t.Paint((v ? Ui.Tide : Ui.Abyss).A(on ? 1 : .5f), 32, null, true); Ui.Box(t, "Knob", v ? Ui.CR : Ui.CL, v ? -6 : 6, 0, 52, 52).Paint((v ? Ui.Glow : Ui.Mist).A(on ? 1 : .5f), 0, Cat.disc); Ui.Text(r, v ? "On" : "Off", 26, Ui.Mist, Ui.CR, -176, 0, 90, 60, TextAlignmentOptions.Right); if (on) Ui.Tappable(t, () => set(!v));
        }
        public override void Tick() { var s = app.Arena; if (!s || !note) return; note.color = s.LawsIn > 0 ? Ui.Ember : Ui.Mist; note.Say(s.LawsIn > 0 ? Loc.F("The rules change in {0} seconds", s.LawsIn) : !s.Leader ? "Only the leader can change these." : s.TeamStarted ? "Everyone is told, and a change counts ten seconds later." : "You lead the team, so you set the rules."); }
    }

    /// <summary>Everyone met here who typed their own name. A name can be hidden on this phone, or reported so it goes for everybody.</summary>
    public sealed class ArenaPlayers : Screen_
    {
        readonly RectTransform list; readonly TextMeshProUGUI none; int count = -1;
        public ArenaPlayers(App a, Transform p) : base(a, p, "ArenaPlayers")
        {
            Scrim(.6f); var c = Panel(Ui.CC, 0, 0, 1180, 880, .99f); Ui.Text(c, "Players here", 56, Ui.Glow, Ui.TL, 60, -40, 700, 70, TextAlignmentOptions.Left, true); Ui.Text(c, "Hide a name for yourself, or report it and it goes for everyone once others report it too.", 28, Ui.Mist, Ui.TL, 60, -116, 1060, 76, TextAlignmentOptions.TopLeft); Ui.Button(c, "Done", Ui.Style.Primary, Ui.TR, -50, -34, 240, 80, Hide);
            none = Ui.Text(c, "Nobody here has written their own name.", 32, Ui.Foam, Ui.CC, 0, -40, 900, 60, TextAlignmentOptions.Center); list = Scroll.Make(c, Ui.TC, 0, -204, 1080, 640);
        }
        public override void Refresh()
        {
            Ui.Clear(list); var s = app.Arena; count = s ? s.Met.Count : 0; none.gameObject.SetActive(count == 0); list.sizeDelta = new Vector2(1080, count * 116); list.anchoredPosition = Vector2.zero; if (count == 0) return;
            for (int i = 0; i < count; i++)
            {
                var m = s.Met[i]; bool off = ArenaSession.Hidden(m.name); var r = Ui.Box(list, "Row", Ui.TL, 0, -i * 116, 1080, 104); r.Paint(Ui.Abyss.A(.55f), 34); Ui.Icon(r, Cat.heroes[m.hero].species.portrait, Color.white, Ui.CL, 22, 0, 84); Ui.Text(r, "", 34, off ? Ui.Mist : Ui.Foam, Ui.CL, 128, 0, 420, 50).Say(m.name, true);
                Ui.Button(r, off ? "Show" : "Hide", Ui.Style.Quiet, Ui.CR, -268, 0, 210, 76, () => { s.Hide(m.name, !off); Redraw(); }); var b = Ui.Button(r, m.reported ? "Reported" : "Report", Ui.Style.Quiet, Ui.CR, -22, 0, 230, 76, () => { s.Report(m); Redraw(); }); if (m.reported) Ui.SetEnabled(b, false);
            }
        }
        void Redraw() { var at = list.anchoredPosition; Refresh(); list.anchoredPosition = at; }
        public override void Tick() { if (app.Arena && app.Arena.Met.Count != count) Redraw(); }
    }

    /// <summary>The prize giving between two rounds: three winners on their steps, and how this player did.</summary>
    public sealed class ArenaPodium : Screen_
    {
        readonly RectTransform c; readonly TextMeshProUGUI next; RectTransform[] step = new RectTransform[3]; float shownAt; int popped;
        public ArenaPodium(App a, Transform p) : base(a, p, "ArenaPodium") { Scrim(.86f); c = Ui.Fill(Root, "Card"); next = Ui.Text(Root, "", 34, Ui.Foam, Ui.BC, 0, 60, 900, 48, TextAlignmentOptions.Center); Ui.Button(Root, "Leave", Ui.Style.Quiet, Ui.BL, 60, 48, 240, 84, () => app.LeaveArena()); }
        public override void Refresh()
        {
            var s = app.Arena; Ui.Clear(c); step = new RectTransform[3]; shownAt = Time.unscaledTime; popped = 0; if (!s || s.Winners.Count == 0) return; Ui.Text(c, "", 72, Ui.Glow, Ui.TC, 0, -44, 1500, 96, TextAlignmentOptions.Center, true).Say(s.Laws.versus ? s.Ours == s.Theirs ? Loc.T("A draw") : Loc.F(s.Ours > s.Theirs ? "Your side wins, {0:N0} to {1:N0}" : "The other side wins, {1:N0} to {0:N0}", s.Ours, s.Theirs) : s.BellPlace == 1 ? Loc.T("You win the round") : Loc.F("{0} wins the round", s.Winners[0].name), true); Ui.KeepSides = true;
            for (int i = 0; i < 3 && i < s.Winners.Count; i++)
            {
                var w = s.Winners[i]; float high = i == 0 ? 330 : i == 1 ? 256 : 196, x = i == 0 ? 0 : i == 1 ? -370 : 370, face = i == 0 ? 250 : 200; bool me = i + 1 == s.BellPlace; var r = step[i] = Ui.Box(c, "Step", Ui.BC, x, 232, 350, high + face); r.localScale = Vector3.zero; var b = Ui.Box(r, "Block", Ui.BC, 0, 0, 350, high); bool top = i == 0; b.Paint(top ? Ui.Ember : Color.Lerp(Ui.Trench, Ui.Lume, .12f), 36);
                Ui.Text(b, (i + 1).ToString(), 60, top ? Ui.Abyss : Ui.Mist, Ui.TC, 0, -14, 200, 70, TextAlignmentOptions.Center, true); var n = Ui.Text(b, "", 30, top ? Ui.Abyss : me ? Ui.Ember : Ui.Foam, Ui.TC, 0, -88, 336, 38, TextAlignmentOptions.Center); n.textWrappingMode = TextWrappingModes.NoWrap; n.Say(w.name, true); Ui.Text(b, "", 34, top ? Ui.Abyss : Ui.Glow, Ui.TC, 0, -126, 330, 42, TextAlignmentOptions.Center, true).text = w.score.ToString("N0");
                Ui.Icon(r, Cat.heroes[w.hero].species.portrait, Color.white, Ui.BC, 0, high - face * .20f, face); if (top) Ui.Icon(r, Cat.crown, Color.white, Ui.BC, 34, high + face * .42f, 140);
            }
            Ui.KeepSides = false; var l = Ui.Box(c, "You", Ui.BC, 0, 132, 1000, 70); bool here = s.BellPlace > 0, paid = s.BellPearls > 0; Ui.Text(l, here ? Loc.F("Your place: {0} of {1}", s.BellPlace, s.BellTotal) : Loc.T("The next round is yours to win"), 38, Ui.Lume, Ui.CC, paid ? -200 : 0, 0, 560, 56, TextAlignmentOptions.Center); if (paid) { Ui.Icon(l, Cat.pearl, Color.white, Ui.CC, 112, 0, 50); Ui.Text(l, Loc.F("+{0} experience", s.BellXp), 32, Ui.Lume, Ui.CC, 432, 0, 320, 50, TextAlignmentOptions.Left); Ui.Text(l, "", 42, Ui.Glow, Ui.CC, 212, 0, 130, 56, TextAlignmentOptions.Left, true).text = "+" + s.BellPearls; }
        }
        public override void Tick()
        {
            var s = app.Arena; if (!s) return; next.Say(Loc.F("Next round in {0}", Mathf.CeilToInt(s.Left))); float t = Time.unscaledTime - shownAt;
            for (int i = 0; i < 3; i++) { if (!step[i]) continue; float k = Mathf.Clamp01((t - (2 - i) * .35f - .15f) / .4f); if (k > 0 && (popped & 1 << i) == 0) { popped |= 1 << i; AudioDirector.Play("chain_" + (6 - i * 2), .5f); } k = 1 - k; step[i].localScale = Vector3.one * Mathf.Max(0, 1 - k * k * (1 + 2.4f * k - 2.4f)); }
        }
    }
}
