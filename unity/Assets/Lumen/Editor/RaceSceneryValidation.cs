#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using Lumen.World;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Lumen.Editor
{
    public static class RaceSceneryValidation
    {
        public static void Run()
        {
            var world = AcademyWorld.Build();
            try
            {
                var transforms = world.Root.GetComponentsInChildren<Transform>();
                CheckEasternWayfinding(world, transforms);
                foreach (var plaque in transforms.Where(t => t.name == "Subject pavilion plate"))
                {
                    Vector3 toCommons = Vector3.ProjectOnPlane(-plaque.position, Vector3.up).normalized;
                    if (Vector3.Dot(-plaque.forward, toCommons) <= .70f)
                        throw new InvalidOperationException("Pavilion title faces away from its bridge: " + plaque.parent.name);
                }
                var harbor = transforms.Single(t => t.name == "Meridian Sound / coastal skyline");
                var ruins = transforms.Single(t => t.name == "Horizon / distant ruined observatories");
                var clouds = world.Root.GetComponentInChildren<CampusAtmosphere>().CloudLayer;
                var failures = new HashSet<string>();
                int segments = 0;
                for (int index = 0; index < RaceTracks.Count; index++)
                {
                    var course = RaceTracks.Get(index);
                    var corridor = new List<Bounds>();
                    void AddLane(IReadOnlyList<CloudRaceCourse.Mark> line, float halfWidth, bool closed)
                    {
                        for (int i = 0; i < line.Count - (closed ? 0 : 1); i++)
                        {
                            var a = line[i];
                            var b = line[(i + 1) % line.Count];
                            var bounds = new Bounds(a.Position, Vector3.zero);
                            foreach (var mark in new[] { a, b })
                            {
                                Vector3 edge = mark.Right * (halfWidth + .5f);
                                foreach (int side in new[] { -1, 1 })
                                {
                                    Vector3 curb = mark.Position + edge * side;
                                    bounds.Encapsulate(curb);
                                    bounds.Encapsulate(curb + Vector3.up * 7.5f);
                                    bounds.Encapsulate(curb - mark.Forward * 8f + Vector3.up * 5.5f);
                                }
                            }
                            corridor.Add(bounds);
                        }
                    }
                    AddLane(course.Line, course.RoadHalfWidth, true);
                    foreach (var route in course.Shortcuts) AddLane(route.Line, route.HalfWidth, false);
                    segments += corridor.Count;

                    foreach (var filter in harbor.GetComponentsInChildren<MeshFilter>())
                        CheckMesh(filter, false);
                    foreach (var filter in clouds.GetComponentsInChildren<MeshFilter>())
                        CheckMesh(filter, true);
                    foreach (var renderer in ruins.GetComponentsInChildren<MeshRenderer>())
                        Inspect(renderer.bounds, renderer.name);

                    void CheckMesh(MeshFilter filter, bool drifting)
                    {
                        Vector3[] points = filter.sharedMesh.vertices;
                        int[] triangles = filter.sharedMesh.triangles;
                        for (int j = 0; j < points.Length; j++)
                            points[j] = filter.transform.TransformPoint(points[j]);
                        for (int j = 0; j < triangles.Length; j += 3)
                        {
                            var bounds = new Bounds(points[triangles[j]], Vector3.zero);
                            bounds.Encapsulate(points[triangles[j + 1]]);
                            bounds.Encapsulate(points[triangles[j + 2]]);
                            if (drifting)
                            {
                                float radial = new Vector2(bounds.center.x, bounds.center.z).magnitude + bounds.extents.magnitude;
                                float wind = radial * 2.3f * Mathf.Deg2Rad;
                                bounds.Expand(new Vector3(wind + 3, .9f, wind + 4) * 2);
                            }
                            if (Inspect(bounds, filter.name)) break;
                        }
                    }

                    bool Inspect(Bounds b, string name)
                    {
                        foreach (var lane in corridor)
                            if (b.Intersects(lane))
                            {
                                failures.Add(course.Name + " / " + name + " near " + lane.center.ToString("F1"));
                                return true;
                            }
                        return false;
                    }
                }
                if (failures.Count > 0)
                    throw new InvalidOperationException("Race scenery intersects driving or chase camera space: " + string.Join(" | ", failures));
                Debug.Log("NUMERION_RACE_SCENERY_PASSED: " + segments + " lane segments across four courses and eight shortcuts clear the academy cliffs, archive ruins and moving clouds.");
                Debug.Log("NUMERION_COMMONS_APPROACHES_PASSED: " + AcademyRouteValidation.ValidatePromenade() + " bridge approach lanes clear.");
            }
            finally
            {
                Object.DestroyImmediate(world.Root);
            }
        }

        private static void CheckEasternWayfinding(WorldLayout world, Transform[] transforms)
        {
            Transform causeway = transforms.Single(t => t.name == "Subject causeway / chemistry");
            Transform court = transforms.Single(t => t.name == "Arena / Knowledge companions");
            Transform post = causeway.Find("Bridge destination");
            var chemistry = post.Find("Enamel wayfinding plate/Dark sign face").GetComponent<Renderer>().bounds;
            var duel = court.Find("Enamel wayfinding plate/Dark sign face").GetComponent<Renderer>().bounds;
            var eye = world.Stations.Single(s => s.Id == "pet-arena").transform.position + court.forward * 2.5f + Vector3.up * 1.6f;
            Vector3 facing = Vector3.ProjectOnPlane(duel.center - eye, Vector3.up).normalized;
            Vector3 right = Vector3.Cross(Vector3.up, facing);
            float edge(Bounds sign) => Mathf.Abs(right.x) * sign.extents.x + Mathf.Abs(right.z) * sign.extents.z;
            float spacing = Mathf.Abs(Vector3.Dot(right, chemistry.center - duel.center)) - edge(chemistry) - edge(duel);
            if (spacing < .5f)
                throw new InvalidOperationException($"The chemistry waypost crowds the duel court's approach. Projected clearance: {spacing:F2} m.");
            Physics.SyncTransforms();
            var ground = Physics.RaycastAll(post.position + Vector3.up * .32f, Vector3.down, .65f,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            if (!ground.Any(hit => hit.transform.IsChildOf(world.Root.transform) && hit.normal.y >= .7f))
                throw new InvalidOperationException($"The chemistry waypost at {post.position:F2} has no supporting campus ground. Found {ground.Length} colliders.");
        }
    }
}
#endif

