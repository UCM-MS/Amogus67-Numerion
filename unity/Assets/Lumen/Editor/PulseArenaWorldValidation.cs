#if UNITY_EDITOR
using System;
using System.Linq;
using Lumen.World;
using UnityEngine;

namespace Lumen.Editor
{
    public static class PulseArenaWorldValidation
    {
        public static void Run()
        {
            for (int map = 0; map < PulseArenaStage.MapCount; map++)
            {
                ValidateMap(map, false);
                ValidateMap(map, true);
            }
            Debug.Log("NUMERION_PULSE_ARENA_WORLD_PASSED: three physical courts, six map and mode combinations, clear spawns and connected routes.");
        }

        private static void ValidateMap(int map, bool teams)
        {
            var fixture = new GameObject("Pulse arena world validation");
            try
            {
                var stage = AcademyWorld.BuildPulseArena(fixture.transform, map, teams);
                Require(!stage.Root.activeSelf, "Stage geometry must stay disabled between matches.");
                stage.Root.SetActive(true);
                Physics.SyncTransforms();

                var boards = stage.Root.GetComponentsInChildren<TextMesh>().Where(text => text.name == "Court score").ToArray();
                Require(boards.Length == 2 && boards.All(text => text.text == (teams ? "0   /   0" : "0   /   10")),
                    "Each baseline displays the correct scoring objective on entry.");
                stage.ShowCourtScore(2, teams ? 1 : 10);
                Require(boards.All(text => text.text == (teams ? "2   /   1" : "2   /   10")
                    && !stage.Contains(text.transform.parent.position)
                    && Vector3.Dot(-text.transform.forward, (stage.Center - text.transform.position).normalized) > .9f
                    && !text.transform.parent.GetComponentInChildren<Collider>()),
                    "Both scoreboards update, face the players and leave the court clear.");

                var boxColliders = stage.Root.GetComponentsInChildren<BoxCollider>();
                var covers = boxColliders.Where(box => box.name.StartsWith("Pulse cover ", StringComparison.Ordinal)).ToArray();
                Require(covers.Length == 7 + map, "Each visible cover needs one physical collider.");
                foreach (var cover in covers)
                {
                    var bounds = cover.bounds;
                    Vector3 from = bounds.center - Vector3.forward * (bounds.extents.z + 1);
                    Vector3 to = bounds.center + Vector3.forward * (bounds.extents.z + 1);
                    Require(stage.BlocksSegment(from, to) && cover.Raycast(new Ray(from, Vector3.forward), out _, 2 + bounds.size.z),
                        "Physical cover and analytic tag visibility must agree.");
                    from.y = to.y = stage.FloorY + 3;
                    Require(!stage.BlocksSegment(from, to), "An overhead pulse must clear low geometry.");
                }

                Vector3[] points = new[] { stage.PlayerSpawn }.Concat(stage.BotSpawns).Concat(stage.Waypoints).ToArray();
                for (int slot = 0; slot < 4; slot++)
                {
                    Vector3 spawn = stage.SafeSpawn(slot);
                    Vector3 exit = stage.LaunchExit(slot);
                    Require(stage.Waypoints.Contains(exit) && Vector3.Distance(spawn, exit) >= 4f
                        && !stage.BlocksWalk(spawn, exit, .68f),
                        "Every launch marking must lead to a reachable route node on this court.");
                }
                foreach (var point in points)
                {
                    Require(stage.Contains(point, .4f) && !stage.BlocksWalk(point, point), "Every spawn and route node needs capsule clearance.");
                    Require(Physics.Raycast(point + Vector3.up * .25f, Vector3.down, out var floor, .7f)
                        && floor.collider.transform.IsChildOf(stage.Root.transform) && Mathf.Abs(floor.point.y - stage.FloorY) < .03f,
                        "Each navigation point must have a continuous physical floor underneath.");
                }

                var connected = new bool[points.Length];
                connected[0] = true;
                for (int pass = 0; pass < points.Length; pass++)
                    for (int from = 0; from < points.Length; from++)
                    {
                        if (!connected[from]) continue;
                        for (int to = 0; to < points.Length; to++)
                            if (!connected[to] && !stage.BlocksWalk(points[from], points[to])) connected[to] = true;
                    }
                Require(connected.All(reachable => reachable), "The circuit must connect all spawns and flank routes around cover.");

                var east = new Ray(stage.Center + Vector3.up, Vector3.right);
                var north = new Ray(stage.Center + Vector3.up, Vector3.forward);
                Require(boxColliders.Any(box => box.name == "Long safety wall" && box.Raycast(east, out _, 21))
                    && boxColliders.Any(box => box.name == "End safety wall" && box.Raycast(north, out _, 19)),
                    "The stage must contain real collision barriers at both arena extents.");
                stage.Root.SetActive(false);
                Physics.SyncTransforms();
                Require(stage.Root.GetComponentsInChildren<Collider>(true).All(collider => !collider.gameObject.activeInHierarchy)
                    && (!Physics.Raycast(stage.PlayerSpawn + Vector3.up * .25f, Vector3.down, out var inactiveFloor, .7f)
                        || !inactiveFloor.collider.transform.IsChildOf(stage.Root.transform)),
                    "An inactive arena must leave no live contacts.");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(fixture);
            }
        }

        private static void Require(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException("Pulse arena: " + message);
        }
    }
}
#endif
