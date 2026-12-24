using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Lumivore
{
    /// <summary>Design-system tokens and the handful of widgets every screen is built from.</summary>
    public static class Ui
    {
        public static readonly Color Abyss = Hex("050a33"), Trench = Hex("0a1a5c"), Shelf = Hex("12307a"), Tide = Hex("0f8fb8"), Lume = Hex("6ff0ea"), Ember = Hex("ffa227"), Glow = Hex("fff2c8"), Foam = Hex("e8f7fb"), Mist = Hex("9cc3d8"), Threat = Hex("ff5a4e"), Violet = Hex("a77bff");
        public static GameCatalog Cat;
        static Color Hex(string h) { ColorUtility.TryParseHtmlString("#" + h, out var c); return c; }
        public static Color A(this Color c, float a) { c.a = a; return c; }

        /// <summary>Arabic screens run right to left. Everything is placed through Box, so flipping it there flips every screen; the dive itself keeps its sides, because thumbs do.</summary>
        public static bool Mirror => Loc.Arabic && !KeepSides; public static bool KeepSides;
        static TextAlignmentOptions Side(TextAlignmentOptions a) => !Mirror ? a : a switch { TextAlignmentOptions.Left => TextAlignmentOptions.Right, TextAlignmentOptions.Right => TextAlignmentOptions.Left, TextAlignmentOptions.TopLeft => TextAlignmentOptions.TopRight, TextAlignmentOptions.TopRight => TextAlignmentOptions.TopLeft, _ => a };

        // ---- layout: anchor and pivot are the same corner, which keeps placement readable: Put(new(0, 1), 40, -40, w, h)
        public static RectTransform Box(Transform parent, string name, Vector2 corner, float x, float y, float w, float h)
        {
            if (Mirror) { corner.x = 1 - corner.x; x = -x; } var r = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>(); r.SetParent(parent, false); r.anchorMin = r.anchorMax = r.pivot = corner; r.anchoredPosition = new Vector2(x, y); r.sizeDelta = new Vector2(w, h); return r;
        }
        public static RectTransform Fill(Transform parent, string name, float pad = 0) { var r = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>(); r.SetParent(parent, false); r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = Vector2.one * pad; r.offsetMax = -Vector2.one * pad; return r; }
        public static Image Paint(this RectTransform r, Color c, float radius = 0, Sprite s = null, bool hit = false)
        {
            var i = r.gameObject.AddComponent<Image>(); i.color = c; i.raycastTarget = hit; if (s) { i.sprite = s; i.preserveAspect = true; } else if (radius > 0) { i.sprite = Cat.round; i.type = Image.Type.Sliced; i.pixelsPerUnitMultiplier = 48 / radius; } return i;
        }
        public static Image Icon(Transform p, Sprite s, Color c, Vector2 corner, float x, float y, float size) => Box(p, "Icon", corner, x, y, size, size).Paint(c, 0, s);
        public static TextMeshProUGUI Text(Transform p, string s, float size, Color c, Vector2 corner, float x, float y, float w, float h, TextAlignmentOptions al = TextAlignmentOptions.Left, bool display = false)
        {
            var t = Box(p, "Text", corner, x, y, w, h).gameObject.AddComponent<TextMeshProUGUI>(); t.font = display ? Cat.display : Cat.text; t.fontSize = size; t.color = c; t.alignment = Side(al); t.raycastTarget = false; t.textWrappingMode = TextWrappingModes.Normal; t.overflowMode = TextOverflowModes.Overflow; if (display) t.characterSpacing = -2; t.Say(s); return t;
        }

        public static Button Tappable(RectTransform r, Action click, string sound = "tap")
        {
            var g = r.GetComponent<Graphic>(); if (!g) g = r.Paint(new Color(0, 0, 0, 0), 0, null, true); g.raycastTarget = true; var b = r.gameObject.AddComponent<Button>(); b.transition = Selectable.Transition.None; b.targetGraphic = g; r.gameObject.AddComponent<PressFeel>(); b.onClick.AddListener(() => { if (sound != null) AudioDirector.Play(sound, .6f); Haptics.Tap(10); click(); }); return b;
        }
        public enum Style { Primary, Quiet, Bare }
        public static Button Button(Transform p, string label, Style st, Vector2 corner, float x, float y, float w, float h, Action click, Sprite icon = null)
        {
            var r = Box(p, label, corner, x, y, w, h); r.Paint(st == Style.Primary ? Ember : st == Style.Quiet ? Color.Lerp(Shelf, Tide, .32f).A(.96f) : new Color(0, 0, 0, 0), h * .5f, null, true); var col = st == Style.Primary ? Abyss : Foam; float inset = icon ? h * .62f : 0;
            var t = Text(r, label, st == Style.Primary ? 38 : 30, col, new Vector2(.5f, .5f), inset * .35f, 0, w, h, TextAlignmentOptions.Center, st == Style.Primary); if (icon) { t.ForceMeshUpdate(); float tw = t.preferredWidth; Icon(r, icon, col, new Vector2(.5f, .5f), inset * .35f - tw * .5f - h * .34f, 0, h * .40f); }
            return Tappable(r, click);
        }
        public static Button Round(Transform p, Sprite icon, Vector2 corner, float x, float y, float size, Action click) { var r = Box(p, "Round", corner, x, y, size, size); r.Paint(Trench.A(.80f), 0, Cat.disc, true); var im = Icon(r, icon, Foam, new Vector2(.5f, .5f), 0, 0, size * .44f); if (Mirror && icon == Cat.back) im.transform.localScale = new Vector3(-1, 1, 1); return Tappable(r, click); }
        public static void SetEnabled(Button b, bool on) { b.interactable = on; var g = b.GetComponent<CanvasGroup>(); if (!g) g = b.gameObject.AddComponent<CanvasGroup>(); g.alpha = on ? 1 : .42f; }
        public static void Clear(Transform t) { for (int i = t.childCount - 1; i >= 0; i--) { var g = t.GetChild(i).gameObject; g.SetActive(false); UnityEngine.Object.Destroy(g); } }

        /// <summary>Horizontal meter; the fill keeps its round ends at any value.</summary>
        public sealed class Meter
        {
            readonly RectTransform fill; readonly float w, h; public readonly RectTransform Root; public readonly Image Fill; float shown = -1;
            public Meter(Transform p, Vector2 corner, float x, float y, float w, float h, Color c) { this.w = w; this.h = h; Root = Box(p, "Meter", corner, x, y, w, h); Root.Paint(Color.Lerp(Abyss, c, .26f).A(.88f), h * .5f); /* an empty bar still shows its colour */ fill = Box(Root, "Fill", new Vector2(0, .5f), 0, 0, h, h); Fill = fill.Paint(c, h * .5f); }
            public void Set(float v, bool snap = false) { v = Mathf.Clamp01(v); shown = shown < 0 || snap ? v : Mathf.Lerp(shown, v, 1 - Mathf.Exp(-UnityEngine.Time.unscaledDeltaTime * 10)); fill.sizeDelta = new Vector2(Mathf.Max(h, w * shown), h); Fill.enabled = shown > .004f; }
        }
        public static Vector2 TL => new(0, 1); public static Vector2 TC => new(.5f, 1); public static Vector2 TR => new(1, 1); public static Vector2 CL => new(0, .5f); public static Vector2 CC => new(.5f, .5f); public static Vector2 CR => new(1, .5f); public static Vector2 BL => new(0, 0); public static Vector2 BC => new(.5f, 0); public static Vector2 BR => new(1, 0);
        public static float OutBack(float k) { k -= 1; return 1 + 2.4f * k * k * k + 1.4f * k * k; }
        public static float Out(float k) => 1 - Mathf.Pow(1 - k, 3);
        public static string Time(float s) => $"{(int)s / 60}:{(int)s % 60:00}";
    }

    /// <summary>A window onto a longer column; returns the column, whose height the caller sets.</summary>
    public static class Scroll
    {
        public static RectTransform Make(Transform p, Vector2 corner, float x, float y, float w, float h) { var view = Ui.Box(p, "View", corner, x, y, w, h); view.gameObject.AddComponent<RectMask2D>(); view.Paint(new Color(0, 0, 0, 0), 0, null, true); var list = Ui.Box(view, "List", Ui.TC, 0, 0, w, h); var sr = view.gameObject.AddComponent<ScrollRect>(); sr.content = list; sr.horizontal = false; sr.viewport = view; sr.scrollSensitivity = 40; return list; }
    }

    public sealed class PressFeel : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        float k; bool down; Vector3 baseScale = Vector3.one; void Awake() => baseScale = transform.localScale;
        public void OnPointerDown(PointerEventData e) => down = true; public void OnPointerUp(PointerEventData e) => down = false; public void OnPointerExit(PointerEventData e) => down = false;
        void Update() { float t = down ? 1 : 0; if (Mathf.Approximately(k, t)) return; k = Mathf.MoveTowards(k, t, Time.unscaledDeltaTime * 12); transform.localScale = baseScale * (1 - .06f * k); }
        void OnDisable() { k = 0; down = false; transform.localScale = baseScale; }
    }

    /// <summary>Unscaled tweens. A new tween with the same key replaces the old one.</summary>
    public sealed class Tweens : MonoBehaviour
    {
        static Tweens I; readonly List<(object key, float t, float d, float wait, Action<float> f, Action end)> list = new();
        public static void Create(Transform p) { I = p.gameObject.AddComponent<Tweens>(); }
        public static void Run(object key, float d, Action<float> f, float wait = 0, Action end = null) { if (key != null) I.list.RemoveAll(x => Equals(x.key, key)); if (wait <= 0) f(0); I.list.Add((key, 0, d, wait, f, end)); }
        public static void Clear() => I.list.Clear();
        void Update()
        {
            float dt = Mathf.Min(Time.unscaledDeltaTime, .05f); for (int i = 0; i < list.Count; i++) { var x = list[i]; if (x.wait > 0) { x.wait -= dt; list[i] = x; continue; } x.t += dt; float k = Mathf.Clamp01(x.t / x.d); list[i] = x; if (k >= 1) list.RemoveAt(i--); if (x.key is UnityEngine.Object o && !o) { if (k < 1) list.RemoveAt(i--); continue; } /* its widget is gone */ x.f(k); if (k >= 1) x.end?.Invoke(); }
        }
    }

    public abstract class Screen_
    {
        protected readonly App app; public readonly RectTransform Root; readonly CanvasGroup g; public bool Open { get; private set; }
        protected GameSession Game => app.Game; protected SaveData Save => SaveService.Data; protected GameCatalog Cat => Ui.Cat;
        protected Screen_(App a, Transform parent, string name) { app = a; Root = Ui.Fill(parent, name); g = Root.gameObject.AddComponent<CanvasGroup>(); Root.gameObject.SetActive(false); }
        public void Show() { Open = true; Root.gameObject.SetActive(true); Refresh(); g.blocksRaycasts = true; Tweens.Run(this, .28f, k => { g.alpha = k; Root.localScale = Vector3.one * Mathf.Lerp(1.03f, 1, Ui.Out(k)); }); }
        public void Hide() { if (!Open) return; Open = false; g.blocksRaycasts = false; float a = g.alpha; Tweens.Run(this, .16f, k => g.alpha = a * (1 - k), 0, () => Root.gameObject.SetActive(false)); }
        public virtual void Refresh() { } public virtual void Tick() { }
        /// <summary>Dark scrim for dialogs; the sea stays visible behind.</summary>
        protected void Scrim(float a = .72f) { var r = Ui.Fill(Root, "Scrim", -200); r.Paint(Ui.Abyss.A(a), 0, null, true); }
        protected RectTransform Panel(Vector2 corner, float x, float y, float w, float h, float solid = .88f) { var r = Ui.Box(Root, "Panel", corner, x, y, w, h); r.Paint(Ui.Trench.A(solid), 44, null, true); return r; }
    }
}
