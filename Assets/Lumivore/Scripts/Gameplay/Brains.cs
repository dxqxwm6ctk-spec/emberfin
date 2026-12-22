using UnityEngine;

namespace Lumivore
{
    /// <summary>One behaviour per creature kind. Think runs a few times a second; Act runs every frame.</summary>
    public abstract class Brain
    {
        protected FishAgent me; protected Vector2 goal; protected float speedK = .5f, clock, wanderT;
        public virtual void Init(FishAgent a) { me = a; clock = Random.value * 3; goal = me.Body.Pos; }
        public virtual void Think(GameSession g) { }
        public virtual void Act(GameSession g, float dt) { clock += dt; Go(dt); }
        protected float Speed => me.Body.Def.speed * speedK;
        protected void Go(float dt, float accel = 7)
        {
            Vector2 d = goal - me.Body.Pos; if (d.sqrMagnitude < .3f) wanderT = 0;
            Vector2 v = d.normalized * Speed; v += me.Separation * 1.6f; me.Body.Steer(v, accel * Mathf.Max(1, me.Body.Def.speed * .35f), dt);
        }
        protected void Wander(float step, float range = 9, float vertical = .35f)
        {
            if ((wanderT -= step) > 0) return; wanderT = Random.Range(2.5f, 5f); var o = Random.insideUnitCircle * range; o.y *= vertical; goal = World.Clamp(me.Body.Pos + o, 2);
        }
        protected bool FleeFromPlayer(GameSession g, float sense)
        {
            var p = g.Player; if (!p.Alive) return false; Vector2 d = me.Body.Pos - p.Body.Pos; float r = sense + p.Body.Size * .5f; bool danger = g.PlayerCanEat(me);
            if (!danger || d.sqrMagnitude > r * r) return false; goal = World.Clamp(me.Body.Pos + (d.normalized + Random.insideUnitCircle * .35f) * 4, 1.5f); return true;
        }
        /// <summary>Nearest thing this predator can swallow, the player included.</summary>
        protected Vector2? Prey(GameSession g, float sense, out bool player)
        {
            player = false; Vector2? best = null; float bd = sense * sense; var p = g.Player; if (p.Alive && !p.Safe && !g.Blooming && Rules.CanEat(me.Body.Bulk, p.Body.Bulk)) { float d = (p.Body.Pos - me.Body.Pos).sqrMagnitude; if (d < bd * (1 + p.Light01 * .35f)) { player = true; return p.Body.Pos + p.Body.Vel * .15f; } }
            if (me.Fed > 0) return null; foreach (var o in g.Agents) { if (o == me || o.Body.Def.brain is BrainKind.Jelly or BrainKind.Puffer || o.Body.Bulk > me.Body.Bulk * .5f) continue; float d = (o.Body.Pos - me.Body.Pos).sqrMagnitude; if (d < bd * .3f) { bd = d / .3f; best = o.Body.Pos; } }
            return best;
        }
        public static Brain For(BrainKind k) => k switch { BrainKind.School => new SchoolBrain(), BrainKind.Skittish => new SkittishBrain(), BrainKind.Hunter => new HunterBrain(), BrainKind.Lancer => new LancerBrain(), BrainKind.Ambush => new AmbushBrain(), BrainKind.Puffer => new PufferBrain(), BrainKind.Venom => new VenomBrain(), BrainKind.Jelly => new JellyBrain(), _ => new WanderBrain() };
    }

    public sealed class WanderBrain : Brain { public override void Think(GameSession g) { speedK = .45f; if (FleeFromPlayer(g, me.Body.Def.sense * .55f)) speedK = .95f; else Wander(FishAgent.ThinkStep); } }
    public sealed class SkittishBrain : Brain { public override void Think(GameSession g) { speedK = .5f; if (FleeFromPlayer(g, me.Body.Def.sense)) speedK = 1.25f; else Wander(FishAgent.ThinkStep, 12); } }

    public sealed class SchoolBrain : Brain
    {
        public override void Think(GameSession g)
        {
            speedK = .6f; if (FleeFromPlayer(g, me.Body.Def.sense * .8f)) { speedK = 1.25f; return; }
            if (me.Leader == null || !me.Leader.Active) { me.Leader = null; Wander(FishAgent.ThinkStep, 14, .45f); }
            else { goal = World.Clamp(me.Leader.Body.Pos + me.Slot + me.Leader.Body.Vel * .5f, 1); if ((goal - me.Body.Pos).sqrMagnitude > 4) speedK = 1.05f; }
            var p = g.Player; if (p.Attract > 0 && (p.Body.Pos - me.Body.Pos).sqrMagnitude < p.Attract * p.Attract) { goal = p.Body.Pos; speedK = .5f; }
        }
    }

    public sealed class HunterBrain : Brain
    {
        float tired; bool hot;
        public override void Think(GameSession g)
        {
            tired -= FishAgent.ThinkStep; me.Hunting = false; if (me.BiteCool > 1.2f) { tired = 1; hot = false; } if (me.Stun > 0) { hot = false; speedK = .2f; return; }
            if (FleeFromPlayer(g, me.Body.Def.sense * .6f)) { speedK = 1.1f; hot = false; return; }
            bool onPlayer = false; Vector2? t = null; if (tired <= 0) t = Prey(g, me.Body.Def.sense * (hot ? 1.5f : 1), out onPlayer);
            if (t.HasValue) { goal = t.Value; speedK = 1; if (onPlayer) { me.Hunting = true; if (!hot) g.OnHunted(me); hot = true; if (clock > 5.5f) { tired = 3.2f; hot = false; clock = 0; } } else hot = false; }
            else { hot = false; speedK = .42f; Wander(FishAgent.ThinkStep, 13); }
            if (!hot) clock = 0;
        }
    }

