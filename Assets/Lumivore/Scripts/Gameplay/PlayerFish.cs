using System.Collections.Generic;
using UnityEngine;

namespace Lumivore
{
    /// <summary>The light-eater. Light is stamina, vision and lure at once: dashing dims you, eating relights you.</summary>
    public sealed class PlayerFish
    {
        public readonly FishBody Body; public HeroDef Hero; public readonly Dictionary<MutationId, int> Mutations = new();
        public int Stage, Hearts, MaxHearts; public float Growth, Light01 = 1, Invulnerable, Attract; public bool Alive = true; float dashT, shield, idle, warmth = 1; Vector2 dashDir;
        public readonly Leap Leap; public PlayerFish(Transform parent, TextAsset leap) { Body = FishBody.Create(parent); Leap = new Leap(leap); }
        public int Has(MutationId m) => Mutations.TryGetValue(m, out int n) ? n : 0;
        public bool Dashing => dashT > 0; public bool Safe => Invulnerable > 0 || Leap.Active; public bool ShieldReady => Hero.shieldEvery > 0 && shield <= 0;
        public float EatRatio => Rules.EdibleRatio + .16f * Has(MutationId.IronJaw);
        public float Speed => (5.4f + Body.Size * .75f) * Hero.speed * (1 + .12f * Has(MutationId.QuickFins)) * (1 + .03f * SaveService.Data.upgrades[0]);
        public float DashCost => .34f * Hero.dashCost * Mathf.Pow(.78f, Has(MutationId.Surge));
        public float LightRadius => Mathf.Lerp(3.4f, 8.2f, Light01) * (.75f + Body.Size * .42f) * Hero.lightRadius * (1 + .28f * Has(MutationId.Lantern)) * (1 + .05f * SaveService.Data.upgrades[1]);
        public float Reach => Body.Size * .30f * (1 + .25f * Has(MutationId.WideMaw));

        public void Begin(HeroDef h, SkinDef skin, Vector2 at, Tide tide = Tide.Calm)
        {
            Hero = h; Leap.Clear(); Mutations.Clear(); Stage = 0; Growth = 0; Light01 = 1; Alive = true; Invulnerable = 2; shield = 0; dashT = 0; MaxHearts = 3 + h.extraHearts - (tide == Tide.Thin ? 1 : 0); warmth = tide == Tide.Cold ? .5f : 1; Hearts = MaxHearts; Attract = h.attract; Body.gameObject.SetActive(true);
            Body.Setup(h.species, 1, at, true); Wear(skin); Body.Size = SizeNow(0);
        }
        public void Wear(SkinDef s) { Body.HueSV = new Vector4(s.hue < 0 ? 0 : Mathf.DeltaAngle(Body.Def.baseHue, s.hue) * Mathf.Deg2Rad, s.saturation, s.value, 0); Body.Spin = s.spin; Body.GlowColor = GlowOf(Body.Def, s); }
        public static Color GlowOf(SpeciesDef d, SkinDef s) => s.price == 0 && s.level == 0 ? d.glow : s.glow;
        // Heroes differ in bulk; normalise so each plays at the same scale.
        public float SizeNow(float p01) => Rules.SizeFor(Stage, p01) / Mathf.Lerp(1, Body.Def.bulk, .8f);

        public bool TryDash(Vector2 dir, GameSession g)
        {
            if (!Alive || Leap.Active || dashT > 0 || (Light01 < DashCost && !g.Blooming)) return false; if (!g.Blooming) Light01 -= DashCost; dashT = .24f * Hero.dashPower; dashDir = dir.sqrMagnitude > .05f ? dir.normalized : Body.Forward; dashDir = AimAssist(g, dashDir);
            Body.Lunge = 1; g.Fx.Bubbles(Body.Pos, 14); AudioDirector.Play("dash", .7f, Random.Range(.94f, 1.08f)); Haptics.Tap(); return true;
        }
        Vector2 AimAssist(GameSession g, Vector2 dir) { float best = .82f; Vector2 r = dir; foreach (var a in g.Agents) { if (a.Spiky || !g.PlayerCanEat(a)) continue; Vector2 d = a.Body.Pos - Body.Pos; if (d.sqrMagnitude > 42) continue; float k = Vector2.Dot(d.normalized, dir); if (k > best) { best = k; r = d.normalized; } } return r; }

