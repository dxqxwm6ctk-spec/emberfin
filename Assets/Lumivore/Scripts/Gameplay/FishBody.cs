using UnityEngine;

namespace Lumivore
{
    /// <summary>Shared physical and visual body: swimming, turning in depth, jaw, puff and glow. All deformation happens on the GPU.</summary>
    public sealed class FishBody : MonoBehaviour
    {
        static readonly int Swim = Shader.PropertyToID("_Swim"), Fx = Shader.PropertyToID("_Fx"), Hue = Shader.PropertyToID("_Hue"), Glow = Shader.PropertyToID("_GlowColor"), JawId = Shader.PropertyToID("_Jaw"), ColorId = Shader.PropertyToID("_Color"), PhaseId = Shader.PropertyToID("_Phase"), ArchId = Shader.PropertyToID("_Arch");
        MeshFilter mf; MeshRenderer mr; MaterialPropertyBlock mpb;
        float phase, yaw = 12, pitch, amp = .08f, bend, jaw, pulse, shown, arch, roll; bool right = true;
        public SpeciesDef Def { get; private set; }
        public bool Free; public Vector2 Pos, Vel; public float Z, Size = 1, JawTarget, Puff, Hit, Threat, Fade = 1, GlowScale = 1, Lunge; public Vector4 HueSV = new(0, 1, 1, 0); public float Spin; public Color GlowColor;
        public float Bulk => Size * Def.bulk;
        public Vector2 Forward => (Vector2)(transform.rotation * Vector3.right).normalized is var f && f.sqrMagnitude > .1f ? f : (right ? Vector2.right : Vector2.left);
        public Vector2 Mouth => Pos + Forward * Size * .40f;
        public Bounds Bounds => mr.bounds;
        public bool IsJelly => Def.brain == BrainKind.Jelly;

        public static FishBody Create(Transform parent) { var g = new GameObject("Fish"); g.transform.SetParent(parent); var b = g.AddComponent<FishBody>(); b.mf = g.AddComponent<MeshFilter>(); b.mr = g.AddComponent<MeshRenderer>(); b.mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; b.mr.receiveShadows = false; b.mpb = new MaterialPropertyBlock(); return b; }
        public void Setup(SpeciesDef d, float size, Vector2 pos, bool faceRight)
        {
            Def = d; name = d.id; mf.sharedMesh = d.mesh; mr.sharedMaterial = d.material; Size = size; Pos = pos; Vel = Vector2.zero; right = faceRight; yaw = right ? 12 : 168; phase = Random.value * 20; JawTarget = jaw = Puff = Hit = Threat = bend = pulse = Lunge = arch = roll = 0; Fade = 0; GlowScale = 1; GlowColor = d.glow; HueSV = new Vector4(0, 1, 1, 0); Spin = 0; shown = 1; Tick(0);
        }
        public void Pulse(float a = .16f) => pulse = a;
        public void SnapJaw() { jaw = 1.1f; JawTarget = 0; }
        public void Steer(Vector2 want, float accel, float dt) { Vel = Vector2.MoveTowards(Vel, want, accel * dt); }

