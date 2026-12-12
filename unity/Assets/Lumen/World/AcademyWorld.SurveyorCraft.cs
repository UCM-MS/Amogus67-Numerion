using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Lumen.World
{
    public static partial class AcademyWorld
    {
        private sealed partial class Builder
        {
            private void AcademySurveyorCraft()
            {
                if (!headless) SurveyorCampusCraft.Attach(root);
            }
        }
    }

    /// <summary>Measured material scale and low-profile masonry. This layer never owns gameplay collision.</summary>
    public static class SurveyorCampusCraft
    {
        public const string RootName = "Numerion / surveyor material and path craft";
        public const int MaximumRenderers = 24;
        public const int MaximumTriangles = 12500;
        public const float StoneRepeatsPerMetre = .25f;
        public const float GrassRepeatsPerMetre = .18f;
        internal static readonly Vector3 SurveyCourtCenter = new Vector3(-10.2f, 0, 4.15f);
        internal static bool HasSurveyCourt(int section) => section == 1 || section == 3 || section == 4;

        public static SurveyorCraftResources Attach(Transform academy)
        {
            if (!academy) throw new ArgumentNullException(nameof(academy));
            var parent = new GameObject(RootName).transform; parent.SetParent(academy, false);
            var resources = parent.gameObject.AddComponent<SurveyorCraftResources>();
            RefineGroundMaterials(academy, resources);
            var limestone = LumenMaterials.GetSurface("stone", new Color(.57f,.57f,.50f), 1, 0, .24f);
            var slate = LumenMaterials.GetSurface("stone", new Color(.24f,.31f,.31f), 1, 0, .26f);
            var brass = LumenMaterials.Get("surveyor-inlay-weathered-brass", new Color(.57f,.46f,.28f), .42f, .44f);
            for (int area = 0; area < 7; area++)
            {
                Vector3 center = area == 0 ? Vector3.zero : AcademyWorld.SectionPositions[area - 1];
                var island = new GameObject(area == 0 ? "Commons / measured promenade" : "Department / measured threshold " + (area - 1)).transform;
                island.SetParent(parent, false); island.localPosition = center;
                var edges = new CampusMeshDraft(); var joints = new CampusMeshDraft(); var inlay = new CampusMeshDraft();
                if (area == 0) CommonsMasonry(edges, joints, inlay);
                else DepartmentMasonry(edges, joints, inlay, area - 1);
                Create("Limestone dressed edges", island, edges, limestone, resources);
                Create("Recessed slate paving joints", island, joints, slate, resources);
                Create("Brass subject and measurement inlays", island, inlay, brass, resources);
            }
            return resources;
        }

        private static void RefineGroundMaterials(Transform academy, SurveyorCraftResources resources)
        {
            var variants = new Dictionary<Material, Material>();
            foreach (var renderer in academy.GetComponentsInChildren<MeshRenderer>())
            {
                string name = renderer.name;
                bool grass = name == "Meadow";
                bool paving = name == "Central plaza" || name == "Learning plaza" || name == "Walkable stone causeway"
                    || name == "Academy radial stone path" || name == "Course approach";
                if ((!grass && !paving) || renderer.isPartOfStaticBatch || !renderer.sharedMaterial) continue;
                var filter = renderer.GetComponent<MeshFilter>();
                if (!filter || !filter.sharedMesh || !filter.sharedMesh.isReadable) continue;
                Mesh source = filter.sharedMesh;
                Mesh mesh = UnityEngine.Object.Instantiate(source); mesh.name = "Surveyor / metre UV / " + name;
                Vector3[] vertices = mesh.vertices, normals = mesh.normals; var uv = new Vector2[vertices.Length];
                float density = grass ? GrassRepeatsPerMetre : StoneRepeatsPerMetre;
                for (int i = 0; i < vertices.Length; i++)
                {
                    Vector3 p = filter.transform.TransformPoint(vertices[i]);
                    Vector3 n = i < normals.Length ? filter.transform.TransformDirection(normals[i]).normalized : Vector3.up;
                    float ax = Mathf.Abs(n.x), ay = Mathf.Abs(n.y), az = Mathf.Abs(n.z);
                    uv[i] = (ay >= ax && ay >= az ? new Vector2(p.x, p.z)
                        : ax > az ? new Vector2(p.z, p.y) : new Vector2(p.x, p.y)) * density;
                }
                mesh.uv = uv; mesh.RecalculateTangents(); filter.sharedMesh = mesh; resources.Own(mesh);
                Material original = renderer.sharedMaterial;
                if (!variants.TryGetValue(original, out var variant))
                {
                    variant = new Material(original) { name = "Surveyor / coherent PBR / " + original.name, enableInstancing = true };
                    foreach (string property in new[] {"_BaseColorMap", "_MainTex", "_NormalMap", "_MaskMap", "_BumpMap", "_MetallicGlossMap", "_OcclusionMap", "_SpecGlossMap", "_EmissiveColorMap", "_EmissionMap"})
                        if (variant.HasProperty(property)) { variant.SetTextureScale(property, Vector2.one); variant.SetTextureOffset(property, Vector2.zero); }
                    variants.Add(original, variant); resources.Own(variant);
                }
                renderer.sharedMaterial = variant;
                resources.RefinedSurfaces++;
            }
        }

        private static void CommonsMasonry(CampusMeshDraft edges, CampusMeshDraft joints, CampusMeshDraft inlay)
        {
            foreach (Vector3 section in AcademyWorld.SectionPositions)
            {
                Vector3 direction = section.normalized, across = Vector3.Cross(Vector3.up, direction);
                AcademyMapGeometry.BridgeEndpoints(section, out var bridgeStart, out var bridgeEnd);
                // Bridge borders and ticks are separated from the 3 cm render deck and 5.8 cm enamel arrows.
                for (int side = -1; side <= 1; side += 2)
                {
                    Strip(edges, direction * 11.8f + across * (side * 2.32f), direction * 19.3f + across * (side * 2.32f), .17f, .064f);
                    Strip(edges, bridgeStart + across * (side * 2.48f), bridgeEnd + across * (side * 2.48f), .11f, .047f);
                }
                float length = Vector3.Distance(bridgeStart, bridgeEnd);
                for (float at = 1.1f; at < length - .6f; at += 1.55f)
                {
                    Vector3 center = bridgeStart + direction * at;
                    Strip(joints, center - across * 2.2f, center + across * 2.2f, .018f, .041f);
                    // Tiny ruler graduations make bridge length perceptible while keeping the middle quiet.
                    for (int side = -1; side <= 1; side += 2)
                        Strip(inlay, center + across * (side * 1.9f), center + across * (side * 2.12f), .025f, .051f);
                }
            }
            RingStrip(edges, Vector3.zero, 11.42f, 11.59f, .072f, 96);
            RingStrip(inlay, Vector3.zero, 11.26f, 11.285f, .077f, 96);
            // Deliberate planting borders remain at the perimeter, clear of authored service routes.
            for (int i = 0; i < 23; i++)
            {
                float a = (i * 15.65f + 4) * Mathf.Deg2Rad;
                Vector3 p = new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)) * 19.25f;
                if (NearRadialLane(p, 3.45f)) continue;
                float b = a + .10f;
                Strip(edges, p, new Vector3(Mathf.Sin(b), 0, Mathf.Cos(b)) * 19.25f, .24f, .014f);
            }
        }

        private static void DepartmentMasonry(CampusMeshDraft edges, CampusMeshDraft joints, CampusMeshDraft inlay, int section)
        {
            RingStrip(edges, Vector3.zero, 9.23f, 9.39f, .061f, 80);
            for (int i = 0; i < 16; i++)
            {
                float a = (i * 22.5f) * Mathf.Deg2Rad;
                Vector3 inner = new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)) * 8.95f;
                Strip(joints, inner, inner * (9.4f / 8.95f), .023f, .069f);
            }
            Vector3 badge = new Vector3(0, 0, 8.1f);
            RingStrip(inlay, badge, .79f, .83f, .075f, 40);
            // Six related, genuinely mathematical motifs distinguish the subject thresholds.
            if (section == 0)
            {
                for (int i = 0; i < 8; i++)
                {
                    float a = i * Mathf.PI / 4, b = (i + 1) * Mathf.PI / 4;
                    Strip(inlay, badge + new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)) * .055f,
                        badge + new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)) * .64f, .021f, .086f);
                    if (i < 3) Sector(inlay, badge, .61f, a + .035f, b - .035f, .076f);
                }
            }
            else if (section == 1)
            {
                Strip(inlay, badge + new Vector3(-.33f, 0, -.4f), badge + new Vector3(.33f, 0, .4f), .055f, .076f);
                RingStrip(inlay, badge + new Vector3(-.32f, 0, .3f), .12f, .18f, .076f, 16);
                RingStrip(inlay, badge + new Vector3(.32f, 0, -.3f), .12f, .18f, .076f, 16);
            }
            else if (section == 2)
            {
                Strip(inlay, badge + new Vector3(-.5f, 0, .18f), badge + new Vector3(.5f, 0, .18f), .07f, .076f);
                Strip(inlay, badge + new Vector3(-.5f, 0, -.18f), badge + new Vector3(.5f, 0, -.18f), .07f, .076f);
            }
            else if (section == 3)
            {
                Vector3 a = badge + new Vector3(-.48f, 0, -.3f), b = badge + new Vector3(.48f, 0, -.3f), c = badge + new Vector3(0, 0, .5f);
                Strip(inlay, a, b, .045f, .076f); Strip(inlay, b, c, .045f, .076f); Strip(inlay, c, a, .045f, .076f);
                Strip(inlay, badge + new Vector3(0,0,-.3f), c, .024f, .076f);
            }
            else if (section == 4)
                for (int i = 0; i < 4; i++) inlay.Box(badge + new Vector3((i - 1.5f) * .25f, .076f, (i % 3) * .11f), new Vector3(.13f, .012f, .28f + (i % 3) * .22f));
            else
            {
                Strip(inlay, badge + new Vector3(-.48f, 0, -.34f), badge + new Vector3(.48f, 0, -.34f), .04f, .076f);
                Strip(inlay, badge + new Vector3(-.48f, 0, -.34f), badge + new Vector3(-.48f, 0, .44f), .04f, .076f);
                Strip(inlay, badge + new Vector3(-.4f, 0, -.24f), badge + new Vector3(.42f, 0, .39f), .045f, .076f);
            }

            if (HasSurveyCourt(section))
                DepartmentSurveyCourt(edges, joints, inlay, section);
        }

        private static void DepartmentSurveyCourt(CampusMeshDraft edges, CampusMeshDraft joints, CampusMeshDraft inlay, int section)
        {
            // Three walk-through garden courts beyond the pavilion paving, away from the field displays and bridge ramps.
            Vector3 center = SurveyCourtCenter;
            RingStrip(edges, center, 1.13f, 1.3f, .049f, 40);
            RingStrip(joints, center, .94f, 1.12f, .030f, 40);
            RingStrip(inlay, center, .88f, .92f, .038f, 40);

            if (section == 1)
            {
                // A quartered dial with three filled quadrants: 75 percent.
                for (int quarter = 0; quarter < 3; quarter++)
                    Sector(inlay, center, .72f, quarter * Mathf.PI * .5f + .045f,
                        (quarter + 1) * Mathf.PI * .5f - .045f, .042f);
            }
            else if (section == 3)
            {
                Vector3 a = center + new Vector3(-.55f, 0, -.47f);
                Vector3 b = center + new Vector3(-.55f, 0, .51f);
                Vector3 c = center + new Vector3(.69f, 0, -.47f);
                Strip(inlay, a, b, .07f, .043f);
                Strip(inlay, a, c, .07f, .047f);
                Strip(inlay, b, c, .07f, .051f);
                Vector3 elbow = a + new Vector3(.22f, 0, .22f);
                Strip(inlay, a + Vector3.forward * .22f, elbow, .038f, .044f);
                Strip(inlay, elbow, a + Vector3.right * .22f, .038f, .049f);
            }
            else
            {
                // A tiny inlaid chart, proportioned like the lesson's bar plots.
                for (int bar = 0; bar < 4; bar++)
                {
                    Vector3 foot = center + new Vector3((bar - 1.5f) * .31f, 0, -.41f);
                    Strip(inlay, foot, foot + Vector3.forward * (.39f + bar * .15f), .19f, .043f);
                }
                Strip(inlay, center + new Vector3(-.67f, 0, -.49f), center + new Vector3(.67f, 0, -.49f), .043f, .05f);
            }
        }

        private static bool NearRadialLane(Vector3 p, float clearance)
        {
            foreach (Vector3 section in AcademyWorld.SectionPositions)
            {
                Vector3 direction = section.normalized; float along = Vector3.Dot(p, direction);
                if (along > 0 && (p - direction * along).magnitude < clearance) return true;
            }
            return false;
        }

        private static void Strip(CampusMeshDraft draft, Vector3 a, Vector3 b, float width, float y)
        {
            a.y = b.y = y; Vector3 side = Vector3.Cross(Vector3.up, b - a).normalized * (width * .5f);
            draft.Quad(a - side, b - side, b + side, a + side);
        }
        private static void RingStrip(CampusMeshDraft draft, Vector3 center, float inner, float outer, float y, int segments)
        {
            for (int i = 0; i < segments; i++)
            {
                float a = i * Mathf.PI * 2 / segments, b = (i + 1) * Mathf.PI * 2 / segments;
                Vector3 da = new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)), db = new Vector3(Mathf.Sin(b), 0, Mathf.Cos(b)); center.y = y;
                draft.Quad(center + da * inner, center + da * outer, center + db * outer, center + db * inner);
            }
        }
        private static void Sector(CampusMeshDraft draft, Vector3 center, float radius, float start, float end, float y)
        {
            center.y = y;
            for (int i = 0; i < 6; i++)
            {
                float a = Mathf.Lerp(start, end, i / 6f), b = Mathf.Lerp(start, end, (i + 1) / 6f);
                draft.Triangle(center, center + new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)) * radius, center + new Vector3(Mathf.Sin(b), 0, Mathf.Cos(b)) * radius);
            }
        }
        private static void Create(string name, Transform parent, CampusMeshDraft draft, Material material, SurveyorCraftResources resources)
        {
            var item = new GameObject(name); item.transform.SetParent(parent, false);
            Mesh mesh = draft.ToMesh("Surveyor / " + name); resources.Own(mesh);
            item.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = item.AddComponent<MeshRenderer>(); renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off; renderer.lightProbeUsage = LightProbeUsage.Off; renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
        }
    }

}
