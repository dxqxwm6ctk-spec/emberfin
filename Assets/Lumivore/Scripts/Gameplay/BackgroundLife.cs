using System.Collections.Generic;
using UnityEngine;

namespace Lumivore
{
    /// <summary>Scenery that swims: hazy schools behind the play plane and, now and then, something enormous passing far away. Never interacts with the game.</summary>
    public sealed class BackgroundLife
    {
        const int Schools = 3, PerSchool = 9; readonly List<FishBody> small = new(); readonly FishBody giant; readonly Vector2[] slot = new Vector2[Schools * PerSchool]; readonly float[] heading = new float[Schools], clock = new float[Schools]; float giantWait;
        public BackgroundLife(GameCatalog c, Transform parent)
        {
            var root = new GameObject("Background life").transform; root.SetParent(parent); var sprat = c.Species("sprat"); var mack = c.Species("mackerel");
            for (int i = 0; i < Schools * PerSchool; i++) { var b = FishBody.Create(root); b.Free = true; b.Setup(i / PerSchool == 1 ? mack : sprat, 1, Vector2.zero, true); small.Add(b); } giant = FishBody.Create(root); giant.Free = true; giant.Setup(c.Species("shark"), 15, new Vector2(999, 0), true);
        }
        public void Reset(Vector2 cam)
        {
            for (int s = 0; s < Schools; s++) { heading[s] = Random.value > .5f ? 1 : -1; clock[s] = Random.value * 10; Place(s, cam.x + Random.Range(-16f, 16f), Random.Range(-3f, 10f)); } giantWait = Random.Range(14f, 40f); giant.gameObject.SetActive(false);
        }
        void Place(int s, float x, float y) { float z = 9 + s * 4; for (int i = 0; i < PerSchool; i++) { int k = s * PerSchool + i; slot[k] = new Vector2(Random.Range(-3.4f, 3.4f), Random.Range(-1.3f, 1.3f)); var b = small[k]; b.Z = z + Random.Range(-1f, 1f); b.Size = Random.Range(.8f, 1.15f) * (s == 1 ? 1.7f : 1); b.Pos = new Vector2(x, y) + slot[k]; b.Vel = new Vector2(heading[s] * 2, 0); b.Fade = 1; } }
        public void Tick(Vector2 cam, float dt)
        {
            for (int s = 0; s < Schools; s++)
            {
                clock[s] += dt; float range = 26 + s * 6; Vector2 mid = Vector2.zero; for (int i = 0; i < PerSchool; i++) mid += small[s * PerSchool + i].Pos; mid /= PerSchool; if ((mid.x - cam.x) * heading[s] > range) { Place(s, cam.x - heading[s] * range, Random.Range(-3f, 10f)); continue; }
                for (int i = 0; i < PerSchool; i++) { int k = s * PerSchool + i; var b = small[k]; var want = new Vector2(heading[s] * 2.1f, Mathf.Sin(clock[s] * .5f + i * .25f) * .5f) + (mid + slot[k] - b.Pos) * .35f; b.Steer(want, 3, dt); b.Tick(dt); }
            }
            if (!giant.gameObject.activeSelf) { if ((giantWait -= dt) > 0) return; float d = Random.value > .5f ? 1 : -1; giant.gameObject.SetActive(true); giant.Z = 34; giant.Pos = new Vector2(cam.x - d * 42, Random.Range(1f, 6f)); giant.Vel = new Vector2(d * 5.5f, 0); giant.Fade = 1; }
            giant.Tick(dt); if (Mathf.Abs(giant.Pos.x - cam.x) > 48) { giant.gameObject.SetActive(false); giantWait = Random.Range(45f, 90f); }
        }
    }
}
