using System.Collections.Generic;
using UnityEngine;

namespace Lumen.World
{
    public sealed partial class CampusAtmosphere
    {
        private const float WaterLevel = -15.65f;
        private const int SchoolCount = 6, FishPerSchool = 4, FishTriangles = 20;
        private const int BasinSegments = 44, FoamSegments = 12, WakeTriangles = 4;
        private static readonly float[] LagoonRings = { 39, 78, 124 };
        private static readonly Color[] LagoonTints = {
            new Color(.13f, .46f, .57f), new Color(.16f, .53f, .60f), new Color(.20f, .48f, .59f)
        };
        private readonly Vector3[] fishOutline = new Vector3[6];
        private Mesh coralFish, goldFish, surfaceFoam;
        private MeshRenderer coralRenderer, goldRenderer, foamRenderer;
        private Vector3[] coralPositions, coralNormals, goldPositions, goldNormals, foamPositions, foamNormals;

        private void CreateLagoon()
        {
            var waterMaterials = new Material[LagoonTints.Length];
            for (int i = 0; i < waterMaterials.Length; i++)
                waterMaterials[i] = LumenMaterials.Get("lagoon water " + i, LagoonTints[i], .035f, .76f);
            var surface = Render("Lagoon / deep and shallow water", BasinMesh(), Color.white, material: waterMaterials[0]);
            surface.sharedMaterials = waterMaterials;

            int fishVertices = SchoolCount * FishPerSchool / 2 * FishTriangles * 3;
            coralFish = Dynamic("Coral lagoon fish", fishVertices, out coralPositions, out coralNormals);
            goldFish = Dynamic("Gold lagoon fish", fishVertices, out goldPositions, out goldNormals);
            surfaceFoam = Dynamic("Swimming wakes and waterfall foam", SchoolCount * (FishPerSchool * WakeTriangles + FoamSegments * 2) * 3,
                out foamPositions, out foamNormals);
            var coral = new Color(.98f, .40f, .29f);
            var gold = new Color(.98f, .78f, .33f);
            coralRenderer = Render("Lagoon / coral fish", coralFish, coral,
                material: LumenMaterials.Get("lagoon fish coral", coral, .02f, .49f, .09f));
            goldRenderer = Render("Lagoon / gold fish", goldFish, gold,
                material: LumenMaterials.Get("lagoon fish gold", gold, .02f, .49f, .09f));
            foamRenderer = Render("Lagoon / wakes and plunge rings", surfaceFoam, new Color(.64f, .83f, .84f));
            MoveLagoon(true);
        }

        private static Mesh BasinMesh()
        {
            var vertices = new List<Vector3> { Vector3.up * WaterLevel };
            var normals = new List<Vector3> { Vector3.up };
            for (int ring = 0; ring < LagoonRings.Length; ring++)
            for (int segment = 0; segment < BasinSegments; segment++)
            {
                float angle = segment * Mathf.PI * 2 / BasinSegments;
                float radius = LagoonRings[ring] + Mathf.Sin(angle * 3 + ring) * (3 + ring);
                vertices.Add(new Vector3(Mathf.Sin(angle) * radius, WaterLevel, Mathf.Cos(angle) * radius));
                normals.Add(Vector3.up);
            }
            var mesh = new Mesh { name = "Numerion / water below the floating islands", subMeshCount = LagoonRings.Length };
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            for (int ring = 0; ring < LagoonRings.Length; ring++)
            {
                int outer = 1 + ring * BasinSegments;
                int inner = outer - BasinSegments;
                var triangles = new List<int>(BasinSegments * (ring == 0 ? 3 : 6));
                for (int segment = 0; segment < BasinSegments; segment++)
                {
                    int next = (segment + 1) % BasinSegments;
                    triangles.Add(ring == 0 ? 0 : inner + segment);
                    triangles.Add(outer + segment);
                    triangles.Add(outer + next);
                    if (ring == 0) continue;
                    triangles.Add(inner + segment);
                    triangles.Add(outer + next);
                    triangles.Add(inner + next);
                }
                mesh.SetTriangles(triangles, ring);
            }
            return mesh;
        }

        private void MoveLagoon(bool near)
        {
            coralRenderer.enabled = goldRenderer.enabled = foamRenderer.enabled = near;
            if (!near) return;

            int coral = 0, gold = 0, foam = 0;
            for (int school = 0; school < SchoolCount; school++)
            {
                // The gaps between the learning islands give the best view down from the bridges.
                float azimuth = (27 + school * 60) * Mathf.Deg2Rad;
                Vector3 outward = new Vector3(Mathf.Sin(azimuth), 0, Mathf.Cos(azimuth));
                Vector3 across = Vector3.Cross(Vector3.up, outward);
                Vector3 center = outward * (30 + school % 3 * 6) + Vector3.up * WaterLevel;
                float width = 6.5f + school % 3 * 1.2f;
                float depth = 4.7f + school % 2 * 1.8f;
                float travel = clock * Mathf.PI * 2 / (school % 2 == 0 ? 24 : 30) + school * 1.71f;
                for (int fish = 0; fish < FishPerSchool; fish++)
                {
                    float angle = travel - fish * .27f;
                    float lane = (fish % 2 == 0 ? -.75f : .75f) + fish * .1f;
                    Vector3 surface = center + across * (Mathf.Cos(angle) * (width + lane))
                        + outward * (Mathf.Sin(angle) * (depth + lane));
                    Vector3 heading = (-across * (Mathf.Sin(angle) * (width + lane))
                        + outward * (Mathf.Cos(angle) * (depth + lane))).normalized;
                    Vector3 side = Vector3.Cross(Vector3.up, heading);
                    float size = fish == 0 ? 1.23f : 1.0f - fish * .07f;
                    float beat = clock * Mathf.PI * 4 + school * .8f + fish * 1.4f;
                    Vector3 body = surface + Vector3.up * (.19f + Mathf.Sin(beat * .25f) * .04f);
                    if ((school + fish) % 2 == 0)
                        DrawFish(coralPositions, coralNormals, ref coral, body, heading, side, size, Mathf.Sin(beat));
                    else
                        DrawFish(goldPositions, goldNormals, ref gold, body, heading, side, size, Mathf.Sin(beat));
                    DrawWake(ref foam, surface, heading, side, size);
                }
                DrawPlungeRing(ref foam, school);
            }
            UploadLagoonMesh(coralFish, coralPositions, coralNormals);
            UploadLagoonMesh(goldFish, goldPositions, goldNormals);
            UploadLagoonMesh(surfaceFoam, foamPositions, foamNormals);
        }

