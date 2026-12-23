#if LUMI_CAPTURE
using System.Collections;
using System.Diagnostics;
using System.IO;
using Unity.Collections;
using UnityEngine;

namespace Lumivore
{
    /// <summary>Films the game at 30 frames a second with sound: one dive for a trailer (-mode clip), with the time of every big moment written beside it.</summary>
    public sealed class Film : MonoBehaviour
    {
        App app; string dir; Process ff; FileStream wav; byte[] raw; long samples; bool rolling; int frames; float began; string scene = ""; readonly int stills = int.Parse(PlaytestBot.Arg("stills", "0")), super = int.Parse(PlaytestBot.Arg("super", "1")); // -stills N keeps a store picture every N frames instead of a film
        public static IEnumerator Clip(App a, string dir, System.Func<Vector2> steer, int level, float seconds)
        {
            var f = a.gameObject.AddComponent<Film>(); f.app = a; f.dir = dir; f.steer = steer; yield return f.Dive(level, seconds);
        }
        /// <summary>A guided dive through The Deep: each stop is a place, a heading and a length.</summary>
        public static IEnumerator Deep(App a, string dir) { var f = a.gameObject.AddComponent<Film>(); f.app = a; f.dir = dir; yield return f.Guided(); }
        IEnumerator Guided()
        {
            AudioListener.volume = 1; var s = SaveService.Data; foreach (var h in new[] { "deep_swim", "deep_dim", "deep_edge", "deep_hid", "deep_squid", "deep_bank" }) s.seenHints.Add(h); app.GateDeep(); for (int i = 0; i < 70; i++) yield return null; Roll(); for (int i = 0; i < 105; i++) yield return null; app.DiveDeep(); for (int i = 0; i < 24; i++) yield return null; var d = app.Deep; Vector3 dir_ = Vector3.zero, sm = Vector3.zero; bool dash = false, pulse = false; d.Input.Auto = () => { sm = Vector3.Lerp(sm, dir_, 1 - Mathf.Exp(-Time.deltaTime * 4)); var r = (sm, dash, pulse); dash = pulse = false; return r; };
            IEnumerator Go(string n, float sec, System.Func<float, Vector3> way, float pulseAt = -1, float dashAt = -1) { Note(n); int k = Mathf.RoundToInt(sec * 30); for (int i = 0; i < k; i++) { dir_ = way(i / 30f); if (i == (int)(pulseAt * 30)) pulse = true; if (i == (int)(dashAt * 30)) dash = true; if (d.State == DeepState.Reading) app.DeepPage.Close(); if (!d.Alive) d.Heal(); yield return null; } }
            void Cut_(Vector3 at, Vector3 look) { d.Jump(at, look); sm = look.normalized * .6f; }
            Vector3 To(Vector3 p) => (p - d.Hero.Pos).normalized; var blue = d.Life.Find(c => c.Def.id == "blue_whale").B; var hump = d.Life.Find(c => c.Def.id == "humpback").B;
            yield return Go("start", 6.5f, t => new Vector3(.05f, t < 2.5f ? .05f : -.45f, -1), -1, 2.2f);
            s.deepPages = DeepStory.Pages.Length;
            IEnumerator Beside(string id, string note, float sec, float back) { var c = d.Life.Find(x => x.Def.id == id); var b = c.B; Vector3 Side() => Vector3.Cross(Vector3.up, b.Fwd).normalized; Cut_(d.World.Clear(b.Pos - Side() * (c.Radius + 2.4f) - b.Fwd * back, 1.2f), b.Fwd + Side() * .45f); if (id == "manta") c.Play(); yield return Go(note, sec, t => { var to = b.Pos + b.Fwd * (id == "manta" ? -back : t * .5f - 2) - Side() * (c.Radius + 1.9f) - d.Hero.Pos; return Vector3.ClampMagnitude(to * .3f, .6f) + b.Fwd * .1f; }); }
            yield return Beside("loggerhead", "turtle", 9, 5);
            Cut_(blue.Pos + blue.Fwd * 34 + Vector3.Cross(Vector3.up, blue.Fwd) * 9 - Vector3.up * 5, -blue.Fwd + Vector3.up * .12f); yield return Go("blue whale", 8.5f, t => t < 4.5f ? (-blue.Fwd + Vector3.up * .10f) * .75f : (Vector3.Cross(Vector3.up, blue.Fwd) * -.55f - blue.Fwd * .5f) * .5f);
            Cut_(new Vector3(-24, -34, 16), new Vector3(.75f, -.5f, .35f)); yield return Go("wall", 5, t => new Vector3(.9f, -.5f, .1f), -1, 1.4f);
            yield return Beside("manta", "manta", 10, 9);
            // small, hungry, and then not so small
            s.deepFound.Add("lanternfish"); s.deepGrown = 8; { DeepCreature P() { DeepCreature best = null; foreach (var c in d.Life) if (c.Def.id == "lanternfish" && !c.Eaten && (best == null || (c.B.Pos - d.Hero.Pos).sqrMagnitude < (best.B.Pos - d.Hero.Pos).sqrMagnitude)) best = c; return best; } var a = P(); Cut_(d.World.Clear(a.B.Pos + new Vector3(6, .5f, 3), 1.2f), new Vector3(-1, -.1f, -.5f)); Note("eating"); for (int i = 0, next = 24; i < 30 * 9; i++) { var c = P(); var to = c.B.Pos + c.B.Vel * .12f - d.Hero.Pos; dir_ = to.normalized * .9f; if (to.magnitude < 7 && i > next) { dash = true; next = i + 30; } yield return null; } }
            var jelly = d.Life.Find(c => c.Def.id == "atolla" && c.B.Pos.z > 50).B; Cut_(new Vector3(-10, -73, 52), jelly.Pos - new Vector3(-10, -73, 52)); yield return Go("hollow", 6, t => To(jelly.Pos) * ((jelly.Pos - d.Hero.Pos).magnitude > 3.4f ? .8f : .05f), .7f);
            Cut_(new Vector3(-10, -70, -20), new Vector3(0, .1f, -1)); d.Whale(); yield return Go("sperm whale", 11, t => t < 5 ? new Vector3(-.15f, .12f, -1) * .3f : new Vector3(.4f, .25f, -1) * .55f);
            // the iron ship comes out of the dark, a chain at a time; then somebody else's light finds her
            s.deepMoments.Add("visitors"); d.Moments.Clear(); d.Squid.Reset(); d.Heal(); Cut_(new Vector3(24, -103.5f, -38), new Vector3(-.2f, -.12f, -1)); yield return Go("iron ship", 9, t => new Vector3(-.28f, -.05f, -.55f) * (t < 6 ? .42f : .2f), 1.6f);
            d.Squid.Reset(); d.Heal(); Cut_(new Vector3(20, -106, -44), new Vector3(-.1f, -.10f, -1)); s.deepMoments.Remove("visitors"); d.Moments.Now("visitors"); yield return Go("visitors", 9.5f, t => new Vector3(-.1f, 0, -1) * .03f);
            for (int i = 0; i < 30 * 12 && !d.Moments.Gazing; i++) yield return null; var sub = d.Animals.Find(x => x.d.id == "visitors").b; { var from = d.Hero.Pos - sub.Pos; from.y = 0; var spot = sub.Pos + from.normalized * 6.4f + Vector3.up * .3f; Vector3 Eye() => sub.Pos + Vector3.up * .35f - d.Hero.Pos; Cut_(spot, sub.Pos - spot); sm = Vector3.zero; for (int i = 0; i < 100; i++) { dir_ = Eye().normalized * .02f; yield return null; } Cut_(d.Hero.Pos, Eye()); sm = Vector3.zero; yield return Go("faces", 11, t => Eye().normalized * .02f + Vector3.Cross(Vector3.up, Eye()).normalized * .05f * Mathf.Sin(t * .8f)); }
            var dumbo = d.Life.Find(c => c.Def.id == "dumbo_octopus").B; Cut_(dumbo.Pos + new Vector3(5, .5f, 5), new Vector3(-1, -.1f, -1)); yield return Go("dumbo", 5.5f, t => To(dumbo.Pos) * ((dumbo.Pos - d.Hero.Pos).magnitude > 3.6f ? .8f : .05f));
            Cut_(new Vector3(-50, -148.5f, -56), new Vector3(.25f, -.2f, .9f)); yield return Go("whale fall", 6, t => new Vector3(.75f, .02f, t < 2 ? .8f : .1f) * .7f);
            Cut_(new Vector3(54, -146, -10), new Vector3(.6f, -.05f, .8f)); yield return Go("vents", 5, t => new Vector3(.75f, .10f, .55f) * .55f);
            foreach (var x in new[] { "atolla", "loggerhead", "manta", "humpback", "blue_whale", "siphonophore", "hatchetfish", "isopod" }) if (!s.deepFound.Contains(x)) s.deepFound.Add(x);
            { var path = new[] { DeepWorld.Gate, new Vector3(-47, -114, 25), new Vector3(-50, -110, 36), new Vector3(-50, -106, 48) }; int k = 0; Cut_(DeepWorld.Gate + new Vector3(.5f, .5f, -19), Vector3.forward); yield return Go("garden", 17, t => { if (k < path.Length - 1 && (path[k] - d.Hero.Pos).magnitude < 2.2f) k++; var to = path[k] - d.Hero.Pos; return t < 1 ? Vector3.forward * .2f : k == path.Length - 1 && to.magnitude < 4 ? new Vector3(.25f, 0, .1f) : to.normalized * .62f; }); }
            var stern = new Vector3(45, -144.5f, -18); Cut_(new Vector3(6, -143, -4), new Vector3(34, -148, -34) - new Vector3(6, -143, -4)); yield return Go("wreck", 9.5f, t => t < 2.2f ? To(new Vector3(30, -146, -22)) : t < 6.5f ? To(stern) : To(new Vector3(50, -146, -27)) * .3f, 1f);
            Cut_(new Vector3(-6, -92, -18), new Vector3(.2f, 0, -1)); d.Squid.Reset(); d.Heal(); d.Squid.Provoke(2); Note("squid"); int hits = 0; float cool = 0; var last = d.Squid.State; bool second = false; for (int i = 0; i < 30 * 26; i++)
            {
                var q = d.Squid; cool -= 1 / 30f; if (last != q.State) { Note("squid " + q.State); if (last == DeepSquid.Mood.Past) second = true; last = q.State; } var to = q.B.Pos - d.Hero.Pos; dir_ = q.State switch { DeepSquid.Mood.Stalk => to.normalized * .28f, DeepSquid.Mood.Turn => to.normalized * .05f, DeepSquid.Mood.Charge => to.normalized * .05f, DeepSquid.Mood.Past => new Vector3(.2f, .3f, -1), _ => new Vector3(.1f, .5f, -1) * .6f };
                if (q.State == DeepSquid.Mood.Charge && cool <= 0) { if (second && to.magnitude < 21) { pulse = true; cool = 3; } else if (!second && to.magnitude < 14) { dir_ = sm = (Vector3.Cross(q.B.Fwd, Vector3.up) + Vector3.up * .35f).normalized; dash = true; cool = 2; } } if (cool > 1.2f && !second) dir_ = sm; if (!d.Alive) { hits++; d.Heal(); } if (q.State == DeepSquid.Mood.Away && i > 90) break; yield return null;
            }
            // down through the crack: the bell, the city, the shark that listens, and the answer
            Cut_(DeepWorld.Mouth, new Vector3(.2f, -.75f, .6f)); yield return Go("trench", 6, t => new Vector3(.1f, -.6f, .55f) * .7f);
            Cut_(new Vector3(4, -484, -12), DeepWorld.Bell - new Vector3(4, -484, -12)); yield return Go("bell", 6, t => To(DeepWorld.Bell + Vector3.down * 5) * .5f);
            Cut_(new Vector3(-6, -518, 14), new Vector3(-.75f, -.35f, .7f)); yield return Go("city", 7, t => new Vector3(-.7f, -.32f, .6f) * .7f);
            var room = d.World.Clear(new Vector3(8, -505, 8), 7); Cut_(room, Vector3.forward); d.Shark.Call(room + new Vector3(0, 2, 24)); d.Heal(); yield return Go("shark", 13, t => t < 3 ? new Vector3(.2f, 0, 1) * .3f : t < 4.5f ? new Vector3(.3f, 0, .9f) : To(d.Shark.B.Pos) * .12f, 3.4f, 9.5f);
            Cut_(new Vector3(14, -505, 12), new Vector3(-.6f, -.25f, .5f)); d.Shark.Reset(); d.Moments.Now("answer"); yield return Go("answer", 9, t => new Vector3(-.6f, -.12f, .5f) * .35f, .8f);
            foreach (var x in new[] { "lanternfish", "atolla", "dumbo_octopus", "squid", "whale", "blue_whale", "humpback", "vampire_squid", "anglerfish" }) if (!s.deepFound.Contains(x)) s.deepFound.Add(x); d.Finish(); for (int i = 0; i < 6; i++) yield return null; app.DeepEnd.Hide(); Note("book"); app.OpenBook(app.DeepGate); for (int i = 0; i < 26; i++) yield return null; foreach (int k in new[] { 14, 10, 16 }) { app.DeepBook.Peek(k); for (int i = 0; i < 80; i++) yield return null; } Cut();
        }
        System.Func<Vector2> steer; Vector2 smooth;

