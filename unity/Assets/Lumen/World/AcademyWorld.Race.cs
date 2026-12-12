using UnityEngine;
using UnityEngine.Rendering;

namespace Lumen.World
{
    public sealed class CloudRaceStage
    {
        public readonly GameObject Root;
        private readonly Renderer[] gateSignals, startLights;
        private readonly RaceBoxPresentation[] items;
        private readonly RaceTrackEffects trackEffects;
        private readonly Material signal, dimSignal, waitLight;
        private int lightStep = -1;

        internal CloudRaceStage(GameObject root, Renderer[] signals, Renderer[] countdown, RaceBoxPresentation[] pickups,
            Material lit, Material dim, Material waiting, RaceTrackEffects effects)
        {
            Root = root;
            gateSignals = signals;
            startLights = countdown;
            items = pickups;
            signal = lit;
            dimSignal = dim;
            waitLight = waiting;
            trackEffects = effects;
        }

        internal void PresentTrackFeatures(float raceTime, bool reducedMotion) => trackEffects.Present(raceTime, reducedMotion);

        internal void PresentTrackContact(RaceTrackFeedback cue, Vector3 position, Vector3 facing, bool reducedMotion) =>
            trackEffects.Contact(cue, position, facing, reducedMotion);

        public void ShowGate(int active)
        {
            for (int i = 0; i < gateSignals.Length; i++)
                gateSignals[i].sharedMaterial = i == active ? signal : dimSignal;
        }

        internal void PresentStartLights(float countdown)
        {
            int step = !float.IsFinite(countdown) || countdown <= 0 ? 0 : Mathf.Clamp(Mathf.CeilToInt(countdown), 1, 4);
            if (step == lightStep) return;
            lightStep = step;
            int litCount = step == 0 ? startLights.Length : Mathf.Max(0, startLights.Length - (step - 1) * 2);
            for (int i = 0; i < startLights.Length; i++)
                startLights[i].sharedMaterial = step == 0 ? signal : i < litCount ? waitLight : dimSignal;
        }

        public void SetItemVisible(int index, bool visible, bool? reducedMotion = null)
        {
            if (index >= 0 && index < items.Length && items[index]) items[index].SetAvailable(visible, reducedMotion);
        }

        public void CollectItem(int index, bool reducedMotion = false)
        {
            if (index >= 0 && index < items.Length && items[index]) items[index].Collect(reducedMotion);
        }
    }

    public static partial class AcademyWorld
    {
        public static CloudRaceStage BuildCloudRace(Transform parent, int trackIndex = 0) =>
            new Builder(false).CloudRace(parent, RaceTracks.Get(trackIndex));
        public static Transform BuildCloudKart(Transform parent, int index = 0) => new Builder(false).CloudKart(parent, KartCatalog.Get(index));

        private sealed partial class Builder
        {
            private sealed class CircuitMeshes
            {
                public Mesh Road, Edges, CurbChecks, LaneMarks, Shoulders, Reflectors, PadDeck, PadArrows, StartLight, StartDark;
            }

            private static readonly CircuitMeshes[] circuits = new CircuitMeshes[RaceTracks.Count];
            private static readonly Color CircuitNavy = new Color(.13f, .21f, .26f);
            private static readonly Color CircuitCopper = new Color(.96f, .57f, .25f);
            private static readonly Color CircuitAqua = new Color(.30f, .89f, .89f);
            private static readonly Color CircuitWhite = new Color(.97f, .93f, .78f);

            private readonly struct RacePalette
            {
                public readonly Color Ground, Cliff, Asphalt, Curb, Gate, Bright;

                public RacePalette(Color ground, Color cliff, Color asphalt, Color curb, Color gate, Color bright)
                {
                    Ground = ground;
                    Cliff = cliff;
                    Asphalt = asphalt;
                    Curb = curb;
                    Gate = gate;
                    Bright = bright;
                }
            }

            private static RacePalette PaletteFor(int index)
            {
                if (index == 1) return new RacePalette(new Color(.62f,.69f,.48f), new Color(.47f,.71f,.65f),
                    new Color(.12f,.27f,.31f), new Color(.97f,.67f,.37f), new Color(.11f,.33f,.36f), new Color(.96f,.92f,.77f));
                if (index == 2) return new RacePalette(new Color(.39f,.39f,.56f), new Color(.65f,.47f,.74f),
                    new Color(.17f,.16f,.28f), new Color(.75f,.57f,.95f), new Color(.22f,.18f,.34f), new Color(.93f,.86f,.99f));
                if (index == 3) return new RacePalette(new Color(.68f,.39f,.24f), new Color(.53f,.26f,.21f),
                    new Color(.25f,.17f,.16f), new Color(.97f,.63f,.28f), new Color(.18f,.29f,.30f), new Color(1f,.88f,.62f));
                return new RacePalette(new Color(.27f,.51f,.41f), new Color(.32f,.58f,.47f),
                    CircuitNavy, CircuitCopper, CircuitNavy, CircuitWhite);
            }

