#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using Lumen.World;
using UnityEditor;
using UnityEngine;

namespace Lumen.Editor
{
    /// <summary>Checks fixed-topology navigation across real bridge/portal coordinates. This is not obstacle pathfinding.</summary>
    public static class NavigationValidation
    {
        private static int checks;
        [MenuItem("Numerion/Validate Waypoint Guidance")]
        public static void Run()
        {
            WorldLayout world = null;
            try { world = AcademyWorld.Build(true); Validate(world); }
            finally { if (world?.Root) UnityEngine.Object.DestroyImmediate(world.Root); }
        }

        public static void Validate(WorldLayout world)
        {
            if (world == null || !world.Root) throw new ArgumentNullException(nameof(world));
            checks = 0;
            Require(world.Root.GetComponentsInChildren<Renderer>(true).Length == 0, "Guidance geometry must not create scenery renderers.");
            for (int x = -88; x <= 88; x += 11)
                for (int z = -88; z <= 88; z += 11)
                {
                    Vector3 result = AcademyNavigation.ClampToFloor(new Vector3(x, 0, z));
                    Require(AcademyNavigation.OnFloor(result), "A map click must not select the empty sky.");
                    Require(result.y == 0 && float.IsFinite(result.x) && float.IsFinite(result.z), "A map waypoint must be finite and flat.");
                }
            Vector3 centralWaypoint = AcademyNavigation.ClampToFloor(Vector3.zero);
            Require(AcademyNavigation.ClampToFloor(new Vector3(float.NaN, 0, 0)) == centralWaypoint, "Invalid map coordinates must fall back to the commons.");
            Require(AcademyNavigation.ClampToFloor(new Vector3(0, 0, float.PositiveInfinity)) == centralWaypoint, "Infinite map coordinates must fall back to the commons.");
            for (int i = 0; i < 3; i++)
                foreach (bool returning in new[] {false, true})
                {
                    string id = (returning ? "expedition-return-" : "expedition-portal-") + i;
                    var station = world.Stations.Find(s => s && s.Id == id);
                    Require(station != null, "Actual expedition portal missing: " + id);
                    Require(AcademyNavigation.Distance(AcademyNavigation.PortalPosition(world, i, returning), station.transform.position) < .0001f,
                        "Guidance must point to the real interactive portal.");
                    Require(AcademyNavigation.Distance(AcademyNavigation.PortalPosition(null, i, returning), station.transform.position) < .0001f,
                        "Fallback topology must match the real portal coordinates.");
                }
            for (int source = 0; source < 10; source++)
                for (int target = 0; target < 10; target++)
                    for (int side = 0; side < 4; side++)
                    {
                        Vector3 start = RegionCenter(source) + Quaternion.Euler(0, side * 90 + 23, 0) * Vector3.forward * (source >= 7 ? 5 : 10);
                        Vector3 goal = RegionCenter(target) + new Vector3(2, 0, -2);
                        Simulate(world, start, goal);
                    }
            for (int i = 0; i < 6; i++)
            {
                Vector3 bridgeGoal = Vector3.Lerp(AcademyNavigation.InnerLanding(i), AcademyNavigation.OuterLanding(i), .5f);
                Simulate(world, world.SpawnPosition, bridgeGoal);
                Simulate(world, AcademyWorld.SectionPositions[i] + new Vector3(7, 0, 4), bridgeGoal);
            }
            ValidateFountainBypass(world);
            Debug.Log("NUMERION_NAVIGATION_PASSED: " + checks + " checks; real portal coordinates, reachable map clicks, ten-island routes and a swept capsule check around the fountain.");
        }

