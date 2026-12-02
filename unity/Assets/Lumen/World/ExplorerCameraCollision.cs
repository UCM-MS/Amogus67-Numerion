using UnityEngine;

namespace Lumen.World
{
    /// <summary>
    /// Reusable camera sweep workspace. Inward obstruction correction is immediate; only clear
    /// outward movement is smoothed. A final sweep also protects the interpolated corner path.
    /// </summary>
    public sealed class ExplorerCameraCollision
    {
        public const float Radius = .2f;
        public const float Clearance = .03f;
        public const float MinimumDistance = .025f;
        private readonly RaycastHit[] hits = new RaycastHit[32], crowdedHits = new RaycastHit[256];
        private readonly Collider[] overlaps = new Collider[32], crowdedOverlaps = new Collider[256];
        public bool LastQuerySaturated { get; private set; }

        public Vector3 Resolve(Vector3 pivot, Vector3 requestedOffset, Vector3 current, Transform owner, float deltaTime)
        {
            LastQuerySaturated = false;
            if (!Finite(pivot)) return Finite(current) ? current : Vector3.zero;
            if (!Finite(requestedOffset) || !float.IsFinite(requestedOffset.sqrMagnitude) || requestedOffset.sqrMagnitude < .000001f) return pivot;
            if (!Finite(current) || !float.IsFinite((current - pivot).sqrMagnitude)) current = pivot;
            float requested = requestedOffset.magnitude;
            Vector3 direction = requestedOffset / requested;
            if (InitialOverlap(pivot, owner)) return pivot + direction * Mathf.Min(MinimumDistance, requested);
            float allowed = ClearDistance(pivot, direction, requested, owner);
            Vector3 desired = pivot + direction * allowed;
            float blend = float.IsFinite(deltaTime) ? 1 - Mathf.Exp(-Mathf.Clamp(deltaTime, 0, 1) * 12) : 0;
            bool blocked = allowed < requested - .001f;
            Vector3 candidate = blocked && (current - pivot).sqrMagnitude > allowed * allowed
                ? desired : Vector3.Lerp(current, desired, blend);
            Vector3 offset = candidate - pivot;
            float distance = offset.magnitude;
            if (!Finite(candidate) || !float.IsFinite(distance) || distance < .0001f) return pivot;
            // Reuse the first sweep when the interpolation stays on that same, already clear ray.
            if (distance <= allowed + .000001f && Vector3.Dot(offset, direction) >= 0
                && Vector3.Cross(offset / distance, direction).sqrMagnitude < .0000000001f)
                return candidate;
            // Rotating around a corner can cross a wall even when the desired endpoint is clear.
            return pivot + offset / distance * ClearDistance(pivot, offset / distance, distance, owner);
        }

        private float ClearDistance(Vector3 pivot, Vector3 direction, float requested, Transform owner)
        {
            int count = Physics.SphereCastNonAlloc(pivot, Radius, direction, hits, requested, ~0, QueryTriggerInteraction.Collide);
            RaycastHit[] results = hits;
            if (count == hits.Length)
            {
                count = Physics.SphereCastNonAlloc(pivot, Radius, direction, crowdedHits, requested, ~0, QueryTriggerInteraction.Collide);
                results = crowdedHits;
            }
            float nearest = requested;
            for (int i = 0; i < count; i++)
                if (Obstacle(results[i].collider, owner))
                    nearest = Mathf.Min(nearest, Mathf.Max(0, results[i].distance - Clearance));
            if (count == crowdedHits.Length)
            {
                LastQuerySaturated = true;
                // NonAlloc's saturated array is an unordered subset. An independent closest-hit
                // query is authoritative if external; when an owner blocks it, fail conservatively.
                if (Physics.SphereCast(pivot, Radius, direction, out RaycastHit closest, requested, ~0, QueryTriggerInteraction.Collide)
                    && Obstacle(closest.collider, owner))
                    nearest = Mathf.Min(nearest, Mathf.Max(0, closest.distance - Clearance));
                else nearest = Mathf.Min(nearest, MinimumDistance);
            }
            return Mathf.Min(nearest, requested);
        }

        private bool InitialOverlap(Vector3 pivot, Transform owner)
        {
            int count = Physics.OverlapSphereNonAlloc(pivot, Radius, overlaps, ~0, QueryTriggerInteraction.Collide);
            Collider[] results = overlaps;
            if (count == overlaps.Length)
            {
                count = Physics.OverlapSphereNonAlloc(pivot, Radius, crowdedOverlaps, ~0, QueryTriggerInteraction.Collide);
                results = crowdedOverlaps;
            }
            for (int i = 0; i < count; i++)
                if (Obstacle(results[i], owner)) return true;
            if (count == crowdedOverlaps.Length) { LastQuerySaturated = true; return true; }
            return false;
        }
        private static bool Owned(Transform candidate, Transform owner) => owner && candidate && candidate.IsChildOf(owner);
        private static bool Obstacle(Collider candidate, Transform owner) => candidate && !Owned(candidate.transform, owner)
            && (!candidate.isTrigger || candidate.GetComponent<ExplorerCameraOccluder>());
        private static bool Finite(Vector3 p) => float.IsFinite(p.x) && float.IsFinite(p.y) && float.IsFinite(p.z);
    }
}
