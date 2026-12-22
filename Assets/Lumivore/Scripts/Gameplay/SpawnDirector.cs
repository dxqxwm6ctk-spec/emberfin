using UnityEngine;

namespace Lumivore
{
    /// <summary>Keeps each stage's population topped up just outside the frame, and guarantees there is always something to eat.</summary>
    public sealed class SpawnDirector
    {
        readonly GameSession g; float timer; readonly int[] alive = new int[32]; public SpawnDirector(GameSession s) => g = s;
        public void Fill() { for (int i = 0; i < 6; i++) Pass(true); }
        public void Tick(float dt) { if ((timer -= dt) > 0) return; timer = .45f; Pass(false); }
        void Pass(bool anywhere)
        {
            var lv = g.Level; System.Array.Clear(alive, 0, alive.Length); int edible = 0; for (int i = g.Agents.Count - 1; i >= 0; i--) { var a = g.Agents[i]; bool stale = g.Stage > lv.spawns[a.EntryIndex].toStage; if (!anywhere && !Visible(a.Body.Pos, 5) && (stale || Mathf.Abs(a.Body.Pos.x - g.Player.Body.Pos.x) > 48)) { g.Release(a); continue; } alive[a.EntryIndex]++; if (g.PlayerCanEat(a)) edible++; }
            for (int i = 0; i < lv.spawns.Length; i++) { var e = lv.spawns[i]; if (g.State == SessionState.Attract && (e.species.IsPredator || e.species.brain is BrainKind.Venom or BrainKind.Puffer)) continue; if (g.Stage < e.fromStage || g.Stage > e.toStage || alive[i] >= e.count) continue; Spawn(i, e, anywhere); if (!anywhere && edible > 9) return; }
        }
        void Spawn(int index, SpawnEntry e, bool anywhere)
        {
            Vector2 at = default; bool ok = false; for (int i = 0; i < 14 && !ok; i++) { at = new Vector2(Random.Range(-World.HalfWidth + 2, World.HalfWidth - 2), Random.Range(World.Bottom + 1.5f, World.Top - 2)); if (e.species.brain == BrainKind.Ambush) at.y = Random.Range(World.Bottom + 1.5f, World.Bottom + 9); ok = !Visible(at, 3) && (at - g.Player.Body.Pos).magnitude > (e.species.IsPredator ? 13 : 7); if (anywhere && !ok) ok = !e.species.IsPredator && (at - g.Player.Body.Pos).magnitude > 5; }
            if (!ok) return; FishAgent lead = null; int n = Mathf.Max(1, e.group);
            for (int i = 0; i < n; i++) { float k = e.sizeScale <= 0 ? 1 : e.sizeScale; var a = g.Rent(); var slot = i == 0 ? Vector2.zero : new Vector2(-(.55f + i * .30f) + Random.Range(-.3f, .3f), Random.Range(-1.3f, 1.3f)); a.Spawn(e.species, Random.Range(e.species.sizeMin, e.species.sizeMax) * k, World.Clamp(at + slot, 1), index); a.Body.Z = g.State == SessionState.Attract ? Random.Range(3.5f, 9f) : 0; if (lead == null) lead = a; else { a.Leader = lead; a.Slot = slot; } if (anywhere) a.Body.Fade = 1; }
        }
        bool Visible(Vector2 p, float pad) { var c = g.Rig.Cam; float d = -c.transform.position.z, h = Mathf.Tan(c.fieldOfView * .5f * Mathf.Deg2Rad) * d + pad, w = h * c.aspect + pad; Vector2 o = p - (Vector2)c.transform.position; return Mathf.Abs(o.x) < w && Mathf.Abs(o.y) < h; }
    }
}