    /// <summary>Barracuda: lines up, holds still for a beat (the tell), then fires straight.</summary>
    public sealed class LancerBrain : Brain
    {
        int phase; Vector2 dir;
        public override void Think(GameSession g)
        {
            if (phase != 0) return; me.Hunting = false; if (me.Stun > 0) return; if (FleeFromPlayer(g, me.Body.Def.sense * .5f)) { speedK = 1.1f; return; } speedK = .5f; Wander(FishAgent.ThinkStep, 14);
            if (clock > 2.4f && Prey(g, me.Body.Def.sense, out bool pl).HasValue && pl) { phase = 1; clock = 0; me.Hunting = true; g.OnHunted(me); }
        }
        public override void Act(GameSession g, float dt)
        {
            clock += dt; var b = me.Body; if (me.Stun > 0) phase = 0;
            if (phase == 0) { Go(dt); return; }
            if (phase == 1) { dir = (g.Player.Body.Pos - b.Pos).normalized; b.Steer(dir * .35f, 20, dt); b.JawTarget = clock * .8f; if (clock > .75f) { phase = 2; clock = 0; b.Vel = dir * b.Def.burst; b.Lunge = 1; g.Fx.Bubbles(b.Pos, 10); } }
            else { b.Steer(dir * b.Def.burst * (1 - clock), 12, dt); b.JawTarget = 1; if (clock > .85f) { phase = 0; clock = 0; b.JawTarget = 0; me.Hunting = false; wanderT = 0; } }
        }
    }

    /// <summary>Angler: hangs in the dark behind a friendly light. Its lure looks like food.</summary>
    public sealed class AmbushBrain : Brain
    {
        float cool, strike; Vector2 dir, home; bool set;
        public override void Think(GameSession g)
        {
            if (!set) { home = me.Body.Pos; set = true; } cool -= FishAgent.ThinkStep; if (strike > 0) return; me.Hunting = false; if (me.Stun > 0) return; if (FleeFromPlayer(g, 5)) { speedK = 1; return; } speedK = .3f; if (me.Body.Fade >= 1) Wander(FishAgent.ThinkStep, 3); if ((me.Body.Pos - home).sqrMagnitude > 40) goal = home;
            if (cool <= 0 && Prey(g, me.Body.Def.sense, out bool pl) is { } t && pl) { strike = 1.15f; me.Hunting = true; dir = (t - me.Body.Pos).normalized; g.OnHunted(me); }
        }
        public override void Act(GameSession g, float dt)
        {
            clock += dt; var b = me.Body; b.GlowScale = 1 + .3f * Mathf.Sin(clock * 2); if (strike <= 0) { Go(dt, 4); return; }
            strike -= dt; if (strike > .72f) { b.GlowScale = .15f; b.JawTarget = 1; b.Steer(-dir * .6f, 12, dt); dir = Vector2.Lerp(dir, (g.Player.Body.Pos - b.Pos).normalized, dt * 5).normalized; if (strike - dt <= .72f) { b.Vel = dir * b.Def.burst; b.Lunge = 1; } }
            else b.Steer(dir * 1.2f, 11, dt); if (strike <= 0) { cool = 2.6f; b.JawTarget = 0; me.Hunting = false; }
        }
    }

    /// <summary>Puffer: soft food until you hesitate next to it, then a ball of spines.</summary>
    public sealed class PufferBrain : Brain
    {
        float full;
        public override void Think(GameSession g) { speedK = .4f; Wander(FishAgent.ThinkStep, 7); var p = g.Player; float d = (p.Body.Pos - me.Body.Pos).magnitude; if (p.Alive && full <= -2.2f && d < me.Body.Def.sense + p.Body.Size * .4f && !g.Blooming) { full = 2.6f; AudioDirector.Play("bubbles_1", .5f, .7f); } }
        public override void Act(GameSession g, float dt) { full -= dt; me.Body.Puff = Mathf.MoveTowards(me.Body.Puff, full > 0 ? 1 : 0, dt * (full > 0 ? 2.1f : 1.3f)); me.Spiky = me.Body.Puff > .62f; if (me.Spiky) speedK = .15f; base.Act(g, dt); }
    }

    /// <summary>Lionfish: venom on every side but the front. Meet it face to face.</summary>
    public sealed class VenomBrain : Brain
    {
        public override void Think(GameSession g) { speedK = .4f; Wander(FishAgent.ThinkStep, 8); }
        public override void Act(GameSession g, float dt) { var p = g.Player; me.Spiky = Vector2.Dot(me.Body.Forward, (p.Body.Pos - me.Body.Pos).normalized) < .15f; base.Act(g, dt); }
    }

    public sealed class JellyBrain : Brain
    {
        public override void Init(FishAgent a) { base.Init(a); me.Spiky = true; }
        public override void Act(GameSession g, float dt) { clock += dt; float k = Mathf.Max(0, Mathf.Sin(clock * 2.4f)); me.Spiky = true; me.Body.Vel = new Vector2(Mathf.Sin(clock * .3f) * .35f, k * 1.1f - .42f + (me.Body.Pos.y < World.Bottom + 5 ? .4f : me.Body.Pos.y > World.Top - 4 ? -.4f : 0)); }
    }
}
