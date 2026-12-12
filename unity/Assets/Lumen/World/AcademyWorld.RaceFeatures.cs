using System.Collections.Generic;
using UnityEngine;

namespace Lumen.World
{
    public static partial class AcademyWorld
    {
        private sealed partial class Builder
        {
            private static readonly Color RampAmber = new Color32(255, 185, 79, 255);
            private static readonly Color RampTeal = new Color32(89, 242, 217, 255);
            private static readonly Color RailWhite = new Color32(250, 236, 199, 255);

            private RaceTrackEffects DressRaceFeatures(Transform parent, RaceTrack track, RacePalette palette)
            {
                var root = new GameObject("Ramps and circuit hazards").transform;
                root.SetParent(parent, false);
                string key = "Circuit " + track.Index + " / equipment";
                var dark = LumenMaterials.Get(key + " / foundations", palette.Gate, .26f, .51f);
                var inset = LumenMaterials.Get(key + " / trim", palette.Curb, .22f, .54f);
                var copper = LumenMaterials.Get("Ramp / warm launch markers", RampAmber, .08f, .50f, .85f);
                var turquoise = LumenMaterials.Get("Ramp / charged launch markers", RampTeal, .06f, .58f, 1.2f);
                var luminousWhite = LumenMaterials.Get("Circuit / enamel reflectors", RailWhite, .08f, .48f, .34f);
                var ramps = (Supports: new CampusMeshDraft(), Surface: new CampusMeshDraft(), Gold: new CampusMeshDraft(), Teal: new CampusMeshDraft());
                foreach (var ramp in track.Ramps)
                    DraftRamp(ramp, root.position, ramps.Supports, ramps.Surface, ramp.Boost ? ramps.Teal : ramps.Gold);
                FeatureMesh(root, "Cut steel ramp edges", ramps.Supports, dark);
                FeatureMesh(root, "Ribbed launch decks", ramps.Surface, inset);
                FeatureMesh(root, "Jump markings", ramps.Gold, copper);
                FeatureMesh(root, "Turbo ramp markings", ramps.Teal, turquoise);

                var obstacles = new List<RaceTrackEffects.Hazard>();
                var roadMarks = new CampusMeshDraft();
                var roadMarkBorders = new CampusMeshDraft();
                foreach (var obstacle in track.Obstacles)
                {
                    DraftObstacleWarning(track, obstacle, root.position, roadMarkBorders, roadMarks);
                    var color = obstacle.Kind switch
                    {
                        RaceObstacleKind.CloudBar => copper,
                        RaceObstacleKind.TideCrate => turquoise,
                        RaceObstacleKind.CrystalSpike => LumenMaterials.Get("Circuit / magenta crystal", new Color32(220, 116, 249, 255), .27f, .60f, .76f),
                        _ => copper
                    };
                    obstacles.Add(BuildTrackHazard(root, obstacle, dark, color, luminousWhite));
                }
                FeatureMesh(root, "Amber obstacle warning lines", roadMarks, copper);
                FeatureMesh(root, "Inset hazard warning beds", roadMarkBorders, dark);
                var feedback = root.gameObject.AddComponent<RaceTrackEffects>();
                feedback.Configure(obstacles.ToArray(), copper, turquoise, luminousWhite, inset);
                return feedback;
            }

