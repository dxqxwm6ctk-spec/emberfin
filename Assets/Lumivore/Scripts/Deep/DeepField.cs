using UnityEngine;

namespace Lumivore
{
    /// <summary>Distance to the nearest solid thing, sampled from the volume Blender carved. Negative inside rock. This is all the physics the place needs.</summary>
    public sealed class DeepField
    {
        readonly byte[] d; readonly int nx, ny, nz, at; readonly Vector3 lo;
        public DeepField(TextAsset a) { d = a.bytes; nx = System.BitConverter.ToInt32(d, 0); ny = System.BitConverter.ToInt32(d, 4); nz = System.BitConverter.ToInt32(d, 8); lo = new Vector3(System.BitConverter.ToSingle(d, 12), System.BitConverter.ToSingle(d, 16), System.BitConverter.ToSingle(d, 20)); at = 24; }
        float Cell(int x, int y, int z) => (sbyte)d[at + (z * ny + y) * nx + x] * .25f;
        public float At(Vector3 p)
        {
            p -= lo; float x = Mathf.Clamp(p.x - .5f, 0, nx - 1.001f), y = Mathf.Clamp(p.y - .5f, 0, ny - 1.001f), z = Mathf.Clamp(p.z - .5f, 0, nz - 1.001f); int i = (int)x, j = (int)y, k = (int)z; x -= i; y -= j; z -= k;
            float a = Mathf.Lerp(Mathf.Lerp(Cell(i, j, k), Cell(i + 1, j, k), x), Mathf.Lerp(Cell(i, j + 1, k), Cell(i + 1, j + 1, k), x), y), b = Mathf.Lerp(Mathf.Lerp(Cell(i, j, k + 1), Cell(i + 1, j, k + 1), x), Mathf.Lerp(Cell(i, j + 1, k + 1), Cell(i + 1, j + 1, k + 1), x), y); return Mathf.Lerp(a, b, z);
        }
        public Vector3 Out(Vector3 p) { const float e = .9f; var g = new Vector3(At(p + Vector3.right * e) - At(p - Vector3.right * e), At(p + Vector3.up * e) - At(p - Vector3.up * e), At(p + Vector3.forward * e) - At(p - Vector3.forward * e)); return g.sqrMagnitude > 1e-6f ? g.normalized : Vector3.up; }
        /// <summary>Pushes a ball out of the rock and removes the part of its velocity that points in.</summary>
        public bool Slide(ref Vector3 p, ref Vector3 v, float r) { float h = At(p) - r; if (h >= 0) return false; var n = Out(p); p += n * Mathf.Min(-h, 1.2f); float into = Vector3.Dot(v, n); if (into < 0) v -= n * into; return true; }
        /// <summary>How far a ball travels along a line before it touches rock.</summary>
        public float March(Vector3 from, Vector3 dir, float far, float r) { float t = .3f; for (int i = 0; i < 28 && t < far; i++) { float h = At(from + dir * t) - r; if (h < .05f) return Mathf.Max(0, t - .1f); t += Mathf.Max(h * .8f, .12f); } return far; }
        public bool Sees(Vector3 a, Vector3 b) { var d = b - a; float l = d.magnitude; return March(a, d / Mathf.Max(l, .01f), l, .1f) >= l - .8f; }
        /// <summary>Turns a wish away from walls ahead.</summary>
        public Vector3 Avoid(Vector3 p, Vector3 want, float r) { float h = At(p + want.normalized * r) - r; return h > 0 ? want : (want + Out(p) * want.magnitude * Mathf.Clamp(-h / r + .4f, 0, 1.6f)); }
    }
}