        public void Tick(float dt, float look = 0)
        {
            Pos += Vel * dt; if (!Free) Pos = World.Clamp(Pos, Size * .5f); float sp = Vel.magnitude, rel = Mathf.Clamp01(sp / Mathf.Max(Def.burst, .1f));
            Fade = Mathf.MoveTowards(Fade, 1, dt * 1.6f); Hit = Mathf.MoveTowards(Hit, 0, dt * 5); pulse = Mathf.MoveTowards(pulse, 0, dt * .9f);
            if (IsJelly)
            {
                phase += dt * 2.4f; transform.SetPositionAndRotation(new Vector3(Pos.x, Pos.y, Z + .1f), Quaternion.Euler(-14, phase * 9, -Vel.x * 9)); transform.localScale = Vector3.one * Size;
                mpb.SetColor(ColorId, GlowColor); mpb.SetFloat(PhaseId, phase); mr.SetPropertyBlock(mpb); return;
            }
            if (Mathf.Abs(Vel.x) > .25f + sp * .12f) right = Vel.x > 0;
            float ty = right ? 12 : 168, oy = yaw; yaw = Mathf.MoveTowards(yaw, ty, dt * Mathf.Lerp(420, 760, rel)); float side = Mathf.Cos(yaw * Mathf.Deg2Rad);
            float tp = sp > .2f ? Mathf.Clamp(Mathf.Atan2(Vel.y, Mathf.Max(Mathf.Abs(Vel.x), .4f)) * Mathf.Rad2Deg, -58, 58) : look; float op = pitch; pitch = Mathf.Lerp(pitch, tp, 1 - Mathf.Exp(-dt * 9));
            float turn = dt > 0 ? (yaw - oy) / dt * .0011f + (pitch - op) / dt * .0012f : 0; bend = Mathf.Lerp(bend, Mathf.Clamp(turn, -.5f, .5f), 1 - Mathf.Exp(-dt * 8));
            arch = Mathf.Lerp(arch, 0, 1 - Mathf.Exp(-dt * 7)); phase += dt * (3.2f + sp / Mathf.Max(Size, .3f) * 2.3f); amp = Mathf.Lerp(amp, Mathf.Lerp(.07f, .19f, rel), 1 - Mathf.Exp(-dt * 6)); jaw = Mathf.Lerp(jaw, JawTarget, 1 - Mathf.Exp(-dt * (JawTarget > jaw ? 16 : 24))); Show(dt, side);
        }
        /// <summary>One frame of an authored move: the clip owns the pose, physics waits. Swimming picks up from here afterwards.</summary>
        public void Pose(Vector2 at, Vector2 vel, bool faceRight, in LeapFrame f, float dt)
        {
            Pos = at; Vel = vel; right = faceRight; yaw = Mathf.MoveTowards(yaw, right ? 12 : 168, dt * 900); Fade = 1; Hit = Mathf.MoveTowards(Hit, 0, dt * 5); pulse = Mathf.MoveTowards(pulse, 0, dt * .9f);
            float ease = 1 - Mathf.Exp(-dt * 26); pitch = Mathf.Lerp(pitch, f.pitch, ease); roll = f.roll; arch = Mathf.Lerp(arch, f.arch, ease); bend = f.wag; jaw = f.jaw; amp = Mathf.Lerp(amp, .12f, ease); phase += dt * 16; Show(dt, right ? 1 : -1);
        }
        /// <summary>After a somersault the nose points the right way but the angle has gone all the way round.</summary>
        public void Unwind() { pitch = Mathf.DeltaAngle(0, pitch); roll = 0; }
        /// <summary>A colour that wanders round the wheel.</summary>
        public static Vector4 Turned(Vector4 h, float spin) { if (spin != 0) h.x += Mathf.Repeat(Time.time * spin, 360) * Mathf.Deg2Rad; return h; }
        void Show(float dt, float side)
        {
            transform.SetPositionAndRotation(new Vector3(Pos.x, Pos.y, Z), Quaternion.AngleAxis(pitch * side, Vector3.forward) * Quaternion.Euler(0, yaw, 0) * Quaternion.AngleAxis(roll, Vector3.right));
            float st = Mathf.Clamp(Lunge, 0, 1) * .16f; float s = Size * shown; transform.localScale = new Vector3(s * (1 + st - pulse * .5f), s * (1 - st * .6f + pulse), s * (1 - st * .6f + pulse)); Lunge = Mathf.MoveTowards(Lunge, 0, dt * 3.4f);
            mpb.SetVector(Swim, new Vector4(phase, amp, bend, Puff)); mpb.SetVector(Fx, new Vector4(Hit, Threat, Fade, GlowScale)); mpb.SetVector(Hue, Turned(HueSV, Spin)); mpb.SetColor(Glow, GlowColor); mpb.SetFloat(JawId, jaw); mpb.SetFloat(ArchId, arch); mr.SetPropertyBlock(mpb);
        }
    }
}
