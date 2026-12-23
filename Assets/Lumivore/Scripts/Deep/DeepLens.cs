using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Lumivore
{
    /// <summary>The camera while time stands still: circle the fish or the nearest animal, move in or out, and see what is in the frame.</summary>
    public sealed class DeepLens
    {
        readonly DeepDive g; float yaw, pitch, dist, wantDist, near = 1.2f, far = 14, roll; Vector3 pivot; readonly List<DeepBody> targets = new(); int at; public bool OnAnimal => at > 0; public int Choices => targets.Count;
        public DeepLens(DeepDive dive) { g = dive; }
        public void Begin(Quaternion rot, float d)
        {
            var e = rot.eulerAngles; yaw = e.y; pitch = Mathf.DeltaAngle(0, e.x); dist = wantDist = d; at = 0; targets.Clear(); targets.Add(g.Hero); foreach (var (b, _, len) in g.Animals) if ((b.Pos - g.Hero.Pos).magnitude < 26 + len) targets.Add(b); targets.Sort((a, b) => (a == g.Hero ? -1 : (a.Pos - g.Hero.Pos).magnitude).CompareTo(b == g.Hero ? -1 : (b.Pos - g.Hero.Pos).magnitude)); if (targets.Count > 5) targets.RemoveRange(5, targets.Count - 5); pivot = Pivot; Limits();
        }
        float Length(DeepBody b) { foreach (var (x, _, len) in g.Animals) if (x == b) return len; return 1; }
        void Limits() { float len = targets[at] == g.Hero ? 1.1f : Length(targets[at]); near = len * .62f + .75f; far = Mathf.Min(48, len * 1.7f + 12); }
        Vector3 Pivot => targets[at].Pos + Vector3.up * (at == 0 ? .15f : 0);
        /// <summary>Looks at the next thing: the hero, then the animals around it.</summary>
        public void Next() { if (targets.Count < 2) return; at = (at + 1) % targets.Count; Limits(); wantDist = Mathf.Lerp(near, far, at == 0 ? .18f : .22f); }
        public void Turn(Vector2 d) { yaw += d.x; pitch = Mathf.Clamp(pitch - d.y, -80, 80); }
        public void Zoom(float by) => wantDist = Mathf.Clamp(wantDist * Mathf.Exp(-by), near, far);
        public void Place(Transform cam, float dt)
        {
            pivot = Vector3.Lerp(pivot, Pivot, 1 - Mathf.Exp(-dt * 7)); wantDist = Mathf.Clamp(wantDist, near, far); var rot = Quaternion.Euler(pitch, yaw, roll); float free = g.World.Field.March(pivot, rot * Vector3.back, wantDist + .4f, .3f); dist = Mathf.Lerp(dist, Mathf.Max(near * .8f, Mathf.Min(wantDist, free)), 1 - Mathf.Exp(-dt * 9)); cam.SetPositionAndRotation(pivot + rot * Vector3.back * dist, rot);
        }
        /// <summary>Kinds clearly in the picture, the best placed first.</summary>
        public List<string> Framed(Camera cam)
        {
            var got = new List<(string id, float k)>(); foreach (var (b, d, len) in g.Animals)
            {
                if (!b.Go.activeInHierarchy || b.Fade < .5f) continue; var v = cam.WorldToViewportPoint(b.Pos); if (v.z < .3f || v.x < .04f || v.x > .96f || v.y < .04f || v.y > .96f) continue; float size = len / (v.z * 2 * Mathf.Tan(cam.fieldOfView * .5f * Mathf.Deg2Rad)); if (size < .11f || len < 12 && !g.World.Field.Sees(cam.transform.position, b.Pos)) continue; got.Add((d.id, Mathf.Min(size, 1) - new Vector2(v.x - .5f, v.y - .5f).magnitude * 1.3f));
            }
            return got.OrderByDescending(x => x.k).Select(x => x.id).Distinct().ToList();
        }
    }
}
