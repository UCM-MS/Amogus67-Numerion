#if UNITY_EDITOR
using System;
using System.Linq;
using Lumen.World;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Lumen.Editor
{
    /// <summary>Validates actual generated campus meshes and production ambient motion, without a GPU claim.</summary>
    public static class WorldLifeValidation
    {
        private static int checks;
        [MenuItem("Numerion/Validate Living Campus")]
        public static void Run()
        {
            checks = 0; GameObject fixture = null; bool frozen = WorldAnimation.Frozen;
            try
            {
                fixture = new GameObject("Living campus validation");
                var cloth = new GameObject("Academy fabric pennant"); cloth.transform.SetParent(fixture.transform, false);
                cloth.transform.localPosition = new Vector3(.55f, 4.1f, 0);
                cloth.transform.localScale = new Vector3(1, 1.8f, .07f);
                var clothDraft = new CampusMeshDraft();
                clothDraft.Quad(new Vector3(-.5f, -.5f, 0), new Vector3(.5f, -.5f, 0), new Vector3(.5f, .5f, 0), new Vector3(-.5f, .5f, 0), true);
                Mesh sourceCloth = clothDraft.ToMesh("validation source cloth");
                cloth.AddComponent<MeshFilter>().sharedMesh = sourceCloth;
                cloth.AddComponent<MeshRenderer>().sharedMaterial = LumenMaterials.Get("campus-validation-cloth", Color.gray);
                var canopy = new GameObject("Faceted canopy"); canopy.transform.SetParent(fixture.transform, false);
                canopy.transform.localPosition = new Vector3(3, 3, 1);
                canopy.AddComponent<MeshFilter>().sharedMesh = sourceCloth;
                canopy.AddComponent<MeshRenderer>().sharedMaterial = LumenMaterials.Get("campus-validation-cloth", Color.gray);
                var motion = LivingCampusArt.Attach(fixture.transform);
                motion.OwnMesh(sourceCloth);
                Transform campus = fixture.GetComponentsInChildren<Transform>(true).Single(t => t.name == LivingCampusArt.RootName);
                Require(campus && campus.GetComponentsInChildren<Collider>(true).Length == 0, "Art must not introduce colliders.");
                Require(campus.GetComponentsInChildren<Light>(true).Length == 0, "Art must not add real-time lights.");
                MeshRenderer[] renderers = campus.GetComponentsInChildren<MeshRenderer>(true);
                Require(renderers.Length <= LivingCampusArt.MaximumNewRenderers, "New renderers exceeded the low-end art budget.");
                Require(renderers.Length >= 35, "Expected island-specific combined botanical and fountain art.");
                Require(motion.MovingCount <= LivingCampusArt.MaximumMovingPieces && motion.MovingCount >= 6, "Moving pieces must stay within the fixed budget.");
                int triangles = 0;
                foreach (var filter in campus.GetComponentsInChildren<MeshFilter>())
                {
                    Mesh mesh = filter.sharedMesh;
                    Require(mesh && mesh.isReadable, "Generated campus mesh must remain inspectable.");
                    var vertices = mesh.vertices; var normals = mesh.normals; var indices = mesh.triangles;
                    Require(vertices.Length == normals.Length && vertices.Length > 0, "Every generated vertex needs a lighting normal.");
                    triangles += indices.Length / 3;
                    for (int i = 0; i < vertices.Length; i++)
                    {
                        Require(Finite(vertices[i]) && Finite(normals[i]), "Generated geometry must be finite.");
                        Require(normals[i].sqrMagnitude > .8f, "Back faces may not cancel the lighting normal.");
                    }
                    for (int i = 0; i < indices.Length; i++) Require(indices[i] >= 0 && indices[i] < vertices.Length, "Triangle index outside mesh.");
                    if (filter.name == "Fountain / moving water surface")
                        for (int i = 0; i < indices.Length; i += 3)
                            Require(Vector3.Cross(vertices[indices[i + 1]] - vertices[indices[i]], vertices[indices[i + 2]] - vertices[indices[i]]).y > 0, "Water must face upward.");
                }
                Require(triangles < 18000, "Combined new geometry exceeded the bounded polygon budget.");
                for (int bed = 0; bed < 6; bed++)
                {
                    Vector3 p = LivingCampusArt.BedCenter(0, bed);
                    Require(new Vector2(p.x, p.z).magnitude < 18, "Commons planting must stay on the island.");
                    foreach (Vector3 gate in AcademyWorld.SectionPositions)
                    {
                        Vector3 direction = gate.normalized;
                        float along = Vector3.Dot(p, direction);
                        float across = (p - direction * along).magnitude;
                        Require(along <= 0 || across > 5, "Border planting may not cover the radial approach lanes.");
                    }
                }
                var waterFilter = campus.GetComponentsInChildren<MeshFilter>(true).Single(t => t.name == "Fountain / moving water surface");
                Vector3[] restWater = waterFilter.sharedMesh.vertices;
                Quaternion restCanopy = canopy.transform.localRotation;
                WorldAnimation.Frozen = false;
                for (int i = 0; i < 80; i++) motion.Advance(.025f);
                Require(Quaternion.Angle(restCanopy, canopy.transform.localRotation) > .05f, "Trees should move in an active ambient frame.");
                Require(Different(restWater, waterFilter.sharedMesh.vertices), "Fountain vertices should produce actual wave motion.");
                Require(cloth.GetComponent<MeshFilter>().sharedMesh != sourceCloth, "Each wind pennant must own its deformable mesh.");
                float before = motion.Phase; Quaternion beforeCanopy = canopy.transform.localRotation;
                Vector3[] beforeWater = waterFilter.sharedMesh.vertices;
                WorldAnimation.Frozen = true; motion.Advance(1);
                Require(before == motion.Phase && Quaternion.Angle(beforeCanopy, canopy.transform.localRotation) == 0, "Reduced-motion and photo mode must stop animation time and transforms.");
                Require(!Different(beforeWater, waterFilter.sharedMesh.vertices), "Frozen fountain waves must not advance.");
                WorldAnimation.Frozen = false;
                motion.Advance(float.NaN); motion.Advance(float.PositiveInfinity); motion.Advance(-1);
                Require(before == motion.Phase, "Invalid elapsed time must not poison ambient animation.");
                motion.Advance(50);
                Require(motion.Phase - before <= .05001f, "A long hitch must not fast-forward the visual simulation.");
                beforeCanopy = canopy.transform.localRotation;
                motion.Advance(.05f, new Vector3(1000, 0, 1000));
                Require(Quaternion.Angle(beforeCanopy, canopy.transform.localRotation) == 0, "Distant ambient objects should skip their update work.");
                Debug.Log("NUMERION_WORLD_LIFE_PASSED: " + checks + " checks; " + renderers.Length + " combined renderers, " + triangles + " triangles, original leaves/flowers/cobbles, upward water, bounded motion/freeze/camera distance; no new collision or realtime light.");
            }
            finally { WorldAnimation.Frozen = frozen; if (fixture) Object.DestroyImmediate(fixture); }
        }
        private static bool Finite(Vector3 value) => float.IsFinite(value.x) && float.IsFinite(value.y) && float.IsFinite(value.z);
        private static bool Different(Vector3[] a, Vector3[] b)
        { for (int i = 0; i < a.Length; i++) if ((a[i] - b[i]).sqrMagnitude > .0000001f) return true; return false; }
        private static void Require(bool value, string message)
        { checks++; if (!value) throw new InvalidOperationException("Living campus validation: " + message); }
    }
}
#endif