            public CloudRaceStage CloudRace(Transform parent, RaceTrack track)
            {
                var group = new GameObject(track.Name + " / circuit");
                group.transform.SetParent(parent, false);
                group.transform.position = track.Island;
                var palette = PaletteFor(track.Index);
                string materialKey = "circuit " + track.Index + " / ";
                Disc("Meadow", group.transform, Vector3.zero, track.IslandRadius, 1.3f, palette.Ground, true);
                IslandStonework(group.transform, track.IslandRadius, palette.Cliff);
                var mesh = PrepareCircuitMeshes(track);
                RaceMesh(group.transform, "Sweep of the road", mesh.Road, LumenMaterials.Get(materialKey + "asphalt", palette.Asphalt, .05f, .31f));
                RaceMesh(group.transform, "Race curb lines", mesh.Edges, LumenMaterials.Get(materialKey + "curb", palette.Curb, .24f, .49f, .24f));
                RaceMesh(group.transform, "Warm white curb checks", mesh.CurbChecks,
                    LumenMaterials.Get(materialKey + "curb check", palette.Bright, .06f, .41f));
                RaceMesh(group.transform, "Roadside shoulder panels", mesh.Shoulders,
                    LumenMaterials.Get(materialKey + "shoulder", Color.Lerp(palette.Asphalt, palette.Ground, .37f), .08f, .35f));
                RaceMesh(group.transform, "Inset road reflectors", mesh.Reflectors,
                    LumenMaterials.Get(materialKey + "reflector", palette.Bright, .08f, .48f, .31f));
                RaceMesh(group.transform, "Dashed driving line", mesh.LaneMarks, LumenMaterials.Get(materialKey + "lane paint",
                    Color.Lerp(palette.Asphalt, palette.Bright, .61f), 0, .29f));
                RaceMesh(group.transform, "Blue boost zones", mesh.PadDeck, LumenMaterials.Get("circuit pad", new Color(.11f,.54f,.62f), .12f, .58f, .27f));
                RaceMesh(group.transform, "Triple chevrons", mesh.PadArrows, LumenMaterials.Get("circuit pad arrows", CircuitAqua, .05f, .61f, .7f));
                RaceMesh(group.transform, "Start squares / white", mesh.StartLight, LumenMaterials.Get("circuit checker white", CircuitWhite));
                RaceMesh(group.transform, "Start squares / dark", mesh.StartDark, LumenMaterials.Get("circuit checker dark", new Color(.07f,.12f,.14f)));
                DrawRaceShortcuts(group.transform, track);

                var gateSignals = new Renderer[track.Gates.Length];
                var startLights = new Renderer[5];
                for (int i = 0; i < gateSignals.Length; i++)
                {
                    CloudRaceCourse.Mark mark = track.Gates[i];
                    var gate = new GameObject("Race gate " + i).transform;
                    gate.SetParent(group.transform, false);
                    gate.position = mark.Position;
                    gate.rotation = Quaternion.LookRotation(mark.Forward);
                    gateSignals[i] = BuildRaceGantry(gate, track, palette, i == 0 ? startLights : null);
                    string label = i switch
                    {
                        0 => "ŠTART / CIEĽ",
                        1 => "▼  TURBO",
                        2 => "▼  PRIĽNAVOSŤ",
                        _ => "▼  BOD " + i
                    };
                    WorldLabels.Create(group.transform, label,
                        mark.Position - group.transform.position + Vector3.up * (RaceGantryRoof(i == 0) + .68f), .88f, palette.Bright);
                }
                DressStartStand(group.transform, track, palette, materialKey);
                DressCircuit(group.transform, track, palette, materialKey);
                var trackEffects = DressRaceFeatures(group.transform, track, palette);
                var items = AddRaceItems(group.transform, track);
                return new CloudRaceStage(group, gateSignals, startLights, items,
                    LumenMaterials.Get("circuit next gate", CircuitAqua, 0, .52f, 1.05f),
                    LumenMaterials.Get("circuit passed gate", new Color(.26f,.38f,.41f), 0, .4f),
                    LumenMaterials.Get("circuit countdown lamp", new Color(1f,.40f,.15f), .08f, .56f, 1.34f), trackEffects);
            }