            private static void DraftRamp(RaceRamp ramp, Vector3 origin, CampusMeshDraft support,
                CampusMeshDraft surface, CampusMeshDraft markings)
            {
                float width = ramp.HalfWidth;
                float length = ramp.Length;
                Vector3 center = ramp.Mark.Position - origin;
                Vector3 Point(float x, float z, float lift) => center + ramp.Mark.Right * x + ramp.Mark.Forward * z + Vector3.up * lift;
                Vector3 Top(float x, float z, float extra = 0) => Point(x, z,
                    Mathf.Lerp(.055f, ramp.DeckHeight, (z + length) / length) + extra);
                void Upper(CampusMeshDraft mesh, float left, float right, float back, float front, float lift = 0) =>
                    mesh.Quad(Top(left, back, lift), Top(left, front, lift), Top(right, front, lift), Top(right, back, lift));

                Upper(support, -width, width, -length, 0);
                Upper(surface, -width + .14f, width - .14f, -length + .08f, -.045f, .012f);
                support.Quad(Top(-width, 0), Top(-width, -length), Point(-width, -length, .037f), Point(-width, 0, .037f), true);
                support.Quad(Top(width, -length), Top(width, 0), Point(width, 0, .037f), Point(width, -length, .037f), true);
                support.Quad(Top(width, 0), Top(-width, 0), Point(-width, 0, .037f), Point(width, 0, .037f), true);
                for (int edge = -1; edge <= 1; edge += 2)
                {
                    float x = edge * (width - .095f);
                    Upper(markings, x - .047f, x + .047f, -length, 0, .018f);
                    for (int i = 1; i < 6; i++)
                    {
                        float z = -length * i / 6f;
                        Upper(support, x - .115f, x + .115f, z - .02f, z + .025f, .025f);
                    }
                }
                Upper(markings, -width + .13f, width - .13f, -.18f, -.035f, .021f);

                float arrowWidth = width * .68f;
                for (int i = 0; i < 3; i++)
                {
                    float z = -length * (.73f - i * .22f);
                    float tip = z + length * .115f;
                    markings.Quad(Top(-arrowWidth, z, .028f), Top(-arrowWidth, z + .12f, .028f),
                        Top(0, tip, .028f), Top(0, tip - .13f, .028f));
                    markings.Quad(Top(0, tip - .13f, .028f), Top(0, tip, .028f),
                        Top(arrowWidth, z + .12f, .028f), Top(arrowWidth, z, .028f));
                }
            }

            private static void DraftObstacleWarning(RaceTrack track, RaceObstacle obstacle, Vector3 origin,
                CampusMeshDraft bed, CampusMeshDraft paint)
            {
                var mark = obstacle.Mark;
                float span = Mathf.Max(obstacle.HalfWidth, track.RoadHalfWidth - .55f);
                Vector3 Point(float x, float z, float y) => mark.Position - origin + mark.Right * x
                    + mark.Forward * z + Vector3.up * y;
                for (int depth = -1; depth <= 1; depth += 2)
                {
                    float z = depth * (obstacle.HalfLength + .38f);
                    for (int i = 0; i < 11; i++)
                    {
                        float x = Mathf.Lerp(-span, span, i / 10f);
                        if (!track.OnRoad(origin + Point(x, z, 0))) continue;
                        bed.Quad(Point(x - .16f, z - .14f, .064f), Point(x - .16f, z + .14f, .064f),
                            Point(x + .16f, z + .14f, .064f), Point(x + .16f, z - .14f, .064f));
                        paint.Quad(Point(x - .11f, z - .075f, .069f), Point(x - .07f, z + .086f, .069f),
                            Point(x + .11f, z + .086f, .069f), Point(x + .06f, z - .075f, .069f));
                    }
                }
            }

