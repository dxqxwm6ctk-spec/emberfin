using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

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
        static int super = 1; public static bool ShowsSplash => Active && mode == "splash"; public static bool SkipsCards => Active && mode != "hands"; public static string Lang => Active ? Arg("lang", "en") : null;
        public static string Arg(string k, string d = null) { var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, "-" + k); return i >= 0 && i + 1 < a.Length ? a[i + 1] : d; }
        public static void Prepare() { if (!Allowed) return; dir = Arg("playtest"); if (dir == null) return; Active = true; mode = Arg("mode", "play"); level = int.Parse(Arg("level", "0")); seconds = float.Parse(Arg("seconds", "60")); speed = float.Parse(Arg("speed", "1")); super = int.Parse(Arg("super", "1")); dir = Path.GetFullPath(dir); Directory.CreateDirectory(dir); SaveService.Folder = "playtest_" + System.Diagnostics.Process.GetCurrentProcess().Id; Application.runInBackground = true; UnityEngine.Random.InitState(int.Parse(Arg("seed", "7"))); AudioListener.volume = 0; if (Arg("xp") != null) { var s = SaveService.Data; s.xp = int.Parse(Arg("xp")); s.ranked = true; s.levelPaid = Profile.Level; } if (Arg("skin") != null) SaveService.Data.skin = int.Parse(Arg("skin")); }
        public static void Attach(App a) { if (!Active) return; a.gameObject.AddComponent<PlaytestBot>().app = a; }
        void Shot(string n) => ScreenCapture.CaptureScreenshot(Path.Combine(dir, n + ".png"), super);
        IEnumerator Start()
        {
#if LUMI_CAPTURE
            if (mode == "clip") { yield return Film.Clip(app, dir, Steer, level, seconds); Application.Quit(); yield break; }
#endif
#if LUMI_CAPTURE
            if (mode == "filmdeep") { yield return Film.Deep(app, dir); Application.Quit(); yield break; }
#endif
            if (mode.StartsWith("deep")) { yield return DeepBot.Run(app, dir, mode, seconds); Application.Quit(); yield break; }
#if UNITY_STANDALONE
            if (mode == "desk")
            {
                InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus; var kb = InputSystem.AddDevice<Keyboard>("BotKeys"); kb.MakeCurrent(); string log = ""; yield return Wait(1.5f); app.Open(app.Settings);
                foreach (var how in new[] { "F11", "F11", "switch", "switch" }) { bool was = Desk.Full; if (how == "F11") { InputSystem.QueueStateEvent(kb, new UnityEngine.InputSystem.LowLevel.KeyboardState(Key.F11)); yield return Wait(.1f); InputSystem.QueueStateEvent(kb, new UnityEngine.InputSystem.LowLevel.KeyboardState()); } else Desk.Full = !was; yield return Wait(1.5f); log += $"{(Desk.Full != was && app.Settings.Full == Desk.Full ? "ok  " : "FAIL")} {how}: full {was} to {Desk.Full}, {Screen.width}x{Screen.height}\n"; }
                File.WriteAllText(Path.Combine(dir, "Ldesk.txt"), log); Desk.Quit(); yield break;
            }
#endif
            if (mode.StartsWith("arena")) { yield return ArenaBot.Run(app, dir, mode); Application.Quit(); yield break; }
            if (mode == "splash") { yield return Opening(); Application.Quit(); yield break; }
            var s = SaveService.Data; s.pearls = 860; s.stars = new int[Ui.Cat.levels.Length]; int until = mode == "menus" ? 20 : level; for (int i = 0; i < until; i++) s.stars[i] = 3 - i % 2; for (int i = until; i < level; i++) s.stars[i] = 1; if (mode != "menus") for (int i = 0; i < level; i++) s.stars[i] = 3; s.heroes.Add(1); s.AddStat("eat", 412); s.AddStat("eat_sprat", 100); Missions.Roll(); if (mode == "menus") yield return Menus(); else if (mode == "adflow") yield return AdFlow(); else if (mode == "hands") yield return HandsOn(); else if (mode == "leap") yield return Leaps(); else if (mode == "balance") yield return Balance(); else yield return Play(); Application.Quit(); }
        /// <summary>Photographs the opening film every quarter second. -skip 1 presses a key early on.</summary>
        IEnumerator Opening()
        {
            var kb = InputSystem.AddDevice<Keyboard>("BotKeys"); InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus; bool early = Arg("skip") == "1"; float t = 0, next = 0, gone = -1; int n = 0; bool tapped = false;
            while (t < 8) { if (t >= next && Arg("shots") != "0") { Shot($"s_{n++:00}"); next += .25f; } if (early && !tapped && t > 1.2f) { tapped = true; InputSystem.QueueStateEvent(kb, new KeyboardState(Key.Space)); } if (gone < 0 && !Splash.Showing) gone = t; t += Time.unscaledDeltaTime; yield return null; }
            File.WriteAllText(Path.Combine(dir, "Lsplash.txt"), $"splash gone at {gone:0.00}s, home open {app.Home.Open}, state {app.Game.State}\n");
        }
        /// <summary>Loses a dive, comes back for a video, loses again, and doubles the pearls. -ad ok|none, -pearls N</summary>
        IEnumerator AdFlow()
        {
            var g = app.Game; var log = new System.Text.StringBuilder(); SaveService.Data.pearls = int.Parse(Arg("pearls", "860")); IEnumerator Lose() { while (g.Player.Alive) { g.Player.Invulnerable = 0; g.Player.Hearts = 1; g.Wound(); yield return null; } yield return Wait(3.4f); }
            app.Dive(Ui.Cat.levels[3]); yield return Wait(3); yield return Lose(); Shot("revive"); yield return Wait(.3f); log.AppendLine($"offer open {app.Revive.Open}"); int had = SaveService.Data.pearls; app.Revive.Offer.Tap(); yield return Wait(.5f); Shot("revive_tapped"); yield return Wait(.3f);
            log.AppendLine($"after the video: alive {g.Player.Alive}, state {g.State}, hearts {g.Player.Hearts}, pearls spent {had - SaveService.Data.pearls}, daily left {Ads.Left}"); if (g.State != SessionState.Playing) { g.DeclineRevive(); app.Revive.Hide(); } else yield return Lose(); yield return Wait(1);
            log.AppendLine($"second loss: offer open {app.Revive.Open}, result open {app.Result.Open}"); app.Result.Fill(true, 2, 45, false); yield return Wait(2.6f); Shot("result"); yield return Wait(.3f); had = SaveService.Data.pearls; app.Result.Offer.Tap(); yield return Wait(.2f); app.Result.Offer.Tap(); yield return Wait(.8f); Shot("result_doubled"); yield return Wait(.3f);
            log.AppendLine($"doubled: +{SaveService.Data.pearls - had}"); File.WriteAllText(Path.Combine(dir, "Lflow.txt"), log.ToString());
        }
        IEnumerator Menus()
        {
            app.Home_(); yield return Wait(2.5f); Shot("home"); yield return Wait(.3f); if (Arg("ad") != null) { int had = SaveService.Data.pearls; app.Home.Offer.Tap(); yield return Wait(.6f); Shot("home_ad"); app.Home.Offer.Tap(); app.Open(app.Settings); yield return Wait(.6f); File.WriteAllText(Path.Combine(dir, "Lhome.txt"), $"home ad paid {SaveService.Data.pearls - had}, {Ads.Left} left, state {Ads.State}\n"); app.Settings.Hide(); app.Home_(); yield return Wait(.5f); } app.Open(app.Profile); yield return Wait(1); Shot("profile"); yield return Wait(.3f); app.Open(app.Map); yield return Wait(1.5f); Shot("map"); yield return Wait(.3f); app.Map.Peek(LevelDef.SeasPerChart); yield return Wait(1.5f); Shot("map_night"); yield return Wait(.3f); app.Open(app.Fish); yield return Wait(1.2f); Shot("fish"); yield return Wait(.3f); if (Arg("ad") != null) { int was = SaveService.Data.pearls; for (int i = 0; i < 7; i++) { app.Fish.Offer.Tap(); yield return Wait(.4f); if (i == 0) Shot("ad_paid"); } yield return Wait(.5f); Shot("ad_done"); File.WriteAllText(Path.Combine(dir, "Lad.txt"), $"ads paid {SaveService.Data.pearls - was} pearls, {Ads.Left} left\n"); yield return Wait(.3f); } app.Open(app.Missions); yield return Wait(1); Shot("missions"); yield return Wait(.3f); app.Home_(); app.Open(app.Settings); yield return Wait(1); Shot("settings"); yield return Wait(.3f); app.Licences.Show(); yield return Wait(.6f); Shot("licences"); yield return Wait(.3f); { var sr = GameObject.Find("LicencePage").GetComponentInChildren<UnityEngine.UI.ScrollRect>(); sr.verticalNormalizedPosition = 0; } yield return Wait(.3f); Shot("licences_end"); yield return Wait(.3f); app.Licences.Hide(); app.Settings.Hide();
            for (int b = 1; b < Ui.Cat.biomes.Length; b++) { app.Backdrop(Ui.Cat.levels[b * LevelDef.PerSea]); app.Open(app.Home); yield return Wait(2); Shot("sea_" + b); yield return Wait(.3f); }
            app.Dive(Ui.Cat.levels[0]); yield return Wait(2.2f); Shot("intro"); yield return Wait(.3f); foreach (int b in new[] { 3, 4, 5, 9, 11, 30, 81 }) { app.Game.Begin(Ui.Cat.levels[b]); app.Open(app.Hud); app.Game.Pause(true); yield return Wait(.5f); Shot("goal_" + b); yield return Wait(.3f); app.Brief.For(app.Game.Level, () => { }); yield return Wait(.7f); Shot("brief_" + b); yield return Wait(.3f); app.Brief.Hide(); app.Game.Pause(false); } app.PauseGame(); yield return Wait(.8f); Shot("pause"); yield return Wait(.3f); app.Pause.Hide(); app.Game.Pause(false); app.Draft.Show(); app.Draft.Deal(Rules.Draft(Ui.Cat.mutations, app.Game.Player.Mutations, new System.Random(5))); yield return Wait(1.2f); Shot("draft"); yield return Wait(.3f); app.Draft.Hide(); app.Revive.Show(); yield return Wait(.8f); Shot("revive"); yield return Wait(.3f); app.Revive.Hide(); Profile.Gain(260); app.Result.Show(); app.Result.Fill(true, 2, 128, false); yield return Wait(2.6f); Shot("result"); yield return Wait(.4f); app.Result.Fill(false, 0, 12, false); yield return Wait(3); Shot("lost"); yield return Wait(.3f); app.Result.Hide(); app.Open(app.Home); app.Speak(Loc.Arabic ? "en" : "ar"); yield return Wait(1); Shot("switched"); yield return Wait(.4f); File.WriteAllLines(Path.Combine(dir, "missing.txt"), Loc.Missing);
        }
        static IEnumerator Wait(float s) { for (float t = 0; t < s; t += Time.unscaledDeltaTime) yield return null; }
        /// <summary>Plays without the bot's shortcuts: a virtual keyboard, gamepad or Mac-style pointer goes through the menus and swims. -hands keys|pad|pointer</summary>
        IEnumerator HandsOn()
        {
            string hands = Arg("hands", "keys"); InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus; var kb = InputSystem.AddDevice<Keyboard>("BotKeys"); var pad = hands == "pad" ? InputSystem.AddDevice<Gamepad>("BotPad") : null; var log = new System.Text.StringBuilder(); var g = app.Game; int bad = 0;
            void Hold(string b)
            {
                if (pad != null) { var st = new GamepadState(); st = b switch { "left" => st.WithButton(GamepadButton.DpadLeft), "right" => st.WithButton(GamepadButton.DpadRight), "up" => st.WithButton(GamepadButton.DpadUp), "down" => st.WithButton(GamepadButton.DpadDown), "ok" or "dash" => st.WithButton(GamepadButton.South), "back" => st.WithButton(GamepadButton.East), "pause" => st.WithButton(GamepadButton.Start), _ => st }; InputSystem.QueueStateEvent(pad, st); }
                else InputSystem.QueueStateEvent(kb, b switch { "left" => new KeyboardState(Key.LeftArrow), "right" => new KeyboardState(Key.RightArrow), "up" => new KeyboardState(Key.UpArrow), "down" => new KeyboardState(Key.DownArrow), "ok" => new KeyboardState(Key.Enter), "dash" => new KeyboardState(Key.Space), "back" or "pause" => new KeyboardState(Key.Escape), _ => new KeyboardState() });
            }
            IEnumerator Tap(params string[] keys) { foreach (var k in keys) { Hold(k); yield return Wait(.09f); Hold(""); yield return Wait(.16f); } }
            void Check(string what, bool ok) { if (!ok) bad++; log.AppendLine($"{(ok ? "ok  " : "FAIL")} {what}"); }
            yield return Wait(2); yield return Tap("down"); Shot("home"); yield return Tap("ok"); yield return Wait(1.6f); Check("accept on Home opens the goal card", app.Brief.Open); yield return Tap("ok"); yield return Wait(1); Check("accept starts the dive", g.State == SessionState.Playing);
            float x = g.Player.Body.Pos.x; Hold("right"); yield return Wait(.8f); Check("right swims right", g.Player.Body.Pos.x > x + 1); x = g.Player.Body.Pos.x; Hold("left"); yield return Wait(1); Check("left swims left", g.Player.Body.Pos.x < x - 1); Hold(""); float y = g.Player.Body.Pos.y; Hold("up"); yield return Wait(.7f); Check("up swims up", g.Player.Body.Pos.y > y + .5f); Hold("");
            float light = g.Player.Light01; yield return Tap("dash"); Check($"dash spends light {light:0.00} to {g.Player.Light01:0.00}", g.Player.Light01 < light - .03f); Shot("swim"); yield return Wait(3);
            var mouse = InputSystem.AddDevice<Mouse>("BotMouse"); mouse.MakeCurrent(); IEnumerator RightClick() { InputSystem.QueueStateEvent(mouse, new MouseState { position = new Vector2(Screen.width * .5f, Screen.height * .5f) }.WithButton(MouseButton.Right)); yield return Wait(.09f); InputSystem.QueueStateEvent(mouse, new MouseState { position = new Vector2(Screen.width * .5f, Screen.height * .5f) }); yield return Wait(.16f); }
            light = g.Player.Light01; yield return RightClick(); Check($"right click dashes {light:0.00} to {g.Player.Light01:0.00}", g.Player.Light01 < light - .03f); yield return Wait(2);
            if (hands == "pointer")
            {
                Controls.Pretend(); var ts = InputSystem.AddDevice<Touchscreen>("BotTouch"); void Finger(UnityEngine.InputSystem.TouchPhase ph, Vector2 at) => InputSystem.QueueStateEvent(ts, new TouchState { touchId = 5, phase = ph, position = at });
                var spot = new Vector2(Screen.width * .8f, Screen.height * .5f); x = g.Player.Body.Pos.x; Finger(UnityEngine.InputSystem.TouchPhase.Began, spot); yield return Wait(.9f); Check("holding a click swims toward it", g.Player.Body.Pos.x > x + 1); light = g.Player.Light01; yield return RightClick(); Check($"right click dashes while the left is held {light:0.00} to {g.Player.Light01:0.00}", g.Player.Light01 < light - .03f); Finger(UnityEngine.InputSystem.TouchPhase.Ended, spot); yield return Wait(.6f); light = g.Player.Light01;
                for (int i = 0; i < 2; i++) { Finger(UnityEngine.InputSystem.TouchPhase.Began, spot); yield return Wait(.05f); Finger(UnityEngine.InputSystem.TouchPhase.Ended, spot); yield return Wait(.05f); } Check($"double click dashes {light:0.00} to {g.Player.Light01:0.00}", g.Player.Light01 < light - .03f);
            }
            yield return Tap("pause"); yield return Wait(.6f); Check("pause opens the pause menu", app.Pause.Open); yield return Tap("down"); Shot("pause"); yield return Tap("down", "down"); yield return Tap("ok"); yield return Wait(.7f); Check("third button is Settings", app.Settings.Open);
            float music = SaveService.Data.music; yield return Tap("down"); Shot("settings"); yield return Tap("up", "up", "up", "up", "up", "up", "left", "left"); Shot("slider"); Check($"slider moves {music:0.00} to {SaveService.Data.music:0.00}", SaveService.Data.music < music - .1f); yield return Tap("back"); yield return Wait(.5f); Check("back closes Settings", !app.Settings.Open && app.Pause.Open); yield return Tap("back"); yield return Wait(.5f); Check("back returns to the dive", g.State == SessionState.Playing);
            app.Leave(true); yield return Wait(1.6f); yield return Tap("down"); Shot("map"); yield return Tap("left", "left", "left"); Shot("map_node"); yield return Tap("back"); yield return Wait(.6f); Check("back leaves the map", app.Home.Open);
            app.Open(app.Missions); yield return Wait(.7f); yield return Tap("down", "right", "down", "down", "down", "down", "down", "down"); yield return Wait(.3f); Shot("missions"); yield return Wait(.3f); app.Open(app.Fish); yield return Wait(.7f); yield return Tap("down", "right"); Shot("fish"); yield return Wait(.3f);
            log.AppendLine($"{hands}: {(bad == 0 ? "all passed" : bad + " failed")}"); File.WriteAllText(Path.Combine(dir, "L_hands.txt"), log.ToString());
        }
        /// <summary>Swims to the surface and photographs one roll and one somersault. -mode leap -level N -stage 0..4</summary>
        IEnumerator Leaps()
        {
            var g = app.Game; var log = new System.Text.StringBuilder(); Vector2 stick = Vector2.zero; int bad = 0; void Check(string what, bool ok) { if (!ok) bad++; log.AppendLine($"{(ok ? "ok  " : "FAIL")} {what}"); }
            app.Dive(Ui.Cat.levels[level]); yield return Wait(1.2f); g.Input.Override = () => stick; g.Player.Stage = int.Parse(Arg("stage", "0"));
            for (int k = 0; k < 2; k++)
            {
                var p = g.Player; bool dash = k == 1; int before = p.Leap.Count, hearts = p.Hearts, n = 0; p.Invulnerable = 60; p.Light01 = 1; stick = Vector2.zero; p.Body.Pos = new Vector2(dash ? 6 : -6, World.Top - (dash ? 2.2f : 5)); yield return Wait(1.6f); stick = new Vector2(dash ? -.55f : .6f, .8f); if (dash) g.Input.OverrideDash = true;
                for (float w = 0; w < 4 && p.Leap.Count == before; w += Time.unscaledDeltaTime) yield return null; Check(dash ? "a dash through the surface leaps" : "swimming up at the surface leaps", p.Leap.Count == before + 1); Check(dash ? "it is a somersault" : "it is a roll", p.Leap.Flipping == dash);
                float top = 0, next = 0, tt = 0; stick = new Vector2(stick.x, 0); while (p.Leap.Active) { top = Mathf.Max(top, p.Body.Pos.y); if (tt >= next) { next += .12f; Shot($"leap{k}_{n++:00}"); } tt += Time.deltaTime; yield return null; }
                Check($"clears the water by {top - World.Line:0.0} in {tt:0.00}s", top > World.Line + 2); for (int i = 0; i < 4; i++) { Shot($"leap{k}_{n++:00}"); yield return Wait(.15f); } Check("is back under water and unhurt", p.Body.Pos.y < World.Top && p.Hearts == hearts); yield return Wait(1);
            }
            log.AppendLine(bad == 0 ? "all passed" : bad + " failed"); File.WriteAllText(Path.Combine(dir, "L_leap.txt"), log.ToString());
        }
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
