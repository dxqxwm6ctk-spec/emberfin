using System.Collections;
using System.IO;
using System.Text;
using UnityEngine;

namespace Lumivore
{
    /// <summary>Plays the open sea against a real server. -mode arena -server URL -team solo|create|join -codefile PATH -seconds N; -mode arenaui photographs the screens; -mode arenawake starts before the server does.</summary>
    public static class ArenaBot
    {
        static readonly StringBuilder log = new(); static int bad; static string dir;
        static void Check(string what, bool ok) { if (!ok) bad++; log.AppendLine($"{(ok ? "ok  " : "FAIL")} {what}"); }
        static void Shot(string n) => ScreenCapture.CaptureScreenshot(Path.Combine(dir, n + ".png"));
        static IEnumerator Wait(float s) { for (float t = 0; t < s; t += Time.unscaledDeltaTime) yield return null; }
        static IEnumerator Until(System.Func<bool> f, float most) { for (float t = 0; t < most && !f(); t += Time.unscaledDeltaTime) yield return null; }

        public static IEnumerator Run(App app, string to, string mode)
        {
            UnityEngine.UI.Button Switch(int row) { int n = 0; foreach (Transform t in GameObject.Find("ArenaLawBook").transform.Find("Panel")) if (t.gameObject.activeSelf && t.name == "Row" && n++ == row) return t.Find("Toggle").GetComponent<UnityEngine.UI.Button>(); return null; }
            dir = to; bool laws = PlaytestBot.Arg("laws") == "1"; bool bait = PlaytestBot.Arg("bait") == "1"; string team = PlaytestBot.Arg("team", "solo"), file = PlaytestBot.Arg("codefile"); float secs = float.Parse(PlaytestBot.Arg("seconds", "40")); Vector2 wander = Vector2.zero; float turn = 0; ArenaNames.Type(PlaytestBot.Arg("name")); if (PlaytestBot.Arg("hero") != null) SaveService.Data.hero = int.Parse(PlaytestBot.Arg("hero")); bool rounds = PlaytestBot.Arg("rounds") == "1", crowned = false, far = false, late = false; int rung = 0, crownsHad = SaveService.Data.arenaCrowns; yield return Wait(1.5f); Shot("home"); yield return Wait(.4f); app.GateArena(); yield return Wait(1); Shot("gate"); yield return Wait(.4f);
            if (mode == "arenaui")
            {
                // a real finger on the name button, through the same path as the phone
                UnityEngine.InputSystem.InputSystem.settings.backgroundBehavior = UnityEngine.InputSystem.InputSettings.BackgroundBehavior.IgnoreFocus; var ts = UnityEngine.InputSystem.InputSystem.AddDevice<UnityEngine.InputSystem.Touchscreen>("ArenaTouch");
                IEnumerator Tap(RectTransform r) { Vector2 at = RectTransformUtility.WorldToScreenPoint(null, r.TransformPoint(r.rect.center)); foreach (var ph in new[] { UnityEngine.InputSystem.TouchPhase.Began, UnityEngine.InputSystem.TouchPhase.Ended }) { UnityEngine.InputSystem.InputSystem.QueueStateEvent(ts, new UnityEngine.InputSystem.LowLevel.TouchState { touchId = 1, phase = ph, position = at }); yield return Wait(.12f); } }
                string was = ArenaNames.Mine; var key = GameObject.Find("ArenaGate").transform.Find("Column/Name/Another") as RectTransform; yield return Tap(key); yield return Wait(.3f); string shown = ""; foreach (var tx in key.parent.GetComponentsInChildren<TMPro.TextMeshProUGUI>()) shown += tx.text + " | "; Check($"a tap gives another name: {was} -> {ArenaNames.Mine}, shown {shown}", was != ArenaNames.Mine); Shot("renamed"); yield return Wait(.3f);
                var kb = UnityEngine.InputSystem.InputSystem.AddDevice<UnityEngine.InputSystem.Keyboard>("ArenaKeys"); kb.MakeCurrent(); yield return Wait(.5f); IEnumerator Key(UnityEngine.InputSystem.Key k) { UnityEngine.InputSystem.InputSystem.QueueStateEvent(kb, new UnityEngine.InputSystem.LowLevel.KeyboardState(k)); yield return Wait(.1f); UnityEngine.InputSystem.InputSystem.QueueStateEvent(kb, new UnityEngine.InputSystem.LowLevel.KeyboardState()); yield return Wait(.1f); }
                foreach (var word in new[] { "Wasd Dad", "أبو حسن 7" }) { var row = key.parent; yield return Tap(row.Find("Write") as RectTransform); if (word[0] == 'أ') for (int i = 0; i < 9; i++) yield return Key(UnityEngine.InputSystem.Key.Backspace); foreach (char ch in word) { UnityEngine.InputSystem.InputSystem.QueueTextEvent(kb, ch); yield return Wait(.04f); } Shot(word[0] == 'أ' ? "typing_ar" : "typing_en"); yield return Wait(.3f); yield return Key(UnityEngine.InputSystem.Key.Enter); yield return Wait(.3f); Check($"typed {word}, kept {ArenaNames.Mine}, still at the door", ArenaNames.Mine == word && app.ArenaGate.Open && !Controls.Typing); }
                Shot("typed"); yield return Wait(.3f); string kept = ArenaNames.Mine; yield return Tap(key.parent as RectTransform); UnityEngine.InputSystem.InputSystem.QueueTextEvent(kb, 'x'); yield return Wait(.1f); yield return Key(UnityEngine.InputSystem.Key.Escape); Check("escape keeps the old name and the screen", ArenaNames.Mine == kept && app.ArenaGate.Open); UnityEngine.InputSystem.InputSystem.RemoveDevice(kb); UnityEngine.InputSystem.InputSystem.RemoveDevice(ts);
            }
            if (mode == "arenaui") { app.Open(app.ArenaCode); foreach (var k in "427") { app.ArenaCode.Press(k.ToString()); yield return Wait(.1f); } yield return Wait(.5f); Shot("code"); yield return Wait(.3f); app.JoinArena(ArenaMode.Join, 10001); float asked = Time.unscaledTime; yield return Until(() => app.ArenaGate.Open, 30); Check($"the answer came after {Time.unscaledTime - asked:0.0} s", Time.unscaledTime - asked < 6); yield return Wait(.6f); Check("a wrong code comes back with a reason", app.ArenaGate.Note != null); Shot("wrong"); yield return Wait(.3f); }
            int code = 0; if (team == "join") { yield return Until(() => File.Exists(file), 40); yield return Wait(.3f); code = int.Parse(File.ReadAllText(file)); }
            app.JoinArena(team == "create" ? ArenaMode.Create : team == "join" ? ArenaMode.Join : ArenaMode.Solo, code); var s = app.Arena; if (mode == "arenawake") { yield return Wait(7); Shot("wait"); }
            if (team != "solo") { yield return Until(() => app.ArenaTeam.Open, 20); Check("the team room opens", app.ArenaTeam.Open); if (team == "create") { File.WriteAllText(file, s.Code.ToString()); yield return Until(() => s.Mates.Count > 1, 60); Check($"a friend came with the code: {s.Mates.Count} in the room", s.Mates.Count > 1); } yield return Wait(1.5f); Shot("team"); yield return Wait(.5f);
                if (laws)
                {
                    Check($"the rules are offered, leader {s.Leader}", s.HasLaws && s.Leader == (team == "create")); app.ArenaLawBook.Show(); yield return Wait(.6f); Shot("laws_first"); yield return Wait(.3f);
                    if (team == "create") { Check("the last two wait for a sea of our own", Switch(2) == null && Switch(1) != null); Switch(1).onClick.Invoke(); yield return Until(() => s.Laws.own, 4); Switch(0).onClick.Invoke(); yield return Until(() => s.Laws.friends, 4); Switch(2).onClick.Invoke(); yield return Until(() => s.Laws.calm, 4); yield return Wait(.3f); Shot("laws_set"); yield return Wait(.3f); Check("all three were set", s.Laws.own && s.Laws.friends && s.Laws.calm); }
                    else { Check("nobody but the leader has a switch", Switch(0) == null && Switch(1) == null && Switch(2) == null); yield return Until(() => s.Laws.own && s.Laws.friends && s.Laws.calm, 15); Check("the leader's rules reach a friend", s.Laws.own && s.Laws.friends && s.Laws.calm); yield return Wait(.3f); Shot("laws_seen"); yield return Wait(.3f); }
                    app.ArenaLawBook.Hide(); yield return Wait(.4f); Shot("team_laws"); yield return Wait(team == "create" ? 3 : .3f);
                }
                if (team == "create") s.Go(); }
            yield return Until(() => s.InSea && s.Me?.body, 110); Check("in the water", s.InSea && s.Me?.body); if (!s.InSea) { Done(); yield break; }
            var g = app.Game; Vector2 Steer()
            {
                if (s.Me == null) return Vector2.zero; Vector2 at = s.Self.Pos, flee = Vector2.zero, hunt = Vector2.zero; float near = bait ? 200 : 5 + s.Self.Size * 2, food = 6; foreach (var f in s.All.Values) { if (f == s.Me || !f.shown || s.Mate(f)) continue; var d = f.pos - at; float m = d.magnitude; if (ArenaRules.CanEat(f.size, s.Self.Size) && m - f.size * .5f < near) { near = m - f.size * .5f; flee = bait ? d.normalized : -d.normalized; } else if (ArenaRules.CanEat(s.Self.Size, f.size) && m < food) { food = m; hunt = d.normalized; } }
                if (bait && flee != Vector2.zero) return flee; if (flee != Vector2.zero) { if (at.y > World.Top - 4) flee.y = 1; if (near < 2 && s.Self.Light > .4f) g.Input.OverrideDash = true; return flee; } if (hunt != Vector2.zero) return hunt; return (s.Nearest(at) - at).normalized;
            }
            bool up = false, slowLine = PlaytestBot.Arg("slow") == "1"; g.Input.Override = () => up ? new Vector2(.4f, 1) : Steer(); yield return Wait(2); Check($"others are here: {s.All.Count} fish, {s.FryCount} small fish near, {s.FryDrawn} drawn", s.All.Count > 3 && s.FryCount > 5); string all = ""; foreach (var f in s.All.Values) if (f.typed) all += f.name + " | "; string call = PlaytestBot.Arg("name") == null ? null : ArenaNames.Mine, other = PlaytestBot.Arg("other"); if (call != null) Check($"typed names in the sea: {all}", (PlaytestBot.Arg("refused") == "1" ? s.NameRefused : s.Me.name == ArenaNames.Clean(call)) && (other == null || all.Contains(other))); Shot("swim"); int seen = 0, mates = 0, deaths = 0, leaps = 0; bool flying = false; float gap = 0; int frames = 0; float start = Time.unscaledTime, next = start + 6; bool cut = false; int shots = 0; Vector2 last = s.Self.Pos; float jump = 0;
            while (Time.unscaledTime - start < secs)
            {
                float t = Time.unscaledTime - start; frames++; gap = Mathf.Max(gap, Time.unscaledDeltaTime); int vis = 0, m = 0; foreach (var f in s.All.Values) { if (f.shown) vis++; if (s.Mate(f)) m++; } seen = Mathf.Max(seen, vis); mates = Mathf.Max(mates, m); if (s.Me != null && !s.Lost && (s.Me.pos - last).magnitude < 5) jump = Mathf.Max(jump, (s.Me.pos - last).magnitude / Mathf.Max(Time.unscaledDeltaTime, .008f)); last = s.Me?.pos ?? last; up = !bait && t % 14 > 10.5f; bool fly = s.Me != null && s.Self.Leap != 0; if (fly && !flying) leaps++; if (fly && s.Self.LeapT > .4f && leaps == 1) { Shot("leap"); leaps = 2; } flying = fly;
                if (Time.unscaledTime > next && shots < 6) { next += 6; Shot("play_" + shots++); }
                if (!cut && !bait && t > secs * .5f && s.State == ArenaState.Swimming) { cut = true; int id = s.Me.id; float size = s.Self.Size; s.Cut(); yield return Wait(.15f); Shot("lost"); yield return Until(() => !s.Lost && s.Me?.body, 12); Check($"line cut and mended, same fish: {id} and {s.Me?.id}", s.Me != null && s.Me.id == id); last = s.Self.Pos; }
                if (rounds && s.King != 0 && s.Me != null && !s.Bell) { if (s.King == s.Me.id && !crowned && s.Self.Leap == 0) { crowned = true; yield return Wait(.3f); Shot("king"); } else if (s.King != s.Me.id && !far) { far = true; yield return Wait(.3f); Shot("hunt"); } }
                if (rounds && !late && s.HasRounds && !s.Bell && s.Left is > 1 and < 8) { late = true; Shot("late"); }
                if (rounds && app.ArenaPodium.Open)
                {
                    rung++; int was = s.Round, had = s.Winners.Count; int place = s.BellPlace, pearls = SaveService.Data.pearls; yield return Wait(2.2f); Shot("podium" + rung); if (deaths > 0 || place == 0) log.AppendLine($"     at the bell: {s.State}, place {place}"); Check($"bell {rung}: round {was}, place {place} of {s.BellTotal}, {had} winners, +{s.BellPearls}, next in {s.Left:0.0}", had == 3 && s.Left > 2 && (place is 0 or > 3 || s.Laws.own || s.BellPearls > 0)); if (place == 1) Check("a crown is kept", SaveService.Data.arenaCrowns > crownsHad); crownsHad = SaveService.Data.arenaCrowns;
                    yield return Until(() => !app.ArenaPodium.Open, 20); yield return Until(() => s.State == ArenaState.Swimming && s.Me?.body && app.ArenaHud.Open, 5); yield return Wait(1.2f); Check($"round {s.Round} begins small: score {s.Score}, {s.Left:0} s", s.Round == was + 1 && s.Score < 260 && app.ArenaHud.Open && s.State == ArenaState.Swimming && SaveService.Data.pearls == pearls); Shot("again" + rung); last = s.Me?.pos ?? last; next += 15;
                }
                if (s.State == ArenaState.Dead && app.ArenaEnd.Open && PlaytestBot.Arg("linger") == "1") { if (deaths == 0) { deaths = 1; yield return Wait(.6f); Shot("end"); } }
                else if (s.State == ArenaState.Dead && app.ArenaEnd.Open) { deaths++; yield return Wait(.8f); if (deaths == 1) Shot("end"); yield return Wait(.5f); s.Go(); yield return Until(() => s.State == ArenaState.Swimming && s.Me?.body, 10); Check("swims again after being eaten", s.State == ArenaState.Swimming); last = s.Self.Pos; }
                yield return null;
            }
            Check($"grew: score {s.Score}, {s.Fed} small fish and {s.Eaten} rivals eaten, {deaths} deaths, {leaps} leaps", bait || s.Fed > 4); if (rounds) Check($"the bell rang {rung} times, clock seen {late}", rung > 0 && late); Check($"own fish stays close to the server: {s.Corrections} nudges, {s.Snaps} snaps, worst {s.WorstPull:0.0} m, rtt {s.Rtt:0} ms", s.Snaps <= (slowLine ? 2 : 1)); if (bait) Check("was eaten and saw the end card", deaths > 0); log.AppendLine($"     most visible {seen}, humans {s.Humans}, {frames / secs:0} fps, longest frame {gap * 1000:0} ms, fastest move {jump:0.0} m/s"); if (team != "solo") Check($"team mates seen: {mates}", mates > 0);
            if (laws && s.InSea && team == "create")
            {
                app.ArenaLeave.Show(); yield return Wait(.6f); Shot("leave_laws"); yield return Wait(.3f); app.ArenaLawBook.Show(); yield return Wait(.5f); Check("only friends of the switches moves the sea once inside", Switch(1) == null && Switch(0) != null); Switch(0).onClick.Invoke(); yield return Until(() => s.LawsIn > 0, 4); Check($"a change waits {s.LawsIn} s", s.LawsIn > 5 && s.Laws.friends); yield return Wait(.3f); Shot("laws_wait"); yield return Until(() => !s.Laws.friends, 14); Check("and then counts", !s.Laws.friends && s.LawsIn == 0); app.ArenaLawBook.Hide(); app.ArenaLeave.Hide(); yield return Wait(.6f);
            }
            if (mode == "arenaui") { app.ArenaLeave.Show(); yield return Wait(.6f); Shot("leave"); yield return Wait(.3f); app.ArenaPlayers.Show(); yield return Wait(.6f); Shot("players"); yield return Wait(.3f); }
            if (mode == "arenaui" && PlaytestBot.Arg("other") is { } them)
            {
                ArenaMet m = null; yield return Until(() => (m = s.Met.Find(x => x.name == them)) != null, 5); Check($"{them} is on the list of {s.Met.Count}, and I am not", m != null && !s.Met.Exists(x => x.id == s.Me?.id)); if (m != null)
                {
                    string Shown() => s.All.TryGetValue(m.id, out var f) ? f.name : null; void Press(int n) => GameObject.Find("ArenaPlayers").transform.GetComponentInChildren<UnityEngine.UI.ScrollRect>().content.GetChild(s.Met.IndexOf(m)).GetComponentsInChildren<UnityEngine.UI.Button>()[n].onClick.Invoke(); bool there = Shown() != null;
                    Press(0); yield return null; Check($"hidden: {Shown()}", ArenaSession.Hidden(them) && (!there || Shown() != them)); Press(0); yield return null; Check($"shown again: {Shown()}", !ArenaSession.Hidden(them) && (!there || Shown() == them)); Press(1); yield return Wait(.6f); Check($"reported and hidden: {Shown()}", m.reported && ArenaSession.Hidden(them)); Shot("reported"); yield return Wait(1); Check("the line stays up after a report", !s.Lost && s.State != ArenaState.Off);
                }
                app.ArenaPlayers.Hide(); yield return Wait(.3f);
            } app.LeaveArena(); yield return Wait(1.6f); Check("back at the door with the reef restored", app.ArenaGate.Open && !g.Lent && Mathf.Approximately(World.HalfWidth, World.Reef) && s.State == ArenaState.Off); Shot("back"); yield return Wait(.4f); g.Input.Override = null; app.Dive(Ui.Cat.levels[0]); yield return Wait(1.5f); Check("a normal dive still starts", g.State == SessionState.Playing && g.Player.Body.gameObject.activeInHierarchy); Shot("dive"); yield return Wait(.3f); Done();
        }
        static void Done() { log.AppendLine(bad == 0 ? "all passed" : bad + " failed"); if (Loc.Missing.Count > 0) log.AppendLine("missing Arabic: " + string.Join(" | ", Loc.Missing)); File.WriteAllText(Path.Combine(dir, "L_arena.txt"), log.ToString()); }
    }
}
