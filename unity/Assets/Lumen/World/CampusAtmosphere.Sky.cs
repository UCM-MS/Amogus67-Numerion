using System.Collections.Generic;
using UnityEngine;

namespace Lumen.World
{
    public sealed partial class CampusAtmosphere
    {
        public const int CloudBankCount = 16;
        public const int CloudCrownPuffs = 4;
        private const int CloudSlices = 8, CloudRings = 4;
        public const int CloudVerticesPerPuff = CloudSlices * (CloudRings - 1) + 2;
        public const int CloudTrianglesPerPuff = CloudSlices * (CloudRings - 1) * 2;
        public const int SkyRadius = 310;
        private static readonly float[] CloudElevations = { 1, 8, -12, 15, 4, -8, 18, -1 };
        private static readonly int SkyPhaseId = Shader.PropertyToID("_SkyPhase");
        private MeshRenderer skyRenderer;
        private Material skyMaterial;
        private MaterialPropertyBlock skyProperties;

        private void CreateSky()
        {
            var shader = Resources.Load<Shader>("Textures/NumerionSky");
            if (shader)
            {
                skyMaterial = new Material(shader) { name = "Numerion / afternoon sky palette" };
                var dome = new SkyMeshBuilder(24, 12);
                dome.Add(Vector3.zero, Vector3.one * SkyRadius, 0);
                skyRenderer = Render("Sky / painted afternoon dome", dome.ToMesh("Numerion / 310m sky dome"), Color.white, material: skyMaterial);
                skyProperties = new MaterialPropertyBlock();
            }

            clouds = new GameObject("Drifting high and low cloud banks").transform;
            clouds.SetParent(transform, false);
            var crowns = new SkyMeshBuilder(CloudSlices, CloudRings);
            var undersides = new SkyMeshBuilder(CloudSlices, CloudRings);
            for (int bank = 0; bank < CloudBankCount; bank++)
            {
                float yaw = bank * (360f / CloudBankCount) + 9 + Mathf.Sin(bank * 2.4f) * 7;
                float angle = yaw * Mathf.Deg2Rad;
                Vector3 outward = new Vector3(Mathf.Sin(angle), 0, Mathf.Cos(angle));
                Vector3 tangent = Vector3.Cross(Vector3.up, outward);
                Vector3 center = outward * (114 + bank % 4 * 15) + Vector3.up * CloudElevations[bank % CloudElevations.Length];
                float breadth = .84f + bank % 4 * .17f;
                float height = .88f + bank % 3 * .22f;
                float windward = bank % 2 == 0 ? 1 : -1;
                tangent *= windward;
                undersides.Add(center - Vector3.up * .75f, new Vector3(12.2f * breadth, 2.05f * height, 5.4f), yaw);
                crowns.Add(center - tangent * (6.6f * breadth) + Vector3.up * (.55f * height),
                    new Vector3(5.3f * breadth, 2.85f * height, 4.7f), yaw + 10);
                crowns.Add(center - tangent * (2.7f * breadth) + Vector3.up * (2.85f * height) + outward * .75f,
                    new Vector3(5.4f * breadth, 4.5f * height, 5.9f), yaw - 14);
                crowns.Add(center + tangent * (2.5f * breadth) + Vector3.up * (1.5f * height) - outward * .9f,
                    new Vector3(6.9f * breadth, 3.6f * height, 5.75f), yaw + 12);
                crowns.Add(center + tangent * (8.7f * breadth) + Vector3.up * (.38f * height),
                    new Vector3(5.2f * breadth, 2.05f * height, 4.1f), yaw - 8);
            }
            Render("Sky / warm cloud crowns", crowns.ToMesh("Numerion / sculpted cloud crowns"), new Color(.99f, .91f, .79f), clouds);
            Render("Sky / blue-grey cloud undersides", undersides.ToMesh("Numerion / layered cloud undersides"), new Color(.65f, .72f, .84f), clouds);

            var archives = new CampusMeshDraft();
            for (int i = 0; i < 3; i++)
            {
                float angle = (i * 120 + 22) * Mathf.Deg2Rad;
                Vector3 origin = new Vector3(Mathf.Sin(angle) * 154, -11, Mathf.Cos(angle) * 154);
                Ellipsoid(archives, origin, new Vector3(17, 4, 11), yaw: i * 120 + 22);
                archives.Rock(origin + Vector3.down * 5, new Vector3(11, 7, 8), angle);
                for (int root = 0; root < 4; root++)
                    archives.Rock(origin + new Vector3((root - 1.5f) * 5, -6 - root % 2 * 2, Mathf.Sin(root) * 4),
                        new Vector3(2.3f, 6, 2.5f), angle + root);
            }
            Render("Horizon / weathered archive island shelves", archives.ToMesh("distant floating archive strata"), new Color(.38f, .48f, .57f));

            var shoals = new CampusMeshDraft();
            for (int i = 0; i < 9; i++)
            {
                float angle = i * 2.39996f + .34f;
                Vector3 outward = new Vector3(Mathf.Sin(angle), 0, Mathf.Cos(angle));
                Vector3 tangent = Vector3.Cross(Vector3.up, outward);
                Vector3 center = outward * (204 + i % 3 * 19) + Vector3.down * (14 + i % 4 * 4);
                float size = 8 + i % 4 * 3;
                shoals.Rock(center, new Vector3(size, 3.8f, size * .64f), angle);
                shoals.Rock(center + Vector3.down * 6, new Vector3(size * .63f, 8, size * .46f), angle + .4f);
                shoals.Rock(center - tangent * (size * 1.15f) + Vector3.down * 4,
                    new Vector3(size * .34f, 3.8f, size * .29f), angle + 1);
            }
            Render("Horizon / lavender shoals", shoals.ToMesh("far atmospheric shoals"), new Color(.54f, .55f, .70f));
        }

