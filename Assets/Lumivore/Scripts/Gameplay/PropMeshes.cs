using UnityEngine;

namespace Lumivore
{
    public static class PropMeshes
    {
        static Mesh plain, strip;
        /// <summary>Unit quad. With a bottom pivot it is split into rows so plants can bend.</summary>
        public static Mesh Quad(int rows, bool bottomPivot)
        {
            if (bottomPivot && strip) return strip; if (!bottomPivot && plain) return plain; var v = new Vector3[(rows + 1) * 2]; var u = new Vector2[v.Length]; var t = new int[rows * 6];
            for (int i = 0; i <= rows; i++) { float k = i / (float)rows; v[i * 2] = new Vector3(-.5f, k - (bottomPivot ? 0 : .5f)); v[i * 2 + 1] = new Vector3(.5f, k - (bottomPivot ? 0 : .5f)); u[i * 2] = new Vector2(0, k); u[i * 2 + 1] = new Vector2(1, k); if (i < rows) { int a = i * 2, o = i * 6; t[o] = a; t[o + 1] = a + 2; t[o + 2] = a + 1; t[o + 3] = a + 1; t[o + 4] = a + 2; t[o + 5] = a + 3; } }
            var m = new Mesh { name = "Quad", vertices = v, uv = u, triangles = t }; var col = new Color[v.Length]; System.Array.Fill(col, Color.white); m.colors = col; m.RecalculateBounds(); var b = m.bounds; b.Expand(new Vector3(.8f, .2f, .2f)); m.bounds = b; if (bottomPivot) strip = m; else plain = m; return m;
        }
    }
}
