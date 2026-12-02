#if UNITY_EDITOR
using System;
using System.Linq;
using System.Reflection;
using Lumen.Core;
using Lumen.World;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Lumen.Editor
{
    /// <summary>Checks actual generated material UVs and observation models, without a rendering-performance claim.</summary>
    public static class SurveyorCraftValidation
    {
        private static int checks;
        [MenuItem("Numerion/Validate Surveyor Craft and Field Models")]
        public static void Run()
        {
            checks = 0;
            ValidateMaterialsAndPaths();
            ValidateFieldModels();
            Debug.Log("NUMERION_SURVEYOR_CRAFT_PASSED: " + checks + " checks; metre-scale UVs preserve source geometry/collision/PBR textures, 21 combined-detail renderers within bounded triangle budget, upward floor inlays, six model/node locations with exact supply/chart counts and solid proportions, headless visual exclusion; authored tree and bench plan unchanged.");
        }

        private static void ValidateMaterialsAndPaths()
        {
            GameObject fixture = null; Material standardSource = null;
            try
            {
                fixture = new GameObject("Surveyor validation / actual source surfaces");
                var path = GameObject.CreatePrimitive(PrimitiveType.Cube); path.name = "Walkable stone causeway";
                path.transform.SetParent(fixture.transform, false); path.transform.localPosition = new Vector3(12,-.24f,28);
                path.transform.localScale = new Vector3(5.4f,.48f,11.5f); path.transform.localRotation = Quaternion.Euler(0,31,0);
                Material sourceMaterial = LumenMaterials.GetSurface("stone", new Color(.57f,.55f,.49f), 4);
                path.GetComponent<MeshRenderer>().sharedMaterial = sourceMaterial;
                var sourceMesh = path.GetComponent<MeshFilter>().sharedMesh; var sourceUv = sourceMesh.uv;
                var originalVertices = sourceMesh.vertices; var originalTriangles = sourceMesh.triangles;
                string baseProperty = sourceMaterial.HasProperty("_BaseColorMap") ? "_BaseColorMap" : "_MainTex";
                string normalProperty = sourceMaterial.HasProperty("_NormalMap") ? "_NormalMap" : "_BumpMap";
                string maskProperty = sourceMaterial.HasProperty("_MaskMap") ? "_MaskMap" : "_MetallicGlossMap";
                Vector2 originalScale = sourceMaterial.GetTextureScale(baseProperty);
                Physics.SyncTransforms(); Bounds originalBounds = path.GetComponent<Collider>().bounds;
                var grass = GameObject.CreatePrimitive(PrimitiveType.Cube); grass.name = "Meadow";
                grass.transform.SetParent(fixture.transform, false); grass.transform.localPosition = new Vector3(-20,-.7f,5);
                grass.transform.localScale = new Vector3(32,1.4f,32);
                grass.GetComponent<MeshRenderer>().sharedMaterial = LumenMaterials.GetSurface("grass", new Color(.4f,.52f,.37f), 8);
                // The Web export uses Standard. Exercise its independent primary PBR channels,
                // starting from deliberately non-unit scales and offsets instead of assuming defaults.
                Shader standard = Shader.Find("Standard"); Require(standard, "The Web-compatible Standard shader is available for inspection.");
                standardSource = new Material(standard) { name = "Surveyor validation / Standard source" };
                string[] standardProperties = {"_MainTex","_BumpMap","_MetallicGlossMap","_OcclusionMap","_EmissionMap"};
                foreach (string property in standardProperties)
                    if (standardSource.HasProperty(property))
                    {
                        string sourceProperty = property == "_BumpMap" ? normalProperty : property == "_MetallicGlossMap" || property == "_OcclusionMap" ? maskProperty : baseProperty;
                        standardSource.SetTexture(property, sourceMaterial.HasProperty(sourceProperty) ? sourceMaterial.GetTexture(sourceProperty) : null);
                        standardSource.SetTextureScale(property, new Vector2(3,5)); standardSource.SetTextureOffset(property, new Vector2(.12f,.34f));
                    }
                var standardFloor = GameObject.CreatePrimitive(PrimitiveType.Cube); standardFloor.name = "Academy radial stone path";
                standardFloor.transform.SetParent(fixture.transform, false); standardFloor.transform.localScale = new Vector3(4.9f,.035f,9);
                standardFloor.GetComponent<MeshRenderer>().sharedMaterial = standardSource;
                var resources = SurveyorCampusCraft.Attach(fixture.transform);
                Require(resources.RefinedSurfaces == 3, "Native grass/stone and Web-compatible stone surfaces are refined once.");
                Mesh refined = path.GetComponent<MeshFilter>().sharedMesh;
                Require(refined != sourceMesh && sourceMesh.uv.SequenceEqual(sourceUv), "Shared source buffers must never be rewritten.");
                Require(refined.vertices.SequenceEqual(originalVertices) && refined.triangles.SequenceEqual(originalTriangles), "Material craft may not change rendered surface dimensions or topology.");
                Physics.SyncTransforms();
                Require(path.GetComponent<Collider>().bounds == originalBounds, "UV refinement must preserve actual collision bounds.");
                var normals = refined.normals; var uvs = refined.uv; int topVertices = 0;
                for (int i = 0; i < originalVertices.Length; i++)
                    if (normals[i].y > .9f)
                    {
                        Vector3 world = path.transform.TransformPoint(originalVertices[i]);
                        Require(Vector2.Distance(uvs[i], new Vector2(world.x,world.z) * SurveyorCampusCraft.StoneRepeatsPerMetre) < .0001f,
                            "A rotated, stretched bridge must still have the same world-metre texel density."); topVertices++;
                    }
                Require(topVertices >= 4, "The inspected bridge has real top-face vertices.");
                Material refinedMaterial = path.GetComponent<MeshRenderer>().sharedMaterial;
                Require(refinedMaterial != sourceMaterial && sourceMaterial.GetTextureScale(baseProperty) == originalScale, "Shared architectural materials must retain their previous tiling.");
                foreach (string property in new[] {"_BaseColorMap","_MainTex","_NormalMap","_MaskMap","_BumpMap","_MetallicGlossMap","_OcclusionMap","_SpecGlossMap","_EmissiveColorMap","_EmissionMap"})
                    if (sourceMaterial.HasProperty(property))
                    {
                        Require(refinedMaterial.GetTexture(property) == sourceMaterial.GetTexture(property), "Albedo, normal and mask retain the authored source texture: " + property);
                        Require(refinedMaterial.GetTextureScale(property) == Vector2.one, "All PBR channels use the same corrected UV scale.");
                        Require(refinedMaterial.GetTextureOffset(property) == Vector2.zero, "Native PBR offsets agree with the world-metre UVs.");
                    }
                Material standardRefined = standardFloor.GetComponent<MeshRenderer>().sharedMaterial;
                Require(standardRefined != standardSource, "Web-compatible variants also have private ownership.");
                foreach (string property in standardProperties)
                    if (standardSource.HasProperty(property))
                    {
                        Require(standardRefined.GetTexture(property) == standardSource.GetTexture(property), "Web PBR channels preserve their texture source: " + property);
                        Require(standardRefined.GetTextureScale(property) == Vector2.one && standardRefined.GetTextureOffset(property) == Vector2.zero,
                            "Web albedo/normal/metallic/AO/emission channels share the corrected primary UVs.");
                        Require(standardSource.GetTextureScale(property) == new Vector2(3,5) && standardSource.GetTextureOffset(property) == new Vector2(.12f,.34f),
                            "Refining the Web variant cannot mutate a shared source material.");
                    }
                Require(resources.GetComponentsInChildren<Collider>(true).Length == 0 && resources.GetComponentsInChildren<Light>(true).Length == 0,
                    "Low-profile material craft adds neither collision nor real-time lights.");
                var renderers = resources.GetComponentsInChildren<MeshRenderer>();
                Require(renderers.Length == 21 && renderers.Length <= SurveyorCampusCraft.MaximumRenderers, "Seven island detail groups must stay within the fixed renderer budget.");
                int triangles = 0;
                foreach (var filter in resources.GetComponentsInChildren<MeshFilter>())
                {
                    var mesh = filter.sharedMesh; var points = mesh.vertices; var faces = mesh.triangles; var ns = mesh.normals;
                    Require(points.Length == ns.Length && points.Length > 0, "Generated surface art needs finite geometry and lighting normals.");
                    triangles += faces.Length / 3;
                    for (int i = 0; i < points.Length; i++) Require(Finite(points[i]) && Finite(ns[i]) && ns[i].sqrMagnitude > .8f, "Every inlay vertex and normal must be valid.");
                    for (int i = 0; i < faces.Length; i += 3)
                    {
                        Vector3 a = points[faces[i]], b = points[faces[i+1]], c = points[faces[i+2]];
                        if (Mathf.Abs(a.y-b.y)<.00001f && Mathf.Abs(a.y-c.y)<.00001f)
                            Require(Vector3.Cross(b-a,c-a).y > 0, "Flush floor triangles must face upward rather than disappear from above.");
                    }
                }
                Require(triangles < SurveyorCampusCraft.MaximumTriangles, "Path craft exceeded its bounded polygon budget.");
                Require(CampusPlacementPlan.Trees.Length == 23 && CampusPlacementPlan.CommonsBenches.Length == 2 && CampusPlacementPlan.SectionBenchOffsets.Length == 2,
                    "The authored planting and fourteen seats remain unchanged.");
                Object.DestroyImmediate(resources.gameObject);
                Require(!refined && !refinedMaterial && !standardRefined && sourceMesh && sourceMaterial && standardSource, "Destroying this layer releases private resources and preserves shared sources.");
            }
            finally { if (fixture) Object.DestroyImmediate(fixture); if (standardSource) Object.DestroyImmediate(standardSource); Physics.SyncTransforms(); }
        }

        private static void ValidateFieldModels()
        {
            GameObject client = null, headless = null;
            try
            {
                client = BuildFields(false); headless = BuildFields(true);
                var nodes = client.GetComponentsInChildren<InteractiveStation>(); var serverNodes = headless.GetComponentsInChildren<InteractiveStation>();
                Require(nodes.Length == 6 && serverNodes.Length == 6, "Exactly six new observation nodes must be added to the existing six.");
                foreach (var mission in OfflineFieldExpeditionRules.Missions.Where(m => m.AcademySection >= 0))
                    foreach (var point in mission.Points)
                    {
                        var node = nodes.Single(n => n.Id == point.StationId); var serverNode = serverNodes.Single(n => n.Id == point.StationId);
                        Vector3 expected = AcademyWorld.SectionPositions[mission.AcademySection] + new Vector3(point.LocalX,0,point.LocalZ);
                        Require(Vector3.Distance(node.transform.position,expected)<.0001f && node.transform.position == serverNode.transform.position,
                            "Field observation coordinates must agree between rendered and headless worlds.");
                        Require(node.Mode == "expedition" && node.InteractionRadius == OfflineFieldExpeditionRules.InteractionRadius,
                            "New field models use the existing observation authority contract.");
                    }
                Require(headless.GetComponentsInChildren<Renderer>(true).Length == 0, "Headless observations must not allocate models or labels.");
                Require(client.GetComponentsInChildren<Collider>(true).Length == 0 && headless.GetComponentsInChildren<Collider>(true).Length == 0,
                    "The study exhibits cannot add hidden route blockers.");
                var transforms = client.GetComponentsInChildren<Transform>();
                Require(transforms.Count(t => t.name == "Ratio / blue supply token") == 2 && transforms.Count(t => t.name == "Ratio / gold supply token") == 3,
                    "The displayed supply ratio must contain exactly two blue and three gold pieces.");
                Require(transforms.Count(t => t.name == "Probability / blue draw token") == 3 && transforms.Count(t => t.name == "Probability / gold draw token") == 2,
                    "The probability tray must contain exactly the five described tokens.");
                foreach (int value in new[] {2,4,6}) Require(transforms.Count(t => t.name == "Statistics / column value " + value) == (value == 4 ? 2 : 1), "Statistics columns must depict 2,4,4,6.");
                Transform cube = transforms.Single(t => t.name == "Solids / cube edge 2 cm"), cuboid = transforms.Single(t => t.name == "Solids / cuboid 3 by 4 by 5 cm");
                Require(cube.localScale.x == cube.localScale.y && cube.localScale.y == cube.localScale.z, "The cube must have equal edges.");
                Require(Mathf.Abs(cuboid.localScale.x/cuboid.localScale.z-.6f)<.0001f && Mathf.Abs(cuboid.localScale.y/cuboid.localScale.z-.8f)<.0001f,
                    "The cuboid must visually preserve its 3:4:5 proportions.");
            }
            finally { if (client) Object.DestroyImmediate(client); if (headless) Object.DestroyImmediate(headless); }
        }

        private static GameObject BuildFields(bool headless)
        {
            var root = new GameObject("Surveyor validation / " + (headless ? "headless" : "rendered") + " field models");
            Type type = typeof(AcademyWorld).GetNestedType("Builder", BindingFlags.NonPublic);
            object builder = Activator.CreateInstance(type, new object[] {headless});
            type.GetField("root", BindingFlags.Instance|BindingFlags.NonPublic).SetValue(builder,root.transform);
            try { type.GetMethod("AcademyFieldMissions", BindingFlags.Instance|BindingFlags.NonPublic).Invoke(builder,null); }
            catch { Object.DestroyImmediate(root); throw; }
            return root;
        }
        private static bool Finite(Vector3 p) => float.IsFinite(p.x) && float.IsFinite(p.y) && float.IsFinite(p.z);
        private static void Require(bool condition, string message) { checks++; if (!condition) throw new InvalidOperationException("Surveyor craft validation: " + message); }
    }
}
#endif
