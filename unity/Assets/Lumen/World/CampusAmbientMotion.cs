using System.Collections.Generic;
using UnityEngine;

namespace Lumen.World
{
    /// <summary>Bounded, allocation-free ambient animation. Time only advances while motion is enabled.</summary>
    public sealed class CampusAmbientMotion : MonoBehaviour
    {
        private struct WindPiece { public Transform Target; public Quaternion Rest; public float Phase, Sway; }
        private struct Ripple { public Transform Target; public Vector3 Rest; public float Phase; }
        private sealed class Cloth { public Mesh Mesh; public Transform Target; public Vector3[] Rest, Live; public float Phase; }
        private readonly List<WindPiece> wind = new List<WindPiece>(64);
        private readonly List<Ripple> ripples = new List<Ripple>(3);
        private readonly List<Cloth> cloths = new List<Cloth>(20);
        private readonly List<Mesh> ownedMeshes = new List<Mesh>(64);
        private Mesh water;
        private Transform waterTransform;
        private Vector3[] waterRest, waterLive, waterNormals;
        private Camera view;
        private float phase, nextCameraSearch, nextMeshFrame;
        public int MovingCount => wind.Count + cloths.Count + ripples.Count + (water ? 1 : 0);
        public float Phase => phase;
        public int OwnedMeshCount => ownedMeshes.Count;
        public void OwnMesh(Mesh mesh) { if (mesh && !ownedMeshes.Contains(mesh)) ownedMeshes.Add(mesh); }
        public void AddWind(Transform item, float seed, float sway)
        {
            if (!item || MovingCount >= LivingCampusArt.MaximumMovingPieces) return;
            wind.Add(new WindPiece { Target = item, Rest = item.localRotation, Phase = seed, Sway = sway });
        }
        public void AddRipple(Transform item, float seed)
        { if (item) ripples.Add(new Ripple { Target = item, Rest = item.localScale, Phase = seed }); }
        public void AddCloth(MeshFilter filter, float seed)
        {
            if (!filter || !filter.sharedMesh || MovingCount >= LivingCampusArt.MaximumMovingPieces) return;
            Mesh mesh = Instantiate(filter.sharedMesh); mesh.name = "Numerion / individual wind pennant";
            mesh.MarkDynamic(); filter.sharedMesh = mesh; OwnMesh(mesh);
            var rest = mesh.vertices;
            cloths.Add(new Cloth { Mesh = mesh, Target = filter.transform, Rest = rest, Live = (Vector3[])rest.Clone(), Phase = seed });
            Bounds bounds = mesh.bounds; bounds.Expand(new Vector3(0, 0, 2)); mesh.bounds = bounds;
        }
        public void SetWater(Mesh mesh, Transform item)
        {
            water = mesh; waterTransform = item;
            if (!mesh) return;
            mesh.MarkDynamic(); waterRest = mesh.vertices; waterLive = (Vector3[])waterRest.Clone(); waterNormals = new Vector3[waterRest.Length];
            Bounds bounds = mesh.bounds; bounds.Expand(new Vector3(0, .1f, 0)); mesh.bounds = bounds;
        }
        private void Update()
        {
            if (WorldAnimation.Frozen) return;
            if (!view && Time.unscaledTime >= nextCameraSearch) { view = Camera.main; nextCameraSearch = Time.unscaledTime + 1; }
            Advance(Time.deltaTime, view ? view.transform.position : (Vector3?)null);
        }
        /// <summary>Explicit clock also lets headless checks exercise exactly the production motion.</summary>
        public void Advance(float deltaTime, Vector3? cameraPosition = null)
        {
            if (WorldAnimation.Frozen || !float.IsFinite(deltaTime) || deltaTime <= 0) return;
            phase += Mathf.Min(deltaTime, .05f);
            for (int i = 0; i < wind.Count; i++)
            {
                WindPiece e = wind[i]; if (!Near(e.Target, cameraPosition, 70)) continue;
                e.Target.localRotation = e.Rest * Quaternion.Euler(Mathf.Sin(phase * .83f + e.Phase) * e.Sway * .45f,
                    Mathf.Sin(phase * .42f + e.Phase) * e.Sway * .3f, Mathf.Sin(phase * .68f + e.Phase) * e.Sway);
            }
            for (int i = 0; i < ripples.Count; i++)
            {
                Ripple e = ripples[i]; if (!Near(e.Target, cameraPosition, 38)) continue;
                float s = 1 + Mathf.Sin(phase * .52f + e.Phase) * .035f;
                e.Target.localScale = new Vector3(e.Rest.x * s, e.Rest.y, e.Rest.z * s);
            }
            // Mesh waves need only 20 Hz, while all transform movement remains frame-rate independent.
            if (phase < nextMeshFrame) return;
            nextMeshFrame = phase + .05f;
            for (int c = 0; c < cloths.Count; c++)
            {
                Cloth cloth = cloths[c]; if (!cloth.Mesh || !Near(cloth.Target, cameraPosition, 55)) continue;
                for (int v = 0; v < cloth.Live.Length; v++)
                {
                    Vector3 p = cloth.Rest[v];
                    p.z += Mathf.Sin(phase * 1.8f + p.x * 6.2f + cloth.Phase) * Mathf.Clamp01(p.x + .5f) * .85f;
                    cloth.Live[v] = p;
                }
                cloth.Mesh.vertices = cloth.Live;
                // Tiny double-sided cloth keeps its authored faceted normals; no per-frame normal array allocations.
            }
            if (!water || !Near(waterTransform, cameraPosition, 38)) return;
            for (int i = 0; i < waterLive.Length; i++)
            {
                Vector3 p = waterRest[i];
                float r = Mathf.Sqrt(p.x * p.x + (p.z + 3.5f) * (p.z + 3.5f));
                float a = r * 10 - phase * 1.7f;
                p.y += Mathf.Sin(a) * .008f + Mathf.Sin(p.x * 7 + p.z * 4 + phase * .9f) * .003f;
                waterLive[i] = p;
                Vector3 radial = new Vector3(p.x, 0, p.z + 3.5f).normalized;
                waterNormals[i] = (Vector3.up - radial * (Mathf.Cos(a) * .08f)).normalized;
            }
            water.vertices = waterLive; water.normals = waterNormals;
        }
        private static bool Near(Transform item, Vector3? cameraPosition, float radius)
        { return item && (!cameraPosition.HasValue || (item.position - cameraPosition.Value).sqrMagnitude < radius * radius); }
        private void OnDestroy()
        {
            foreach (Mesh mesh in ownedMeshes)
                if (mesh) { if (Application.isPlaying) Destroy(mesh); else DestroyImmediate(mesh); }
            ownedMeshes.Clear();
        }
    }
}
