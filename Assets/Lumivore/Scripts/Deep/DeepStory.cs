using UnityEngine;

namespace Lumivore
{
    /// <summary>The log of the Lantern Rose: eight sealed pages, found in order, each naming where the next one lies.</summary>
    public static class DeepStory
    {
        public sealed class Page { public string title, date, text, next; public int zone; public Vector3 at; }
        static Page P(int zone, float x, float y, float z, string date, string title, string text, string next) => new() { zone = zone, at = new Vector3(x, y, z), date = date, title = title, text = text, next = next };
        public static readonly Page[] Pages = {
            P(0, -23, -27, 24, "3 March 1891", "A light under the keel", "Third night over the same water. When the lamps are out we all see it: a gold light far below us, rising after dusk and sinking before dawn. The mate calls it a shoal. No shoal holds still when I lower a line beside it. I am staying.", "The current carried the next page into the Hollow, the cave in the cliff at 580 metres."),
            P(0, 4, -81, 72, "5 March 1891", "The lantern with no oil", "We sent an unlit lantern down on the long line, to see if anything would come to it. It came back burning. There is no oil in it and no heat, and it has not gone out since. I have hung it where the whole crew can see it.", "The next page lies among the bones of a whale, on the floor at 970 metres."),
            P(0, -43.5f, -150.6f, -37, "9 March 1891", "The whale", "A dead whale came up beside us today, and by evening it had gone down again. I watched the small lights follow it, hundreds of them, like people walking behind a coffin. Nothing is wasted down there. I have stopped calling it dark.", "The next page never left the ship. Look under the lamp of the Lantern Rose, at 940 metres."),
            P(0, 47.6f, -148.3f, -27.5f, "11 March 1891", "The storm", "The glass fell all morning, and by noon the sea was over the hatches. I put the crew in both boats, all nineteen, and saw them clear. Then I went back for the lantern. If the Rose goes down, let her go down lit, so that whatever sent it can find her.", "She did not stay with her ship. Find the crack in the sea floor, at 1000 metres."),
            P(0, -8, -156.5f, -4, "11 March, night", "Through the floor", "The chain ran out when the Rose rolled, and the diving bell dropped with me in it: past the ship, past the sea floor, through a crack no wider than a church door. The air holds. Small fish with embers under their skin are circling the window. They seem to be waiting for me.", "Follow the crack down. The bell still hangs in the trench, at 2460 metres."),
            P(1, .4f, -487.7f, -30, "12 March 1891", "The bell", "The chain has caught on an arch of rock and I hang here like a lantern myself. I have air for a day. Something very large goes by and does not see me, but it turns its head when I cough. So I sit still, and write, and the embers sit with me.", "She left the bell for the white towers, at 3260 metres."),
            P(1, -28, -538, 33, "No date", "White towers", "I opened the bell and the embers closed round me like a coat, and the cold did not come in. They have lit my way between towers as white as salt and warm to the touch. There is gold light on the last of them, and it comes from below. It is the same light. I was never following a shoal.", "One page is left. It lies in the pit beyond the towers, where the gold light is, at 4000 metres."),
            P(1, 34, -581, 64, "No date", "The first lantern", "It is made of glass, and it is alive, and it is older than any ship. It has no fire of its own. The embers bring theirs: each one swims up to the edge of the sun, comes all this way down, and leaves a little inside. That is all the gold light ever was. I have left mine. If you can read this, you carry one too.", "The log ends here. The lantern is still lit.") };
        public static int Found => Mathf.Clamp(SaveService.Data.deepPages, 0, Pages.Length); public static Page Next => Found < Pages.Length ? Pages[Found] : null;
        /// <summary>Where to look now, in one line.</summary>
        public static string Lead => Found == 0 ? "The first page of a captain's log drifts by the cliff, at 340 metres." : Pages[Found - 1].next;
    }

    /// <summary>The page that is waiting in the water now: a brass tube, slowly turning, that chimes when you come near.</summary>
    public sealed class DeepLog
    {
        readonly Transform t; readonly DeepProp prop; DeepStory.Page page; Vector3 at; float chime, k; public Vector3 At => at; public bool Here => page != null && t.gameObject.activeSelf;
        public DeepLog(DeepCatalog c, Transform parent) { prop = c.Prop("log_tube"); var g = new GameObject("LogPage"); t = g.transform; t.SetParent(parent); g.AddComponent<MeshFilter>().sharedMesh = prop.mesh; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = prop.material; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false; t.localScale = Vector3.one * 1.15f; g.SetActive(false); }
        public void Hide() { page = null; t.gameObject.SetActive(false); }
        public void Tick(DeepDive g, float dt)
        {
            var now = DeepStory.Next; if (now == null || now.zone != g.Zone) { if (page != null) Hide(); return; }
            if (now != page) { page = now; at = g.World.Clear(now.at, now.zone == 1 && now.at.y > -500 ? .4f : 1.1f); t.gameObject.SetActive(true); chime = 0; }
            k += dt; float d = (g.Hero.Pos - at).magnitude; t.SetPositionAndRotation(at + Vector3.up * Mathf.Sin(k * .9f) * .16f, Quaternion.Euler(14 * Mathf.Sin(k * .5f), k * 24, 18 + 8 * Mathf.Sin(k * .7f))); g.Light.Lamp(t.position + Vector3.up * .5f, 9.5f, new Color(1.9f, 1.25f, .55f) * (.8f + .2f * Mathf.Sin(k * 2.1f)));
            if ((chime -= dt) < 0 && d < 30 && g.Swimming) { chime = Mathf.Lerp(1.6f, 4.5f, d / 30); g.Voice("deep_near", at, Mathf.Lerp(.9f, .35f, d / 30)); } if (d < 2.1f && g.Swimming) g.Read(page);
        }
    }
}
