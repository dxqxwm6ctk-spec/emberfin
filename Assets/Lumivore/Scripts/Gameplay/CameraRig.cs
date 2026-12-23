using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Lumivore
{
    /// <summary>Follows with lead, pulls back as the player grows, and carries shake, punch and lens effects.</summary>
    public sealed class CameraRig
    {
        public readonly Camera Cam; readonly Bloom bloom; readonly Vignette vignette; readonly ChromaticAberration chroma; readonly ColorAdjustments grade; Vector3 pos; float dist = 15, shake, punch, danger, aberr; Vector2 lead; public float Danger; /* lets the view rise past the waterline during a leap */ public bool Air; float air;
        public CameraRig(Camera c, Volume v) { Cam = c; var p = v.profile; p.TryGet(out bloom); p.TryGet(out vignette); p.TryGet(out chroma); p.TryGet(out grade); }
        public void Shake(float a) { if (!SaveService.Data.reducedMotion) shake = Mathf.Max(shake, a); }
        public void Punch(float a) { if (!SaveService.Data.reducedMotion) punch = Mathf.Max(punch, a); }
        public void Aberrate(float a) => aberr = Mathf.Max(aberr, a);
        public void Snap(Vector2 p, float size) { air = 0; Air = false; dist = Dist(size); lead = Vector2.zero; pos = Clamp(p, dist); }
        static float Dist(float size) => 5.4f + size * 4.2f;
        Vector3 Clamp(Vector2 p, float d)
        {
            float h = Mathf.Tan(Cam.fieldOfView * .5f * Mathf.Deg2Rad) * d, w = h * Cam.aspect; float lo = World.Bottom - 2.6f + h, hi = World.Top + 1.2f - h + air * 14; float y = lo > hi ? (lo + hi) * .5f : Mathf.Clamp(p.y, lo, hi), mx = World.HalfWidth - w + 3; return new Vector3(mx < 0 ? 0 : Mathf.Clamp(p.x, -mx, mx), y, -d);
        }
        /// <summary>Menu framing: tablets stand further back so the fish keeps its place beside the buttons.</summary>
        float MenuDist => 3.5f * Mathf.Max(1, 1.7f / Aspect); float Aspect => (float)Screen.width / Mathf.Max(1, Screen.height); public Vector2 MenuOffset => new((Loc.Arabic ? 1.45f : -1.45f) * MenuDist / 3.5f * Aspect / 2.17f, .05f);
        public void Tick(Vector2 target, Vector2 vel, float size, float bloom01, bool frame, float dt, float udt)
        {
            air = Mathf.MoveTowards(air, Air ? 1 : 0, dt * (Air ? 9 : 1.4f)); dist = Mathf.Lerp(dist, frame ? MenuDist : Dist(size) * (1 + bloom01 * .10f), 1 - Mathf.Exp(-udt * 1.6f)); lead = Vector2.Lerp(lead, vel * .30f, 1 - Mathf.Exp(-dt * 2.2f)); var want = Clamp(target + lead, dist); pos = Vector3.Lerp(pos, want, 1 - Mathf.Exp(-udt * (Air ? 11 : 5.5f))); shake = Mathf.MoveTowards(shake, 0, udt * 1.9f); punch = Mathf.MoveTowards(punch, 0, udt * 2.6f); aberr = Mathf.MoveTowards(aberr, 0, udt * 1.6f); danger = Mathf.MoveTowards(danger, Danger, udt * 2);
            float t = Time.unscaledTime; var sh = new Vector3(Mathf.PerlinNoise(t * 24, 0) - .5f, Mathf.PerlinNoise(0, t * 24) - .5f) * shake * shake * 1.5f; var drift = SaveService.Data.reducedMotion ? Vector3.zero : new Vector3(Mathf.Sin(t * .37f), Mathf.Sin(t * .53f)) * .10f;
            Cam.transform.SetPositionAndRotation(pos + sh + drift * Mathf.Min(1, dist * .1f) + Vector3.forward * punch * dist * .09f, Quaternion.Euler(-(target.y - pos.y) * .12f, (target.x - pos.x) * .15f, Mathf.Sin(t * .3f) * .35f + sh.x * 2));
            if (bloom) bloom.intensity.value = .5f + bloom01 * .25f; if (chroma) chroma.intensity.value = aberr * .75f + bloom01 * .12f; if (vignette) { vignette.intensity.value = .30f + danger * .16f - bloom01 * .08f; vignette.color.value = Color.Lerp(new Color(.01f, .02f, .10f), new Color(.42f, .02f, .03f), danger); } if (grade) { grade.saturation.value = 18 + bloom01 * 14; grade.postExposure.value = bloom01 * .04f; }
        }
    }
}
