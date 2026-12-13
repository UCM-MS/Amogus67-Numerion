#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Lumen.Runtime;
using Lumen.World;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Lumen.Editor
{
    public static class MapExperienceValidation
    {
        private static int checks;
        [MenuItem("Numerion/Validate Map Destinations and Route Preview")]
        public static void Run()
        {
            checks = 0; WorldLayout world = null; GameObject fixture = null; Mesh mesh = null;
            try
            {
                world = AcademyWorld.Build(true);
                var rest = world.Stations.SingleOrDefault(s => s.Id == "pet-rest-grove");
                Require(rest && rest.Mode == "pets" && AcademyNavigation.Distance(rest.transform.position, AcademyWorld.PetRestGardenPosition) < .001f,
                    "Rest grove must be a real discoverable pet station on headless and client worlds.");
                Require(rest.GetComponents<Collider>().Length == 0, "The rest-grove interaction root is not an invisible movement blocker.");
                // Visible seats/posts now have matching child solids. The actual front approach must remain open.
                Physics.SyncTransforms();
                Vector3 restApproach = rest.transform.position;
                Require(Physics.Raycast(restApproach + Vector3.up * 2, Vector3.down, out var restFloor, 4, ~0, QueryTriggerInteraction.Ignore),
                    "The rest-grove front approach has a real walkable floor.");
                Vector3 restFeet = restFloor.point + Vector3.up * .06f;
                Require(!Physics.CheckCapsule(restFeet + Vector3.up * .35f, restFeet + Vector3.up * 1.45f, .29f, ~0, QueryTriggerInteraction.Ignore),
                    "Rendered grove seating and its hitboxes leave standing room within interaction distance.");
                Require(Vector3.Distance(restFeet, rest.transform.position) < rest.InteractionRadius,
                    "A player standing in the clear grove approach can actually interact with the station.");
                var gallery = world.Stations.Single(s => s.Id == AcademyWorld.EmoteShopStationId);
                Vector3 galleryFeet = AcademyWorld.EmoteShopEntrance;
                Require(gallery.Mode == "emote-shop" && Vector3.Distance(gallery.transform.position, galleryFeet) < .001f
                    && Physics.Raycast(galleryFeet + Vector3.up * 2, Vector3.down, 4, ~0, QueryTriggerInteraction.Ignore)
                    && !Physics.CheckCapsule(galleryFeet + Vector3.up * .4f, galleryFeet + Vector3.up * 1.5f, .29f, ~0, QueryTriggerInteraction.Ignore),
                    "The Academy gallery has a physical service point and unobstructed approach.");
                var ids = new HashSet<string>();
                foreach (int category in new[] { 0, 1, 2 })
                {
                    var places = AcademyMapPlaces.ForCategory(world, category);
                    Require(places.Count == (category == 0 ? 12 : category == 1 ? 7 : 12+CampusResidents.All.Length), "All authored named map destinations must remain discoverable.");
                    foreach (var place in places)
                    {
                        var station = world.Stations.Single(s => s.Id == place.Id);
                        Require(ids.Add(place.Id) && !string.IsNullOrWhiteSpace(place.Title) && !string.IsNullOrWhiteSpace(place.Description), "Named destinations need distinct IDs and readable labels.");
                        Require(AcademyNavigation.Distance(place.Position, station.transform.position) < .001f, "A selected destination must use its actual station position.");
                        Require(AcademyNavigation.OnFloor(AcademyNavigation.ClampToFloor(place.Position)), "A destination must resolve to the actual floor plan.");
                    }
                }
                Require(AcademyMapPlaces.ForCategory(null, 0).Count == 0, "An absent world must not produce fake station locations.");
                var legs = new List<AcademyMapRoute.Leg>();
                for (int source = 0; source < 11; source++)
                    for (int target = 0; target < 11; target++)
                        for (int sample = 0; sample < 4; sample++)
                        {
                            Vector3 start = Center(source) + Quaternion.Euler(0, sample * 90 + 15, 0) * Vector3.forward * 4;
                            Vector3 goal = Center(target) + new Vector3(3, 0, -2);
                            Require(AcademyMapRoute.Build(world, start, goal, legs), "The route preview must finish its bounded landmark plan.");
                            Require(legs.Count <= AcademyMapRoute.MaximumLegs, "A route preview exceeded its fixed vertex-work budget.");
                            if (legs.Count > 0)
                            {
                                Require(AcademyNavigation.Distance(legs[0].From, start) < .001f && AcademyNavigation.Distance(legs[legs.Count - 1].To, goal) < .001f,
                                    "Route preview must start at the player and end at the selected destination.");
                            }
                            foreach (var leg in legs)
                            {
                                Require(AcademyNavigation.OnFloor(leg.From) && AcademyNavigation.OnFloor(leg.To), "Route endpoints must lie on actual islands or bridges.");
                                if (!leg.Portal)
                                {
                                    for (int point = 0; point <= 24; point++)
                                        Require(AcademyNavigation.OnFloor(Vector3.Lerp(leg.From, leg.To, point / 24f)), "A gold walking leg must not cross empty sky.");
                                }
                                else
                                {
                                    Require(world.Stations.Any(s => (s.Mode == "expedition" && !s.Id.Contains("lesson") && !s.Id.Contains("test")
                                        || s.Id == AcademyWorld.CompanionIslePortalId || s.Id == AcademyWorld.CompanionIsleReturnId)
                                        && AcademyNavigation.Distance(s.transform.position, leg.From) < .001f), "A blue jump must begin at an actual portal.");
                                    Require(AcademyWorld.ExpeditionAnchors.Any(a => AcademyNavigation.Distance(a, leg.To) < .001f)
                                        || AcademyNavigation.Distance(AcademyWorld.CompanionIsleArrival, leg.To) < .001f
                                        || AcademyNavigation.Distance(AcademyWorld.CompanionIsleHubArrival, leg.To) < .001f,
                                        "A blue jump must end at an actual allowed arrival anchor.");
                                }
                            }
                        }
                Vector3 bowl = AcademyWorld.FountainPosition;
                Require(AcademyMapRoute.Build(world, world.SpawnPosition, bowl, legs) && legs.Count > 0
                    && AcademyNavigation.Distance(legs[legs.Count - 1].To, AcademyNavigation.ClampToFloor(bowl)) < .001f,
                    "Selecting the stone bowl should end the route on its accessible apron.");
                Require(AcademyMapRoute.Build(world, bowl, world.SpawnPosition, legs) && legs.Count > 0
                    && AcademyNavigation.Distance(legs[0].From, bowl) < .001f,
                    "A player standing on the fountain should see the line start at their actual position.");
                Require(!AcademyMapRoute.Build(world, new Vector3(float.NaN, 0, 0), Vector3.zero, legs) && legs.Count == 0,
                    "Invalid positions must not poison a cached route preview.");
                fixture = new GameObject("Map experience rendered-geometry fixture", typeof(RectTransform), typeof(Canvas));
                fixture.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace;
                var graphic = new GameObject("Map marker and route", typeof(RectTransform), typeof(LumenMapMarker)).GetComponent<LumenMapMarker>();
                graphic.transform.SetParent(fixture.transform, false); graphic.Initialize(world); mesh = new Mesh();
                foreach (Vector2 size in new[] { new Vector2(260, 300), new Vector2(440, 380), new Vector2(700, 600) })
                {
                    graphic.rectTransform.sizeDelta = size;
                    graphic.SetState(Vector3.zero, 90, 0, AcademyWorld.ExpeditionCenters[0]);
                    Require(graphic.RouteLegCount >= 3 && graphic.PortalLegCount == 1, "Marker graphic must draw a real portal route, not a straight walking line through sky.");
                    using (var helper = new VertexHelper())
                    {
                        graphic.GetType().GetMethod("OnPopulateMesh", BindingFlags.Instance | BindingFlags.NonPublic,
                            null, new[] { typeof(VertexHelper) }, null).Invoke(graphic, new object[] { helper });
                        mesh.Clear(); helper.FillMesh(mesh);
                    }
                    Require(mesh.vertexCount > 60 && mesh.vertexCount < 12000, "Route/markers must stay within a bounded UI mesh.");
                    foreach (Vector3 vertex in mesh.vertices)
                        Require(float.IsFinite(vertex.x) && float.IsFinite(vertex.y) && graphic.rectTransform.rect.Contains(vertex), "Live marker or route vertex lies outside its panel.");
                    graphic.SetState(Vector3.zero, 90, 0, null);
                    Require(graphic.RouteLegCount == 0 && graphic.PortalLegCount == 0, "Clearing the goal must also clear the route preview.");
                }
                Debug.Log("NUMERION_MAP_EXPERIENCE_PASSED: " + checks + " checks; "+ids.Count+" actual named destinations, 484 eleven-island route previews, walking floor samples, explicit real portal jumps, bounded marker meshes and clear-goal behavior; obstacle avoidance remains player-controlled.");
            }
            finally
            {
                if (mesh) Object.DestroyImmediate(mesh);
                if (fixture) Object.DestroyImmediate(fixture);
                if (world?.Root) Object.DestroyImmediate(world.Root);
            }
        }
        private static Vector3 Center(int area) => area == 0 ? Vector3.zero : area <= 6 ? AcademyWorld.SectionPositions[area - 1]
            : area == 10 ? AcademyWorld.CompanionIsleCenter : AcademyWorld.ExpeditionCenters[area - 7];
        private static void Require(bool condition, string message)
        { checks++; if (!condition) throw new InvalidOperationException("Map experience validation: " + message); }
    }
}
#endif
