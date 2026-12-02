using UnityEngine;

namespace Lumen.World
{
    public static partial class AcademyWorld
    {
        private sealed partial class Builder
        {
            private static Mesh craftedCanopy;
            private static Mesh CraftedCanopy()
            {
                if (craftedCanopy) return craftedCanopy;
                const int rings = 10, slices = 20;
                var points = new Vector3[(rings + 1) * (slices + 1)];
                var normals = new Vector3[points.Length]; var uv = new Vector2[points.Length];
                var indices = new System.Collections.Generic.List<int>(1080);
                for (int ring = 0; ring <= rings; ring++)
                for (int slice = 0; slice <= slices; slice++)
                {
                    float theta = ring * Mathf.PI / rings, phi = slice * Mathf.PI * 2 / slices;
                    Vector3 axis = new Vector3(Mathf.Sin(theta) * Mathf.Cos(phi), Mathf.Cos(theta), Mathf.Sin(theta) * Mathf.Sin(phi));
                    // One continuous crown, with layered lobes and an asymmetric sun-facing shoulder.
                    float lobe = 1 + Mathf.Sin(phi * 5 + theta * 2.6f) * .065f * Mathf.Sin(theta)
                        + Mathf.Cos(phi * 3 - theta * 4) * .045f * Mathf.Sin(theta);
                    int n = ring * (slices + 1) + slice;
                    points[n] = axis * (.5f * lobe); points[n].x += Mathf.Sin(theta) * .035f;
                    normals[n] = axis; uv[n] = new Vector2(slice / (float)slices, ring / (float)rings);
                    if (ring == rings || slice == slices) continue;
                    int a = n, b = n + slices + 1, c = b + 1, d = n + 1;
                    if (ring > 0) { indices.Add(a); indices.Add(d); indices.Add(c); }
                    if (ring < rings - 1) { indices.Add(a); indices.Add(c); indices.Add(b); }
                }
                craftedCanopy = new Mesh { name = "Numerion / original layered botanical crown" };
                craftedCanopy.vertices = points; craftedCanopy.normals = normals; craftedCanopy.uv = uv;
                craftedCanopy.SetTriangles(indices, 0); craftedCanopy.RecalculateBounds(); return craftedCanopy;
            }
        }
    }
}
