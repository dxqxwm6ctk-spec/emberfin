using System;
using System.Collections;
using System.IO;
using UnityEngine;

namespace Lumivore
{
    /// <summary>Automated player for development builds. Start with: Emberfin.exe -playtest OUT -level 3 -seconds 60. Never active otherwise, and it writes to its own save folder.</summary>
    public sealed class PlaytestBot : MonoBehaviour
    {
        public static bool Active { get; private set; } static string dir, mode = "play"; static int level; static float seconds = 60, speed = 1; App app; float frames, worst; int count; Vector2 wander; float wanderT; FishAgent target; float targetT;
#if LUMI_CAPTURE
        const bool Allowed = true; // store captures: a release player, so no development watermark
#else
        static bool Allowed => Debug.isDebugBuild;
#endif
        static int super = 1; public static string Lang => Active ? Arg("lang", "en") : null;
        static string Arg(string k, string d = null) { var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, "-" + k); return i >= 0 && i + 1 < a.Length ? a[i + 1] : d; }
        public static void Prepare() { if (!Allowed) return; dir = Arg("playtest"); if (dir == null) return; Active = true; mode = Arg("mode", "play"); level = int.Parse(Arg("level", "0")); seconds = float.Parse(Arg("seconds", "60")); speed = float.Parse(Arg("speed", "1")); super = int.Parse(Arg("super", "1")); dir = Path.GetFullPath(dir); Directory.CreateDirectory(dir); SaveService.Folder = "playtest_" + System.Diagnostics.Process.GetCurrentProcess().Id; Application.runInBackground = true; UnityEngine.Random.InitState(int.Parse(Arg("seed", "7"))); AudioListener.volume = 0; }
        public static void Attach(App a) { if (!Active) return; a.gameObject.AddComponent<PlaytestBot>().app = a; }
        void Shot(string n) => ScreenCapture.CaptureScreenshot(Path.Combine(dir, n + ".png"), super);
        IEnumerator Start() { var s = SaveService.Data; s.pearls = 860; s.stars = new int[Ui.Cat.levels.Length]; int until = mode == "menus" ? 20 : level; for (int i = 0; i < until; i++) s.stars[i] = 3 - i % 2; for (int i = until; i < level; i++) s.stars[i] = 1; if (mode != "menus") for (int i = 0; i < level; i++) s.stars[i] = 3; s.heroes.Add(1); s.AddStat("eat", 412); s.AddStat("eat_sprat", 100); Missions.Roll(); if (mode == "menus") yield return Menus(); else if (mode == "balance") yield return Balance(); else yield return Play(); Application.Quit(); }
        IEnumerator Menus()
        {
            app.Home_(); yield return Wait(2.5f); Shot("home"); yield return Wait(.3f); app.Open(app.Map); yield return Wait(1.5f); Shot("map"); yield return Wait(.3f); app.Map.Peek(LevelDef.SeasPerChart); yield return Wait(1.5f); Shot("map_night"); yield return Wait(.3f); app.Open(app.Fish); yield return Wait(1.2f); Shot("fish"); yield return Wait(.3f); app.Open(app.Missions); yield return Wait(1); Shot("missions"); yield return Wait(.3f); app.Home_(); app.Open(app.Settings); yield return Wait(1); Shot("settings"); yield return Wait(.3f); app.Settings.Hide();
            for (int b = 1; b < Ui.Cat.biomes.Length; b++) { app.Backdrop(Ui.Cat.levels[b * LevelDef.PerSea]); app.Open(app.Home); yield return Wait(2); Shot("sea_" + b); yield return Wait(.3f); }
            app.Dive(Ui.Cat.levels[0]); yield return Wait(2.2f); Shot("intro"); yield return Wait(.3f); foreach (int b in new[] { 3, 4, 5, 9, 11, 30, 81 }) { app.Game.Begin(Ui.Cat.levels[b]); app.Open(app.Hud); app.Game.Pause(true); yield return Wait(.5f); Shot("goal_" + b); yield return Wait(.3f); app.Brief.For(app.Game.Level, () => { }); yield return Wait(.7f); Shot("brief_" + b); yield return Wait(.3f); app.Brief.Hide(); app.Game.Pause(false); } app.PauseGame(); yield return Wait(.8f); Shot("pause"); yield return Wait(.3f); app.Pause.Hide(); app.Game.Pause(false); app.Draft.Show(); app.Draft.Deal(Rules.Draft(Ui.Cat.mutations, app.Game.Player.Mutations, new System.Random(5))); yield return Wait(1.2f); Shot("draft"); yield return Wait(.3f); app.Draft.Hide(); app.Revive.Show(); yield return Wait(.8f); Shot("revive"); yield return Wait(.3f); app.Revive.Hide(); app.Result.Show(); app.Result.Fill(true, 2, 128, false); yield return Wait(2.6f); Shot("result"); yield return Wait(.4f); app.Result.Fill(false, 0, 12, false); yield return Wait(1.6f); Shot("lost"); yield return Wait(.3f); app.Result.Hide(); app.Open(app.Home); app.Speak(Loc.Arabic ? "en" : "ar"); yield return Wait(1); Shot("switched"); yield return Wait(.4f); File.WriteAllLines(Path.Combine(dir, "missing.txt"), Loc.Missing);
        }
        static IEnumerator Wait(float s) { for (float t = 0; t < s; t += Time.unscaledDeltaTime) yield return null; }
        IEnumerator Play()
        {
            var g = app.Game; bool over = false, won = false; float every = float.Parse(Arg("every", "6")); g.Ended += w => { over = true; won = w; }; g.DraftReady += h => StartCoroutine(Pick(h)); g.Died += () => StartCoroutine(Decline()); g.BloomStarted += () => StartCoroutine(Later("bloom", .9f)); g.Input.Override = Steer; app.Dive(level < 0 ? Ui.Cat.endless : Ui.Cat.levels[level]); yield return Wait(1.2f); g.Input.Override = Steer; float t = 0, next = 2.5f; int n = 0; var log = new System.Text.StringBuilder(); int stage = 0;
            while (!over && t < seconds) { t += Time.unscaledDeltaTime; count++; frames += Time.unscaledDeltaTime; worst = Mathf.Max(worst, Time.unscaledDeltaTime); if (g.Stage != stage) { stage = g.Stage; log.AppendLine($"stage {stage + 1} at {g.Elapsed:0.0}s score {g.Score}"); } if (t > next) { next += every; Shot($"L{level + 1:00}_{n++:00}"); } yield return null; }
            yield return Wait(2.8f); Shot($"L{level + 1:00}_end"); yield return Wait(.5f); log.AppendLine($"level {level + 1} {(over ? won ? "WON" : "LOST" : "TIMEOUT")} time {g.Elapsed:0.0} par {g.Level.parSeconds} hearts lost {g.HeartsLost} score {g.Score} eaten {g.Eaten} chain {g.BestChain} blooms {g.Blooms} stage {g.Stage + 1} objective {g.Objective}/{g.ObjectiveTarget} fps {count / frames:0} worst {worst * 1000:0}ms agents {g.Agents.Count}"); File.WriteAllText(Path.Combine(dir, $"L{level + 1:00}.txt"), log.ToString());
        }
        /// <summary>Plays a range of dives at fixed time steps, as fast as the machine allows, and writes one line each.</summary>
        IEnumerator Balance()
        {
            Time.captureDeltaTime = 1 / 30f; Application.targetFrameRate = -1; var g = app.Game; bool over = false, won = false; g.Ended += w => { over = true; won = w; }; g.DraftReady += h => { app.Draft.Hide(); app.Game.Take(h[UnityEngine.Random.Range(0, h.Count)]); }; g.Died += () => { app.Revive.Hide(); g.DeclineRevive(); }; g.Hurt += () => bites += " " + g.LastBiter.id; g.Input.Override = Steer; int to = int.Parse(Arg("to", (Ui.Cat.levels.Length - 1).ToString())), runs = int.Parse(Arg("runs", "2"));
            using var f = new StreamWriter(Path.Combine(dir, $"balance_{level}.txt")); for (int l = level; l <= to; l++) for (int r = 0; r < runs; r++) { over = false; target = null; var lv = l < 0 ? Ui.Cat.endless : Ui.Cat.levels[l]; string marks = ""; int st = 0; bites = ""; g.Begin(lv); while (!over && g.Elapsed < 420) { if (g.Stage != st) { st = g.Stage; marks += $" {g.Elapsed:0}"; } yield return null; } f.WriteLine($"{l + 1,2} {lv.biome.id,-7} {lv.objective,-11} {lv.tide,-7} {(over ? won ? "won " : "LOST" : "time")} {g.Elapsed,4:0}s par {lv.parSeconds,3} bites {g.HeartsLost} score {g.Score,6} eaten {g.Eaten,3} chain {g.BestChain,2} blooms {g.Blooms} obj {g.Objective}/{g.ObjectiveTarget} stages{marks} |{bites}"); f.Flush(); yield return null; }
        }
        string bites; FishAgent banned; float banT, chaseT; bool draftShot; IEnumerator Later(string n, float s) { yield return Wait(s); Shot($"L{level + 1:00}_{n}"); }
        IEnumerator Pick(System.Collections.Generic.List<MutationDef> h) { yield return Wait(.9f); if (!draftShot) { draftShot = true; Shot($"L{level + 1:00}_draft"); yield return Wait(.2f); } app.Draft.Hide(); app.Game.Take(h[UnityEngine.Random.Range(0, h.Count)]); }
        IEnumerator Decline() { yield return Wait(.6f); app.Revive.Hide(); app.Game.DeclineRevive(); }

