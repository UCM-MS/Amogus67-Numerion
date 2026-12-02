#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Lumen.Networking;
using Lumen.World;
using UnityEngine;

namespace Lumen.Editor
{
    /// <summary>Walks real controllers through authored service routes and checks full production tree crowns/camera volumes.</summary>
    public static class WorldPlacementValidation
    {
        private static int checks, steps, cameraSteps;

        public static void Run()
        {
            WorldLayout world = null;
            try
            {
                world = AcademyWorld.Build(true);
                Validate(world);
                AcademyRouteValidation.Validate(world);
            }
            finally { if (world?.Root) UnityEngine.Object.DestroyImmediate(world.Root); Physics.SyncTransforms(); }
            MapExperienceValidation.Run();
            MapPlacesUiValidation.Run();
        }

        public static void Validate(WorldLayout world)
        {
            checks = steps = cameraSteps = 0;
            if (world?.Root == null) throw new ArgumentNullException(nameof(world));
            GameObject trees = null, actor = null;
            try
            {
                Require(world.Root.GetComponentsInChildren<Renderer>(true).Length == 0, "Headless campus must stay render-free.");
                trees = ProductionTrees();
                Physics.SyncTransforms();
                var crowns = trees.GetComponentsInChildren<MeshRenderer>().Where(r => r.name == "Faceted canopy" || r.name == "Canopy highlight").ToArray();
                var trunks = world.Root.GetComponentsInChildren<Collider>().Where(c => c.name == "Tree trunk").ToArray();
                Require(trunks.Length == CampusPlacementPlan.Trees.Length && crowns.Length == trunks.Length * 2,
                    "One canonical planted tree and its complete two-part crown are built per plot.");
                var clientTrunks = trees.GetComponentsInChildren<Collider>().Where(c => c.name == "Tree trunk").ToArray();
                for (int i = 0; i < trunks.Length; i++)
                {
                    var matching = clientTrunks.Single(c => Vector3.Distance(c.bounds.center, trunks[i].bounds.center) < .001f);
                    Require(Vector3.Distance(matching.bounds.size, trunks[i].bounds.size) < .001f, "Rendered and headless tree trunks have matching hitboxes.");
                }
                foreach (var crown in crowns)
                {
                    var collider = crown.GetComponent<SphereCollider>();
                    Require(collider && collider.isTrigger && crown.GetComponent<ExplorerCameraOccluder>(),
                        "A rendered crown has a marked camera envelope, not a movement-blocking wall.");
                }
                Require(!world.Root.GetComponentsInChildren<ExplorerCameraOccluder>().Any(), "Headless trees do not allocate visual camera envelopes.");
                Require(world.Root.GetComponentsInChildren<Collider>().Count(c => c.name == "Bench seat") == 14,
                    "Both commons seats and all twelve pavilion seats exist in authoritative physics.");
                Require(world.Root.GetComponentsInChildren<Collider>().Count(c => c.name == "Rest grove seat collision") == 2
                    && world.Root.GetComponentsInChildren<Collider>().Count(c => c.name == "Arena training bench collision") == 2,
                    "Existing grove/arena seating has matching collision rather than pass-through art.");

                actor = new GameObject("Placement / actual explorer controller");
                var controller = actor.AddComponent<CharacterController>(); ExplorerPhysics.Configure(controller);
                Physics.SyncTransforms();
                int route = 0;
                foreach (var points in CampusPlacementPlan.CommonsRoutes)
                    Walk(controller, points, crowns, "commons service route " + route, route++ == 0);
                for (int island = 0; island < AcademyWorld.SectionPositions.Length; island++)
                {
                    Vector3 center = AcademyWorld.SectionPositions[island];
                    Vector3 landing = center - center.normalized * 14;
                    foreach (float side in new[] {-1f, 1f})
                    {
                        // Kiosks face north. Southern arrivals walk beside the exhibit, then
                        // between the kiosks; a direct diagonal would deliberately hit a pedestal.
                        var approach = landing.z > center.z
                            ? new[] { landing, center + new Vector3(side * 3.4f, 0, 6.25f) }
                            : new[] { landing, center + new Vector3(side * 3, 0, -7), center + new Vector3(side * 3, 0, 2),
                                center + new Vector3(0, 0, 2), center + new Vector3(0, 0, 6.25f), center + new Vector3(side * 3.4f, 0, 6.25f) };
                        Walk(controller, approach, crowns, "pavilion station approach " + island + "/" + side, false);
                    }
                }
                foreach (var bench in CampusPlacementPlan.CommonsBenches)
                    StandingRoom(bench.Position + Quaternion.Euler(0, bench.Yaw, 0) * Vector3.forward * 1.5f, "commons bench front");
                foreach (Vector3 center in AcademyWorld.SectionPositions)
                    foreach (Vector3 offset in CampusPlacementPlan.SectionBenchOffsets)
                        StandingRoom(center + offset + Vector3.back * 1.5f, "pavilion bench front");
                CheckCrownCamera(controller, crowns);
                Debug.Log("NUMERION_WORLD_PLACEMENT_PASSED: " + checks + " checks; " + steps + " actual CharacterController walking steps across six commons and twelve pavilion approaches, "
                    + cameraSteps + " spawn-to-arena camera steps, complete rendered crown footprints with pet clearance, marked foliage camera collision, fourteen accessible benches and client/headless tree parity. "
                    + CampusPlacementPlan.Trees.Length + " canonical perimeter trees; no station or portal relocation.");
            }
            finally { if (actor) UnityEngine.Object.DestroyImmediate(actor); if (trees) UnityEngine.Object.DestroyImmediate(trees); Physics.SyncTransforms(); }
        }

