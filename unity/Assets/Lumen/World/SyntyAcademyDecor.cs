using UnityEngine;

namespace Lumen.World
{
    /// <summary>Optional licensed POLYGON visuals. All gameplay collision stays in AcademyWorld.</summary>
    public static class SyntyAcademyDecor
    {
        public static void Attach(Transform worldRoot, bool headless)
        {
            if (headless || !worldRoot) return;
            var prefab = Resources.Load<GameObject>("Generated/SyntyDecor");
            if (!prefab) return; // The educational game also opens without the separately licensed pack.
            var decor = Object.Instantiate(prefab, worldRoot, false);
            decor.name = "POLYGON / Academy collection";
            // The licensed sampler carried a second, independently scattered set of trees.
            // Retain its exhibit props; the canonical planted trees now provide both art and collision.
            for (int i = decor.transform.childCount - 1; i >= 0; i--)
            {
                var child = decor.transform.GetChild(i).gameObject;
                if (!child.name.StartsWith("SM_Generic_Tree_", System.StringComparison.Ordinal)) continue;
                child.SetActive(false);
                if (Application.isPlaying) Object.Destroy(child); else Object.DestroyImmediate(child);
            }
        }
    }
}
