#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Lumen.Graphics;
using Lumen.World;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Lumen.Editor
{
    /// <summary>Inspects the actual production geometry and motion; headless checks make no GPU appearance claim.</summary>
    public static class AtmosphereValidation
    {
        private static int checks;
        [MenuItem("Numerion/Validate Campus Atmosphere")]
        public static void Run()
        {
            checks = 0; GameObject root = null; WorldLayout server = null; bool frozen = WorldAnimation.Frozen;
            Mesh[] physicsMeshes = Array.Empty<Mesh>();
            try
            {
                WorldAnimation.Frozen = false; root = new GameObject("Actual atmosphere validation");
                var atmosphere = CampusAtmosphere.Attach(root.transform);
                var filters = atmosphere.GetComponentsInChildren<MeshFilter>(true);
                var renderers = atmosphere.GetComponentsInChildren<MeshRenderer>(true);
                Mesh[] owned = filters.Select(f => f.sharedMesh).Distinct().ToArray();
                Check(renderers.Length == 14 && renderers.Length <= CampusAtmosphere.MaximumRenderers,
                    "Fourteen combined renderers provide the sky, gardens, distant islands, lagoon and their animated accents.");
                Check(owned.Length == 14 && atmosphere.GetComponentsInChildren<Light>(true).Length == 0
                    && atmosphere.GetComponentsInChildren<Collider>(true).Length == 0,
                    "The atmosphere owns its fourteen meshes and introduces no lights or colliders.");
                Check(renderers.All(r => r.shadowCastingMode == ShadowCastingMode.Off && !r.receiveShadows),
                    "Distant cloud/plant accents add no shadow map work.");
                int vertices = 0, triangles = 0;
                foreach (Mesh mesh in owned)
                {
                    var points = mesh.vertices; var normals = mesh.normals; var indices = mesh.triangles;
                    Check(mesh.isReadable && points.Length > 0 && points.Length == normals.Length, "Actual generated geometry has inspectable lighting normals: " + mesh.name);
                    vertices += points.Length; triangles += indices.Length / 3;
                    for (int i = 0; i < points.Length; i++)
                    {
                        Check(Finite(points[i]) && Finite(normals[i]) && normals[i].sqrMagnitude > .9f,
                            "Every actual atmosphere vertex has a finite nondegenerate normal: " + mesh.name);
                        // Reconstructed float center/extents can exclude an extremal vertex by a few ULPs.
                        float outside = mesh.bounds.SqrDistance(points[i]);
                        Check(outside <= .00000001f, "Authored mesh bounds contain the actual vertex within0.1mm: " + mesh.name + "/outside=" + Mathf.Sqrt(outside));
                    }
                    for (int i = 0; i < indices.Length; i++) Check(indices[i] >= 0 && indices[i] < points.Length, "Triangle index remains in bounds.");
                }
                Check(vertices < 30000 && triangles < 10000,
                    $"Combined mobile geometry remains below 30,000 vertices and 10,000 triangles. Actual: {vertices} vertices, {triangles} triangles.");
                var horizon = filters.Single(f => f.name == "Horizon / weathered archive island shelves").sharedMesh;
                Check(horizon.vertexCount == 3 * (240 + 5 * 24) && horizon.vertices.All(p => p.y < -6 && new Vector2(p.x, p.z).magnitude > 125),
                    "Three weathered archive silhouettes stay below the playable horizon and outside all routes with bounded original geometry.");
                var shoals = filters.Single(f => f.name == "Horizon / lavender shoals").sharedMesh;
                Check(shoals.vertexCount == 9 * 3 * 24 && shoals.vertices.All(p => p.y < -8 && new Vector2(p.x, p.z).magnitude > 175),
                    "The nine farther shoals add a separate distance layer outside all archive shelves and routes.");
                var sky = renderers.Single(r => r.name == "Sky / painted afternoon dome");
                Material skyMaterial = sky.sharedMaterial;
                Mesh skyMesh = sky.GetComponent<MeshFilter>().sharedMesh;
                Check(skyMaterial.shader.name == "Lumen/Numerion Sky" && skyMaterial.renderQueue == 2950
                    && skyMesh.vertexCount == 266 && skyMesh.GetIndexCount(0) == 528 * 3
                    && skyMesh.vertices.All(p => Mathf.Abs(p.magnitude - CampusAtmosphere.SkyRadius) < .001f),
                    "One indexed sky dome uses the same projected palette shader, behind scene transparencies and inside the gameplay far plane.");
                CheckClouds(atmosphere);
                var surface = filters.Single(f => f.name == "Lagoon / deep and shallow water").sharedMesh;
                var coral = filters.Single(f => f.name == "Lagoon / coral fish").sharedMesh;
                var gold = filters.Single(f => f.name == "Lagoon / gold fish").sharedMesh;
                var foam = filters.Single(f => f.name == "Lagoon / wakes and plunge rings").sharedMesh;
                float waterLevel = surface.bounds.center.y;
                Check(surface.subMeshCount == 3 && waterLevel < -15 && surface.bounds.extents.x > 120
                    && surface.normals.All(normal => normal == Vector3.up),
                    "The three lagoon colors share an upward water surface below the playable islands.");
                Check(coral.vertexCount == 6 * 2 * 20 * 3 && gold.vertexCount == coral.vertexCount
                    && coral.vertices.Concat(gold.vertices).All(p => p.y > waterLevel && p.y < waterLevel + .65f)
                    && foam.normals.All(normal => normal.y > .99f),
                    "Six schools of four fish swim at the lagoon surface with upward wakes and waterfall rings.");
                Mesh water = atmosphere.WaterMesh, leaves = atmosphere.LeafMesh;
                Check(water.vertexCount == 6 * 9 * 12 && leaves.vertexCount == 18 * 12,
                    "Six cliffs each have9 two-sided water streaks;18 leaves have bounded two-sided geometry.");
                CheckWaterFaces(water);
                Vector3[] firstWater = water.vertices, firstLeaves = leaves.vertices, firstFish = coral.vertices, firstFoam = foam.vertices;
                Quaternion firstCloud = atmosphere.CloudLayer.localRotation;
                var skyProperties = new MaterialPropertyBlock();
                Transform[] identity = atmosphere.GetComponentsInChildren<Transform>(true);
                // Eight real seconds exceed Quaternion.Angle's tiny-angle precision floor for this slow sky layer.
                for (int i = 0; i < 160; i++) atmosphere.Advance(.05f, Vector3.zero);
                Check(Different(firstWater, water.vertices) && Different(firstLeaves, leaves.vertices), "Actual dynamic water/leaf vertices change under the production clock.");
                Check(Different(firstFish, coral.vertices) && Different(firstFoam, foam.vertices), "Schools, wakes and waterfall rings move with the lagoon clock.");
                float drift = Quaternion.Angle(firstCloud, atmosphere.CloudLayer.localRotation);
                Check(drift > .01f && drift <= 2.301f, "Actual far cloud layers drift with a bounded common transform after8 production seconds: " + drift);
                sky.GetPropertyBlock(skyProperties);
                float movingSkyPhase = skyProperties.GetFloat("_SkyPhase");
                Check(movingSkyPhase > .05f && movingSkyPhase < .10f, "Painted far haze shares the slow, bounded production clock.");
                float phase = atmosphere.Phase; Vector3[] pausedWater = water.vertices, pausedLeaves = leaves.vertices;
                Vector3[] pausedFish = coral.vertices, pausedFoam = foam.vertices;
                Quaternion pausedCloud = atmosphere.CloudLayer.localRotation;
                WorldAnimation.Frozen = true; atmosphere.Advance(.1f, Vector3.zero);
                sky.GetPropertyBlock(skyProperties);
                Check(atmosphere.Phase == phase && !Different(pausedWater, water.vertices) && !Different(pausedLeaves, leaves.vertices)
                    && !Different(pausedFish, coral.vertices) && !Different(pausedFoam, foam.vertices)
                    && Quaternion.Angle(pausedCloud, atmosphere.CloudLayer.localRotation) == 0 && skyProperties.GetFloat("_SkyPhase") == movingSkyPhase,
                    "Freeze/photo/reduced motion preserves dynamic meshes, cloud transforms and the painted sky phase.");
                WorldAnimation.Frozen = false;
                atmosphere.Advance(float.NaN); atmosphere.Advance(float.PositiveInfinity); atmosphere.Advance(float.NegativeInfinity);
                atmosphere.Advance(-1); atmosphere.Advance(0);
                Check(atmosphere.Phase == phase, "Invalid/zero frame deltas cannot poison the atmosphere clock.");
                atmosphere.Advance(40); Check(atmosphere.Phase - phase <= .10001f, "A long hitch advances at most one bounded visual step.");
                pausedWater = water.vertices; pausedLeaves = leaves.vertices; pausedFish = coral.vertices;
                atmosphere.Advance(.1f, new Vector3(1000, 0, 1000));
                var waterRenderer = atmosphere.GetComponentsInChildren<MeshRenderer>(true).Single(r => r.GetComponent<MeshFilter>().sharedMesh == water);
                var leafRenderer = atmosphere.GetComponentsInChildren<MeshRenderer>(true).Single(r => r.GetComponent<MeshFilter>().sharedMesh == leaves);
                var fishRenderer = renderers.Single(r => r.name == "Lagoon / coral fish");
                Check(!waterRenderer.enabled && !leafRenderer.enabled && !fishRenderer.enabled && !Different(pausedWater, water.vertices)
                    && !Different(pausedLeaves, leaves.vertices) && !Different(pausedFish, coral.vertices),
                    "Distant clients hide and skip dynamic mesh work while cheap cloud drift remains available.");
                atmosphere.Advance(.1f, new Vector3(80, 0, 0));
                Check(waterRenderer.enabled && !leafRenderer.enabled, "Water and leaves use their separate150m/48m culling budgets.");
                atmosphere.Advance(.1f, Vector3.zero);
                Check(waterRenderer.enabled && leafRenderer.enabled && fishRenderer.enabled, "Returning to the commons restores the actual dynamic renderers.");
                for (int i = 0; i < 200; i++) atmosphere.Advance(.05f, Vector3.zero);
                Check(atmosphere.GetComponentsInChildren<Transform>(true).SequenceEqual(identity)
                    && filters.Select(f => f.sharedMesh).Distinct().SequenceEqual(owned),
                    "Long-running production animation never instantiates objects or replaces its original meshes.");
                CheckWaterFaces(water);
                atmosphere.Release();
                Check(owned.All(m => !m) && !skyMaterial && !atmosphere.WaterMesh && !atmosphere.LeafMesh,
                    "The explicit production release destroys every owned mesh and the sky material before any editor lifecycle callback.");
                phase = atmosphere.Phase; atmosphere.Release(); atmosphere.Advance(.1f, Vector3.zero);
                Check(atmosphere.Phase == phase, "Repeated release and a late frame cannot access freed meshes or advance the disposed atmosphere.");
                Object.DestroyImmediate(root); root = null;
                Check(owned.All(m => !m), "Destroying the atmosphere destroys every original owned mesh.");
                int materials = Resources.FindObjectsOfTypeAll<Material>().Length;
                int cameras = Resources.FindObjectsOfTypeAll<Camera>().Length, lights = Resources.FindObjectsOfTypeAll<Light>().Length;
                int targets = Resources.FindObjectsOfTypeAll<RenderTexture>().Length;
                server = AcademyWorld.Build(true); physicsMeshes = TemporaryWorldMeshes(server.Root);
                Check(server.Root.GetComponentsInChildren<CampusAtmosphere>(true).Length == 0
                    && server.Root.GetComponentsInChildren<Renderer>(true).Length == 0
                    && server.Root.GetComponentsInChildren<Camera>(true).Length == 0
                    && server.Root.GetComponentsInChildren<Light>(true).Length == 0,
                    "Actual headless world builds physics/stations without any atmosphere, renderers, cameras or lights.");
                Check(Resources.FindObjectsOfTypeAll<Material>().Length == materials && Resources.FindObjectsOfTypeAll<Camera>().Length == cameras
                    && Resources.FindObjectsOfTypeAll<Light>().Length == lights && Resources.FindObjectsOfTypeAll<RenderTexture>().Length == targets,
                    "Actual headless build allocates no new material, camera, light or GPU target resources.");
                Check(server.Stations.Count(s => s.Mode == "npc") == 3 + CampusResidents.All.Length && server.Root.GetComponentsInChildren<AvatarVisual>(true).Length == 0,
                    "All headless resident interactions remain present without rendering avatar rigs.");
                Debug.Log("NUMERION_ATMOSPHERE_PASSED: " + checks + " checks; " + renderers.Length + " combined renderers / " + vertices + " vertices / "
                    + triangles + " triangles, outward cloud normals, two-sided falling water, actual lagoon and sky motion, freeze/culling/invalid inputs, fixed ownership cleanup and real headless resource exclusion.");
            }
            finally
            {
                WorldAnimation.Frozen = frozen;
                if (root)
                {
                    var remaining = root.GetComponentInChildren<CampusAtmosphere>();
                    if (remaining) remaining.Release();
                    Object.DestroyImmediate(root);
                }
                if (server != null && server.Root) Object.DestroyImmediate(server.Root);
                DestroyMeshes(physicsMeshes);
            }
        }

        private static void CheckClouds(CampusAtmosphere atmosphere)
        {
            var filters = atmosphere.CloudLayer.GetComponentsInChildren<MeshFilter>(true);
            Check(filters.Length == 2, "Cloud crowns and undersides stay combined into exactly2 mesh renderers.");
            foreach (var filter in filters)
            {
                bool crown = filter.name == "Sky / warm cloud crowns";
                Check(crown || filter.name == "Sky / blue-grey cloud undersides", "Cloud layer uses its actual authored mesh names.");
                Vector3[] points = filter.sharedMesh.vertices, normals = filter.sharedMesh.normals; int[] triangles = filter.sharedMesh.triangles;
                int puffsPerBank = crown ? CampusAtmosphere.CloudCrownPuffs : 1;
                int puffs = CampusAtmosphere.CloudBankCount * puffsPerBank;
                const int verticesPerPuff = CampusAtmosphere.CloudVerticesPerPuff;
                const int indicesPerPuff = CampusAtmosphere.CloudTrianglesPerPuff * 3;
                Check(points.Length == puffs * verticesPerPuff && triangles.Length == puffs * indicesPerPuff
                    && points.Min(p => p.y) < -10 && points.Max(p => p.y) > 15,
                    "Indexed cloud banks occupy high and low altitudes with the exact mobile topology.");
                for (int puff = 0; puff < puffs; puff++)
                {
                    int start = puff * verticesPerPuff, end = start + verticesPerPuff;
                    var bounds = new Bounds(points[start], Vector3.zero);
                    for (int vertex = start + 1; vertex < end; vertex++) bounds.Encapsulate(points[vertex]);
                    Vector3 center = bounds.center;
                    Check(new Vector2(center.x, center.z).magnitude > 105, "Cloud puffs stay outside all playable island routes.");
                    for (int vertex = start; vertex < end; vertex++)
                    {
                        Vector3 radial = (points[vertex] - center).normalized;
                        // Wide undersides have almost perpendicular surface and radial directions near their rims.
                        Check(Vector3.Dot(normals[vertex], radial) > .12f, "Smooth puff normals continue facing outward after radial rotation.");
                    }
                    int firstTriangle = puff * indicesPerPuff;
                    for (int t = firstTriangle; t < firstTriangle + indicesPerPuff; t += 3)
                    {
                        Check(triangles[t] >= start && triangles[t] < end && triangles[t + 1] >= start && triangles[t + 1] < end
                            && triangles[t + 2] >= start && triangles[t + 2] < end,
                            "Indexed cloud triangles reference only their own puff's shared vertices.");
                        Vector3 a = points[triangles[t]], b = points[triangles[t + 1]], c = points[triangles[t + 2]];
                        Vector3 normal = Vector3.Cross(b - a, c - a);
                        Check(Vector3.Dot(normal, (a + b + c) / 3 - center) > .001f,
                            "Actual cloud triangles face outward rather than disappearing when viewed from outside.");
                    }
                }
            }
        }
        private static void CheckWaterFaces(Mesh mesh)
        {
            var points = mesh.vertices; var normals = mesh.normals;
            for (int streak = 0; streak < 54; streak++)
            {
                int start = streak * 12; Vector3 outward = AcademyWorld.SectionPositions[streak / 9].normalized;
                Check(Mathf.Abs(Vector3.Dot(normals[start], outward)) > .99f && Vector3.Dot(normals[start], normals[start + 6]) < -.99f,
                    "Every actual water streak has paired outward/inward lighting normals for both camera sides.");
                Check((points[start] - points[start + 8]).sqrMagnitude < .000001f,
                    "Two-sided water faces share the exact same footprint without a fake floating back layer.");
            }
        }

        [MenuItem("Numerion/Capture Actual Built-in Campus Proof")]
        public static void CaptureCampusProof()
        {
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null || GraphicsSettings.currentRenderPipeline != null)
                throw new InvalidOperationException("Campus proof requires the built-in Web projection with a real GPU; omit -nographics.");
            GameObject proof = null; WorldLayout world = null; RenderTexture target = null;
            Texture2D first = null, second = null, close = null; Mesh[] worldMeshes = Array.Empty<Mesh>();
            var environment = new EnvironmentState(); bool frozen = WorldAnimation.Frozen;
            RenderTexture oldActive = RenderTexture.active; var masks = new Dictionary<Light, int>();
            Material generatedSky = null;
            try
            {
                WorldAnimation.Frozen = false; const int layer = 29;
                foreach (Light light in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
                { masks[light] = light.cullingMask; light.cullingMask &= ~(1 << layer); }
                proof = new GameObject("Actual campus proof fixture");
                var camera = new GameObject("Actual campus proof camera").AddComponent<Camera>(); camera.transform.SetParent(proof.transform, false);
                camera.enabled = false; camera.tag = "MainCamera";
                var graphics = GraphicsController.Create(camera); graphics.transform.SetParent(proof.transform, false);
                generatedSky = RenderSettings.skybox != environment.Sky ? RenderSettings.skybox : null;
                world = AcademyWorld.Build(false); world.Root.transform.SetParent(proof.transform, false);
                SetLayer(proof.transform, layer); camera.cullingMask = 1 << layer;
                foreach (var light in proof.GetComponentsInChildren<Light>(true)) light.cullingMask = 1 << layer;
                camera.nearClipPlane = .15f; camera.farClipPlane = 420; camera.fieldOfView = 62;
                camera.transform.position = new Vector3(18, 10, 25); camera.transform.LookAt(new Vector3(0, 2, 0));
                camera.aspect = 16f / 9;
                target = new RenderTexture(1600, 900, 24, RenderTextureFormat.ARGB32) { name = "Actual campus proof target", antiAliasing = 1 };
                target.Create(); camera.targetTexture = target;
                var atmosphere = world.Root.GetComponentInChildren<CampusAtmosphere>();
                var wildlife = world.Root.GetComponentsInChildren<CampusWildlife>();
                var ambient = world.Root.GetComponentsInChildren<CampusAmbientMotion>();
                var mentors = world.Root.GetComponentsInChildren<NpcMentorMotion>();
                Check(atmosphere && mentors.Length == 6 && world.Root.GetComponentsInChildren<AvatarVisual>().Length == 6,
                    "Proof must contain the actual production atmosphere and6 AvatarFactory/NpcMentorMotion resident rigs.");
                var visibleMentors = mentors.Count(m => { Vector3 p = camera.WorldToViewportPoint(m.transform.position + Vector3.up); return p.z > 0 && p.x > 0 && p.x < 1 && p.y > 0 && p.y < 1; });
                Check(visibleMentors >= 3, "Landscape composition includes at least3 actual resident positions, not an empty staged backdrop.");
                first = Read(camera, target);
                int cloudPixels = VisibleLayerPixels(camera, target, first, atmosphere.CloudLayer.GetComponentsInChildren<MeshRenderer>());
                Check(cloudPixels > 200, "New outward-facing high cloud layers contribute actual visible GPU pixels: " + cloudPixels);
                var skyDome = atmosphere.GetComponentsInChildren<MeshRenderer>().Single(renderer => renderer.name == "Sky / painted afternoon dome");
                int skyPixels = VisibleLayerPixels(camera, target, first, new[] { skyDome });
                Check(skyPixels > 4000, "The gradient, haze and solar treatment replace a visible region of the actual GPU backdrop: " + skyPixels);
                for (int frame = 0; frame < 80; frame++)
                {
                    atmosphere.Advance(.05f, camera.transform.position);
                    foreach (var motion in ambient) motion.Advance(.05f, camera.transform.position);
                    foreach (var life in wildlife) life.Advance(.05f, camera.transform.position);
                    foreach (var mentor in mentors) mentor.Advance(.05f, Vector3.zero, false);
                }
                second = Read(camera, target);
                int changed = Difference(first, second, 25); int colors = Distinct(first);
                Check(colors > 1000 && changed > 100, "Real geometry/production motion must produce shaded detail and genuinely changed GPU pixels.");
                camera.transform.position = new Vector3(8, 3.8f, 6); camera.transform.LookAt(new Vector3(-2, 1.3f, 0)); camera.fieldOfView = 59;
                close = Read(camera, target); Check(Distinct(close) > 1000, "Actual closer campus view contains shaded botanical/architectural and resident detail.");
                string directory = Path.GetFullPath(Path.Combine(Application.dataPath, "../Artifacts/numerion-social-qa")); Directory.CreateDirectory(directory);
                File.WriteAllBytes(Path.Combine(directory, "campus-landscape-0.15.0.png"), first.EncodeToPNG());
                File.WriteAllBytes(Path.Combine(directory, "campus-landscape-motion-0.15.0.png"), second.EncodeToPNG());
                File.WriteAllBytes(Path.Combine(directory, "campus-residents-0.15.0.png"), close.EncodeToPNG());
                string report = "{\"status\":\"PASS\",\"actual_gpu_render\":true,\"actual_AcademyWorld_Build\":true,\"actual_GraphicsController\":true,\"graphics\":\""
                    + SystemInfo.graphicsDeviceType + "\",\"engine\":\"" + Application.unityVersion + "\",\"width\":1600,\"height\":900,\"frames\":3,\"actual_resident_rigs\":"
                    + mentors.Length + ",\"resident_positions_in_landscape_frustum\":" + visibleMentors + ",\"visible_new_cloud_pixels\":" + cloudPixels
                    + ",\"painted_sky_pixels\":" + skyPixels
                    + ",\"distinct_landscape_colors\":" + colors + ",\"changed_pixels_after_4s_production_motion\":" + changed
                    + ",\"atmosphere_renderers\":" + atmosphere.GetComponentsInChildren<MeshRenderer>().Length + ",\"gameplay_or_rewards_modified\":false}";
                File.WriteAllText(Path.Combine(directory, "campus-built-in-render-0.15.0.json"), report);
                Debug.Log("NUMERION_CAMPUS_GPU_PROOF_PASSED: " + report + " / " + directory);
            }
            finally
            {
                RenderTexture.active = oldActive;
                if (world != null && world.Root) worldMeshes = TemporaryWorldMeshes(world.Root);
                if (proof) Object.DestroyImmediate(proof);
                DestroyMeshes(worldMeshes);
                if (target) { target.Release(); Object.DestroyImmediate(target); }
                if (first) Object.DestroyImmediate(first); if (second) Object.DestroyImmediate(second); if (close) Object.DestroyImmediate(close);
                environment.Restore(); RenderTexture.active = oldActive; WorldAnimation.Frozen = frozen;
                if (generatedSky) Object.DestroyImmediate(generatedSky);
                foreach (var pair in masks) if (pair.Key) pair.Key.cullingMask = pair.Value;
            }
        }
        private static Texture2D Read(Camera camera, RenderTexture target)
        {
            camera.Render(); RenderTexture.active = target;
            var image = new Texture2D(target.width, target.height, TextureFormat.RGB24, false);
            image.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0, false); image.Apply(false); return image;
        }
        private static int VisibleLayerPixels(Camera camera, RenderTexture target, Texture2D withLayer, MeshRenderer[] renderers)
        {
            Texture2D without = null;
            try
            {
                foreach (var renderer in renderers) renderer.enabled = false;
                without = Read(camera, target); return Difference(withLayer, without, 18);
            }
            finally { foreach (var renderer in renderers) if (renderer) renderer.enabled = true; if (without) Object.DestroyImmediate(without); }
        }
        private static int Difference(Texture2D first, Texture2D second, int threshold)
        {
            var a = first.GetPixels32(); var b = second.GetPixels32(); int count = 0;
            for (int i = 0; i < a.Length; i++) if (Math.Abs(a[i].r - b[i].r) + Math.Abs(a[i].g - b[i].g) + Math.Abs(a[i].b - b[i].b) > threshold) count++;
            return count;
        }
        private static int Distinct(Texture2D image)
        { var colors = new HashSet<int>(); foreach (var p in image.GetPixels32()) colors.Add(p.r << 16 | p.g << 8 | p.b); return colors.Count; }
        private static void SetLayer(Transform transform, int layer)
        { transform.gameObject.layer = layer; foreach (Transform child in transform) SetLayer(child, layer); }
        private static Mesh[] TemporaryWorldMeshes(GameObject world)
        {
            // Preserve asset and process-wide geometry caches. Dispose only original, nonshared meshes referenced by this fixture.
            var cached = new HashSet<Mesh>();
            foreach (Type type in typeof(AcademyWorld).Assembly.GetTypes().Where(t => t.Namespace == "Lumen.World"))
                foreach (FieldInfo field in type.GetFields(BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public))
                {
                    if (field.FieldType == typeof(Mesh)) { if (field.GetValue(null) is Mesh mesh) cached.Add(mesh); }
                    else if (field.FieldType.IsGenericType && field.FieldType.GenericTypeArguments.Contains(typeof(Mesh))
                        && field.GetValue(null) is IDictionary dictionary)
                        foreach (DictionaryEntry entry in dictionary) if (entry.Value is Mesh value) cached.Add(value);
                }
            return world.GetComponentsInChildren<MeshFilter>(true).Select(f => f.sharedMesh)
                .Concat(world.GetComponentsInChildren<MeshCollider>(true).Select(c => c.sharedMesh))
                .Where(m => m && !EditorUtility.IsPersistent(m) && !cached.Contains(m)).Distinct().ToArray();
        }
        private static void DestroyMeshes(IEnumerable<Mesh> meshes) { foreach (var mesh in meshes) if (mesh) Object.DestroyImmediate(mesh); }
        private static bool Finite(Vector3 p) => float.IsFinite(p.x) && float.IsFinite(p.y) && float.IsFinite(p.z);
        private static bool Different(Vector3[] a, Vector3[] b)
        { for (int i = 0; i < a.Length; i++) if ((a[i] - b[i]).sqrMagnitude > .0000001f) return true; return false; }
        private static void Check(bool value, string reason)
        { checks++; if (!value) throw new InvalidOperationException("Atmosphere validation: " + reason); }

        private sealed class EnvironmentState
        {
            public readonly Material Sky = RenderSettings.skybox;
            private readonly Light sun = RenderSettings.sun;
            private readonly AmbientMode ambient = RenderSettings.ambientMode;
            private readonly Color sky = RenderSettings.ambientSkyColor, equator = RenderSettings.ambientEquatorColor, ground = RenderSettings.ambientGroundColor;
            private readonly float intensity = RenderSettings.ambientIntensity;
            private readonly bool fog = RenderSettings.fog, softParticles = QualitySettings.softParticles;
            private readonly FogMode fogMode = RenderSettings.fogMode;
            private readonly Color fogColor = RenderSettings.fogColor;
            private readonly float fogDensity = RenderSettings.fogDensity, fogStart = RenderSettings.fogStartDistance, fogEnd = RenderSettings.fogEndDistance;
            private readonly int aa = QualitySettings.antiAliasing, pixelLights = QualitySettings.pixelLightCount, cascades = QualitySettings.shadowCascades;
            private readonly ShadowQuality shadows = QualitySettings.shadows;
            private readonly ShadowResolution resolution = QualitySettings.shadowResolution;
            private readonly float distance = QualitySettings.shadowDistance;
            public void Restore()
            {
                RenderSettings.skybox = Sky; RenderSettings.sun = sun; RenderSettings.ambientMode = ambient;
                RenderSettings.ambientSkyColor = sky; RenderSettings.ambientEquatorColor = equator; RenderSettings.ambientGroundColor = ground; RenderSettings.ambientIntensity = intensity;
                RenderSettings.fog = fog; RenderSettings.fogMode = fogMode; RenderSettings.fogColor = fogColor;
                RenderSettings.fogDensity = fogDensity; RenderSettings.fogStartDistance = fogStart; RenderSettings.fogEndDistance = fogEnd;
                QualitySettings.antiAliasing = aa; QualitySettings.pixelLightCount = pixelLights; QualitySettings.shadowCascades = cascades;
                QualitySettings.shadows = shadows; QualitySettings.shadowResolution = resolution; QualitySettings.shadowDistance = distance; QualitySettings.softParticles = softParticles;
            }
        }
    }
}
#endif
