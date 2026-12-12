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
                CheckLibrary(world);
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

        private static void CheckLibrary(WorldLayout world)
        {
            var station = world.Stations.Single(s => s.Id == "study-library");
            Vector3 approach = station.transform.position + Vector3.forward * 2.25f;
            Require(station.Mode == "study" && world.NearestStation(approach) == station,
                "The real library approach must resolve to the shared study interaction.");
            var mapPlace = AcademyMapPlaces.ForCategory(world, 2).Single(p => p.Id == station.Id);
            Require(mapPlace.Position == station.transform.position, "The library map destination matches its lectern.");
            var fixture = new GameObject("Placement / isolated production library");
            try
            {
                Type builder = typeof(AcademyWorld).GetNestedType("Builder", BindingFlags.NonPublic);
                var instance = Activator.CreateInstance(builder, new object[] {false});
                var fields = BindingFlags.Instance | BindingFlags.NonPublic;
                builder.GetField("root", fields).SetValue(instance, fixture.transform);
                builder.GetMethod("Station", fields).Invoke(instance, new object[] {
                    station.Id, station.Subject, station.Mode, station.Prompt, station.transform.position, Color.white
                });
                var shown = fixture.GetComponentInChildren<InteractiveStation>();
                Require(shown.GetComponentsInChildren<MeshFilter>().Count(mesh => mesh.name == "Library page block") == 2
                    && shown.GetComponentsInChildren<TextMesh>().Any(label => label.text == "KNIŽNICA"),
                    "The production study station contains an open book and a library nameplate.");
                Require(shown.GetComponentsInChildren<MeshRenderer>().Length <= 14 && !shown.GetComponentInChildren<Light>(),
                    "The lectern uses a bounded static mesh budget with no lights.");
                Physics.SyncTransforms();
                var actual = shown.GetComponentsInChildren<BoxCollider>().Single();
                var authoritative = station.GetComponentsInChildren<BoxCollider>().Single();
                Require(actual.bounds == authoritative.bounds && shown.GetComponentsInChildren<Collider>().Length == 1,
                    "The rendered library retains the existing authoritative pedestal as its sole collider.");
                var marker = shown.transform.Find("Interaction marker");
                Require(marker && Physics.Raycast(approach + Vector3.up * 2, Vector3.down, out var floor, 4, ~0, QueryTriggerInteraction.Ignore)
                    && marker.position.y > floor.point.y, "The library ground marker is above the real plaza paving.");
                CheckArrivalGuides(world, fixture.transform, builder, instance, fields);
                CheckMeridianCourt(world, fixture.transform, builder, instance, fields);
                CheckObservatoryPromenade(world, fixture.transform, builder, instance, fields);
                CheckDistrictSilhouettes(fixture.transform, builder, instance, fields);
            }
            finally { UnityEngine.Object.DestroyImmediate(fixture); Physics.SyncTransforms(); }
        }

        private static void CheckMeridianCourt(WorldLayout world, Transform fixture, Type builder, object instance, BindingFlags fields)
        {
            const string courtName = "Commons / Meridian Court";
            Require(!world.Root.transform.Cast<Transform>().Any(child => child.name == courtName),
                "The headless world does not allocate court art.");
            builder.GetMethod("MeridianCourt", fields).Invoke(instance, Array.Empty<object>());
            Transform court = fixture.Cast<Transform>().FirstOrDefault(child => child.name == courtName);
            Require(court && court.childCount == 11 && !court.GetComponentInChildren<Collider>() && !court.GetComponentInChildren<Light>(),
                "Plaza inlays and twelve lanterns share eleven renderers with no new collision or lights.");
            Transform ceramic = court.Find("Jade promenade and compass ceramic");
            Require(ceramic && ceramic.GetComponent<MeshFilter>().sharedMesh.normals.All(normal => normal.y > .98f),
                "The glazed floor rings face up and stay visible from the walking camera.");

            Transform hall = new GameObject("Placement / Observatory facade").transform;
            hall.SetParent(fixture, false);
            builder.GetMethod("MeridianStandards", fields).Invoke(instance, new object[] { hall });
            Require(hall.childCount == 2 && hall.GetComponentsInChildren<MeshRenderer>().Length == 6 &&
                hall.GetComponents<MathExhibitMotion>().Length == 1 && !hall.GetComponentInChildren<Collider>(),
                "Two paired standards share one animation driver and remain outside movement physics.");
            Require(hall.GetChild(0).localPosition.x < -3 && hall.GetChild(1).localPosition.x > 3
                && hall.GetChild(0).localPosition.y > 5 && hall.GetChild(1).localPosition.y > 5,
                "The standards frame the entrance above the walking lane.");
        }

        private static void CheckDistrictSilhouettes(Transform fixture, Type builder, object instance, BindingFlags fields)
        {
            var addRoof = builder.GetMethod("SchoolDistrict", fields);
            var addRelief = builder.GetMethod("SubjectFacadeCrest", fields);
            for (int index = 0; index < AcademyWorld.SectionPositions.Length; index++)
            {
                Transform installment = new GameObject("Placement / district silhouette " + index).transform;
                installment.SetParent(fixture, false);
                addRoof.Invoke(instance, new object[] { installment, index, Color.white });
                addRelief.Invoke(instance, new object[] { installment, index, Color.white });
                var roof = installment.GetChild(0).GetComponentsInChildren<MeshRenderer>();
                var crest = installment.GetChild(2).GetComponentsInChildren<MeshRenderer>();
                Require(roof.Length == 3 && crest.Length == 3 && roof.Max(render => render.bounds.max.z) < crest.Min(render => render.bounds.min.z),
                    "The math relief sits on the facade outside the school's roof silhouette for district " + index + ".");
            }
        }

        private static void CheckObservatoryPromenade(WorldLayout world, Transform fixture, Type builder, object instance, BindingFlags fields)
        {
            const string name = "Commons / Observatory terraces";
            Transform server = world.Root.transform.Cast<Transform>().Single(child => child.name == name);
            builder.GetMethod("ObservatoryTerraces", fields).Invoke(instance, Array.Empty<object>());
            Transform terraces = fixture.Cast<Transform>().Single(child => child.name == name);
            Require(terraces.childCount == 2 && terraces.GetComponentsInChildren<MeshRenderer>().Length == 11
                && terraces.GetComponentsInChildren<MathExhibitMotion>().Length == 1 && !terraces.GetComponentInChildren<Light>(),
                "Solar and garden terraces share a bounded, separately shaded composition and one animation clock.");
            Require(server.GetComponentsInChildren<MeshRenderer>().Length == 0, "Only the rear safety rails exist on a headless terrace.");
            Physics.SyncTransforms();
            for (int index = 0; index < terraces.childCount; index++)
            {
                Transform terrace = terraces.GetChild(index);
                var visibleRail = terrace.GetComponentsInChildren<BoxCollider>().Single();
                var sharedRail = server.GetChild(index).GetComponentsInChildren<BoxCollider>().Single();
                Require(visibleRail.bounds == sharedRail.bounds, "Both sides share precisely the same parapet collision.");
                Bounds footprint = terrace.GetComponentsInChildren<MeshRenderer>().First().bounds;
                foreach (var renderer in terrace.GetComponentsInChildren<MeshRenderer>()) footprint.Encapsulate(renderer.bounds);
                Require(footprint.min.x > AcademyMapGeometry.BridgeWidth * .5f + 1f ||
                    footprint.max.x < -AcademyMapGeometry.BridgeWidth * .5f - 1f,
                    "Both terraces leave the southern approach and its sightline unobstructed.");
                foreach (float x in new[] { footprint.min.x, footprint.max.x })
                foreach (float z in new[] { footprint.min.z, footprint.max.z })
                    Require(new Vector2(x, z).magnitude < AcademyMapGeometry.CommonsRadius - .4f,
                        "Every terrace mesh retains at least 0.4 m of backing shore.");
                foreach (var tree in CampusPlacementPlan.Trees.Where(tree => tree.Position.magnitude < AcademyMapGeometry.CommonsRadius))
                {
                    float x = Mathf.Clamp(tree.Position.x, footprint.min.x, footprint.max.x);
                    float z = Mathf.Clamp(tree.Position.z, footprint.min.z, footprint.max.z);
                    Require(new Vector2(x - tree.Position.x, z - tree.Position.z).magnitude > tree.CrownRadius + .15f,
                        "Terrace silhouette and planting keep independent clearances.");
                }
            }

            Transform hall = new GameObject("Placement / Observatory arch").transform;
            hall.SetParent(fixture, false);
            builder.GetMethod("ObservatorySunburstArch", fields).Invoke(instance, new object[] { hall });
            var arch = hall.GetComponentsInChildren<MeshRenderer>();
            Require(arch.Length == 4 && !hall.GetComponentInChildren<Collider>() && !hall.GetComponentInChildren<Light>(),
                "The assembled sunrise crest adds four shared meshes outside authoritative collision.");
            Require(arch.Max(renderer => renderer.bounds.max.y) < 6.13f
                && arch.Min(renderer => renderer.bounds.min.z) > 1.4f,
                "Arch finishes stay beneath the nameplate and in front of the piers.");
        }

        private static void CheckArrivalGuides(WorldLayout world, Transform fixture, Type builder, object instance, BindingFlags fields)
        {
            builder.GetMethod("CampusWayfinding", fields).Invoke(instance, Array.Empty<object>());
            var directory = fixture.Cast<Transform>().SingleOrDefault(child => child.name == "Commons / Campus directory");
            var arrows = fixture.Cast<Transform>().SingleOrDefault(child => child.name == "Commons / Library direction inlays");
            Vector3[] route = CampusPlacementPlan.CommonsRoutes[1];
            Require(directory && arrows && arrows.childCount == route.Length - 1,
                "The arrival sign leads to the real library along every segment of the walking route.");
            Require(Vector3.Dot(directory.forward, world.SpawnPosition - directory.position) < 0
                && !directory.GetComponentInChildren<Collider>(), "The commons sign faces the arrival and leaves the player path clear.");
            for (int i = 0; i < arrows.childCount; i++)
            {
                var arrow = arrows.GetChild(i);
                Vector3 direction = (route[i + 1] - route[i]).normalized;
                Require(Vector3.Dot(arrow.forward, direction) > .999f && !arrow.GetComponent<Collider>()
                    && arrow.GetComponent<MeshFilter>().sharedMesh.normals.All(normal => normal.y > .98f),
                    "Every library arrow lies face up and points along its walking segment.");
                Require(Physics.Raycast(arrow.position + Vector3.up, Vector3.down, out var ground, 2)
                    && arrow.position.y > ground.point.y && arrow.position.y < ground.point.y + .05f,
                    "Library arrows clear the real plaza ground by less than five centimeters.");
            }

            var buildRoute = builder.GetMethod("ExpeditionGroundRoute", fields);
            for (int index = 0; index < AcademyWorld.ExpeditionNames.Length; index++)
            {
                var island = new GameObject("Expedition guide " + index).transform;
                island.SetParent(fixture);
                island.position = AcademyWorld.ExpeditionCenters[index];
                buildRoute.Invoke(instance, new object[] {island, index, index == 2 ? -1f : 1f});
                var sign = island.Cast<Transform>().SingleOrDefault(child => child.name == "Expedition / Arrival guide");
                var fallbackRoute = island.Find("Return portal direction arrow");
                var exit = world.Stations.Single(station => station.Id == "expedition-return-" + index);
                Require(sign && sign.GetComponentsInChildren<TextMesh>().Any(label =>
                    label.text == AcademyWorld.ExpeditionNames[index].ToUpperInvariant())
                    && Vector3.Dot(sign.forward, AcademyWorld.ExpeditionAnchors[index] - sign.position) < 0,
                    "Each expedition faces its actual arrival and names the same destination as its portal.");
                Require(fallbackRoute && Vector3.Dot(fallbackRoute.forward, (exit.transform.position - fallbackRoute.position).normalized) > .98f
                    && !island.GetComponentInChildren<Collider>(), "The expedition route points to the real exit and never blocks travel.");
            }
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
