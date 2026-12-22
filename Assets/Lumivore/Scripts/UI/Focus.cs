using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Lumivore
{
    /// <summary>Lets every menu be used without a pointer: arrows or stick move a ring between the buttons of the front screen, accept presses the one inside it.</summary>
    public sealed class Focus
    {
        readonly App app; readonly RectTransform ring; readonly Image image; readonly List<Selectable> found = new(); Selectable at; Vector2 lastPos; Screen_ front; float openedAt; static Sprite sprite; readonly Vector3[] corners = new Vector3[4];
        public Focus(App a, Transform canvas) { app = a; ring = Ui.Box(canvas, "Focus", Ui.CC, 0, 0, 10, 10); image = ring.gameObject.AddComponent<Image>(); image.sprite = Ring(); image.type = Image.Type.Sliced; image.raycastTarget = false; image.color = Ui.Glow; image.enabled = false; }

        public void Tick(Screen_ screen)
        {
            if (screen != front) { front = screen; at = null; openedAt = Time.unscaledTime; } if (screen == null || Controls.Last == Hands.Touch || Clicked()) { at = null; image.enabled = false; return; }
            var step = Controls.Step; bool accept = Controls.Accept && Time.unscaledTime - openedAt > .4f; bool lost = image.enabled && !Usable(at);
            if (lost || step != Vector2.zero || accept)
            {
                Collect(screen); if (found.Count == 0) { image.enabled = false; return; }
                if (lost) at = Nearest(lastPos);
                else if (!at) { at = Main(); if (accept && screen is not DraftScreen) { Press(at); at = null; return; } accept = false; }
                else if (step != Vector2.zero) { if (at is Slider s && step.x != 0) { s.value += step.x * (s.direction == Slider.Direction.RightToLeft ? -1 : 1) * (s.maxValue - s.minValue) * .1f; } else { var n = Next(step); if (n) { at = n; AudioDirector.Play("tap", .25f, 1.3f); } } Reveal(at); }
                if (accept) { lastPos = Center(at); Press(at); }
            }
            image.enabled = Usable(at); if (image.enabled) Place();
        }
        static bool Clicked() { var m = UnityEngine.InputSystem.Mouse.current; if (m != null && (m.leftButton.wasPressedThisFrame || m.delta.ReadValue().sqrMagnitude > 40)) return true; var t = UnityEngine.InputSystem.Touchscreen.current; return t != null && t.primaryTouch.press.wasPressedThisFrame; }
        static bool Usable(Selectable s) => s && s.isActiveAndEnabled && s.IsInteractable();
        void Collect(Screen_ s) { s.Root.GetComponentsInChildren(false, found); found.RemoveAll(x => !Usable(x)); }
        static Vector2 Center(Selectable s) { var r = (RectTransform)s.transform; return r.TransformPoint(r.rect.center); }
        Selectable Main() { foreach (var s in found) if (s.targetGraphic && s.targetGraphic.color == Ui.Ember) return s; return found[0]; }
        Selectable Nearest(Vector2 p) { Selectable best = null; float d = float.MaxValue; foreach (var s in found) { float k = (Center(s) - p).sqrMagnitude; if (k < d) { d = k; best = s; } } return best; }
        Selectable Next(Vector2 dir) { dir.Normalize(); var from = Center(at); Selectable best = null; float min = float.MaxValue; foreach (var s in found) { if (s == at) continue; Vector2 d = Center(s) - from; float along = Vector2.Dot(d, dir), side = Mathf.Abs(d.x * dir.y - d.y * dir.x); if (along < 4 || side > along * 3) continue; float k = along + side * 2; if (k < min) { min = k; best = s; } } return best; }
        static void Press(Selectable s) { Controls.Use(); if (s is Button b) b.onClick.Invoke(); }
        void Reveal(Selectable s)
        {
            var v = s.GetComponentInParent<ScrollRect>(); if (!v || !v.viewport) return; var r = (RectTransform)s.transform; Canvas.ForceUpdateCanvases(); var b = RectTransformUtility.CalculateRelativeRectTransformBounds(v.viewport, r); var w = v.viewport.rect;
            float over = b.max.y - (w.yMax - 60), under = w.yMin + 60 - b.min.y; if (over > 0) v.content.anchoredPosition -= new Vector2(0, over); else if (under > 0) v.content.anchoredPosition += new Vector2(0, under); v.velocity = Vector2.zero;
        }
        void Place()
        {
            var r = (RectTransform)at.transform; r.GetWorldCorners(corners); lastPos = Center(at); float k = ring.lossyScale.x; ring.position = (corners[0] + corners[2]) * .5f; var size = (Vector2)(corners[2] - corners[0]) / k + Vector2.one * 18; ring.sizeDelta = size;
            image.pixelsPerUnitMultiplier = 48 / Mathf.Min(Mathf.Min(size.x, size.y) * .5f, 52); image.color = Ui.Glow.A(.8f + .2f * Mathf.Sin(Time.unscaledTime * 5));
        }
        static Sprite Ring()
        {
            if (sprite) return sprite; const int n = 96; var t = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp }; var px = new Color32[n * n];
            for (int y = 0; y < n; y++) for (int x = 0; x < n; x++) { float d = new Vector2(x - 47.5f, y - 47.5f).magnitude, a = Mathf.Clamp01(47.5f - d) * Mathf.Clamp01(d - 41); px[y * n + x] = new Color32(255, 255, 255, (byte)(a * 255)); }
            t.SetPixels32(px); t.Apply(false, true); return sprite = Sprite.Create(t, new Rect(0, 0, n, n), Vector2.one * .5f, 100, 0, SpriteMeshType.FullRect, Vector4.one * 47);
        }
    }
}
