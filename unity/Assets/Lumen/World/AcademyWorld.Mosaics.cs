using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Lumen.World
{
    public static partial class AcademyWorld
    {
        private sealed partial class Builder
        {
            private static readonly Dictionary<int, Mesh> CampusTileMeshes = new Dictionary<int, Mesh>();

            private void CampusMosaics()
            {
                if (headless) return;
                var group = new GameObject("Commons / Six ceramic trails").transform;
                group.SetParent(root, false);
                for (int i = 0; i < SectionPositions.Length; i++)
                {
                    if (!CampusTileMeshes.TryGetValue(i, out var mesh) || !mesh)
                        CampusTileMeshes[i] = mesh = CampusTiles(i);
                    var trail = new GameObject(SubjectNames[i] + " / Ceramic inlay");
                    trail.transform.SetParent(group, false);
                    trail.AddComponent<MeshFilter>().sharedMesh = mesh;
                    var renderer = trail.AddComponent<MeshRenderer>();
                    renderer.sharedMaterial = LumenMaterials.Get("campus-ceramic-" + i, CampusAccents[i], .04f, .36f);
                    renderer.shadowCastingMode = ShadowCastingMode.Off;
                }
            }

            private static Mesh CampusTiles(int section)
            {
                var vertices = new List<Vector3>();
                var triangles = new List<int>();
                Vector3 forward = SectionPositions[section].normalized;
                Vector3 right = Vector3.Cross(Vector3.up, forward);

                Vector3 Tile(float across, float distance, float height) =>
                    right * across + forward * distance + Vector3.up * height;

                void Triangle(Vector3 a, Vector3 b, Vector3 c)
                {
                    int first = vertices.Count;
                    vertices.Add(a);
                    vertices.Add(b);
                    vertices.Add(c);
                    triangles.Add(first);
                    triangles.Add(first + 2);
                    triangles.Add(first + 1);
                }

                // The medallion points along the actual bridges, including their asymmetric angles.
                const float medallion = .189f;
                Vector3 left = Tile(-.48f, 1.31f, medallion);
                Vector3 rightTile = Tile(.48f, 1.31f, medallion);
                Triangle(Tile(0, .36f, medallion), rightTile, left);
                Triangle(left, rightTile, Tile(0, 2.86f, medallion));
                for (int i = -2; i <= 2; i++)
                {
                    float across = i * .205f;
                    Triangle(Tile(across - .075f, 2.98f, medallion), Tile(across + .075f, 2.98f, medallion),
                        Tile(across, 3.25f - Mathf.Abs(i) * .06f, medallion));
                }

                // Three narrow paired inlays lead from the promenade to each causeway.
                const float paving = .051f;
                for (int step = 0; step < 3; step++)
                {
                    float distance = 13.4f + step * 1.95f;
                    Vector3 outerLeft = Tile(-1.02f, distance, paving);
                    Vector3 outerRight = Tile(1.02f, distance, paving);
                    Vector3 tip = Tile(0, distance + .76f, paving);
                    Vector3 notch = Tile(0, distance + .47f, paving);
                    Triangle(outerLeft, notch, tip);
                    Triangle(notch, outerRight, tip);
                    Triangle(outerLeft, tip, Tile(-1.02f, distance + .29f, paving));
                    Triangle(outerRight, Tile(1.02f, distance + .29f, paving), tip);
                }

                var mesh = new Mesh { name = "Numerion ceramic trail " + section };
                mesh.SetVertices(vertices);
                mesh.SetTriangles(triangles, 0);
                mesh.uv = vertices.ConvertAll(vertex => new Vector2(vertex.x, vertex.z)).ToArray();
                mesh.RecalculateNormals();
                mesh.RecalculateTangents();
                mesh.RecalculateBounds();
                return mesh;
            }
        }
    }
}
