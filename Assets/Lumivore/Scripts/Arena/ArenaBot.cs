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
            dir = to; bool bait = PlaytestBot.Arg("bait") == "1"; string team = PlaytestBot.Arg("team", "solo"), file = PlaytestBot.Arg("codefile"); float secs = float.Parse(PlaytestBot.Arg("seconds", "40")); Vector2 wander = Vector2.zero; float turn = 0; yield return Wait(1.5f); Shot("home"); yield return Wait(.4f); app.GateArena(); yield return Wait(1); Shot("gate"); yield return Wait(.4f);
            if (mode == "arenaui") { app.Open(app.ArenaCode); foreach (var k in "427") { app.ArenaCode.Press(k.ToString()); yield return Wait(.1f); } yield return Wait(.5f); Shot("code"); yield return Wait(.3f); app.JoinArena(ArenaMode.Join, 10001); yield return Until(() => app.ArenaGate.Open, 10); yield return Wait(.6f); Check("a wrong code comes back with a reason", app.ArenaGate.Note != null); Shot("wrong"); yield return Wait(.3f); }
            int code = 0; if (team == "join") { yield return Until(() => File.Exists(file), 40); yield return Wait(.3f); code = int.Parse(File.ReadAllText(file)); }
            app.JoinArena(team == "create" ? ArenaMode.Create : team == "join" ? ArenaMode.Join : ArenaMode.Solo, code); var s = app.Arena; if (mode == "arenawake") { yield return Wait(7); Shot("wait"); }
            if (team != "solo") { yield return Until(() => app.ArenaTeam.Open, 20); Check("the team room opens", app.ArenaTeam.Open); if (team == "create") { File.WriteAllText(file, s.Code.ToString()); yield return Until(() => s.Mates.Count > 1, 60); Check($"a friend came with the code: {s.Mates.Count} in the room", s.Mates.Count > 1); } yield return Wait(1.5f); Shot("team"); yield return Wait(.5f); if (team == "create") s.Go(); }
            yield return Until(() => s.InSea && s.Me?.body, 110); Check("in the water", s.InSea && s.Me?.body); if (!s.InSea) { Done(); yield break; }
            var g = app.Game; Vector2 Steer()
            {
                if (s.Me == null) return Vector2.zero; Vector2 at = s.Self.Pos, flee = Vector2.zero, hunt = Vector2.zero; float near = bait ? 200 : 5 + s.Self.Size * 2, food = 6; foreach (var f in s.All.Values) { if (f == s.Me || !f.shown || s.Mate(f)) continue; var d = f.pos - at; float m = d.magnitude; if (ArenaRules.CanEat(f.size, s.Self.Size) && m - f.size * .5f < near) { near = m - f.size * .5f; flee = bait ? d.normalized : -d.normalized; } else if (ArenaRules.CanEat(s.Self.Size, f.size) && m < food) { food = m; hunt = d.normalized; } }
                if (bait && flee != Vector2.zero) return flee; if (flee != Vector2.zero) { if (at.y > World.Top - 4) flee.y = 1; if (near < 2 && s.Self.Light > .4f) g.Input.OverrideDash = true; return flee; } if (hunt != Vector2.zero) return hunt; return (s.Nearest(at) - at).normalized;
            }
            bool up = false, slowLine = PlaytestBot.Arg("slow") == "1"; g.Input.Override = () => up ? new Vector2(.4f, 1) : Steer(); yield return Wait(2); Check($"others are here: {s.All.Count} fish, {s.OrbCount} lights", s.All.Count > 3 && s.OrbCount > 100); Shot("swim"); int seen = 0, mates = 0, deaths = 0, leaps = 0; bool flying = false; float gap = 0; int frames = 0; float start = Time.unscaledTime, next = start + 6; bool cut = false; int shots = 0; Vector2 last = s.Self.Pos; float jump = 0;
            while (Time.unscaledTime - start < secs)
            {
                float t = Time.unscaledTime - start; frames++; gap = Mathf.Max(gap, Time.unscaledDeltaTime); int vis = 0, m = 0; foreach (var f in s.All.Values) { if (f.shown) vis++; if (s.Mate(f)) m++; } seen = Mathf.Max(seen, vis); mates = Mathf.Max(mates, m); if (s.Me != null && !s.Lost && (s.Me.pos - last).magnitude < 5) jump = Mathf.Max(jump, (s.Me.pos - last).magnitude / Mathf.Max(Time.unscaledDeltaTime, .008f)); last = s.Me?.pos ?? last; up = !bait && t % 14 > 10.5f; bool fly = s.Me != null && s.Self.Leap != 0; if (fly && !flying) leaps++; if (fly && s.Self.LeapT > .4f && leaps == 1) { Shot("leap"); leaps = 2; } flying = fly;
                if (Time.unscaledTime > next && shots < 6) { next += 6; Shot("play_" + shots++); }
                if (!cut && !bait && t > secs * .5f && s.State == ArenaState.Swimming) { cut = true; int id = s.Me.id; float size = s.Self.Size; s.Cut(); yield return Wait(.15f); Shot("lost"); yield return Until(() => !s.Lost && s.Me?.body, 12); Check($"line cut and mended, same fish: {id} and {s.Me?.id}", s.Me != null && s.Me.id == id); last = s.Self.Pos; }
                if (s.State == ArenaState.Dead && app.ArenaEnd.Open) { deaths++; yield return Wait(.8f); if (deaths == 1) Shot("end"); yield return Wait(.5f); s.Go(); yield return Until(() => s.State == ArenaState.Swimming && s.Me?.body, 10); Check("swims again after being eaten", s.State == ArenaState.Swimming); last = s.Self.Pos; }
                yield return null;
            }
            Check($"grew: score {s.Score}, {s.Orbs} lights and {s.Eaten} fish eaten, {deaths} deaths, {leaps} leaps", bait || s.Orbs > 10); Check($"own fish stays close to the server: {s.Corrections} nudges, {s.Snaps} snaps, worst {s.WorstPull:0.0} m, rtt {s.Rtt:0} ms", s.Snaps <= (slowLine ? 2 : 1)); if (bait) Check("was eaten and saw the end card", deaths > 0); log.AppendLine($"     most visible {seen}, humans {s.Humans}, {frames / secs:0} fps, longest frame {gap * 1000:0} ms, fastest move {jump:0.0} m/s"); if (team != "solo") Check($"team mates seen: {mates}", mates > 0);
            if (mode == "arenaui") { app.ArenaLeave.Show(); yield return Wait(.6f); Shot("leave"); yield return Wait(.3f); } app.LeaveArena(); yield return Wait(1.6f); Check("back at the door with the reef restored", app.ArenaGate.Open && !g.Lent && Mathf.Approximately(World.HalfWidth, World.Reef) && s.State == ArenaState.Off); Shot("back"); yield return Wait(.4f); g.Input.Override = null; app.Dive(Ui.Cat.levels[0]); yield return Wait(1.5f); Check("a normal dive still starts", g.State == SessionState.Playing && g.Player.Body.gameObject.activeInHierarchy); Shot("dive"); yield return Wait(.3f); Done();
        }
        static void Done() { log.AppendLine(bad == 0 ? "all passed" : bad + " failed"); if (Loc.Missing.Count > 0) log.AppendLine("missing Arabic: " + string.Join(" | ", Loc.Missing)); File.WriteAllText(Path.Combine(dir, "L_arena.txt"), log.ToString()); }
    }
}