        IEnumerator Dive(int level, float seconds)
        {
            if (level < 0) { SaveService.Data.music = 0; for (int i = 0; i < 45; i++) yield return null; Roll(); for (int i = 0; i < seconds * 30; i++) yield return null; Cut(); yield break; } // the home screen
            var g = app.Game; SaveService.Data.music = 0; AudioListener.volume = 1; bool over = false; g.Input.Override = () => smooth = Vector2.Lerp(smooth, steer(), 1 - Mathf.Exp(-Time.deltaTime * 14));
            g.Ended += w => { over = true; Note(w ? "won" : "lost"); }; g.Evolved += () => Note("grew " + (g.Stage + 1)); g.BloomStarted += () => Note("bloom"); g.Hurt += () => Note("bitten " + g.LastBiter.id); g.Died += () => { Note("died"); app.Revive.Hide(); g.AcceptRevive(); };
            g.DraftReady += h => StartCoroutine(Choose(h)); app.Dive(Ui.Cat.levels[level]); for (int i = 0; i < 12; i++) yield return null; Roll();
            int big = 0; for (int i = 0; i < seconds * 30 && !over; i++) { foreach (var x in g.Agents) if (x.Hunting && (x.Body.Pos - g.Player.Body.Pos).magnitude < 9 && i > big) { Note($"hunted {x.Body.Def.id} {x.Body.Size:0.0}"); big = i + 60; } yield return null; }
            for (int i = 0; over && i < 90; i++) yield return null; Cut();
        }
        IEnumerator Choose(System.Collections.Generic.List<MutationDef> h) { Note("cards"); for (int i = 0; i < 30; i++) yield return null; app.Draft.Hide(); app.Game.Take(h[Random.Range(0, h.Count)]); }
        void Note(string s) { scene = s.Replace(' ', '_'); File.AppendAllText(Path.Combine(dir, "film.txt"), $"{frames / 30f:0.0}s {s}\n"); }
        void Roll()
        {
            Time.captureFramerate = 30; QualitySettings.vSyncCount = 0; Application.targetFrameRate = 30; int w = Screen.width, h = Screen.height; if (stills > 0) { rolling = true; StartCoroutine(Shoot()); return; }
            ff = Process.Start(new ProcessStartInfo("ffmpeg", $"-y -loglevel error -f rawvideo -pix_fmt rgba -s {w}x{h} -r 30 -i - -vf vflip -c:v libx264 -threads 4 -preset superfast -crf 16 -pix_fmt yuv420p \"{dir}/video.mp4\"") { UseShellExecute = false, RedirectStandardInput = true, CreateNoWindow = true });
            wav = new FileStream(Path.Combine(dir, "audio.f32"), FileMode.Create); AudioRenderer.Start(); began = Time.realtimeSinceStartup; rolling = true; StartCoroutine(Shoot());
        }
        IEnumerator Shoot()
        {
            var end = new WaitForEndOfFrame();
            while (rolling)
            {
                yield return end; if (!rolling) yield break; Application.targetFrameRate = 30; if (stills > 0) { if (frames++ % stills == 0) ScreenCapture.CaptureScreenshot(Path.Combine(dir, $"{frames:00000}_{scene}.png"), super); continue; }
                int n = AudioRenderer.GetSampleCountForCaptureFrame(); using (var a = new NativeArray<float>(n * 2, Allocator.Temp)) { AudioRenderer.Render(a); var by = a.Reinterpret<byte>(4).ToArray(); wav.Write(by, 0, by.Length); samples += n; }
                var t = ScreenCapture.CaptureScreenshotAsTexture(); var px = new NativeArray<Color32>(t.GetPixels32(), Allocator.Temp).Reinterpret<byte>(4); if (raw == null) raw = new byte[px.Length]; px.CopyTo(raw); ff.StandardInput.BaseStream.Write(raw, 0, raw.Length); Destroy(t); frames++;
            }
        }
        void Cut() { rolling = false; if (stills > 0) { Time.captureFramerate = 0; return; } AudioRenderer.Stop(); wav.Close(); ff.StandardInput.Close(); ff.WaitForExit(); Note($"frames {frames} real {Time.realtimeSinceStartup - began:0}s samples {samples} rate {AudioSettings.outputSampleRate} mode {AudioSettings.speakerMode}"); Time.captureFramerate = 0; }
    }
}
#endif
