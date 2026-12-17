#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using Lumen.Networking;
using Lumen.World;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Lumen.Editor
{
    /// <summary>Checks the occupied space in the rendered campus, including art with no gameplay collider.</summary>
    public static class LobbyLaneValidation
    {
        private readonly struct Lane
        {
            public readonly string Name;
            public readonly Vector3 Center, HalfSize;
            public readonly Quaternion Rotation;
            public readonly Bounds Bounds;

            public Lane(string name, Vector3 a, Vector3 b, float halfWidth)
            {
                Name = name;
                float bottom = ExplorerPhysics.StepOffset + .05f;
                Center = (a + b) * .5f + Vector3.up * ((bottom + ExplorerPhysics.Height) * .5f);
                HalfSize = new Vector3(halfWidth, (ExplorerPhysics.Height - bottom) * .5f, Vector3.Distance(a, b) * .5f);
                Rotation = Quaternion.LookRotation(b - a);
                Vector3 offset = Rotation * Vector3.right * halfWidth;
                var bounds = new Bounds(a + offset + Vector3.up * bottom, Vector3.zero);
                foreach (Vector3 point in new[] {a + offset, a - offset, b + offset, b - offset})
                {
                    bounds.Encapsulate(point + Vector3.up * bottom);
                    bounds.Encapsulate(point + Vector3.up * ExplorerPhysics.Height);
                }
                Bounds = bounds;
            }

            public bool Intersects(Bounds other)
            {
                if (!Bounds.Intersects(other)) return false;
                Vector3 delta = other.center - Center;
                bool Separated(Vector3 axis, float extent) =>
                    Mathf.Abs(Vector3.Dot(delta, axis)) > extent +
                    Mathf.Abs(axis.x) * other.extents.x + Mathf.Abs(axis.z) * other.extents.z;
                return !Separated(Rotation * Vector3.right, HalfSize.x) &&
                       !Separated(Rotation * Vector3.forward, HalfSize.z);
            }
        }

        public static void Run()
        {
            var world = AcademyWorld.Build(false);
            try
            {
                var lanes = new List<Lane>();
                for (int i = 0; i < AcademyWorld.SectionPositions.Length; i++)
                {
                    Vector3 island = AcademyWorld.SectionPositions[i];
                    AcademyMapGeometry.BridgeEndpoints(island, out Vector3 start, out Vector3 end);
                    lanes.Add(new Lane(AcademyWorld.SchoolSubjectSlugs[i], start.normalized * 11.05f, end, 1.45f));
                }
                for (int r = 0; r < CampusPlacementPlan.CommonsRoutes.Length; r++)
                {
                    var route = CampusPlacementPlan.CommonsRoutes[r];
                    for (int i = 1; i < route.Length; i++)
                        lanes.Add(new Lane($"Service {r}, segment {i}", route[i - 1], route[i], ExplorerPhysics.Radius));
                }
                var obstructions = CheckRenderedLanes(world.Root.transform, lanes);
                ValidateMarket(world);
                if (obstructions.Count > 0)
                    throw new InvalidOperationException("Lobby circulation:\n" + string.Join("\n", obstructions));
                Debug.Log($"NUMERION_LOBBY_LANES_PASSED: {lanes.Count} segments across six rendered two-way roads and {CampusPlacementPlan.CommonsRoutes.Length} service approaches.");
            }
            finally { Object.DestroyImmediate(world.Root); Physics.SyncTransforms(); }
        }

        private static SortedSet<string> CheckRenderedLanes(Transform root, List<Lane> lanes)
        {
            // OverlapBox against the real triangles distinguishes a shop counter from an open arch,
            // even when their overall renderer bounds are identical. Proxies only live in this editor fixture.
            var proxies = new Dictionary<Collider, MeshRenderer>();
            var issues = new SortedSet<string>(StringComparer.Ordinal);
            try
            {
                foreach (var renderer in root.GetComponentsInChildren<MeshRenderer>())
                {
                    if (!renderer.enabled || !lanes.Any(lane => lane.Intersects(renderer.bounds))) continue;
                    // Walking actors, their pets and drifting particles are not permanent architecture.
                    if (renderer.GetComponentInParent<AvatarVisual>() || renderer.GetComponentInParent<ResidentCompanion>() ||
                        renderer.GetComponentInParent<CampusAtmosphere>()) continue;
                    if (renderer.GetComponentInParent<CampusWildlife>() && renderer.name == "Meadow butterflies") continue;
                    if (!renderer.TryGetComponent<MeshFilter>(out var filter) || !filter.sharedMesh) continue;
                    var obj = new GameObject("Lane validation geometry");
                    obj.layer = 2; // Ignore Raycast, queried explicitly below.
                    obj.transform.SetParent(filter.transform, false);
                    var proxy = obj.AddComponent<MeshCollider>();
                    proxies.Add(proxy, renderer);
                    proxy.sharedMesh = filter.sharedMesh;
                }
                Physics.SyncTransforms();
                foreach (var lane in lanes)
                {
                    foreach (var hit in Physics.OverlapBox(lane.Center, lane.HalfSize, lane.Rotation, ~0, QueryTriggerInteraction.Ignore))
                    {
                        bool visual = proxies.TryGetValue(hit, out var owner);
                        if (visual && !lane.Intersects(owner.bounds)) continue;
                        Transform transform = visual ? owner.transform : hit.transform;
                        if (!transform.IsChildOf(root)) continue;
                        issues.Add(lane.Name + " / " + (visual ? "mesh " : "collider ") +
                            transform.parent.name + "/" + transform.name + " across " + ContactPoint(lane, hit).ToString("F1"));
                    }
                }
            }
            finally { foreach (var proxy in proxies.Keys) Object.DestroyImmediate(proxy.gameObject); }
            return issues;
        }

        private static Vector3 ContactPoint(Lane lane, Collider obstacle)
        {
            const float spacing = .32f;
            int parts = Mathf.Max(1, Mathf.CeilToInt(2 * lane.HalfSize.z / spacing));
            Vector3 half = lane.HalfSize;
            half.z /= parts;
            for (int i = 0; i < parts; i++)
            {
                var point = lane.Center + lane.Rotation * Vector3.forward * ((2 * i + 1) * half.z - lane.HalfSize.z);
                if (Physics.OverlapBox(point, half, lane.Rotation, ~0, QueryTriggerInteraction.Ignore).Contains(obstacle)) return point;
            }
            return lane.Center;
        }

        internal static void ValidateMarket(WorldLayout world)
        {
            var issues = new List<string>();
            var market = world.Stations.Single(s => s.Id == AcademyWorld.EmoteShopStationId);
            var fitting = world.Stations.Single(s => s.Id == "style-studio");
            if (market.Mode != "emote-shop" || fitting.Mode != "customize" || !fitting.transform.IsChildOf(market.transform.parent))
                issues.Add("The wardrobe and merchant do not share the market frontage.");
            var places = AcademyMapPlaces.ForCategory(world, 2);
            foreach (var station in new[] {market, fitting})
            {
                Vector3 counter = station.transform.position;
                var pin = places.Single(place => place.Id == station.Id);
                if (Vector3.Distance(pin.Position, counter) > .05f ||
                    !CampusPlacementPlan.CommonsRoutes.Any(route => Vector3.Distance(route[route.Length - 1], counter) < .12f))
                    issues.Add(station.Id + " map pin or walking route misses its entrance.");
                if (new Vector2(counter.x, counter.z).magnitude < 13)
                    issues.Add(station.Id + " opens onto the central square instead of the market.");
                Vector3 customer = counter + station.transform.forward * 1.65f;
                if (world.NearestStation(customer) != station || world.NearestStation(counter) != station)
                    issues.Add(station.Id + " does not own its customer approach.");
            }
            if (issues.Count > 0)
                throw new InvalidOperationException("Market frontage: " + string.Join(" ", issues));
        }
    }
}
#endif
