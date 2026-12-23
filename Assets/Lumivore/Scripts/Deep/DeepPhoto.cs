using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Lumivore
{
    /// <summary>Time stands still and the camera comes loose: drag to circle, pinch to come closer, one button to keep the picture.</summary>
    public sealed class DeepPhoto : Screen_
    {
        readonly TextMeshProUGUI name_, note; readonly RawImage print; readonly RectTransform frame; readonly Image flash; readonly Button swap; float look, noteT; bool busy;
        public DeepPhoto(App a, Transform p) : base(a, p, "DeepPhoto")
        {
            var pad = Ui.Fill(Root, "Pad", -300); pad.Paint(new Color(0, 0, 0, 0), 0, null, true); var h = pad.gameObject.AddComponent<Pincher>(); h.Move = d => app.Deep.Lens.Turn(d * .19f); h.Zoom = z => app.Deep.Lens.Zoom(z);
            // the shutter comes first, so a key or a pad button takes the picture rather than leaving
            Ui.KeepSides = true; var s = Ui.Box(Root, "Shutter", Ui.CR, -64, 0, 176, 176); s.Paint(Ui.Glow, 0, Cat.disc, true); var inner = Ui.Fill(s, "In", 11); inner.Paint(Ui.Trench, 0, Cat.disc); Ui.Icon(s, app.DeepCat.camera, Ui.Glow, Ui.CC, 0, 0, 84); Ui.Tappable(s, Take, null); swap = Ui.Round(Root, app.DeepCat.swap, Ui.CR, -96, 170, 112, () => app.Deep.Lens.Next()); swap.name = "Swap"; Ui.KeepSides = false; Ui.Round(Root, Cat.back, Ui.TL, 48, -40, 96, Close);
            name_ = Ui.Text(Root, "", 44, Ui.Glow, Ui.BC, 0, 92, 1100, 60, TextAlignmentOptions.Center, true); note = Ui.Text(Root, "", 28, Ui.Foam, Ui.BC, 0, 44, 1200, 40, TextAlignmentOptions.Center); foreach (var t in new[] { name_, note }) { t.fontSharedMaterial = t.font == Cat.display ? Cat.displayShade : Cat.textShade; t.UpdateMeshPadding(); }
            frame = Ui.Box(Root, "Print", Ui.CC, 0, 0, 100, 100); frame.Paint(Ui.Foam); var im = Ui.Fill(frame, "Image", 8); print = im.gameObject.AddComponent<RawImage>(); print.raycastTarget = false; frame.gameObject.SetActive(false); var f = Ui.Fill(Root, "Flash", -300); flash = f.Paint(new Color(1, 1, 1, 0)); flash.enabled = false;
        }
        public override void Refresh() { look = 0; busy = false; frame.gameObject.SetActive(false); flash.enabled = false; noteT = 5; note.Say(DeepAlbum.Full ? "The album is full. Delete a picture in the book to keep new ones." : Controls.Last == Hands.Touch ? "Drag to look around, pinch to come closer" : "Drag to look around, scroll to come closer"); swap.gameObject.SetActive(app.Deep.Lens.Choices > 1); }
        public void Close() { if (busy) return; Hide(); app.Deep.Photo(false); app.DeepHud.Show(); }
        public void Take() { if (busy || app.Deep.State != DeepState.Photo) return; busy = true; app.StartCoroutine(Snap()); }
        IEnumerator Snap()
        {
            app.Canvas.enabled = false; yield return new WaitForEndOfFrame(); var shot = ScreenCapture.CaptureScreenshotAsTexture(); app.Canvas.enabled = true; app.Deep.Say("deep_shutter", 1); Haptics.Tap(20); bool room = !DeepAlbum.Full, kept = app.Deep.Develop(shot); float w = Root.rect.width, h = w * shot.height / shot.width; print.texture = shot; frame.gameObject.SetActive(true); flash.enabled = true; float side = Loc.Arabic ? 1 : -1; string news = app.Deep.News(); noteT = news == null ? 4 : 6; note.Say(news ?? (kept ? Loc.F("Saved in the Book of the Deep, {0} of {1}", Save.deepShots.Count, DeepAlbum.Most) : room ? "The picture could not be saved." : "The album is full. Delete a picture in the book to keep new ones."));
            Tweens.Run(frame, 2.4f, k => { float t = k * 2.4f, go = Ui.Out(Mathf.Clamp01((t - .12f) * 2.4f)); flash.color = new Color(1, 1, 1, (Save.reducedMotion ? .25f : .85f) * Mathf.Clamp01(1 - t * 3.2f)); frame.sizeDelta = Vector2.Lerp(new Vector2(w, h), new Vector2(380, 380 * h / w), go); frame.anchoredPosition = Vector2.Lerp(Vector2.zero, new Vector2(side * (w * .5f - 260), -Root.rect.height * .5f + 190), go); frame.localRotation = Quaternion.Euler(0, 0, side * -3 * go); frame.localScale = Vector3.one * (t > 2 ? Mathf.Clamp01((2.4f - t) * 2.5f) : 1); }, 0, () => { frame.gameObject.SetActive(false); flash.enabled = false; print.texture = null; UnityEngine.Object.Destroy(shot); }); yield return new WaitForSecondsRealtime(.5f); busy = false;
        }
        public override void Tick()
        {
            float dt = Time.unscaledDeltaTime; noteT -= dt; note.alpha = Mathf.MoveTowards(note.alpha, noteT > 0 ? 1 : 0, dt * 3); var g = Gamepad.current; if (g != null) { var r = g.rightStick.ReadValue(); if (r.magnitude > .15f) app.Deep.Lens.Turn(r * (130 * dt)); app.Deep.Lens.Zoom((g.rightShoulder.isPressed ? 1 : g.leftShoulder.isPressed ? -1 : 0) * dt * 1.6f); if (g.buttonWest.wasPressedThisFrame) app.Deep.Lens.Next(); }
            if ((look -= dt) > 0) return; look = .2f; var ids = app.Deep.Lens.Framed(Camera.main); name_.Say(ids.Count == 0 ? "" : string.Join(Loc.Arabic ? "، " : ", ", ids.Take(3).Select(x => Known(x) ? Loc.T(app.DeepCat.Get(x).name) : Loc.T("Unknown")).Distinct()));
        }
        bool Known(string id) => Save.deepFound.Contains(id) || app.Deep.Carried.Contains(id);
    }

    /// <summary>One finger or the mouse drags, two fingers or the wheel zoom.</summary>
    public sealed class Pincher : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IDragHandler, IScrollHandler
    {
        public Action<Vector2> Move; public Action<float> Zoom; readonly Dictionary<int, Vector2> down = new(); void OnDisable() => down.Clear();
        public void OnPointerDown(PointerEventData e) => down[e.pointerId] = e.position; public void OnPointerUp(PointerEventData e) => down.Remove(e.pointerId); public void OnScroll(PointerEventData e) => Zoom?.Invoke(Mathf.Clamp(e.scrollDelta.y, -3, 3) * .09f);
        public void OnDrag(PointerEventData e)
        {
            if (down.Count >= 2 && down.ContainsKey(e.pointerId)) { var o = down.First(x => x.Key != e.pointerId).Value; float was = (down[e.pointerId] - o).magnitude, now = (e.position - o).magnitude; if (was > 1 && now > 1) Zoom?.Invoke(Mathf.Log(now / was) * 1.4f); } else Move?.Invoke(e.delta * (1080f / Screen.height)); down[e.pointerId] = e.position;
        }
    }
}