        /// <summary>A fair but fallible player: reacts to what is on screen, chases the best meal, veers off when hunted.</summary>
        Vector2 Steer()
        {
            var g = app.Game; var p = g.Player.Body; Vector2 avoid = Vector2.zero; float dt = Time.deltaTime; targetT -= dt; wanderT -= dt; if (wanderT < 0) { wanderT = 3; wander = new Vector2(UnityEngine.Random.Range(-40, 40), UnityEngine.Random.Range(World.Bottom + 3, World.Top - 4)); }
            foreach (var a in g.Agents) { if (!(g.CanEatPlayer(a) && !g.Blooming || a.Spiky && !g.Blooming)) continue; Vector2 d = p.Pos - a.Body.Pos; float r = a.Spiky ? a.Body.Size * .6f + p.Size + .7f : a.Body.Size + p.Size + (a.Hunting ? 4.2f : 1.6f); if (d.magnitude < r) avoid += d.normalized * (1.4f - d.magnitude / r); }
            chaseT += dt; banT -= dt; if (chaseT > 4 && target != null) { banned = target; banT = 6; target = null; } if (target == null || !target.Active || targetT < 0 || !g.PlayerCanEat(target) || target.Spiky) { var old = target; target = null; float best = 0; foreach (var a in g.Agents) { if (a == banned && banT > 0 || !g.PlayerCanEat(a) || a.Spiky && !g.Blooming) continue; float d = (a.Body.Pos - p.Pos).magnitude; if (d > 26) continue; float v = (a.Body.Def.points + 6 + (g.Level.targetSpecies == a.Body.Def ? 60 : 0)) / (2 + d); if (v > best) { best = v; target = a; } } targetT = 1.6f; if (target != old) chaseT = 0; }
            Vector2 go = target != null ? (target.Body.Pos + target.Body.Vel * .2f - p.Mouth) : (wander - p.Pos) * .3f; if (target != null && go.magnitude < 3.6f && go.magnitude > 1.2f && g.Player.Light01 > .5f && UnityEngine.Random.value < dt * 2.2f || avoid.magnitude > .7f && g.Player.Light01 > .35f && UnityEngine.Random.value < dt * 4) g.Input.OverrideDash = true;
            var v2 = Vector2.ClampMagnitude(go, 1) + avoid * 2.2f; return Vector2.ClampMagnitude(v2, 1);
        }
    }
}
