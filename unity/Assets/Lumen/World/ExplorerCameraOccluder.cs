using UnityEngine;

namespace Lumen.World
{
    /// <summary>Visual foliage stops the camera, while its trigger remains passable to players and pets.</summary>
    public sealed class ExplorerCameraOccluder : MonoBehaviour
    {
        public static void Attach(GameObject crown)
        {
            var filter = crown.GetComponent<MeshFilter>();
            if (!filter || !filter.sharedMesh) return;
            Bounds bounds = filter.sharedMesh.bounds;
            var volume = crown.AddComponent<SphereCollider>();
            volume.center = bounds.center;
            volume.radius = Mathf.Max(bounds.extents.x, bounds.extents.y, bounds.extents.z);
            volume.isTrigger = true;
            crown.AddComponent<ExplorerCameraOccluder>();
        }
    }
}