        private sealed class SkyMeshBuilder
        {
            private readonly int slices, rings;
            private readonly List<Vector3> points = new List<Vector3>();
            private readonly List<Vector3> normals = new List<Vector3>();
            private readonly List<int> faces = new List<int>();

            public SkyMeshBuilder(int slices, int rings)
            {
                this.slices = slices;
                this.rings = rings;
            }

            public void Add(Vector3 center, Vector3 size, float yaw)
            {
                Quaternion rotation = Quaternion.Euler(0, yaw, 0);
                void Vertex(Vector3 direction)
                {
                    points.Add(center + rotation * Vector3.Scale(direction, size));
                    // An ellipsoid normal is the unit-sphere direction scaled by the inverse radii.
                    normals.Add(rotation * new Vector3(direction.x / size.x, direction.y / size.y, direction.z / size.z).normalized);
                }

                int top = points.Count;
                Vertex(Vector3.up);
                for (int ring = 1; ring < rings; ring++)
                {
                    float altitude = ring * Mathf.PI / rings;
                    float horizontal = Mathf.Sin(altitude), height = Mathf.Cos(altitude);
                    for (int slice = 0; slice < slices; slice++)
                    {
                        float longitude = slice * Mathf.PI * 2 / slices;
                        Vertex(new Vector3(Mathf.Cos(longitude) * horizontal, height, Mathf.Sin(longitude) * horizontal));
                    }
                }
                int bottom = points.Count;
                Vertex(Vector3.down);

                int first = top + 1, last = bottom - slices;
                for (int slice = 0; slice < slices; slice++)
                {
                    int next = (slice + 1) % slices;
                    Triangle(top, first + next, first + slice);
                    for (int ring = 0; ring < rings - 2; ring++)
                    {
                        int current = first + ring * slices;
                        int lower = current + slices;
                        Triangle(current + slice, current + next, lower + slice);
                        Triangle(current + next, lower + next, lower + slice);
                    }
                    Triangle(last + slice, last + next, bottom);
                }
            }

            private void Triangle(int a, int b, int c)
            {
                faces.Add(a);
                faces.Add(b);
                faces.Add(c);
            }

            public Mesh ToMesh(string name)
            {
                var mesh = new Mesh { name = name };
                mesh.SetVertices(points);
                mesh.SetNormals(normals);
                mesh.SetTriangles(faces, 0);
                return mesh;
            }
        }

        private void MoveSky(float phase)
        {
            clouds.localRotation = Quaternion.Euler(0, Mathf.Sin(phase) * 2.3f, 0);
            clouds.localPosition = new Vector3(Mathf.Sin(phase * 2) * 3, Mathf.Sin(phase) * .9f, (Mathf.Cos(phase) - 1) * 2);
            if (skyRenderer)
            {
                skyProperties.SetFloat(SkyPhaseId, phase);
                skyRenderer.SetPropertyBlock(skyProperties);
            }
        }
    }
}
