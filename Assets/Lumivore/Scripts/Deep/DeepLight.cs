using System.Collections.Generic;
using UnityEngine;

namespace Lumivore
{
    /// <summary>Colour of the water by depth, the hero's light, and the nearest creature lamps. Writes the globals DeepWater.hlsl reads.</summary>
    public sealed class DeepLight
    {
        static readonly int Up = Shader.PropertyToID("_DFogUp"), Side = Shader.PropertyToID("_DFogSide"), Down = Shader.PropertyToID("_DFogDown"), AmbT = Shader.PropertyToID("_DAmbTop"), AmbL = Shader.PropertyToID("_DAmbLow"), Par = Shader.PropertyToID("_DParam"), Hero = Shader.PropertyToID("_DHero"), HeroC = Shader.PropertyToID("_DHeroCol"), Lp = Shader.PropertyToID("_DLamp"), Lc = Shader.PropertyToID("_DLampCol"), Pu = Shader.PropertyToID("_DPulse"), PuC = Shader.PropertyToID("_DPulseCol"), Cl = Shader.PropertyToID("_DClear"), St = Shader.PropertyToID("_DStorm"), Bm = Shader.PropertyToID("_DBeam"), BmD = Shader.PropertyToID("_DBeamDir"), BmC = Shader.PropertyToID("_DBeamCol"); Vector4 beam, beamDir, beamCol;
        /// <summary>0 the sea, where day still reaches; 1 the trench, where it never has.</summary>
        public int Zone;
        /// <summary>Off only to compare pictures: animals as they looked behind the water.</summary>
        public static bool Veiled;
        /// <summary>The whole trench answering a pulse, 0 to 1.</summary>
        public float Storm;
        readonly List<(Vector3 p, float r, Color c, float d)> lamps = new(); readonly Vector4[] lp = new Vector4[6], lc = new Vector4[6]; Vector3 eye;
        public void Begin(Vector3 cam) { eye = cam; lamps.Clear(); beamCol = Vector4.zero; }
        /// <summary>One headlamp: what it touches is lit, everything outside its cone stays dark.</summary>
        public void Beam(Vector3 p, Vector3 dir, float reach, float half, Color c) { beam = new Vector4(p.x, p.y, p.z, reach); dir.Normalize(); beamDir = new Vector4(dir.x, dir.y, dir.z, Mathf.Cos(half * Mathf.Deg2Rad)); beamCol = c; }
        public void Lamp(Vector3 p, float r, Color c) { float d = (p - eye).magnitude - r; if (d < 70) lamps.Add((p, r, c, d)); }
        static Vector4 V(float r, float g, float b, float k) => new(r * k, g * k, b * k, 1);
        void Day()
        {
            float y = Mathf.Min(0, eye.y), day = Mathf.Exp(y * .021f), mid = Mathf.Exp(y * .013f); const float low = .16f;
            Shader.SetGlobalVector(Up, V(.030f, .235f, .330f, day * .95f) + V(.005f, .036f, .062f, low + .10f + mid * .5f)); Shader.SetGlobalVector(Side, V(.008f, .098f, .172f, day * .85f) + V(.0030f, .024f, .046f, low + .10f + mid * .8f)); Shader.SetGlobalVector(Down, V(.001f, .024f, .062f, day * .8f) + V(.001f, .004f, .011f, low + mid * .7f));
            Shader.SetGlobalVector(AmbL, V(.026f, .084f, .122f, 1)); Shader.SetGlobalVector(Par, new Vector4(Mathf.Lerp(.024f, .0155f, day), .021f, .9f, day));
        }
        /// <summary>No sun: a violet so dark that anything alive stands out against it, in very clear water.</summary>
        void Night()
        {
            float up = Mathf.InverseLerp(-600, -400, eye.y); Shader.SetGlobalVector(Up, V(.0034f, .0074f, .0215f, .75f + up * .55f)); Shader.SetGlobalVector(Side, V(.0020f, .0046f, .0140f, .80f + up * .35f)); Shader.SetGlobalVector(Down, V(.0008f, .0014f, .0056f, 1));
            Shader.SetGlobalVector(AmbL, V(.0135f, .0330f, .0680f, 1)); Shader.SetGlobalVector(Par, new Vector4(.0165f, .021f, .45f, 0));
        }
        public void Commit(Vector3 hero, float radius, Color c, Vector3 pulseAt, float pulseR, float pulse)
        {
            if (Zone == 1) Night(); else Day(); Shader.SetGlobalVector(AmbT, V(.16f, .50f, .62f, 1)); Shader.SetGlobalFloat(St, Storm); Shader.SetGlobalVector(Cl, Veiled ? Vector4.zero : Zone == 1 ? new Vector4(.42f, .8f, 0, 0) : new Vector4(.98f, 1, 0, 0));
            Shader.SetGlobalVector(Hero, new Vector4(hero.x, hero.y, hero.z, radius)); c.a = Zone == 1 ? .3f : .42f; Shader.SetGlobalVector(HeroC, c); Shader.SetGlobalVector(Bm, beam); Shader.SetGlobalVector(BmD, beamDir); Shader.SetGlobalVector(BmC, beamCol); Shader.SetGlobalVector(Pu, new Vector4(pulseAt.x, pulseAt.y, pulseAt.z, pulseR)); Shader.SetGlobalVector(PuC, new Vector4(.45f, 1f, .95f, pulse));
            lamps.Sort((a, b) => a.d.CompareTo(b.d)); for (int i = 0; i < 6; i++) if (i < lamps.Count) { var l = lamps[i]; lp[i] = new Vector4(l.p.x, l.p.y, l.p.z, l.r); lc[i] = l.c * Mathf.Clamp01((70 - l.d) * .1f); } else { lp[i] = new Vector4(0, 999, 0, .01f); lc[i] = Vector4.zero; }
            Shader.SetGlobalVectorArray(Lp, lp); Shader.SetGlobalVectorArray(Lc, lc);
        }
    }
}
