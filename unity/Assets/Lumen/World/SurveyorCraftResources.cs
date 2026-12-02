using System.Collections.Generic;
using UnityEngine;

namespace Lumen.World
{
    /// <summary>Owns only this campus layer's generated buffers and material variants.</summary>
    [ExecuteAlways]
    public sealed class SurveyorCraftResources : MonoBehaviour
    {
        private readonly List<Object> owned = new List<Object>(48);
        public int RefinedSurfaces { get; internal set; }
        public int OwnedCount => owned.Count;
        public void Own(Object resource) { if (resource) owned.Add(resource); }
        private void OnDestroy() => ReleaseOwnedResources();
        /// <summary>Editor previews and runtime islands have the same idempotent ownership boundary.</summary>
        public void ReleaseOwnedResources()
        {
            foreach (var resource in owned) if (resource) { if (Application.isPlaying) Destroy(resource); else DestroyImmediate(resource); }
            owned.Clear();
        }
    }
}
