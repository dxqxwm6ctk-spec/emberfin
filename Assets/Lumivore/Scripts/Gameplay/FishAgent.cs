using UnityEngine;

namespace Lumivore
{
    public sealed class FishAgent
    {
        public const float ThinkStep = .14f;
        public readonly FishBody Body; Brain brain; float think;
        public bool Active, Spiky, Hunting; public float Stun, Fed, BiteCool; public FishAgent Leader; public Vector2 Slot, Separation; public int EntryIndex;
        public FishAgent(Transform parent) => Body = FishBody.Create(parent);
        public void Spawn(SpeciesDef d, float size, Vector2 pos, int entry) { Active = true; EntryIndex = entry; Spiky = Hunting = false; Stun = Fed = BiteCool = 0; Leader = null; Body.gameObject.SetActive(true); Body.Setup(d, size, pos, Random.value > .5f); brain = Brain.For(d.brain); brain.Init(this); think = Random.value * ThinkStep; }
        public void Despawn() { Active = false; Body.gameObject.SetActive(false); }
        public void Tick(GameSession g, float dt)
        {
            Stun -= dt; Fed -= dt; BiteCool -= dt; if ((think -= dt) <= 0) { think += ThinkStep; Separate(g); brain.Think(g); }
            brain.Act(g, dt);
            float want = Hunting ? 1 : g.Player.Alive && !Body.IsJelly && g.PlayerCanEat(this) && !Spiky ? -.55f : Spiky || g.CanEatPlayer(this) ? .34f : 0; Body.Threat = Mathf.MoveTowards(Body.Threat, want, dt * 3);
            Body.Tick(dt); if (Body.Def.lightRadius > 0) g.Sea.AddLure(Body.transform.TransformPoint(Body.Def.id == "angler" ? new Vector3(.66f, .47f, 0) : Vector3.zero), Body.Def.lightRadius * Body.Size * Mathf.Clamp(Body.GlowScale, .3f, 1.3f), Body.GlowColor);
        }
        void Separate(GameSession g)
        {
            Separation = Vector2.zero; foreach (var o in g.Agents) { if (o == this) continue; Vector2 d = Body.Pos - o.Body.Pos; float r = (Body.Size + o.Body.Size) * .42f, m = d.sqrMagnitude; if (m < r * r && m > 1e-4f) { float l = Mathf.Sqrt(m); Separation += d / l * (1 - l / r); } }
        }
    }
}