            public Transform CloudKart(Transform parent, KartSpec spec)
            {
                var model = new GameObject("Kart / " + spec.Name).transform;
                model.SetParent(parent, false);
                float axle = .54f;
                float track = .49f;
                float wheel = .50f;
                float rearLightZ = -.79f;
                Color paint = spec.Paint;
                Color trim = spec.Trim;
                switch (spec.Index)
                {
                    case 1:
                        // Narrow open chassis with two swept rails and a tall air scoop.
                        axle = .60f; track = .44f; wheel = .43f;
                        Shape("Poryv open frame", PrimitiveType.Cube, model, new Vector3(0,.27f,.02f), new Vector3(.60f,.17f,1.58f), CircuitNavy, false, .35f);
                        for (int side = -1; side <= 1; side += 2)
                        {
                            var rail = Shape("Poryv sweep rail", PrimitiveType.Capsule, model,
                                new Vector3(side * .32f,.34f,.05f), new Vector3(.17f,.66f,.19f), paint, false, .27f);
                            rail.transform.localRotation = Quaternion.Euler(90,0,side * 8);
                        }
                        Shape("Poryv pointed nose", PrimitiveType.Sphere, model, new Vector3(0,.34f,.68f), new Vector3(.35f,.27f,.57f), trim, false, .24f);
                        Shape("Poryv intake scoop", PrimitiveType.Cube, model, new Vector3(0,.56f,-.63f), new Vector3(.37f,.46f,.26f), paint, false, .26f);
                        Shape("Poryv intake mouth", PrimitiveType.Cube, model, new Vector3(0,.68f,-.49f), new Vector3(.24f,.14f,.035f), CircuitNavy, false);
                        break;
                    case 2:
                        // Low armour, chunky tyres and exposed exhaust stacks.
                        axle = .55f; track = .57f; wheel = .57f; rearLightZ = -.84f;
                        Shape("Hrom armoured tub", PrimitiveType.Cube, model, new Vector3(0,.38f,0), new Vector3(1.10f,.42f,1.65f), paint, false, .35f);
                        Shape("Hrom front bumper", PrimitiveType.Cube, model, new Vector3(0,.34f,.89f), new Vector3(1.17f,.17f,.18f), trim, false, .38f);
                        Shape("Hrom bonnet", PrimitiveType.Cube, model, new Vector3(0,.63f,.50f), new Vector3(.72f,.17f,.55f), CircuitNavy, false, .31f);
                        for (int side = -1; side <= 1; side += 2)
                        {
                            Shape("Hrom vertical exhaust", PrimitiveType.Cylinder, model,
                                new Vector3(side * .40f,.59f,-.57f), new Vector3(.17f,.28f,.17f), trim, false, .39f);
                            Shape("Hrom protective rail", PrimitiveType.Cube, model,
                                new Vector3(side * .59f,.35f,0), new Vector3(.10f,.18f,.50f), CircuitNavy, false, .31f);
                        }
                        break;
                    case 3:
                        // A smooth electric shell, swept light blades and a long central spine.
                        axle = .58f; track = .49f; wheel = .47f; rearLightZ = -.89f;
                        Shape("Blesk teardrop shell", PrimitiveType.Sphere, model, new Vector3(0,.39f,.08f), new Vector3(1.01f,.47f,1.95f), paint, false, .37f, .59f);
                        Shape("Blesk electrical spine", PrimitiveType.Cube, model, new Vector3(0,.60f,.49f), new Vector3(.075f,.055f,.65f), trim, false, 0, .50f, .76f);
                        for (int side = -1; side <= 1; side += 2)
                        {
                            var blade = Shape("Blesk swept tail blade", PrimitiveType.Cube, model,
                                new Vector3(side * .41f,.55f,-.58f), new Vector3(.10f,.24f,.55f), paint, false, .35f);
                            blade.transform.localRotation = Quaternion.Euler(-16,side * 19,side * 19);
                            Shape("Blesk blade light", PrimitiveType.Cube, blade.transform,
                                new Vector3(0,.40f,0), new Vector3(.65f,.22f,.91f), trim, false, 0, .54f, .85f);
                        }
                        break;
                    default:
                        Shape("Medené krídlo chassis", PrimitiveType.Cube, model, new Vector3(0,.31f,0), new Vector3(.87f,.29f,1.54f), CircuitNavy, false, .35f);
                        Shape("Medené krídlo rear wing", PrimitiveType.Cube, model, new Vector3(0,.60f,-.63f), new Vector3(1.1f,.11f,.24f), paint, false, .28f);
                        var nose = Shape("Medené krídlo fairing", PrimitiveType.Capsule, model, new Vector3(0,.42f,.51f), new Vector3(.63f,.42f,.46f), paint, false, .31f);
                        nose.transform.localRotation = Quaternion.Euler(90,0,0);
                        Shape("Medené krídlo front bar", PrimitiveType.Cube, model, new Vector3(0,.28f,.88f), new Vector3(.98f,.14f,.14f), paint, false, .31f);
                        Shape("Medené krídlo pinstripe", PrimitiveType.Cube, model, new Vector3(0,.668f,-.63f), new Vector3(.93f,.03f,.05f), trim, false);
                        break;
                }
                Shape("Kart pilot jacket", PrimitiveType.Capsule, model, new Vector3(0,.65f,-.17f), new Vector3(.49f,.38f,.45f), CircuitNavy, false);
                Shape("Kart pilot helmet", PrimitiveType.Sphere, model, new Vector3(0,1.07f,-.11f), new Vector3(.51f,.49f,.56f), paint, false, .24f);
                Shape("Kart pilot visor", PrimitiveType.Sphere, model, new Vector3(0,1.06f,.092f), new Vector3(.43f,.21f,.18f), CircuitNavy, false, .37f, .79f);
                Shape("Kart rear light", PrimitiveType.Cube, model, new Vector3(0,.35f,rearLightZ), new Vector3(.34f,.10f,.06f), trim, false, 0, .62f, .88f);
                DetailKartBody(model, spec, rearLightZ);
                for (int side = -1; side <= 1; side += 2)
                    for (int row = -1; row <= 1; row += 2)
                    {
                        Vector3 hub = new Vector3(side * track,wheel * .5f + .01f,row * axle);
                        var tyre = Shape("Kart rubber tyre", PrimitiveType.Cylinder, model, hub,
                            new Vector3(wheel,.13f,wheel), new Color(.07f,.10f,.12f), false);
                        tyre.transform.localRotation = Quaternion.Euler(0,0,90);
                        var rim = Shape("Kart wheel hub", PrimitiveType.Cylinder, model, hub + Vector3.right * side * .14f,
                            new Vector3(wheel * .54f,.027f,wheel * .54f), trim, false, .38f);
                        rim.transform.localRotation = Quaternion.Euler(0,0,90);
                    }
                var wake = new GameObject("Turbo wake").transform;
                wake.SetParent(model, false);
                wake.localPosition = new Vector3(0, .33f, -.86f);
                var drift = new GameObject("Drift sparks").transform;
                drift.SetParent(model, false);
                for (int side = -1; side <= 1; side += 2)
                {
                    var jet = Shape("Turbo jet", PrimitiveType.Capsule, wake,
                        new Vector3(side * .22f, 0, -.27f), new Vector3(.15f, .44f, .14f),
                        trim, false, 0, .36f, 1.2f);
                    jet.transform.localRotation = Quaternion.Euler(90, 0, 0);
                    var spark = Shape("Skid streak", PrimitiveType.Cube, drift,
                        new Vector3(side * track, .09f, -.76f), new Vector3(.10f, .035f, .52f),
                        trim, false, 0, .36f, .9f);
                    spark.transform.localRotation = Quaternion.Euler(0, side * 12f, 0);
                }
                wake.gameObject.SetActive(false);
                drift.gameObject.SetActive(false);
                return model;
            }

