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
        App app; string dir; Process ff; FileStream wav; byte[] raw; long samples; bool rolling; int frames; float began;
        public static IEnumerator Clip(App a, string dir, System.Func<Vector2> steer, int level, float seconds)
        {
            var f = a.gameObject.AddComponent<Film>(); f.app = a; f.dir = dir; f.steer = steer; yield return f.Dive(level, seconds);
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
        void Note(string s) => File.AppendAllText(Path.Combine(dir, "film.txt"), $"{frames / 30f:0.0}s {s}\n");
        void Roll()
        {
            Time.captureFramerate = 30; QualitySettings.vSyncCount = 0; Application.targetFrameRate = 30; int w = Screen.width, h = Screen.height;
            ff = Process.Start(new ProcessStartInfo("ffmpeg", $"-y -loglevel error -f rawvideo -pix_fmt rgba -s {w}x{h} -r 30 -i - -vf vflip -c:v libx264 -preset veryfast -crf 17 -pix_fmt yuv420p \"{dir}/video.mp4\"") { UseShellExecute = false, RedirectStandardInput = true, CreateNoWindow = true });
            wav = new FileStream(Path.Combine(dir, "audio.f32"), FileMode.Create); AudioRenderer.Start(); began = Time.realtimeSinceStartup; rolling = true; StartCoroutine(Shoot());
        }
        IEnumerator Shoot()
        {
            var end = new WaitForEndOfFrame();
            while (rolling)
            {
                yield return end; if (!rolling) yield break; Application.targetFrameRate = 30;
                int n = AudioRenderer.GetSampleCountForCaptureFrame(); using (var a = new NativeArray<float>(n * 2, Allocator.Temp)) { AudioRenderer.Render(a); var by = a.Reinterpret<byte>(4).ToArray(); wav.Write(by, 0, by.Length); samples += n; }
                var t = ScreenCapture.CaptureScreenshotAsTexture(); var px = new NativeArray<Color32>(t.GetPixels32(), Allocator.Temp).Reinterpret<byte>(4); if (raw == null) raw = new byte[px.Length]; px.CopyTo(raw); ff.StandardInput.BaseStream.Write(raw, 0, raw.Length); Destroy(t); frames++;
            }
        }
        void Cut() { rolling = false; AudioRenderer.Stop(); wav.Close(); ff.StandardInput.Close(); ff.WaitForExit(); Note($"frames {frames} real {Time.realtimeSinceStartup - began:0}s samples {samples} rate {AudioSettings.outputSampleRate} mode {AudioSettings.speakerMode}"); Time.captureFramerate = 0; }
    }
}
#endif
