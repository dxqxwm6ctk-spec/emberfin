using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Lumivore
{
    /// <summary>Every video offer in the game: its own violet, a play mark, and what it gives in plain words. Google is asked for nothing until it is tapped; then the video opens as soon as it arrives.</summary>
    public sealed class AdButton
    {
        readonly Button b; readonly RectTransform mark; readonly TextMeshProUGUI title, line; readonly Func<string> says, under; readonly Func<bool> front; readonly Action reward; readonly bool daily; bool wanted, done; float sorry; int shown = -1; static Sprite play;

        /// <summary>Tall buttons carry a second line; short ones say everything in one. daily: gives the day's pearls, so it stops when they run out.</summary>
        public AdButton(Transform p, Vector2 corner, float x, float y, float w, float h, Func<string> says, Func<string> under, Func<bool> front, Action reward, bool daily = false)
        {
            this.says = says; this.under = under; this.front = front; this.reward = reward; this.daily = daily; if (!Ads.Offered) return;
            var r = Ui.Box(p, "Ad", corner, x, y, w, h); r.Paint(Ui.Violet, h * .5f, null, true); b = Ui.Tappable(r, Tap); float m = h * .68f, at = h * .16f, from = at + m + h * .16f, room = w - from - h * .28f;
            mark = Ui.Box(r, "Mark", Ui.CL, at, 0, m, m); mark.pivot = new Vector2(.5f, .5f); mark.anchoredPosition += new Vector2(Ui.Mirror ? -m * .5f : m * .5f, 0); mark.Paint(Ui.Abyss, 0, Ui.Cat.disc); Ui.Icon(mark, Play(), Ui.Glow, Ui.CC, 0, 0, m * .56f).transform.localPosition = new Vector3(m * .04f, 0);
            title = Ui.Text(r, "", under != null ? 40 : 29, Ui.Abyss, Ui.CL, from, under != null ? h * .15f : 0, room, h * .5f, TextAlignmentOptions.Left, true); if (under != null) line = Ui.Text(r, "", 28, Ui.Abyss, Ui.CL, from, -h * .19f, room, h * .34f, TextAlignmentOptions.Left);
            foreach (var t in new[] { title, line }) if (t) { t.textWrappingMode = TextWrappingModes.NoWrap; t.enableAutoSizing = true; t.fontSizeMax = t.fontSize; t.fontSizeMin = 18; }
        }
        public void Tap() { if (!done) wanted = true; }
        /// <summary>Leaving the screen takes the wish back, so a video never opens over something else.</summary>
        public void Reset() { wanted = done = false; sorry = 0; shown = -1; }
        public void Tick()
        {
            if (!b) return; if (wanted && !front()) wanted = false; bool spent = daily && Ads.Left <= 0; if (spent) wanted = false;
            if (wanted) { Ads.Prepare(); if (Ads.State == AdState.Ready) { if (Ads.Watch(() => { if (!daily) done = true; reward(); })) wanted = false; } else if (Ads.State == AdState.None) { wanted = false; sorry = Time.unscaledTime + 4; } }
            int now = done ? 4 : spent ? 3 : wanted || Ads.State == AdState.Showing ? 1 : Time.unscaledTime < sorry ? 2 : 0; if (now == 0 && !SaveService.Data.reducedMotion) mark.localScale = Vector3.one * (1 + .07f * Mathf.Max(0, Mathf.Sin(Time.unscaledTime * 3.2f)));
            if (shown == now) return; shown = now; bool gone = now == 4 || now == 3 && line; b.gameObject.SetActive(!gone); if (gone) return; string note = now == 1 ? "Looking for an ad" : now == 2 ? "No ad right now" : now == 3 ? "More ads tomorrow" : null;
            if (line) { title.Say(says()); line.Say(note ?? under()); } else title.Say(note ?? says()); Ui.SetEnabled(b, now == 0); mark.localScale = Vector3.one;
        }
        static Sprite Play()
        {
            if (play) return play; const int n = 96; var t = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp }; var px = new Color32[n * n];
            for (int y = 0; y < n; y++) for (int x = 0; x < n; x++) { float half = Mathf.Abs(y - 47.5f), a = Mathf.Clamp01(x - 16) * Mathf.Clamp01((84 - x) * .53f - half + .5f); px[y * n + x] = new Color32(255, 255, 255, (byte)(a * 255)); }
            t.SetPixels32(px); t.Apply(false, true); return play = Sprite.Create(t, new Rect(0, 0, n, n), Vector2.one * .5f, 100);
        }
    }
}
