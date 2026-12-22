using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using UnityEngine.Video;

namespace Lumivore
{
    /// <summary>The opening film (Art/src/splash.py). It covers the menu while the game warms up behind it, then dissolves into it. Any tap or key skips it, and a device that cannot play it goes straight to the menu.</summary>
    public sealed class Splash : MonoBehaviour, IPointerDownHandler
    {
        public static readonly Color Dark = new(.008f, .016f, .055f); static readonly Color Water = new(.004f, .20f, .29f); const float Sink = .32f, Dissolve = .5f; // the name sinks into plain water first, so it never overlaps the menu's own title
        public static Splash Showing { get; private set; }
        VideoPlayer film; RenderTexture frame; RawImage picture; Image cover; CanvasGroup group; bool skip, broken; double clock; System.Action done;

        public static void Play(VideoClip clip, Transform canvas, System.Action done)
        {
            var r = Ui.Fill(canvas, "Splash"); var cover = r.Paint(Dark, 0, null, true); var s = r.gameObject.AddComponent<Splash>(); s.cover = cover; Showing = s; s.done = done; s.group = r.gameObject.AddComponent<CanvasGroup>();
            s.frame = new RenderTexture((int)clip.width, (int)clip.height, 0) { name = "Splash" }; s.frame.Create(); s.picture = Ui.Fill(r, "Film").gameObject.AddComponent<RawImage>(); s.picture.texture = s.frame; s.picture.raycastTarget = false; s.picture.enabled = false;
            var v = s.film = r.gameObject.AddComponent<VideoPlayer>(); v.playOnAwake = false; v.waitForFirstFrame = true; v.skipOnDrop = true; v.timeReference = VideoTimeReference.ExternalTime; v.audioOutputMode = VideoAudioOutputMode.None; v.renderMode = VideoRenderMode.RenderTexture; v.targetTexture = s.frame; v.timeUpdateMode = VideoTimeUpdateMode.UnscaledGameTime; v.clip = clip; v.errorReceived += (_, e) => { Debug.LogWarning("[Splash] " + e); s.broken = true; }; v.Prepare(); s.StartCoroutine(s.Run());
        }
        public void OnPointerDown(PointerEventData e) => skip = true;
        bool Pressed => skip || Keyboard.current != null && Keyboard.current.anyKey.wasPressedThisFrame || Gamepad.current != null && (Gamepad.current.buttonSouth.wasPressedThisFrame || Gamepad.current.startButton.wasPressedThisFrame);
        IEnumerator Run()
        {
            float t = 0; while (!film.isPrepared && !broken && t < 3) { t += Time.unscaledDeltaTime; yield return null; }
            int calm = 0; for (t = 0; calm < 4 && t < 1.2f; t += Time.unscaledDeltaTime) { calm = Time.unscaledDeltaTime < .04f ? calm + 1 : 0; yield return null; } // let the loading hitches pass on the dark screen, not in the film
            if (film.isPrepared && !broken)
            {
                film.Play(); t = 0; while (film.frame < 1 && !broken && t < 1) { t += Time.unscaledDeltaTime; yield return null; }
                picture.enabled = !broken; AudioDirector.Play("splash"); float length = (float)film.length, at = 0; skip = false;
                while (!broken && at < length + 3 && film.time < length - Sink) { at += Time.unscaledDeltaTime; if (at > .25f && Pressed) break; yield return null; }
            }
            if (picture.enabled) { cover.color = Water; for (t = 0; t < 1; t += Mathf.Min(Time.unscaledDeltaTime, .05f) / Sink) { picture.color = new Color(1, 1, 1, 1 - t * t * (3 - 2 * t)); picture.rectTransform.localScale = Vector3.one * (1 + .05f * t * t); yield return null; } picture.enabled = false; }
            Controls.Use(); done(); for (t = 0; t < 1; t += Mathf.Min(Time.unscaledDeltaTime, .05f) / Dissolve) { group.alpha = 1 - t * t * (3 - 2 * t); yield return null; }
            Destroy(gameObject);
        }
        void Update()
        {
            AudioDirector.Duck(0); if (film && film.isPlaying) film.externalReferenceTime = clock += Mathf.Min(Time.unscaledDeltaTime, .034f); // the film's clock stands still through a hitch, so no picture is ever skipped to catch up
            if (!picture) return; var size = ((RectTransform)transform).rect.size; float wide = (float)frame.width / frame.height, here = size.x / Mathf.Max(1, size.y); // fill the screen, crop the rest
            picture.uvRect = here > wide ? new Rect(0, (1 - wide / here) / 2, 1, wide / here) : new Rect((1 - here / wide) / 2 + .024f * Mathf.Clamp01(1 - (float)film.time / 2.4f), 0, here / wide, 1); // the camera starts a little left, which a narrow screen would show as an off-centre name
        }
        void OnDestroy() { if (Showing == this) Showing = null; if (film) film.Stop(); if (frame) { frame.Release(); Destroy(frame); } }
    }
}
