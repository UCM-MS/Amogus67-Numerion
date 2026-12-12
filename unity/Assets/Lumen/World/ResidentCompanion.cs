using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Lumen.World
{
    /// <summary>Local campus life with the same species rigs and terrain probes as player companions.</summary>
    public sealed class ResidentCompanion : MonoBehaviour
    {
        private static Mesh sphere, capsule;
        private Transform pet;
        private CompanionLife life;
        private CompanionModelMotion motion;
        private Camera view;
        private float radius, nextCameraLookup;

        internal const int CampusGear = 1;

        internal static int StyleFor(string npcId) => npcId switch
        {
            "npc-mira" => 1,
            "npc-tobi" => 2,
            "npc-ema" => 5,
            "npc-nela" => 4,
            "npc-klara" => 3,
            "npc-viktor" => 7,
            "npc-lina" => 10,
            "npc-adam" => 8,
            "npc-sara" => 6,
            "npc-zora" => 9,
            "npc-daniel" => 2,
            "npc-iva" => 4,
            _ => 0
        };

        public void Initialize(NpcMentorMotion mentor, int visualStyle = 0)
        {
            if (pet || !mentor) return;
            int style = visualStyle > 0 ? visualStyle : StyleFor(mentor.NpcId);
            if (style == 0) return;

            radius = Application.isMobilePlatform || Application.platform == RuntimePlatform.WebGLPlayer ? 23 : 33;
            var appearance = mentor.GetComponent<AvatarVisual>()?.Appearance;
            int color = LumenMaterials.Wrap(appearance?.ColorIndex ?? 0, LumenMaterials.OutfitColors.Length);
            pet = CompanionModels.Build(transform, style, LumenMaterials.OutfitColors[color], CampusGear);
            motion = pet.GetComponent<CompanionModelMotion>();
            life = pet.gameObject.AddComponent<CompanionLife>();
            pet.gameObject.SetActive(false);

            // Keep the full silhouette, expressions and gait on all platforms. Simplify repeated
            // primitive meshes and omit their shadow passes because several pets can share a view.
            foreach (var filter in pet.GetComponentsInChildren<MeshFilter>(true))
            {
                if (filter.sharedMesh.name == "Sphere")
                {
                    if (!sphere) sphere = RoundedMesh(false);
                    filter.sharedMesh = sphere;
                }
                else if (filter.sharedMesh.name == "Capsule")
                {
                    if (!capsule) capsule = RoundedMesh(true);
                    filter.sharedMesh = capsule;
                }
                filter.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            }
        }

        private void Update()
        {
            if (!view && Time.unscaledTime >= nextCameraLookup)
            {
                view = Camera.main;
                nextCameraLookup = Time.unscaledTime + 1;
            }
            if (view) UpdateVisibility(view.transform.position);
        }

        public void UpdateVisibility(Vector3 observerPosition)
        {
            if (!pet) return;
            bool visible = pet.gameObject.activeSelf;
            float threshold = visible ? radius + 4 : radius;
            bool nearby = (transform.position - observerPosition).sqrMagnitude <= threshold * threshold;
            if (visible == nearby) return;
            pet.gameObject.SetActive(nearby);
            if (nearby)
            {
                motion.ResetPose();
                life.Initialize(transform, motion, resident: true);
            }
        }

        private static Mesh RoundedMesh(bool elongated)
        {
            const int sides = 10;
            float[] heights = elongated
                ? new[] { 1f, .933013f, .75f, .5f, -.5f, -.75f, -.933013f, -1f }
                : new[] { .5f, .433013f, .25f, 0, -.25f, -.433013f, -.5f };
            var vertices = new Vector3[sides * heights.Length];
            var normals = new Vector3[vertices.Length];
            var indices = new List<int>((heights.Length - 2) * sides * 6);
            for (int ring = 0; ring < heights.Length; ring++)
            {
                float height = heights[ring];
                float normalY = elongated ? height - Mathf.Sign(height) * .5f : height;
                float width = Mathf.Sqrt(Mathf.Max(0, .25f - normalY * normalY));
                for (int side = 0; side < sides; side++)
                {
                    float angle = side * Mathf.PI * 2 / sides;
                    int index = ring * sides + side;
                    float x = Mathf.Cos(angle) * width, z = Mathf.Sin(angle) * width;
                    vertices[index] = new Vector3(x, height, z);
                    normals[index] = new Vector3(x, normalY, z).normalized;
                    if (ring == heights.Length - 1) continue;
                    int next = ring * sides + (side + 1) % sides;
                    if (ring > 0) { indices.Add(index); indices.Add(next); indices.Add(index + sides); }
                    if (ring < heights.Length - 2) { indices.Add(next); indices.Add(next + sides); indices.Add(index + sides); }
                }
            }
            var mesh = new Mesh { name = elongated ? "Resident companion capsule" : "Resident companion sphere" };
            mesh.vertices = vertices;
            mesh.normals = normals;
            mesh.SetTriangles(indices, 0);
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