        public void Tick(Vector2 stick, GameSession g, float dt)
        {
            Invulnerable -= dt; shield -= dt; if (!Alive) { Body.Tick(dt); return; }
            Light01 = Mathf.Min(1, Light01 + dt * .15f * warmth * (1 + .08f * SaveService.Data.upgrades[2])); float s = Speed * (g.Blooming ? 1.22f : 1);
            if (Leap.Active || g.State == SessionState.Playing && Leap.TryStart(this, dashT > 0 ? dashDir : stick, dashT > 0, dt)) { dashT = 0; Body.Size = Mathf.Lerp(Body.Size, SizeNow(g.StageProgress), 1 - Mathf.Exp(-dt * 5)); Body.Threat = 0; Leap.Tick(this, stick.x, g, dt); return; }
            if (dashT > 0) { dashT -= dt; Body.Vel = dashDir * s * 2.7f; if (Random.value < dt * 40) g.Fx.Bubbles(Body.Pos - dashDir * Body.Size * .5f, 1); }
            else Body.Steer(Vector2.ClampMagnitude(stick, 1) * s, (stick.sqrMagnitude > .01f ? 26 : 11) * Mathf.Max(1, Body.Size * .6f), dt);
            idle = stick.sqrMagnitude < .02f ? idle + dt : 0; if (idle > .3f) Body.Vel += new Vector2(0, Mathf.Sin(Time.time * 1.7f)) * dt * .9f;
            float jaw = 0; Vector2 mouth = Body.Mouth; foreach (var a in g.Agents) { if (a.Spiky || !g.PlayerCanEat(a)) continue; Vector2 d = a.Body.Pos - mouth; float r = Body.Size * 1.15f + a.Body.Size * .4f; if (d.sqrMagnitude < r * r && Vector2.Dot(d, Body.Forward) > -.1f) { jaw = Mathf.Max(jaw, 1.15f - d.magnitude / r); Body.Vel += d.normalized * dt * 9; } }
            Body.JawTarget = Mathf.Clamp01(jaw * 1.7f); Body.Size = Mathf.Lerp(Body.Size, SizeNow(g.StageProgress), 1 - Mathf.Exp(-dt * 5)); Body.GlowScale = Mathf.Lerp(.35f, 1.35f, Light01) + (g.Blooming ? 1.2f : 0); Body.Fade = 1;
            Body.Threat = Invulnerable > 0 && Mathf.Sin(Time.time * 26) > 0 ? -.8f : 0; Body.Tick(dt); g.Fx.Trail(Body.Pos - Body.Forward * Body.Size * .46f, Body.Vel.magnitude, Body.Size, Profile.TrailOf(Profile.Level), Body.GlowColor, dt);
        }
        /// <summary>Returns true if the bite landed.</summary>
        public bool Bite(GameSession g, Vector2 from)
        {
            if (!Alive || Safe || g.Blooming) return false; Vector2 away = (Body.Pos - from).normalized; Body.Vel = away * 11; dashT = 0; Body.Hit = 1;
            if (ShieldReady) { shield = Hero.shieldEvery; Invulnerable = 1.2f; g.Fx.Ring(Body.Pos, Body.Size * 2.4f, Body.GlowColor); AudioDirector.Play("bubbles_0", 1, .8f); return false; }
            Hearts--; Invulnerable = 2; Light01 = Mathf.Max(.25f, Light01 - .25f); if (Has(MutationId.Flash) > 0) g.StunAround(Body.Pos, 7, 4); if (Hearts <= 0) Alive = false; return true;
        }
    }
}
