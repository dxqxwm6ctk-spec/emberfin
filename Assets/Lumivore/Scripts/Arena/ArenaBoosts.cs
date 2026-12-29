using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEngine;

namespace Lumivore
{
    /// <summary>The x2, x3, x5 and x10 that float in the open sea, and the one we hold. The server decides who takes them; this only shows them.</summary>
    public sealed class ArenaBoosts
    {
        sealed class Orb { public int id, times; public Vector2 at; public float born; public Transform t; }
        readonly List<Orb> all = new(); readonly Stack<Transform> spare = new(); readonly Transform root; float until, full;
        public ArenaBoosts(Transform r) => root = r;
        /// <summary>How many times faster we grow right now; 1 is the ordinary pace.</summary>
        public int Times { get; private set; } = 1; public float Left => Mathf.Max(0, until - Time.unscaledTime); public float Share => full > 0 ? Mathf.Clamp01(Left / full) : 0; public int Count => all.Count; public int Taken { get; private set; }
        public static Color Tint(int times) => times switch { 2 => Ui.Lume, 3 => new Color(.42f, .90f, .42f), 5 => Ui.Violet, _ => Ui.Ember };
        public void Clear() { foreach (var o in all) Drop(o); all.Clear(); Lost(); }
        public void Lost() { Times = 1; until = full = 0; }
        void Drop(Orb o) { o.t.gameObject.SetActive(false); spare.Push(o.t); }

        public void Read(BinaryReader r)
        {
            var now = new HashSet<int>(); for (int n = r.ReadByte(); n > 0; n--)
            {
                int id = r.ReadUInt16(), times = r.ReadByte(); var at = new Vector2(r.ReadInt16() * .01f, r.ReadInt16() * .01f); now.Add(id); if (all.Exists(x => x.id == id)) continue;
                var t = spare.Count > 0 ? spare.Pop() : Make(); t.gameObject.SetActive(true); var c = Tint(times); var s = t.GetComponentsInChildren<SpriteRenderer>(); s[0].color = c.A(.28f); s[1].color = c; s[2].color = Color.Lerp(Ui.Abyss, c, .16f).A(.92f); var text = t.GetComponentInChildren<TextMeshPro>(); text.text = "x" + times; text.fontSize = times > 9 ? 6.4f : 7.6f; text.color = Color.Lerp(c, Color.white, .55f); t.position = new Vector3(at.x, at.y, -.2f); t.localScale = Vector3.zero;
                all.Add(new Orb { id = id, times = times, at = at, born = Time.unscaledTime, t = t });
            }
            for (int i = all.Count - 1; i >= 0; i--) if (!now.Contains(all[i].id)) { Drop(all[i]); all.RemoveAt(i); }
        }
        /// <summary>True when a new one was just picked up.</summary>
        public bool Hold(BinaryReader r) { int times = r.ReadByte(); float left = r.ReadUInt16() * .1f; bool fresh = times > 1 && (times != Times || left > Left + 1); Times = times; full = left; until = Time.unscaledTime + left; if (fresh) Taken++; return fresh; }
        Transform Make()
        {
            var t = new GameObject("Boost").transform; t.SetParent(root); void Disc(Sprite s, float size, int order) { var d = new GameObject("Disc").AddComponent<SpriteRenderer>(); d.transform.SetParent(t, false); d.sprite = s; d.sortingOrder = order; d.transform.localScale = Vector3.one * (size / s.bounds.size.x); }
            Disc(Ui.Cat.disc, 2.5f, 11); Disc(Ui.Cat.disc, 1.7f, 12); Disc(Ui.Cat.disc, 1.46f, 13); var n = new GameObject("Number").AddComponent<TextMeshPro>(); n.transform.SetParent(t, false); n.font = Ui.Cat.display; n.alignment = TextAlignmentOptions.Center; n.rectTransform.sizeDelta = new Vector2(3, 1.4f); n.textWrappingMode = TextWrappingModes.NoWrap; n.GetComponent<MeshRenderer>().sortingOrder = 14; return t;
        }
        /// <summary>They bob where they are, and grow with the camera's distance so a big fish can still read them.</summary>
        public void Tick(float distance)
        {
            float now = Time.unscaledTime, size = Mathf.Clamp(distance * .045f, .8f, 1.7f); foreach (var o in all) { float k = Mathf.Clamp01((now - o.born) / .4f); o.t.position = new Vector3(o.at.x, o.at.y + Mathf.Sin(now * 1.7f + o.id) * .18f, -.2f); o.t.localScale = Vector3.one * (size * k * (1 + .06f * Mathf.Sin(now * 3.4f + o.id))); }
        }
        /// <summary>For the playtest: where the nearest one is.</summary>
        public bool Nearest(Vector2 from, out Vector2 at) { float d = 1e9f; at = from; foreach (var o in all) if ((o.at - from).sqrMagnitude < d) { d = (o.at - from).sqrMagnitude; at = o.at; } return all.Count > 0; }
    }
}
