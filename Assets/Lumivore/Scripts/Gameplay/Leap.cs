using System;
using UnityEngine;

namespace Lumivore
{
    public struct LeapFrame { public float height, travel, pitch, roll, arch, wag, jaw; }

    /// <summary>One move animated in Art/src/leap.blend and baked to evenly spaced samples.</summary>
    [Serializable]
    public sealed class LeapClip
    {
        public string name; public float seconds; public float[] height, travel, pitch, roll, arch, wag, jaw;
        [Serializable] sealed class Book { public LeapClip[] clips; }
        public static LeapClip[] Read(string json) => JsonUtility.FromJson<Book>(json).clips;
        public static LeapClip Find(LeapClip[] all, string name) { foreach (var c in all) if (c.name == name) return c; throw new ArgumentException("no leap called " + name); }
        static float At(float[] k, float t01) { float f = Mathf.Clamp01(t01) * (k.Length - 1); int i = Mathf.Min((int)f, k.Length - 2); return Mathf.LerpUnclamped(k[i], k[i + 1], f - i); }
        public LeapFrame Sample(float t01) => new() { height = At(height, t01), travel = At(travel, t01), pitch = At(pitch, t01), roll = At(roll, t01), arch = At(arch, t01), wag = At(wag, t01), jaw = At(jaw, t01) };
    }

    /// <summary>Carries the player out of the water, through the clip and back in. Pushing up at the surface rolls; dashing up somersaults higher.</summary>
    public sealed class Leap
    {
        const float Rest = 1.2f; readonly LeapClip roll, flip; LeapClip clip; float t, rest, y0, apex, speed; bool right, wet; public int Count { get; private set; } public bool Flipping => clip == flip;
        public Leap(TextAsset curves) { var all = LeapClip.Read(curves.text); roll = LeapClip.Find(all, "leap"); flip = LeapClip.Find(all, "flip"); }
        public bool Active => clip != null;
        public void Clear() { clip = null; rest = 0; }
        /// <summary>Metres of air under a fish of this size; big fish jump higher but not in proportion.</summary>
        public static float Air(float size, bool dash) => (2.3f + size * .85f) * (dash ? 1.4f : 1);

        public bool TryStart(PlayerFish p, Vector2 push, bool dash, float dt)
        {
            rest -= dt; var b = p.Body; if (Active || rest > 0 || push.y < .5f || b.Pos.y < World.Top - b.Size * .25f - .2f) return false;
            clip = dash ? flip : roll; t = 0; wet = true; Count++; y0 = b.Pos.y; apex = World.Line + Air(b.Size, dash); right = Mathf.Abs(push.x) > .1f ? push.x > 0 : b.Forward.x >= 0; speed = Mathf.Max(Mathf.Abs(push.x) * p.Speed * .8f, 2.2f) * (right ? 1 : -1); return true;
        }
        public void Tick(PlayerFish p, float stickX, GameSession g, float dt)
        {
            if (dt <= 0) return; var b = p.Body; float last = t; t = Mathf.Min(1, t + dt / clip.seconds); var f = clip.Sample(t); float step = (f.travel - clip.Sample(last).travel) * clip.seconds;
            speed += stickX * dt * 5; float edge = World.HalfWidth - b.Size * .5f; var at = new Vector2(Mathf.Clamp(b.Pos.x + speed * step, -edge, edge), Mathf.Lerp(y0, apex, f.height));
            b.Pose(at, (at - b.Pos) / dt, right, f, dt); bool under = at.y < World.Line; if (under != wet) { wet = under; g.OnSurface(at.x, b.Size, under, Flipping); }
            if (t < 1) return; b.Vel = new Vector2(speed, -p.Speed * .9f); b.Unwind(); b.JawTarget = 0; clip = null; rest = Rest;
        }
    }
}
