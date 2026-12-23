using System;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Lumivore
{
    /// <summary>Everything brought back so far: animals that turn in front of you, the captain's pages, rare moments and photographs. What is still unknown keeps its silhouette.</summary>
    public sealed class DeepBook : Screen_
    {
        static readonly string[] Names = { "The sea", "The trench", "The log", "Moments", "Album" }; static readonly string[] Where = { "Open water, below 440 metres", "Open water, below 400 metres", "Beside the blue whale", "The trench, after a pulse of light", "Near the iron ship, below 700 metres" };
        readonly RectTransform tabs, body, view; readonly TextMeshProUGUI count; readonly Image pad; int tab, at, page, sure; float spin, drag; Screen_ from; DeepBody show; Transform stage; DeepShot open; DeepCatalog C => app.DeepCat;
        public DeepBook(App a, Transform p) : base(a, p, "DeepBook")
        {
            pad = Ui.Fill(Root, "Pad", -200).Paint(new Color(0, 0, 0, 0), 0, null, true); pad.gameObject.AddComponent<Dragger>().Move = x => { spin -= x * .35f; drag = 2; }; Ui.Round(Root, Cat.back, Ui.TL, 48, -40, 96, Close); Ui.Text(Root, "Book of the Deep", 54, Ui.Glow, Ui.TL, 172, -40, 620, 72, TextAlignmentOptions.Left, true); count = Ui.Text(Root, "", 27, Ui.Mist, Ui.TL, 176, -106, 600, 40); tabs = Ui.Box(Root, "Tabs", Ui.TR, -48, -44, 1090, 84); body = Ui.Fill(Root, "Body"); view = Ui.Fill(Root, "View"); view.gameObject.SetActive(false);
        }
        public void From(Screen_ s) => from = s;
        void Close() { if (open != null) { Shut(); return; } Drop(); DeepAlbum.Forget(); app.Deep.Shelf(false); app.Open(from ?? app.DeepGate); if (from is null or DeepGate) app.Deep.Lobby(); }
        public void Leave() => Close();
        public void Drop() { if (show != null) UnityEngine.Object.Destroy(show.Go); show = null; }
        public override void Refresh() { app.Deep.Shelf(true); stage = app.Deep.transform; open = null; view.gameObject.SetActive(false); Tab(0); }
        public void Peek(int i) { var s = C.species[i]; Tab(s.zone); at = Array.IndexOf(Shelf, s); Draw(); }
        DeepSpecies[] Shelf => C.species.Where(s => s.zone == tab).ToArray();
        public void Tab(int t)
        {
            tab = t; Drop(); if (t < 2) at = Mathf.Max(0, Array.FindIndex(Shelf, s => Save.deepFound.Contains(s.id))); else if (t == 2) page = Mathf.Max(0, DeepStory.Found - 1); Ui.Clear(tabs); for (int i = 0; i < 5; i++) { int k = i; bool on = i == t; var r = Ui.Box(tabs, "Tab", Ui.TL, i * 218, 0, 206, 80); r.Paint(on ? Ui.Shelf.A(.96f) : Ui.Trench.A(.66f), 40, null, true); Ui.Text(r, Names[i], 29, on ? Ui.Foam : Ui.Mist, Ui.CC, 0, 0, 200, 60, TextAlignmentOptions.Center); if (!on) Ui.Tappable(r, () => Tab(k)); } Draw();
        }
        void Draw()
        {
            Ui.Clear(body); pad.raycastTarget = tab < 2; count.Say(tab switch { 2 => Loc.F("{0} of {1} pages", DeepStory.Found, DeepStory.Pages.Length), 3 => Loc.F("{0} of {1} seen", Save.deepMoments.Count, DeepMoments.All.Length), 4 => Loc.F("{0} of {1} pictures", Save.deepShots.Count, DeepAlbum.Most), _ => Loc.F("{0} of {1} found", Save.deepFound.Count, C.species.Length) }); if (tab < 2) Animals(); else if (tab == 2) Log(); else if (tab == 3) Moments(); else Album(); Tick();
        }
        void Animals()
        {
            var list = Ui.Box(body, "List", Ui.TL, 60, -190, 640, 830); var sp = Shelf; float row = Mathf.Min(112, 830f / ((sp.Length + 1) / 2)); for (int i = 0; i < sp.Length; i++) { int k = i; bool known = Save.deepFound.Contains(sp[i].id), on = i == at; var r = Ui.Box(list, "Row", Ui.TL, i % 2 * 320, -(i / 2) * row, 308, row - 13); r.Paint(on ? Ui.Shelf.A(.96f) : Ui.Trench.A(.66f), 30, null, true); var t = Ui.Text(r, known ? sp[i].name : "Unknown", 29, known ? Ui.Foam : Ui.Mist.A(.75f), Ui.CL, 28, 0, 256, row - 24); t.enableAutoSizing = true; t.fontSizeMax = 29; t.fontSizeMin = 20; if (!on) Ui.Tappable(r, () => { at = k; Draw(); }); }
            var s = sp[at]; bool got = Save.deepFound.Contains(s.id); var c = Ui.Box(body, "Card", Ui.BR, -60, 50, 1060, 236); c.Paint(Ui.Abyss.A(.70f), 44); Ui.Text(c, got ? s.name : "Unknown", 56, Ui.Glow, Ui.TL, 44, -26, 700, 70, TextAlignmentOptions.Left, true); Ui.Text(c, s.depth, 28, Ui.Lume, Ui.TR, -44, -30, 380, 40, TextAlignmentOptions.Right); if (got && DeepMeals.Food(s)) Ui.Text(c, Loc.F("Food from size {0}", DeepMeals.Need(s) + 1), 26, Ui.Ember, Ui.TR, -44, -66, 380, 38, TextAlignmentOptions.Right); Ui.Text(c, got ? s.fact : "Still out there. Swim close and stay with it until the ring fills.", 31, Ui.Foam, Ui.TL, 44, -106, 970, 110, TextAlignmentOptions.TopLeft);
            Drop(); show = new DeepBody(stage, s.mesh, s.material, (s.way == DeepWay.Glide ? 4.7f : s.length > 5 ? 7.4f : s.length > 2.4f ? 6 : 5.2f) / s.length) { Pos = new Vector3(0, 500, 0) }; show.GlowScale = got ? 1 : 0; if (!got) { show.HueSV = new Vector4(0, 0, .015f, 0); show.GlowColor = Color.black; } spin = Loc.Arabic ? -35 : 215; drag = 0;
        }
        void Log()
        {
            for (int i = 0; i < DeepStory.Pages.Length; i++) { int k = i; bool got = i < DeepStory.Found, on = i == page; var r = Ui.Box(body, "Page", Ui.TL, 60, -190 - i * 102, 560, 90); r.Paint(on ? Ui.Shelf.A(.96f) : Ui.Trench.A(.66f), 30, null, true); Ui.Text(r, (i + 1).ToString(), 30, got ? Ui.Ember : Ui.Mist.A(.6f), Ui.CL, 30, 0, 50, 60, TextAlignmentOptions.Left, true); var t = Ui.Text(r, got ? DeepStory.Pages[i].title : "Not found yet", 30, got ? Ui.Foam : Ui.Mist.A(.75f), Ui.CL, 88, 0, 450, 70); t.enableAutoSizing = true; t.fontSizeMax = 30; t.fontSizeMin = 21; if (got && !on) Ui.Tappable(r, () => { page = k; Draw(); }); }
            var s = Ui.Box(body, "Sheet", Ui.TR, -60, -190, 1130, 806); if (DeepStory.Found > 0) DeepPage.Draw(s, DeepStory.Pages[page], page); else { s.Paint(Ui.Trench.A(.60f), 44); Ui.Icon(s, C.page, Ui.Mist.A(.5f), Ui.CC, 0, 90, 130); Ui.Text(s, DeepStory.Lead, 36, Ui.Foam, Ui.CC, 0, -70, 860, 160, TextAlignmentOptions.Center); }
        }
        void Moments()
        {
            for (int i = 0; i < DeepMoments.All.Length; i++) { var m = DeepMoments.All[i]; bool got = Save.deepMoments.Contains(m.id); var r = Ui.Box(body, "Moment", Ui.TC, (i == 4 ? 0 : i % 2 - .5f) * 900, -170 - i / 2 * 272, 870, 252); r.Paint(got ? Ui.Shelf.A(.88f) : Ui.Trench.A(.66f), 44); Ui.Icon(r, Cat.star, got ? Ui.Ember : Ui.Mist.A(.30f), Ui.TL, 44, -34, 56); Ui.Text(r, got ? m.name : "Not seen yet", 58, got ? Ui.Glow : Ui.Mist, Ui.TL, 128, -22, 700, 80, TextAlignmentOptions.Left, true); Ui.Text(r, got ? m.line : Where[i], 30, got ? Ui.Foam : Ui.Mist, Ui.TL, 48, -110, 774, 130, TextAlignmentOptions.TopLeft); }
        }
        void Album()
        {
            var all = Save.deepShots; if (all.Count == 0) { Ui.Icon(body, C.camera, Ui.Mist.A(.5f), Ui.CC, 0, 60, 150); Ui.Text(body, "No pictures yet. The camera button stops time while you dive.", 36, Ui.Foam, Ui.CC, 0, -90, 1100, 120, TextAlignmentOptions.Center); return; }
            for (int i = 0; i < all.Count; i++) { var s = all[all.Count - 1 - i]; var r = Ui.Box(body, "Shot", Ui.TC, (i % 6 - 2.5f) * 298, -196 - i / 6 * 206, 284, 190); r.Paint(Ui.Trench.A(.8f), 0, null, true); var im = Ui.Fill(r, "Image", 5); Show(im, DeepAlbum.Picture(s, true), 274f / 180); Ui.Tappable(r, () => Look(s)); }
        }
        /// <summary>Fills a box with the middle of a picture, whatever its shape.</summary>
        static void Show(RectTransform on, Texture2D t, float shape) { var r = on.gameObject.AddComponent<RawImage>(); r.raycastTarget = false; if (!t) { r.color = Ui.Abyss; return; } r.texture = t; float a = t.width / (float)t.height; r.uvRect = a > shape ? new Rect((1 - shape / a) * .5f, 0, shape / a, 1) : new Rect(0, (1 - a / shape) * .5f, 1, a / shape); }
        void Look(DeepShot s)
        {
            if (open != null && open != s) DeepAlbum.Close(open); open = s; sure = 0; view.gameObject.SetActive(true); Ui.Clear(view); var shade = Ui.Fill(view, "Shade", -200); shade.Paint(Ui.Abyss.A(.94f), 0, null, true); var t = DeepAlbum.Picture(s, false); float a = t ? t.width / (float)t.height : 2; float h = Mathf.Min(850, 1640 / a); var r = Ui.Box(view, "Frame", Ui.CC, 0, 44, h * a + 20, h + 20); r.Paint(Ui.Foam); Show(Ui.Fill(r, "Image", 10), t, a);
            var d = C.Get(s.id); Ui.Text(view, d == null ? "" : Save.deepFound.Contains(d.id) ? d.name : "Unknown", 42, Ui.Glow, Ui.BL, 140, 36, 700, 60, TextAlignmentOptions.Left, true); Ui.Text(view, Loc.F("{0} m", s.metres) + (Loc.Arabic ? "، " : ", ") + s.day, 29, Ui.Mist, Ui.BC, 0, 44, 500, 44, TextAlignmentOptions.Center); Ui.Round(view, Cat.back, Ui.TL, 48, -40, 96, Shut);
            Ui.Button(view, "Delete", Ui.Style.Quiet, Ui.BR, -140, 28, 250, 80, () => { if (sure++ == 0) { var b = view.Find("Delete"); if (b) b.GetComponentInChildren<TextMeshProUGUI>().Say("Delete for good?"); return; } open = null; DeepAlbum.Remove(s); view.gameObject.SetActive(false); Draw(); });
        }
        void Shut() { if (open != null) DeepAlbum.Close(open); open = null; view.gameObject.SetActive(false); }
        public bool Viewing => open != null; public void SendLook(DeepShot s) => Look(s);
        public override void Tick() { if (show != null) { drag -= Time.unscaledDeltaTime; if (drag <= 0) spin += Time.unscaledDeltaTime * 14; show.Fwd = Quaternion.Euler(0, spin, 0) * Vector3.right; bool wings = C.species.Length > 0 && Shelf.Length > at && Shelf[at].way == DeepWay.Glide && Shelf[at].id != "sunfish"; show.Amp = wings ? .4f : .06f; show.Tick(0, 0, wings ? Vector3.up + Vector3.back * .8f : null); show.Phase += Time.unscaledDeltaTime * 2; show.Push(); } app.Deep.Stage(new Vector3(0, 500, 0), Loc.Arabic ? 1 : -1); }
    }
    public sealed class Dragger : MonoBehaviour, IDragHandler { public Action<float> Move; public void OnDrag(PointerEventData e) => Move?.Invoke(e.delta.x * 1080f / Screen.height); }
}
