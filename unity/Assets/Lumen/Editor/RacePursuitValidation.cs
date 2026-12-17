#if UNITY_EDITOR
using System;
using System.Reflection;
using Lumen.Runtime;
using Lumen.World;
using UnityEngine;
using UnityEngine.UI;

namespace Lumen.Editor
{
    public static class RacePursuitValidation
    {
        public static void Run()
        {
            int checks = 0;
            void Require(bool value, string detail)
            {
                checks++;
                if (!value) throw new InvalidOperationException("Time trial: " + detail);
            }
            var trace = new RaceLapTrace();
            trace.Reset();
            Pose At(float x) => new Pose(Vector3.right * x, Quaternion.Euler(0, x * 10, 0));
            trace.Record(0, At(0));
            trace.Record(1, At(10));
            Require(trace.TryPose(.5f, out var pose) && Mathf.Abs(pose.position.x - 5) < .001f &&
                Quaternion.Angle(pose.rotation, At(5).rotation) < .05f, "interpolate a recorded corner");
            trace.Record(3, At(-20), cut: true);
            Require(!trace.TryPose(2, out _) && trace.TryPose(3, out pose) && pose.position.x == -20,
                "hide relocation and resume at the recovered gate");
            Require(!trace.TryPose(4, out _), "disappear once the reference lap is over");
            trace.Reset();
            Require(!trace.TryPose(0, out _), "start each time trial with a clean recording");
            for (int i = 0; i < 12000; i++)
                trace.Record(i * .125f, At(i), cut: i == 865);
            trace.Record(1500, At(12000), force: true);
            Require(trace.Count <= 2048 && trace.TryPose(0, out _) && trace.TryPose(1500, out pose)
                && pose.position.x == 12000 && !trace.TryPose(864.5f * .125f, out _),
                "retain start, finish and discontinuities in a bounded long recording");

            var scene = new GameObject("Time trial regression");
            scene.SetActive(false);
            try
            {
                var game = scene.AddComponent<LumenGame>();
                var rider = new GameObject("Recorded kart");
                rider.transform.SetParent(scene.transform, false);
                var model = new GameObject("Kart bank");
                model.transform.SetParent(rider.transform, false);
                const BindingFlags instance = BindingFlags.Instance | BindingFlags.NonPublic;
                Type type = typeof(LumenGame);
                void Set(string name, object value) => type.GetField(name, instance).SetValue(game, value);
                object Call(string name, params object[] args) => type.GetMethod(name, instance).Invoke(game, args);
                string Gap() => (string)type.GetProperty("TrialSplit", instance).GetValue(game);
                Set("world", new WorldLayout { Root = scene });
                Set("offline", rider);
                Set("raceKart", model.transform);
                Set("raceLap", 1);
                Call("BeginTrialPursuit", true);
                Set("raceClock", 5f);
                rider.transform.position = Vector3.right * 10;
                Call("RecordTrialPose", true, false);
                Call("TrialGateCrossed", 1);
                Set("raceClock", 12f);
                rider.transform.position = Vector3.right * 20;
                Call("TrialGateCrossed", 0);
                Set("raceFirstLap", 12f);
                Set("raceLap", 2);
                Set("raceClock", 15f);
                Call("PresentTrialGhost");
                var ghost = scene.transform.Find("First lap pace ghost");
                Require(ghost && ghost.gameObject.activeSelf && ghost.position.x > 5 && ghost.position.x < 7
                    && ghost.GetComponentsInChildren<Collider>(true).Length == 0, "draw one non-colliding first-lap kart");
                Call("TrialGateCrossed", 1);
                Require(Gap() == "Náskok 2,00 s", "compare elapsed lap time at the matching gate");
                rider.transform.position = ghost.position;
                Call("PresentTrialGhost");
                Require(!ghost.gameObject.activeSelf, "hide the echo when it overlaps the driver");
                Set("raceClock", 18f);
                Require(Gap() == null, "restore the gate counter after the split");
                Call("EndTrialPursuit");
                Call("BeginTrialPursuit", false);
                Call("PresentTrialGhost");
                Require(!ghost.gameObject.activeSelf && Gap() == null, "keep the pace ghost out of a competitive grid");

                var mapNode = new GameObject("Live map", typeof(RectTransform), typeof(RaceTrackPreview));
                mapNode.transform.SetParent(scene.transform, false);
                var map = mapNode.GetComponent<RaceTrackPreview>();
                map.rectTransform.pivot = Vector2.one;
                var draw = typeof(RaceTrackPreview).GetMethod("OnPopulateMesh", instance, null, new[] { typeof(VertexHelper) }, null);
                foreach (Vector2 dimensions in new[] { new Vector2(79, 62), new Vector2(138, 98) })
                for (int i = 0; i < RaceTracks.Count; i++)
                {
                    map.rectTransform.sizeDelta = dimensions;
                    RaceTrack track = RaceTracks.Get(i);
                    map.Configure(track, true);
                    var p = map.MapPoint(track.Gates[0].Position);
                    Require(!map.raycastTarget && map.MapPoint(track.Gates[0].Position + Vector3.right).x > p.x
                        && map.MapPoint(track.Gates[0].Position + Vector3.forward).y > p.y,
                        "keep world east and north aligned on a non-intercepting map");
                    using var vertices = new VertexHelper();
                    draw.Invoke(map, new object[] { vertices });
                    int roads = vertices.currentVertCount;
                    for (int g = 0; g < track.Gates.Length; g++)
                    {
                        map.SetNextGate(g);
                        draw.Invoke(map, new object[] { vertices });
                        var point = map.MapPoint(track.Gates[g].Position);
                        var frame = map.rectTransform.rect;
                        Require(roads > 0 && vertices.currentVertCount == roads + 12 &&
                            frame.Contains(point + Vector2.one * 5) && frame.Contains(point - Vector2.one * 5),
                            "every active gate marker fits on both mobile and desktop");
                    }
                }
            }
            finally { UnityEngine.Object.DestroyImmediate(scene); }
            Debug.Log($"NUMERION_RACE_PURSUIT_PASSED: {checks} checks");
        }
    }
}
#endif
