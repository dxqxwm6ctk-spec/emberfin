using UnityEngine;

namespace Lumivore
{
    /// <summary>One living model in 3D: where it is, where it points, and the numbers its shader bends it with.</summary>
    public sealed class DeepBody
    {
        static readonly int Swim = Shader.PropertyToID("_Swim"), Fx = Shader.PropertyToID("_Fx"), Hue = Shader.PropertyToID("_Hue"), Glow = Shader.PropertyToID("_GlowColor"), JawId = Shader.PropertyToID("_Jaw"), PitchId = Shader.PropertyToID("_Pitch");
        public readonly GameObject Go; public readonly Transform T; readonly MeshFilter mf; readonly MeshRenderer mr; readonly MaterialPropertyBlock mpb = new();
        public Vector3 Pos, Vel, Fwd = Vector3.forward; public float Size = 1, Phase, Amp = .1f, Flare, Reach = 1, Jaw, JawTarget, Hit, Reveal, Fade = 1, GlowScale = 1, Bank, Beat = 1; public Vector4 HueSV = new(0, 1, 1, 0); public float Spin; public Color GlowColor = Color.white; float bend, pitchBend; Vector3 last = Vector3.forward; Quaternion rot = Quaternion.identity;
        public DeepBody(Transform parent, Mesh m, Material mat, float size) { Go = new GameObject(m.name); T = Go.transform; T.SetParent(parent, false); mf = Go.AddComponent<MeshFilter>(); mr = Go.AddComponent<MeshRenderer>(); mf.sharedMesh = m; mr.sharedMaterial = mat; mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; mr.receiveShadows = false; mr.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off; mr.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off; Size = size; Phase = Random.value * 20; }
        public bool Seen => mr.isVisible;
        public void Set(Mesh m, Material mat) { mf.sharedMesh = m; mr.sharedMaterial = mat; }
        public void Face(Vector3 f) { Fwd = last = f.normalized; bend = pitchBend = 0; }
        /// <summary>Turns toward a direction at a rate in degrees a second.</summary>
        public void Turn(Vector3 want, float rate, float dt) { if (want.sqrMagnitude > 1e-4f) Fwd = Vector3.RotateTowards(Fwd, want.normalized, rate * Mathf.Deg2Rad * dt, 0).normalized; }
        public Vector3 Local(Vector3 p) => T.TransformPoint(p);
        public void Tick(float dt, float beat, Vector3? upHint = null)
        {
            if (dt > 0) { var right = Vector3.Cross(Vector3.up, Fwd).normalized; float yaw = Vector3.Dot(Fwd - last, right) / dt, pit = (Fwd.y - last.y) / dt; float k = 1 - Mathf.Exp(-dt * 5); bend = Mathf.Lerp(bend, Mathf.Clamp(yaw * .22f, -.42f, .42f), k); pitchBend = Mathf.Lerp(pitchBend, Mathf.Clamp(-pit * .16f, -.3f, .3f), k); Bank = Mathf.Lerp(Bank, Mathf.Clamp(-yaw * 16, -38, 38), 1 - Mathf.Exp(-dt * 3)); last = Fwd; }
            Phase += dt * beat; Jaw = Mathf.Lerp(Jaw, JawTarget, 1 - Mathf.Exp(-dt * (JawTarget > Jaw ? 9 : 16))); Hit = Mathf.MoveTowards(Hit, 0, dt * 2.5f); Reveal = Mathf.MoveTowards(Reveal, 0, dt * 1.2f);
            var up = upHint ?? (Mathf.Abs(Fwd.y) > .985f ? T.up : Vector3.up); T.SetPositionAndRotation(Pos, Quaternion.LookRotation(Fwd, up) * Quaternion.Euler(0, 0, Bank) * Quaternion.Euler(0, -90, 0)); T.localScale = Vector3.one * Size; Push();
        }
        public void Push() { mpb.SetVector(Swim, new Vector4(Phase, Amp, -bend, Flare)); mpb.SetVector(Fx, new Vector4(Hit, Reveal, Fade, GlowScale)); mpb.SetVector(Hue, FishBody.Turned(HueSV, Spin)); mpb.SetColor(Glow, GlowColor); mpb.SetFloat(JawId, Jaw); mpb.SetVector(PitchId, new Vector4(pitchBend, Reach, 0, 0)); mr.SetPropertyBlock(mpb); }
    }
}