        private static void ValidateFountainBypass(WorldLayout world)
        {
            Vector3 north = world.SpawnPosition;
            north.y = 0;
            Vector3 south = AcademyNavigation.InnerLanding(3);
            Physics.SyncTransforms();
            var basin = world.Root.transform.Find("Fountain basin").GetComponent<MeshCollider>();
            var medallion = world.Root.transform.Find("Compass medallion").GetComponent<MeshCollider>();
            var plaza = world.Root.transform.Find("Central plaza");
            Require(AcademyNavigation.Distance(basin.bounds.center, plaza.position) < .001f &&
                    AcademyNavigation.Distance(basin.bounds.center, medallion.bounds.center) < .001f &&
                    Mathf.Abs(basin.bounds.min.y - medallion.bounds.max.y) < .001f,
                "The fountain must sit exactly on the compass at the centre of the six causeways.");
            float rim = basin.bounds.extents.x;
            foreach (Vector3 direction in AcademyWorld.SectionPositions)
            {
                Vector3 waypoint = AcademyNavigation.ClampToFloor(direction.normalized);
                Require(Vector3.Dot(waypoint, direction.normalized) > rim + .3f &&
                        !Physics.CheckCapsule(waypoint + Vector3.up * .55f, waypoint + Vector3.up * 1.5f, .3f, ~0, QueryTriggerInteraction.Ignore),
                    "A map click on the bowl must select a free viewing spot on the same side.");
            }
            Require(PlazaObstruction(north, south, out var hit) && hit.collider.name == "Fountain basin",
                "The direct southern route must reproduce the real fountain obstruction.");

            var legs = new List<AcademyMapRoute.Leg>();
            var crossings = new List<(Vector3, Vector3)> { (north, south), (south, north) };
            foreach (Vector3 gate in AcademyWorld.SectionPositions)
                crossings.Add((gate.normalized * 5, -gate.normalized * 5));
            foreach (var (start, goal) in crossings)
            {
                Require(AcademyNavigation.Next(world, start, goal).Caption == "Obíď fontánu", "The live arrow should offer the fountain bypass.");
                Require(AcademyMapRoute.Build(world, start, goal, legs) && legs.Count >= 2, "The map should draw the same bypass.");
                foreach (var leg in legs)
                {
                    Require(!leg.Portal, "A fountain bypass should only contain walking legs.");
                    Require(!PlazaObstruction(leg.From, leg.To, out hit),
                        "The plotted bypass intersects an obstacle: " + (hit.collider ? hit.collider.name : "unknown"));
                }
            }
        }

        private static bool PlazaObstruction(Vector3 from, Vector3 to, out RaycastHit hit)
        {
            Vector3 movement = to - from;
            return Physics.CapsuleCast(from + Vector3.up * .55f, from + Vector3.up * 1.5f, .3f,
                movement.normalized, out hit, movement.magnitude, ~0, QueryTriggerInteraction.Ignore);
        }

        private static Vector3 RegionCenter(int area) => area == 0 ? Vector3.zero
            : area <= 6 ? AcademyWorld.SectionPositions[area - 1] : AcademyWorld.ExpeditionCenters[area - 7];

        private static void Simulate(WorldLayout world, Vector3 player, Vector3 goal)
        {
            for (int tick = 0; tick < 300; tick++)
            {
                if (AcademyNavigation.Distance(player, goal) < 1.8f) { Require(true, "Arrived"); return; }
                var step = AcademyNavigation.Next(world, player, goal);
                Require(AcademyNavigation.OnFloor(step.Position), "A next-leg marker must be on a real island or bridge footprint.");
                if (step.Portal && AcademyNavigation.Distance(player, step.Position) <= 1.5f)
                {
                    int from = AcademyNavigation.Area(player), to = AcademyNavigation.Area(goal);
                    player = from >= 7 && from <= 9 ? AcademyWorld.ExpeditionAnchors[3] : AcademyWorld.ExpeditionAnchors[to - 7];
                    continue;
                }
                Vector3 next = Vector3.MoveTowards(player, step.Position, 1.2f);
                for (int sample = 0; sample <= 4; sample++)
                    Require(AcademyNavigation.OnFloor(Vector3.Lerp(player, next, sample * .25f)), "Guidance leg would cross empty sky.");
                Require(AcademyNavigation.Distance(next, player) > .001f, "A bridge gate must not trap the player in a zero-length leg.");
                player = next;
            }
            Require(false, "Fixed topology guidance did not reach its target within bounded simulated steps.");
        }

        private static void Require(bool condition, string message)
        { checks++; if (!condition) throw new InvalidOperationException("Numerion navigation validation: " + message); }
    }
}
#endif
