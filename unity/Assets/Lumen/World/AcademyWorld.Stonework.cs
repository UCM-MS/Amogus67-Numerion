using System.Collections.Generic;
using UnityEngine;

namespace Lumen.World
{
    public static partial class AcademyWorld
    {
        private sealed partial class Builder
        {
            private const int CliffSectors = 24;
            private const float CliffTop = -1.24f;
            private const float StoneTileSize = 3.5f;
            private static readonly Dictionary<float, Mesh> CliffMeshes = new Dictionary<float, Mesh>();
            private static readonly (float depth, float radius, int material)[] CliffBands =
            {
                (0f, .974f, 0), (1.18f, .958f, 1), (1.54f, .970f, 0),
                (3.40f, .863f, 0), (4.32f, .902f, 1), (4.72f, .856f, 2),
                (6.80f, .730f, 2), (9.20f, .622f, 2), (11.60f, .395f, 2),
                (13.72f, .227f, 2)
            };

            private static void IslandStonework(Transform island, float radius, Color accent)
            {
                if (!CliffMeshes.TryGetValue(radius, out var mesh) || !mesh)
                    CliffMeshes[radius] = mesh = StratifiedCliff(radius);

                var limestone = LumenMaterials.GetSurface("stone", new Color(.38f, .49f, .52f), smoothness: .28f);
                var cliff = AddIslandMotifMesh(island, "Stratified limestone / mineral seams", mesh, limestone, Vector3.zero);
                Vector3 position = island.localPosition;
                cliff.localRotation = Quaternion.Euler(0, Mathf.Repeat(position.x * 17 + position.z * 11, 360), 0);
                cliff.GetComponent<MeshRenderer>().sharedMaterials = new[]
                {
                    limestone,
                    LumenMaterials.GetSurface("stone", Color.Lerp(new Color(.64f, .57f, .41f), accent, .35f), smoothness: .36f),
                    LumenMaterials.GetSurface("stone", new Color(.23f, .32f, .43f), smoothness: .23f)
                };
            }

            private static Mesh StratifiedCliff(float radius)
            {
                float depthScale = Mathf.Lerp(.78f, 1, Mathf.InverseLerp(
                    AcademyMapGeometry.ExpeditionRadius, AcademyMapGeometry.SectionRadius, radius));
                float tilesPerSector = (float)Mathf.RoundToInt(Mathf.PI * 2 * radius / StoneTileSize) / CliffSectors;
                var vertices = new List<Vector3>();
                var uv = new List<Vector2>();
                var layers = new[] { new List<int>(), new List<int>(), new List<int>() };

                // Split the radial faces for limestone facets and unwrap each strip by circumference and height.
                for (int band = 0; band < CliffBands.Length - 1; band++)
                {
                    var triangles = layers[CliffBands[band].material];
                    for (int sector = 0; sector < CliffSectors; sector++)
                    {
                        int first = vertices.Count;
                        Vector3 upper = CliffPoint(radius, depthScale, band, sector);
                        Vector3 upperNext = CliffPoint(radius, depthScale, band, sector + 1);
                        Vector3 lower = CliffPoint(radius, depthScale, band + 1, sector);
                        Vector3 lowerNext = CliffPoint(radius, depthScale, band + 1, sector + 1);
                        float u = sector * tilesPerSector;
                        AddFaceVertex(upper, u);
                        AddFaceVertex(upperNext, (sector + 1) * tilesPerSector);
                        AddFaceVertex(lower, u);
                        AddFaceVertex(lowerNext, (sector + 1) * tilesPerSector);
                        triangles.Add(first);
                        triangles.Add(first + 1);
                        triangles.Add(first + 2);
                        triangles.Add(first + 1);
                        triangles.Add(first + 3);
                        triangles.Add(first + 2);
                    }
                }

                // The last ring caps the underside with inward-sloping stone instead of leaving a hole.
                var tip = new Vector3(0, CliffTop - 14.60f * depthScale, 0);
                for (int sector = 0; sector < CliffSectors; sector++)
                {
                    int first = vertices.Count;
                    Vector3 a = CliffPoint(radius, depthScale, CliffBands.Length - 1, sector);
                    Vector3 b = CliffPoint(radius, depthScale, CliffBands.Length - 1, sector + 1);
                    AddCapVertex(a);
                    AddCapVertex(b);
                    AddCapVertex(tip);
                    layers[2].Add(first);
                    layers[2].Add(first + 1);
                    layers[2].Add(first + 2);
                }

                var mesh = new Mesh { name = "Numerion / textured stratified cliff", subMeshCount = layers.Length };
                mesh.SetVertices(vertices);
                mesh.SetUVs(0, uv);
                for (int layer = 0; layer < layers.Length; layer++)
                    mesh.SetTriangles(layers[layer], layer, false);
                mesh.RecalculateNormals();
                mesh.RecalculateTangents();
                mesh.RecalculateBounds();
                return mesh;

                void AddFaceVertex(Vector3 point, float u)
                {
                    vertices.Add(point);
                    uv.Add(new Vector2(u, point.y / StoneTileSize));
                }

                void AddCapVertex(Vector3 point)
                {
                    vertices.Add(point);
                    uv.Add(new Vector2(point.x, point.z) / StoneTileSize);
                }
            }

            private static Vector3 CliffPoint(float radius, float depthScale, int band, int sector)
            {
                float angle = (sector % CliffSectors) * Mathf.PI * 2 / CliffSectors;
                float ridge = Mathf.Sin(angle * 5 + band * .53f) * .035f + Mathf.Cos(angle * 9 - band * .32f) * .018f;
                float taper = Mathf.Lerp(.18f, 1, Mathf.Clamp01(band / 3f));
                float distance = radius * CliffBands[band].radius * (1 + ridge * taper);
                float ripple = band == 0 ? 0 : Mathf.Sin(angle * 3 + band * .26f) * .14f;
                float height = CliffTop - (CliffBands[band].depth + ripple) * depthScale;
                return new Vector3(Mathf.Cos(angle) * distance, height, Mathf.Sin(angle) * distance);
            }

            private static void BridgeStonework(Transform bridge, float length, Color accent)
            {
                var enamel = new CampusMeshDraft();
                const float level = .058f;
                float margin = length * .46f;
                for (int side = -1; side <= 1; side += 2)
                {
                    float x = side * (AcademyMapGeometry.BridgeWidth * .5f - .42f);
                    enamel.Quad(new Vector3(x - .045f, level, -margin), new Vector3(x - .045f, level, margin),
                        new Vector3(x + .045f, level, margin), new Vector3(x + .045f, level, -margin));
                }
                for (int marker = -1; marker <= 1; marker++)
                {
                    float z = marker * length * .28f;
                    enamel.Quad(new Vector3(-.62f, level, z - .30f), new Vector3(-.62f, level, z - .10f),
                        new Vector3(0, level, z + .48f), new Vector3(0, level, z + .26f));
                    enamel.Quad(new Vector3(0, level, z + .26f), new Vector3(0, level, z + .48f),
                        new Vector3(.62f, level, z - .10f), new Vector3(.62f, level, z - .30f));
                }

                AddIslandMotifMesh(bridge, "Glazed wayfinding inlays", enamel.ToMesh("bridge route enamel"),
                    LumenMaterials.Get("route-enamel-" + ColorUtility.ToHtmlStringRGB(accent), accent, .06f, .48f), Vector3.zero);
            }
        }
    }
}