        private static GameObject ProductionTrees()
        {
            var result = new GameObject("Placement / isolated production planting");
            Type builder = typeof(AcademyWorld).GetNestedType("Builder", BindingFlags.NonPublic);
            var instance = Activator.CreateInstance(builder, new object[] {false});
            builder.GetField("root", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(instance, result.transform);
            var tree = builder.GetMethod("Tree", BindingFlags.Instance | BindingFlags.NonPublic);
            foreach (var plot in CampusPlacementPlan.Trees) tree.Invoke(instance, new object[] {plot.Position, plot.Scale, plot.Style});
            return result;
        }

        private static void Place(CharacterController controller, Vector3 position)
        {
            Require(Physics.Raycast(position + Vector3.up * 2, Vector3.down, out var floor, 4, ~0, QueryTriggerInteraction.Ignore), "A planned route starts on actual ground: " + position);
            controller.enabled = false; controller.transform.position = floor.point + Vector3.up * .08f; controller.enabled = true;
            Physics.SyncTransforms(); controller.Move(Vector3.down * .12f);
        }

        private static void Walk(CharacterController controller, Vector3[] points, MeshRenderer[] crowns, string name, bool cameraProof)
        {
            Place(controller, points[0]);
            var resolver = new ExplorerCameraCollision(); Vector3 offset = Quaternion.Euler(25, 180, 0) * new Vector3(0, 0, -6);
            Vector3 camera = controller.transform.position + Vector3.up * 1.35f + offset;
            for (int leg = 1; leg < points.Length; leg++)
            {
                int budget = Mathf.CeilToInt(FlatDistance(controller.transform.position, points[leg]) / .075f) + 80;
                while (FlatDistance(controller.transform.position, points[leg]) > .12f && budget-- > 0)
                {
                    Vector3 delta = points[leg] - controller.transform.position; delta.y = 0;
                    controller.Move(Vector3.ClampMagnitude(delta, .09f) + Vector3.down * .033f); steps++;
                    Vector3 at = controller.transform.position;
                    Require(at.y > -.25f, "Walking route loses its real floor: " + name);
                    foreach (var crown in crowns)
                    {
                        Bounds footprint = crown.bounds; footprint.Expand(new Vector3(1.4f, 0, 1.4f));
                        Require(at.x < footprint.min.x || at.x > footprint.max.x || at.z < footprint.min.z || at.z > footprint.max.z,
                            "A full crown, including pet-width clearance, occupies a reserved walking approach: " + name);
                    }
                    if (cameraProof)
                    {
                        Vector3 pivot = at + Vector3.up * 1.35f;
                        Vector3 previous = camera; camera = resolver.Resolve(pivot, offset, camera, controller.transform, 1f / 60);
                        Require(Vector3.Distance(pivot, camera) > 5.1f && Vector3.Distance(camera, previous) < .35f,
                            "The normal spawn-to-arena view collapses or pops at a planting/bench obstruction.");
                        cameraSteps++;
                    }
                }
                Require(FlatDistance(controller.transform.position, points[leg]) <= .13f, "A real controller cannot finish " + name + " leg " + leg + ": " + controller.transform.position);
            }
        }

        private static void StandingRoom(Vector3 point, string name)
        {
            Require(Physics.Raycast(point + Vector3.up * 2, Vector3.down, out var floor, 4, ~0, QueryTriggerInteraction.Ignore), name + " has no floor.");
            Vector3 feet = floor.point + Vector3.up * .06f;
            Require(!Physics.CheckCapsule(feet + Vector3.up * .35f, feet + Vector3.up * 1.45f, .29f, ~0, QueryTriggerInteraction.Ignore), name + " is blocked.");
        }

        private static void CheckCrownCamera(CharacterController actor, MeshRenderer[] crowns)
        {
            var crown = crowns[0]; Vector3 center = crown.bounds.center;
            Vector3 pivot = center + Vector3.right * 4.5f, offset = Vector3.left * 9;
            var resolver = new ExplorerCameraCollision();
            Vector3 camera = resolver.Resolve(pivot, offset, pivot + offset, actor.transform, .016f);
            Require(Vector3.Distance(pivot, camera) < 4.5f && Vector3.Distance(pivot, camera) > .1f,
                "Camera orbit must stop at visible foliage without passing through its crown.");
            var overlap = Physics.OverlapSphere(camera, ExplorerCameraCollision.Radius * .9f, ~0, QueryTriggerInteraction.Collide);
            Require(!overlap.Any(c => c.GetComponent<ExplorerCameraOccluder>()), "The corrected camera ends inside a foliage envelope.");
        }

        private static float FlatDistance(Vector3 a, Vector3 b) => new Vector2(a.x - b.x, a.z - b.z).magnitude;
        private static void Require(bool value, string message) { checks++; if (!value) throw new InvalidOperationException("World placement: " + message); }
    }
}
#endif