            private static void RaceMesh(Transform parent, string name, Mesh mesh, Material material)
            {
                var obj = new GameObject(name); obj.transform.SetParent(parent, false);
                obj.AddComponent<MeshFilter>().sharedMesh = mesh;
                var renderer = obj.AddComponent<MeshRenderer>(); renderer.sharedMaterial = material;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
            }

            private static CircuitMeshes PrepareCircuitMeshes(RaceTrack track)
            {
                if (circuits[track.Index] != null) return circuits[track.Index];
                var road = new CampusMeshDraft(); var curb = new CampusMeshDraft(); var lane = new CampusMeshDraft();
                var curbChecks = new CampusMeshDraft(); var shoulder = new CampusMeshDraft(); var reflectors = new CampusMeshDraft();
                var padDeck = new CampusMeshDraft(); var arrows = new CampusMeshDraft();
                var light = new CampusMeshDraft(); var dark = new CampusMeshDraft();
                CloudRaceCourse.Mark[] line = track.Line;
                Vector3 origin = track.Island;
                float width = track.RoadHalfWidth;
                for (int i = 0; i < line.Length; i++)
                {
                    CloudRaceCourse.Mark a = line[i], b = line[(i + 1) % line.Length];
                    Ribbon(road, origin, a, b, -width, width, .033f);
                    Ribbon(curb, origin, a, b, -width, -width + .20f, .053f);
                    Ribbon(curb, origin, a, b, width - .20f, width, .053f);
                    Ribbon(shoulder, origin, a, b, -width - .50f, -width, .038f);
                    Ribbon(shoulder, origin, a, b, width, width + .50f, .038f);
                    if (i % 4 < 2)
                    {
                        Ribbon(curbChecks, origin, a, b, -width + .015f, -width + .195f, .057f);
                        Ribbon(curbChecks, origin, a, b, width - .195f, width - .015f, .057f);
                    }
                    if (i % 5 == 0)
                        for (int side = -1; side <= 1; side += 2)
                            Tile(reflectors, origin, a, side * (width + .35f) - .095f, side * (width + .35f) + .095f,
                                -.25f, .25f, .060f);
                    if (i % 4 < 2 && i > 2 && i < line.Length - 3)
                        Ribbon(lane, origin, a, b, -.05f, .05f, .059f);
                }
                foreach (CloudRaceCourse.Mark pad in track.Pads)
                {
                    Tile(padDeck, origin, pad, -.95f, .95f, -1.2f, 1.2f, .063f);
                    for (int i = -1; i <= 1; i++)
                    {
                        float z = i * .62f;
                        arrows.Quad(At(origin,pad,-.62f,z-.10f,.080f), At(origin,pad,-.62f,z+.07f,.080f),
                            At(origin,pad,0,z+.36f,.080f), At(origin,pad,0,z+.19f,.080f));
                        arrows.Quad(At(origin,pad,0,z+.19f,.080f), At(origin,pad,0,z+.36f,.080f),
                            At(origin,pad,.62f,z+.07f,.080f), At(origin,pad,.62f,z-.10f,.080f));
                    }
                }
                for (int column = 0; column < 12; column++)
                    for (int row = 0; row < 2; row++)
                        Tile((column + row) % 2 == 0 ? light : dark, origin, track.Gates[0],
                            (column / 12f - .5f) * width * 1.85f, ((column + 1) / 12f - .5f) * width * 1.85f,
                            -.48f + row * .48f, row * .48f, .066f);

                return circuits[track.Index] = new CircuitMeshes
                {
                    Road = road.ToMesh(track.Name + " road"), Edges = curb.ToMesh(track.Name + " curbs"),
                    CurbChecks = curbChecks.ToMesh(track.Name + " curb checks"), LaneMarks = lane.ToMesh(track.Name + " lane paint"),
                    Shoulders = shoulder.ToMesh(track.Name + " shoulders"), Reflectors = reflectors.ToMesh(track.Name + " reflectors"),
                    PadDeck = padDeck.ToMesh(track.Name + " boost surfaces"),
                    PadArrows = arrows.ToMesh(track.Name + " boost chevrons"),
                    StartLight = light.ToMesh(track.Name + " cream checks"), StartDark = dark.ToMesh(track.Name + " dark checks")
                };
            }

            private static Vector3 At(Vector3 origin, CloudRaceCourse.Mark mark, float right, float forward, float height) =>
                mark.Position - origin + mark.Right * right + mark.Forward * forward + Vector3.up * height;

            private static void Ribbon(CampusMeshDraft draft, Vector3 origin, CloudRaceCourse.Mark a, CloudRaceCourse.Mark b,
                float left, float right, float height) =>
                draft.Quad(At(origin,a,left,0,height), At(origin,b,left,0,height), At(origin,b,right,0,height), At(origin,a,right,0,height));

            private static void Tile(CampusMeshDraft draft, Vector3 origin, CloudRaceCourse.Mark mark, float left, float right,
                float front, float back, float height) =>
                draft.Quad(At(origin,mark,left,front,height), At(origin,mark,left,back,height), At(origin,mark,right,back,height), At(origin,mark,right,front,height));
        }
    }
}