        private void DrawFish(Vector3[] positions, Vector3[] normals, ref int cursor, Vector3 body, Vector3 heading,
            Vector3 side, float size, float wag)
        {
            Vector3 Point(float x, float y, float z) => body + (side * x + Vector3.up * y + heading * z) * size;
            Vector3 ridge = Point(0, .31f, .24f), belly = Point(0, -.1f, .15f);
            Vector3 tail = Point(wag * .16f, .01f, -.68f);
            fishOutline[0] = Point(0, .02f, .88f);
            fishOutline[1] = Point(.29f, 0, .38f);
            fishOutline[2] = Point(.18f, -.02f, -.29f);
            fishOutline[3] = tail;
            fishOutline[4] = Point(-.18f, -.02f, -.29f);
            fishOutline[5] = Point(-.29f, 0, .38f);
            for (int i = 0; i < fishOutline.Length; i++)
            {
                Vector3 a = fishOutline[i], b = fishOutline[(i + 1) % fishOutline.Length];
                Triangle(positions, normals, ref cursor, ridge, a, b);
                Triangle(positions, normals, ref cursor, belly, b, a);
            }
            Vector3 fork = Point(wag * .42f, .04f, -.96f);
            TwoSidedFishFace(positions, normals, ref cursor, tail, Point(.39f + wag * .49f, .14f, -1.25f), fork);
            TwoSidedFishFace(positions, normals, ref cursor, tail, fork, Point(-.39f + wag * .49f, .14f, -1.25f));
            TwoSidedFishFace(positions, normals, ref cursor, fishOutline[1], Point(.59f, -.03f, -.27f), fishOutline[2]);
            TwoSidedFishFace(positions, normals, ref cursor, fishOutline[5], fishOutline[4], Point(-.59f, -.03f, -.27f));
        }

        private static void TwoSidedFishFace(Vector3[] positions, Vector3[] normals, ref int cursor, Vector3 a, Vector3 b, Vector3 c)
        {
            Triangle(positions, normals, ref cursor, a, b, c);
            Triangle(positions, normals, ref cursor, c, b, a);
        }

        private void DrawWake(ref int cursor, Vector3 surface, Vector3 heading, Vector3 side, float size)
        {
            Vector3 foam = surface + Vector3.up * .035f;
            for (int sign = -1; sign <= 1; sign += 2)
            {
                Vector3 a = foam + (side * (.18f * sign) - heading * .54f) * size;
                Vector3 b = foam + (side * (.47f * sign) - heading * 1.34f) * size;
                Vector3 c = foam + (side * (.76f * sign) - heading * 2.2f) * size;
                Vector3 lip = b + side * (.075f * sign) * size;
                if (sign < 0)
                {
                    Triangle(foamPositions, foamNormals, ref cursor, a, b, lip);
                    Triangle(foamPositions, foamNormals, ref cursor, b, c, lip);
                }
                else
                {
                    Triangle(foamPositions, foamNormals, ref cursor, a, lip, b);
                    Triangle(foamPositions, foamNormals, ref cursor, b, lip, c);
                }
            }
        }

        private void DrawPlungeRing(ref int cursor, int school)
        {
            Vector3 island = AcademyWorld.SectionPositions[school];
            Vector3 center = island + island.normalized * 16.3f + Vector3.up * (WaterLevel + .045f);
            float phase = Mathf.Repeat(clock / 5f + school * .147f, 1);
            float radius = 2.7f + phase * 3.6f;
            float thickness = .02f + Mathf.Sin(phase * Mathf.PI) * .19f;
            for (int segment = 0; segment < FoamSegments; segment++)
            {
                float a = segment * Mathf.PI * 2 / FoamSegments, b = (segment + .87f) * Mathf.PI * 2 / FoamSegments;
                Vector3 first = new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)), second = new Vector3(Mathf.Sin(b), 0, Mathf.Cos(b));
                Vector3 innerA = center + first * radius, innerB = center + second * radius;
                Vector3 outerA = innerA + first * thickness, outerB = innerB + second * thickness;
                Triangle(foamPositions, foamNormals, ref cursor, innerA, outerA, outerB);
                Triangle(foamPositions, foamNormals, ref cursor, innerA, outerB, innerB);
            }
        }

        private static void UploadLagoonMesh(Mesh mesh, Vector3[] positions, Vector3[] normals)
        {
            mesh.vertices = positions;
            mesh.normals = normals;
        }

        private void ReleaseLagoon()
        {
            coralFish = goldFish = surfaceFoam = null;
            coralPositions = coralNormals = goldPositions = goldNormals = foamPositions = foamNormals = null;
        }
    }
}