            private static RaceTrackEffects.Hazard BuildTrackHazard(Transform parent, RaceObstacle obstacle,
                Material foundation, Material accent, Material enamel)
            {
                var frame = new GameObject(obstacle.Name).transform;
                frame.SetParent(parent, false);
                frame.SetPositionAndRotation(obstacle.PositionAt(0), Quaternion.LookRotation(obstacle.Mark.Forward));
                var chassis = new CampusMeshDraft();
                var pieces = new CampusMeshDraft();
                var details = new CampusMeshDraft();
                Transform rotor = null;
                float width = obstacle.HalfWidth * 2;
                float depth = obstacle.HalfLength * 2;
                float height = obstacle.Clearance;

                switch (obstacle.Kind)
                {
                    case RaceObstacleKind.CloudBar:
                        chassis.Box(new Vector3(0, height * .18f, 0), new Vector3(width, height * .30f, depth * .96f));
                        chassis.Box(new Vector3(0, height * .64f, 0), new Vector3(width * .98f, height * .34f, depth * .48f));
                        for (int side = -1; side <= 1; side += 2)
                        {
                            pieces.Box(new Vector3(side * width * .43f, height * .46f, 0),
                                new Vector3(width * .12f, height * .76f, depth * .66f));
                            details.Box(new Vector3(0, height * .64f, side * depth * .25f),
                                new Vector3(width * .71f, height * .10f, .037f));
                        }
                        details.Box(new Vector3(0, height * .93f, 0), new Vector3(width * .23f, height * .15f, depth * .3f));
                        break;

                    case RaceObstacleKind.TideCrate:
                        chassis.Box(new Vector3(0, height * .42f, 0), new Vector3(width * .95f, height * .74f, depth * .95f));
                        for (int i = -1; i <= 1; i++)
                        {
                            float x = i * width * .25f;
                            for (int side = -1; side <= 1; side += 2)
                                pieces.Box(new Vector3(x, height * .42f, side * depth * .486f),
                                    new Vector3(width * .228f, height * .56f, depth * .035f));
                            details.Box(new Vector3(x, height * .822f, 0),
                                new Vector3(width * .045f, .04f, depth * 1.01f));
                        }
                        pieces.Rock(new Vector3(0, height * .84f, 0), new Vector3(width * .18f, height * .16f, depth * .23f), .23f);
                        break;

                    case RaceObstacleKind.CrystalSpike:
                        chassis.Box(new Vector3(0, .095f, 0), new Vector3(width * .92f, .14f, depth * .86f));
                        for (int i = -2; i <= 2; i++)
                        {
                            float x = width * i * .16f;
                            float rise = height * (i == 0 ? .90f : .62f - Mathf.Abs(i) * .065f);
                            Vector3 seed = new Vector3(x, .13f, Mathf.Abs(i % 2) * depth * -.15f);
                            pieces.Rock(seed, new Vector3(width * .22f, rise, depth * .32f), i * .42f);
                            details.Rock(seed + new Vector3(width * .08f, .01f, depth * .2f),
                                new Vector3(width * .083f, rise * .42f, depth * .14f), i * -.48f);
                        }
                        break;

                    case RaceObstacleKind.WindFan:
                        chassis.Box(new Vector3(0, height * .14f, 0), new Vector3(width, height * .24f, depth * .98f));
                        chassis.Box(new Vector3(0, height * .41f, 0), new Vector3(width * .31f, height * .66f, depth * .54f));
                        pieces.Box(new Vector3(0, height * .44f, depth * .29f), new Vector3(width * .39f, height * .14f, depth * .09f));
                        rotor = CreateHazardFan(frame, new Vector3(0, height * .60f, -depth * .32f), width, height,
                            foundation, accent, enamel);
                        break;
                }
                FeatureMesh(frame, "Machined obstacle shell", chassis, foundation);
                FeatureMesh(frame, "Colored obstacle inlays", pieces, accent);
                FeatureMesh(frame, "White hazard reflectors", details, enamel);
                return new RaceTrackEffects.Hazard(obstacle, frame, rotor);
            }

            private static Transform CreateHazardFan(Transform parent, Vector3 center, float width, float height,
                Material foundation, Material accent, Material enamel)
            {
                var housing = new GameObject("Turbine cage").transform;
                housing.SetParent(parent, false);
                housing.localPosition = center;
                float radius = Mathf.Min(width * .45f, height * .39f);
                var guard = new CampusMeshDraft();
                Vector3 At(float angle, float r) => new Vector3(Mathf.Sin(angle) * r, Mathf.Cos(angle) * r, 0);
                for (int i = 0; i < 16; i++)
                {
                    float a = i * Mathf.PI / 8, b = a + Mathf.PI / 8;
                    guard.Quad(At(a, radius), At(a, radius * .82f), At(b, radius * .82f), At(b, radius), true);
                }
                FeatureMesh(housing, "Turbine rim", guard, foundation);
                var rotor = new GameObject("Windmill blades").transform;
                rotor.SetParent(housing, false);
                rotor.localPosition = Vector3.forward * -.025f;
                var blade = new CampusMeshDraft();
                for (int i = 0; i < 3; i++)
                {
                    float a = i * Mathf.PI * 2 / 3;
                    blade.Quad(At(a, radius * .16f), At(a - .55f, radius * .69f), At(a - .1f, radius * .83f),
                        At(a + .32f, radius * .63f), true);
                }
                FeatureMesh(rotor, "Three curved fan blades", blade, accent);
                var hub = new CampusMeshDraft();
                hub.Box(new Vector3(0, 0, -.075f), new Vector3(radius * .32f, radius * .32f, .10f));
                FeatureMesh(housing, "Porcelain axle cap", hub, enamel);
                return rotor;
            }

            private static void FeatureMesh(Transform parent, string name, CampusMeshDraft draft, Material material)
            {
                var mesh = draft.ToMesh(name);
                if (mesh.vertexCount > 0) RaceMesh(parent, name, mesh, material);
                else if (Application.isPlaying) Object.Destroy(mesh);
                else Object.DestroyImmediate(mesh);
            }
        }
    }
}
