using UnityEngine;
using UnityEngine.Rendering;

namespace Lumen.World
{
    /// <summary>One reusable focus marker for the actual nearby interaction, with no physics geometry.</summary>
    public sealed class StationFocus : MonoBehaviour
    {
        private Transform ring;
        private InteractiveStation station;
        private float phase;

        public static StationFocus Create()
        {
            var owner = new GameObject("Numerion / interaction focus");
            var focus = owner.AddComponent<StationFocus>();
            var vertices = new Vector3[96]; var indices = new int[288];
            for (int i = 0; i < 48; i++)
            {
                float a = i * Mathf.PI * 2 / 48;
                var direction = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                vertices[i * 2] = direction * .72f; vertices[i * 2 + 1] = direction * .79f;
                int p = i * 2, n = ((i + 1) % 48) * 2, t = i * 6;
                indices[t] = p; indices[t + 1] = n; indices[t + 2] = p + 1;
                indices[t + 3] = n; indices[t + 4] = n + 1; indices[t + 5] = p + 1;
            }
            var mesh = new Mesh { name = "Interaction ring / 96 triangles", vertices = vertices, triangles = indices };
            mesh.RecalculateNormals(); mesh.RecalculateBounds();
            var marker = new GameObject("Focused station footing", typeof(MeshFilter), typeof(MeshRenderer));
            marker.transform.SetParent(owner.transform, false); focus.ring = marker.transform;
            marker.GetComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = marker.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = LumenMaterials.Get("interaction-ochre", new Color(.96f, .72f, .34f), .12f, .45f, .45f);
            renderer.shadowCastingMode = ShadowCastingMode.Off; renderer.receiveShadows = false;
            renderer.rayTracingMode = UnityEngine.Experimental.Rendering.RayTracingMode.Off;
            marker.SetActive(false); return focus;
        }

        public void Present(InteractiveStation target, bool visible, float deltaTime)
        {
            if (!ring) return;
            bool show = target && visible;
            ring.gameObject.SetActive(show);
            if (!show) { station = null; return; }
            if (station != target) { station = target; phase = 0; }
            if (!WorldAnimation.Frozen) phase += Mathf.Clamp(deltaTime, 0, .1f);
            transform.position = target.transform.position + Vector3.up * .17f;
            float scale = WorldAnimation.Frozen ? 1 : 1 + Mathf.Sin(phase * 2.2f) * .025f;
            ring.localScale = Vector3.one * scale;
        }

        private void OnDestroy()
        {
            if (!ring) return;
            var mesh = ring.GetComponent<MeshFilter>().sharedMesh;
            if (mesh) { if (Application.isPlaying) Destroy(mesh); else DestroyImmediate(mesh); }
        }
    }
}
