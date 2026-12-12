using UnityEngine;

namespace Lumen.World
{
    public static partial class AcademyWorld
    {
        private sealed partial class Builder
        {
            private static Mesh coastalRipples;
            private static readonly Mesh[] kartArmor = new Mesh[KartCatalog.Count];
            private static readonly Mesh[] kartMetal = new Mesh[KartCatalog.Count];
            private static readonly Mesh[] kartLamps = new Mesh[KartCatalog.Count];
            private static float RaceGantryRoof(bool start) => start ? 6.85f : 6.55f;

            private Renderer BuildRaceGantry(Transform gate, RaceTrack track, RacePalette palette, Renderer[] startLights)
            {
                var structure = new CampusMeshDraft();
                var enamel = new CampusMeshDraft();
                var metal = new CampusMeshDraft();
                var optic = new CampusMeshDraft();
                bool start = startLights != null;
                float edge = track.RoadHalfWidth + .89f;
                // The chase pivot plus the boosted camera offset sits just above five metres.
                // Keep the crossbeam and its braces above that envelope throughout the pass.
                float roof = RaceGantryRoof(start);
                float depth = start ? 1.18f : .68f;
                for (int side = -1; side <= 1; side += 2)
                {
                    float x = side * edge;
                    structure.Box(new Vector3(x, .18f, 0), new Vector3(.81f, .36f, depth + .15f));
                    structure.Box(new Vector3(x, (roof + .26f) * .5f, 0), new Vector3(.54f, roof - .26f, depth));
                    enamel.Box(new Vector3(x, 1.04f, -depth * .5f - .027f), new Vector3(.55f, 1.05f, .086f));
                    metal.Box(new Vector3(x, roof - .51f, -depth * .5f - .044f), new Vector3(.45f, .18f, .11f));
                    for (int i = 0; i < 3; i++)
                        metal.Box(new Vector3(x, .75f + i * .24f, depth * .5f + .019f), new Vector3(.57f, .055f, .055f));

                    Vector3 low = new Vector3(x - side * .23f, roof - 1.03f, -depth * .51f);
                    Vector3 high = new Vector3(x - side * .97f, roof - .28f, -depth * .51f);
                    Beam(enamel, low, high, .26f, depth);
                    Beam(optic, low + Vector3.back * .07f, high + Vector3.back * .07f, .071f, .055f);
                }
                structure.Box(new Vector3(0, roof, 0), new Vector3(edge * 2 + .65f, start ? .67f : .46f, depth));
                metal.Box(new Vector3(0, roof + (start ? .33f : .22f), 0), new Vector3(edge * 2 + .34f, .073f, depth + .04f));
                if (start)
                {
                    for (int i = 0; i < startLights.Length; i++)
                    {
                        float x = i < 3 ? -edge : edge;
                        float y = 1.86f + (i % 3) * .43f;
                        structure.Box(new Vector3(x, y, -.63f), new Vector3(.50f, .36f, .21f));
                        startLights[i] = Shape("Countdown lamp " + (i + 1), PrimitiveType.Cube, gate,
                            new Vector3(x, y, -.76f), new Vector3(.36f, .25f, .085f),
                            palette.Gate, false).GetComponent<Renderer>();
                    }
                }
                string key = "race gantry / " + track.Index;
                var owner = gate.gameObject.AddComponent<CampusAmbientMotion>();
                DressMesh(gate, "Forged gantry", structure.ToMesh("Race gantry / structure"), owner,
                    LumenMaterials.Get(key + " structure", palette.Gate, .34f, .56f));
                DressMesh(gate, "Enamel corner braces", enamel.ToMesh("Race gantry / enamel"), owner,
                    LumenMaterials.Get(key + " enamel", palette.Curb, .25f, .57f));
                DressMesh(gate, "Machined trim", metal.ToMesh("Race gantry / trim"), owner,
                    LumenMaterials.Get(key + " trim", palette.Bright, .31f, .60f));
                DressMesh(gate, "Side guidance", optic.ToMesh("Race gantry / guidance"), owner,
                    LumenMaterials.Get(key + " guide", palette.Bright, .07f, .54f, .34f));
                return Shape("Gate direction strip", PrimitiveType.Cube, gate, new Vector3(0, roof, -depth * .5f - .052f),
                    new Vector3(edge * 2 - 1.27f, .13f, .064f), CircuitAqua, false).GetComponent<Renderer>();
            }

            private void DressStartStand(Transform parent, RaceTrack track, RacePalette palette, string key)
            {
                var start = track.Gates[0];
                float inland = Vector3.Dot(track.Island - start.Position, start.Right) >= 0 ? 1 : -1;
                Vector3 position = start.Position + start.Right * inland * (track.RoadHalfWidth + 5.3f) + start.Forward * 1.4f;
                if (track.NearShortcut(position, 4.6f)) return;
                var stand = new GameObject("Start grandstand").transform;
                stand.SetParent(parent, false);
                stand.position = position;
                stand.rotation = Quaternion.LookRotation(-inland * start.Right);
                var owner = stand.gameObject.AddComponent<CampusAmbientMotion>();
                var structure = new CampusMeshDraft();
                var seats = new CampusMeshDraft();
                var canopy = new CampusMeshDraft();
                var trim = new CampusMeshDraft();
                for (int step = 0; step < 4; step++)
                {
                    float y = .21f + step * .37f, z = 1.04f - step * .73f;
                    structure.Box(new Vector3(0, y * .55f, z), new Vector3(8.6f, y * 1.1f, .76f));
                    seats.Box(new Vector3(0, y * 1.1f + .07f, z), new Vector3(8.38f, .14f, .58f));
                    for (int post = -3; post <= 3; post++)
                        trim.Box(new Vector3(post * 1.20f, y * 1.1f + .19f, z - .25f), new Vector3(.055f, .25f, .13f));
                }
                for (int side = -1; side <= 1; side += 2)
                {
                    structure.Box(new Vector3(side * 4.12f, 1.77f, -1.64f), new Vector3(.22f, 3.54f, .27f));
                    structure.Box(new Vector3(side * 3.54f, 1.54f, .30f), new Vector3(.13f, 3.08f, .18f));
                }
                canopy.Quad(new Vector3(-4.74f,3.65f,-1.87f), new Vector3(-4.32f,3.22f,1.11f),
                    new Vector3(4.32f,3.22f,1.11f), new Vector3(4.74f,3.65f,-1.87f), true);
                trim.Box(new Vector3(0,3.22f,1.12f), new Vector3(8.64f,.13f,.17f));
                trim.Box(new Vector3(0,3.62f,-1.84f), new Vector3(9.37f,.13f,.23f));
                DressMesh(stand, "Tiered sandstone footing", structure.ToMesh("Race stands / body"), owner,
                    LumenMaterials.GetSurface("stone", palette.Gate, smoothness: .35f));
                DressMesh(stand, "Grandstand racing colors", seats.ToMesh("Race stands / seats"), owner,
                    LumenMaterials.Get(key + " seats", Color.Lerp(palette.Gate, palette.Curb, .58f), .05f, .32f));
                DressMesh(stand, "Grandstand sailcloth", canopy.ToMesh("Race stands / roof"), owner,
                    LumenMaterials.Get(key + " sail", palette.Curb, 0, .35f));
                DressMesh(stand, "Grandstand signal bars", trim.ToMesh("Race stands / trim"), owner,
                    LumenMaterials.Get(key + " stand rails", palette.Bright, .31f, .57f));
            }

            private static void Beam(CampusMeshDraft draft, Vector3 from, Vector3 to, float thickness, float depth)
            {
                Vector3 side = Vector3.Cross(Vector3.forward, (to - from).normalized) * (thickness * .5f);
                Vector3 near = Vector3.back * (depth * .5f), far = -near;
                draft.Quad(from - side + near, from + side + near, to + side + near, to - side + near, true);
                draft.Quad(from + side + near, from + side + far, to + side + far, to + side + near, true);
                draft.Quad(from - side + near, to - side + near, to - side + far, from - side + far, true);
            }

            private static void DetailKartBody(Transform model, KartSpec spec, float rearLight)
            {
                int index = spec.Index;
                if (!kartArmor[index])
                {
                    float bumper = index == 2 ? .51f : .40f;
                    float bonnet = index == 1 ? .46f : index == 2 ? .73f : .56f;
                    var armor = new CampusMeshDraft();
                    var metal = new CampusMeshDraft();
                    var lamps = new CampusMeshDraft();
                    for (int side = -1; side <= 1; side += 2)
                    {
                        float x = side * bumper;
                        armor.Box(new Vector3(x * .64f,.34f,.83f), new Vector3(.25f,.13f,.23f));
                        armor.Box(new Vector3(x,.41f,-.06f), new Vector3(.12f,.22f,.66f));
                        metal.Box(new Vector3(x,.465f,-.11f), new Vector3(.124f,.043f,.48f));
                        metal.Box(new Vector3(x * .87f,.34f,rearLight - .065f), new Vector3(.19f,.17f,.17f));
                        metal.Box(new Vector3(x * .39f,bonnet,.60f), new Vector3(.042f,.025f,.31f));
                        for (int fin = 0; fin < 3; fin++)
                            metal.Box(new Vector3(x * .59f,.30f + fin * .045f,.948f), new Vector3(.18f,.020f,.038f));
                        lamps.Box(new Vector3(x * .67f,.39f,.951f), new Vector3(.195f,.048f,.058f));
                        lamps.Box(new Vector3(x * .94f,.38f,rearLight - .163f), new Vector3(.17f,.047f,.035f));
                        lamps.Box(new Vector3(x,.42f,-.12f), new Vector3(.13f,.042f,.38f));
                    }
                    kartArmor[index] = armor.ToMesh("Kart / fenders and sill");
                    kartMetal[index] = metal.ToMesh("Kart / cooling vents and trim");
                    kartLamps[index] = lamps.ToMesh("Kart / running lights");
                }
                RaceMesh(model, "Front and sill plating", kartArmor[index],
                    LumenMaterials.Get("kart plating / " + index, Color.Lerp(spec.Paint, CircuitNavy, .24f), .30f, .51f));
                RaceMesh(model, "Cooling grille and skirts", kartMetal[index],
                    LumenMaterials.Get("kart grilles / " + index, Color.Lerp(spec.Trim, CircuitNavy, .67f), .49f, .59f));
                RaceMesh(model, "Headlamps and running lights", kartLamps[index],
                    LumenMaterials.Get("kart lamps / " + index, spec.Trim, .12f, .67f, .54f));
            }

            private void DressCircuit(Transform parent, RaceTrack track, RacePalette palette, string materialKey)
            {
                var scenery = new GameObject("Circuit landmarks").transform;
                scenery.SetParent(parent, false);
                scenery.localScale = new Vector3(track.SceneryScale, 1, track.SceneryScale);
                var motion = scenery.gameObject.AddComponent<CampusAmbientMotion>();
                BuildCircuitLandmark(scenery, track, palette, materialKey, motion);
                if (track.Index == 1) DressTidePass(scenery, palette, materialKey, motion);
                else if (track.Index == 2) DressCrystalRidge(scenery, palette, materialKey, motion);
                else if (track.Index == 3) DressWindCanyon(scenery, track, palette, materialKey, motion);
                else
                {
                    for (int i = 0; i < 5; i++)
                        Shape("Infield ring bollard", PrimitiveType.Cylinder, scenery,
                            new Vector3(-4 + i * 2f,.35f,.1f), new Vector3(.22f,.35f,.22f), palette.Curb, false, .35f);
                    var rock = new CampusMeshDraft();
                    rock.Rock(new Vector3(-9,.04f,0), new Vector3(.8f,.65f,1), .42f);
                    rock.Rock(new Vector3(8,.04f,-1), new Vector3(.62f,.50f,.82f), .73f);
                    DressMesh(scenery, "Infield limestone", rock.ToMesh("Cloud Circuit / infield limestone"), motion,
                        LumenMaterials.GetSurface("stone", palette.Cliff, smoothness: .23f));
                    AddRaceFlags(scenery, palette, materialKey, motion, new Vector3(-6,0,3), new Vector3(6,0,-3));
                }
            }

            private static void BuildCircuitLandmark(Transform scenery, RaceTrack track, RacePalette palette, string key, CampusAmbientMotion owner)
            {
                int circuit = track.Index;
                Vector3 position = circuit switch
                {
                    1 => new Vector3(-8,0,-4),
                    2 => new Vector3(.6f,0,-1.2f),
                    3 => new Vector3(-9,0,4),
                    _ => new Vector3(1.9f,0,-1.6f)
                };
                // Prisms and moving tips may be wide. Keep the fixture away from every drivable branch.
                float clearance = track.SceneryScale * (circuit == 3 ? 3.2f : 2.65f);
                if (track.NearShortcut(scenery.TransformPoint(position), clearance))
                {
                    Vector3 shift = new Vector3(circuit == 1 || circuit == 3 ? -4 : 4, 0, 3.6f);
                    position += shift;
                    if (track.NearShortcut(scenery.TransformPoint(position), clearance))
                    {
                        position -= 2 * shift;
                        if (track.NearShortcut(scenery.TransformPoint(position), clearance)) return;
                    }
                }
                var landmark = new GameObject(circuit switch
                {
                    1 => "Coastal lighthouse",
                    2 => "Amethyst survey ring",
                    3 => "Canyon wind collector",
                    _ => "Cloud Circuit observatory"
                }).transform;
                landmark.SetParent(scenery, false);
                landmark.localPosition = position;
                var body = new CampusMeshDraft();
                var trim = new CampusMeshDraft();
                var signal = new CampusMeshDraft();
                var moving = new CampusMeshDraft();
                Vector3 pivot;
                Vector3 axis;
                float speed;

                switch (circuit)
                {
                    case 1:
                        // Terraced limestone and stacked painted bands make the tower readable from the coastal straight.
                        Prism(body, 0, .48f, 1.78f, 1.60f);
                        Prism(trim, .48f, .70f, 1.36f, 1.27f);
                        for (int band = 0; band < 7; band++)
                        {
                            float low = .70f + band * .65f, radius = 1.06f - band * .064f;
                            Prism(band % 2 == 0 ? body : trim, low, low + .65f, radius, radius - .064f);
                        }
                        Prism(trim, 5.25f, 5.43f, .76f, .76f);
                        Prism(signal, 5.43f, 6.28f, .50f, .50f);
                        Prism(body, 6.28f, 6.86f, .77f, .13f);
                        pivot = new Vector3(0,5.85f,0);
                        axis = Vector3.up;
                        speed = 36f;
                        moving.Box(Vector3.forward * .56f, new Vector3(.78f,.12f,.12f));
                        moving.Box(Vector3.back * .56f, new Vector3(.78f,.12f,.12f));
                        break;
                    case 2:
                        Prism(body, 0, .63f, 2.33f, 1.85f);
                        Prism(trim, .63f, .83f, 1.56f, 1.48f);
                        for (int side = -1; side <= 1; side += 2)
                        {
                            Vector3 basePoint = new Vector3(side * 1.67f,.64f,0);
                            Beam(body, basePoint, new Vector3(side * 1.36f,4.42f,0), .48f,.65f);
                            Beam(trim, basePoint + Vector3.back * .43f, new Vector3(side * 1.36f,4.42f,-.43f), .19f,.18f);
                            signal.Rock(basePoint + Vector3.back * .60f, new Vector3(.32f,1.14f,.38f), .39f);
                        }
                        pivot = new Vector3(0,4.70f,0);
                        axis = Vector3.up;
                        speed = 20f;
                        Ring(moving, 2.20f, 1.88f, -.13f);
                        Ring(moving, 2.04f, 1.96f, .15f);
                        moving.Rock(Vector3.down * .31f, new Vector3(.53f,1.55f,.53f), .34f);
                        break;
                    case 3:
                        Prism(body, 0, .68f, 2.1f, 1.4f);
                        for (int side = -1; side <= 1; side += 2)
                        {
                            Beam(body, new Vector3(side * 1.15f,.62f,0), new Vector3(side * .44f,5.95f,0), .49f,.70f);
                            Beam(trim, new Vector3(side * 1.15f,.67f,-.43f), new Vector3(side * .44f,5.81f,-.43f), .12f,.08f);
                        }
                        body.Box(new Vector3(0,5.1f,0), new Vector3(1.05f,.85f,.64f));
                        signal.Box(new Vector3(0,5.1f,-.36f), new Vector3(.65f,.32f,.12f));
                        pivot = new Vector3(0,5.1f,-.47f);
                        axis = Vector3.forward;
                        speed = 52f;
                        Ring(moving, 2.68f, 2.49f, -.02f);
                        for (int blade = 0; blade < 5; blade++)
                        {
                            Quaternion angle = Quaternion.AngleAxis(blade * 72f, Vector3.forward);
                            moving.Quad(angle * new Vector3(-.12f,.30f,0), angle * new Vector3(.17f,.43f,0),
                                angle * new Vector3(.27f,2.58f,0), angle * new Vector3(-.32f,2.46f,0), true);
                        }
                        break;
                    default:
                        Prism(body, 0, .62f, 2.15f, 1.73f);
                        Prism(trim, .62f, .93f, 1.77f, 1.42f);
                        Prism(body, .93f, 3.47f, 1.23f, .95f);
                        Prism(signal, 3.47f, 3.94f, 1.07f, .98f);
                        Prism(body, 3.94f, 4.13f, 1.39f, 1.29f);
                        Prism(trim, 4.13f, 4.68f, 1.29f, .73f);
                        pivot = new Vector3(0,5.74f,0);
                        axis = Vector3.up;
                        speed = 26f;
                        Ring(moving, 1.46f, 1.32f, 0);
                        Ring(moving, 1.52f, 1.47f, -.13f);
                        moving.Box(Vector3.zero, new Vector3(.11f,1.96f,.12f));
                        moving.Rock(Vector3.zero, new Vector3(.41f,.89f,.41f), .38f);
                        break;
                }
                DressMesh(landmark, "Landmark stonework", body.ToMesh("Circuit landmark / body"), owner,
                    LumenMaterials.GetSurface("stone", circuit == 1 ? palette.Bright : palette.Gate, smoothness: .31f));
                DressMesh(landmark, "Landmark colors", trim.ToMesh("Circuit landmark / trim"), owner,
                    LumenMaterials.Get(key + " landmark trim", palette.Curb, .26f, .51f));
                DressMesh(landmark, "Landmark glass", signal.ToMesh("Circuit landmark / optics"), owner,
                    LumenMaterials.Get(key + " landmark glass", circuit == 2 ? new Color(.37f,.79f,.94f) : CircuitAqua, .19f, .65f, .39f));
                var assembly = new GameObject("Moving landmark centerpiece").transform;
                assembly.SetParent(landmark, false);
                assembly.localPosition = pivot;
                DressMesh(assembly, "Rotating circuit emblem", moving.ToMesh("Circuit landmark / moving emblem"), owner,
                    LumenMaterials.Get(key + " landmark emblem", circuit == 2 ? palette.Curb : palette.Bright, .25f, .65f, .53f));
                assembly.gameObject.AddComponent<RaceLandmarkMotion>().Configure(axis, speed);
            }

            private static void Prism(CampusMeshDraft draft, float low, float high, float baseRadius, float topRadius)
            {
                for (int face = 0; face < 8; face++)
                {
                    float a = (face + .5f) * Mathf.PI / 4, b = (face + 1.5f) * Mathf.PI / 4;
                    Vector3 first = new Vector3(Mathf.Sin(a),0,Mathf.Cos(a));
                    Vector3 next = new Vector3(Mathf.Sin(b),0,Mathf.Cos(b));
                    Vector3 topA = first * topRadius + Vector3.up * high, topB = next * topRadius + Vector3.up * high;
                    draft.Quad(first * baseRadius + Vector3.up * low, next * baseRadius + Vector3.up * low, topB, topA);
                    draft.Triangle(Vector3.up * high, topA, topB);
                }
            }

            private static void Ring(CampusMeshDraft draft, float outer, float inner, float z)
            {
                const int segments = 32;
                for (int i = 0; i < segments; i++)
                {
                    float a = i * Mathf.PI * 2 / segments, b = (i + 1) * Mathf.PI * 2 / segments;
                    Vector3 first = new Vector3(Mathf.Cos(a),Mathf.Sin(a),0);
                    Vector3 next = new Vector3(Mathf.Cos(b),Mathf.Sin(b),0);
                    Vector3 depth = Vector3.forward * z;
                    draft.Quad(first * inner + depth, first * outer + depth, next * outer + depth, next * inner + depth, true);
                }
            }

            private void DressWindCanyon(Transform scenery, RaceTrack track, RacePalette palette, string materialKey, CampusAmbientMotion motion)
            {
                var sandstone = new CampusMeshDraft();
                var strata = new CampusMeshDraft();
                Vector2[] towers =
                {
                    new Vector2(24,5), new Vector2(24,8), new Vector2(21,11),
                    new Vector2(-19,9), new Vector2(-21,6), new Vector2(-19,2),
                    new Vector2(-12,-4), new Vector2(-9,-6), new Vector2(2,7), new Vector2(4,10)
                };
                for (int i = 0; i < towers.Length; i++)
                {
                    var position = new Vector3(towers[i].x,.06f,towers[i].y);
                    float height = 2.35f + (i % 4) * 1.08f;
                    float phase = i * .83f;
                    sandstone.Rock(position, new Vector3(1.35f, height, 1.18f), phase);
                    sandstone.Rock(position + new Vector3(1.4f,0,-.8f), new Vector3(.71f,height * .48f,.66f), phase + .4f);
                    strata.Rock(position + Vector3.up * (height * .27f), new Vector3(1.43f,.19f,1.25f), phase);
                    strata.Rock(position + Vector3.up * (height * .51f), new Vector3(1.27f,.16f,1.1f), phase);
                }
                DressMesh(scenery, "Sandstone spires", sandstone.ToMesh("Wind Canyon / sandstone"), motion,
                    LumenMaterials.GetSurface("stone", new Color(.79f,.41f,.25f), smoothness: .19f));
                DressMesh(scenery, "Copper-red sandstone strata", strata.ToMesh("Wind Canyon / strata"), motion,
                    LumenMaterials.Get(materialKey + "strata", new Color(.43f,.21f,.20f), 0, .30f));

                var fanBank = track.Gates[2];
                var rotors = new Transform[3];
                for (int i = 0; i < rotors.Length; i++)
                {
                    Vector3 world = fanBank.Position - fanBank.Right * (9.4f + i * .85f) + fanBank.Forward * ((i - 1) * 4.8f);
                    float clearance = track.SceneryScale * 1.3f;
                    if (track.NearShortcut(world, clearance))
                    {
                        world -= fanBank.Right * 3.2f;
                        if (track.NearShortcut(world, clearance)) continue;
                    }
                    var collector = new GameObject("Wind collector").transform;
                    collector.SetParent(scenery, false);
                    collector.localPosition = scenery.InverseTransformPoint(world);
                    collector.localRotation = Quaternion.LookRotation(fanBank.Right);
                    float height = 3.2f + .26f * i;
                    Shape("Collector foot", PrimitiveType.Cylinder, collector, new Vector3(0,.15f,0),
                        new Vector3(.72f,.15f,.72f), palette.Gate, false);
                    Shape("Collector mast", PrimitiveType.Cube, collector, Vector3.up * (height / 2),
                        new Vector3(.16f,height,.22f), palette.Gate, false, .35f);
                    Shape("Collector beacon", PrimitiveType.Sphere, collector, Vector3.up * (height + .32f),
                        Vector3.one * .20f, palette.Bright, false, .1f, .6f, .8f);
                    var rotor = new GameObject("Collector rotor").transform;
                    rotor.SetParent(collector, false);
                    rotor.localPosition = new Vector3(0,height,.14f);
                    for (int blade = 0; blade < 3; blade++)
                    {
                        Quaternion angle = Quaternion.Euler(0,0,blade * 120);
                        var mesh = Shape("Copper rotor blade", PrimitiveType.Cube, rotor, angle * new Vector3(0,.52f,0),
                            new Vector3(.17f,.9f,.12f), palette.Curb, false, .28f);
                        mesh.transform.localRotation = angle * Quaternion.Euler(0,0,-9);
                    }
                    Shape("Collector hub", PrimitiveType.Sphere, rotor, Vector3.zero, Vector3.one * .32f,
                        palette.Gate, false, .3f, .5f);
                    rotors[i] = rotor;
                }
                scenery.gameObject.AddComponent<WindCanyonRotors>().Configure(rotors);
                AddRaceFlags(scenery, palette, materialKey, motion, new Vector3(-5,0,-12), new Vector3(4,0,15));
                var start = track.Gates[0];
                WorldLabels.Create(scenery, "VETERNÝ KAŇON",
                    scenery.InverseTransformPoint(start.Position + start.Right * 6.3f + Vector3.up * 1.7f), .74f, palette.Bright);
            }

            private static RaceBoxPresentation[] AddRaceItems(Transform parent, RaceTrack track)
            {
                var items = new RaceBoxPresentation[track.ItemBoxCount];
                for (int i = 0; i < items.Length; i++)
                    items[i] = RaceBoxPresentation.Create(parent, track.ItemBox(i), i);
                return items;
            }

            private void DressTidePass(Transform scenery, RacePalette palette, string materialKey, CampusAmbientMotion motion)
            {
                var lagoon = new Vector3(-7, .047f, 2);
                Disc("Pale shore", scenery, lagoon, 4.9f, .13f, new Color(.81f,.74f,.55f), false);
                Disc("Turquoise lagoon", scenery, lagoon + Vector3.up * .039f, 4.47f, .13f, new Color(.16f,.56f,.61f), false, .08f, .81f);
                Disc("Lagoon deep center", scenery, lagoon + Vector3.up * .062f, 3.46f, .08f, new Color(.08f,.38f,.44f), false, .12f, .72f);
                if (!coastalRipples) coastalRipples = CampusMeshDraft.RippleMesh();
                var rippleMaterial = LumenMaterials.Get(materialKey + "foam", new Color(.56f,.85f,.83f), 0, .72f);
                for (int i = 0; i < 3; i++)
                {
                    var ripple = new GameObject("Lagoon ripples " + i).transform;
                    ripple.SetParent(scenery, false);
                    ripple.localPosition = lagoon + Vector3.up * (.083f + i * .009f);
                    ripple.localScale = new Vector3(1.7f + i, 1, 1.7f + i);
                    RaceMesh(ripple, "Foam line", coastalRipples, rippleMaterial);
                    motion.AddRipple(ripple, i * 2.3f);
                }
                var rocks = new CampusMeshDraft();
                var grasses = new CampusMeshDraft();
                Vector3[] placements = {
                    new Vector3(12,0,-3), new Vector3(8,0,10), new Vector3(19,0,11),
                    new Vector3(-17,0,14), new Vector3(-14,0,-16), new Vector3(17,0,-14)
                };
                for (int i = 0; i < placements.Length; i++)
                {
                    Vector3 position = placements[i];
                    rocks.Rock(position, new Vector3(1.24f,.65f + i % 3 * .33f,1.12f), i * .64f);
                    rocks.Rock(position + new Vector3(.91f,0,-.72f), new Vector3(.63f,.42f,.49f), i * .84f);
                    for (int blade = 0; blade < 5; blade++)
                    {
                        float a = blade * 1.26f + i;
                        Vector3 d = new Vector3(Mathf.Sin(a),0,Mathf.Cos(a));
                        grasses.Leaf(position + d * (1.34f + blade * .048f),
                            d * .34f + Vector3.up * (.51f + blade * .082f), .08f);
                    }
                }
                DressMesh(scenery, "Sea-weathered limestone", rocks.ToMesh("Tide Pass / shore rocks"), motion,
                    LumenMaterials.GetSurface("stone", new Color(.65f,.69f,.56f), smoothness: .28f));
                DressMesh(scenery, "Saltgrass tufts", grasses.ToMesh("Tide Pass / saltgrass"), motion,
                    LumenMaterials.Get(materialKey + "saltgrass", new Color(.38f,.56f,.33f), 0, .35f));
                AddRaceFlags(scenery, palette, materialKey, motion, new Vector3(2,0,-3), new Vector3(11,0,1));
            }

            private void DressCrystalRidge(Transform scenery, RacePalette palette, string materialKey, CampusAmbientMotion motion)
            {
                var rock = new CampusMeshDraft();
                var crystal = new CampusMeshDraft();
                var chips = new CampusMeshDraft();
                Vector3[] deposits = {
                    new Vector3(0,0,0), new Vector3(7,0,3), new Vector3(-4,0,-6),
                    new Vector3(17.5f,0,10.5f), new Vector3(-16.5f,0,12.5f)
                };
                for (int i = 0; i < deposits.Length; i++)
                {
                    Vector3 p = deposits[i];
                    rock.Rock(p, new Vector3(1.52f, .68f + i * .12f, 1.39f), i * .53f);
                    crystal.Rock(p + new Vector3(.1f,.34f,0), new Vector3(.65f,2.9f + i % 3 * .38f,.61f), i * .52f);
                    crystal.Rock(p + new Vector3(-.87f,.17f,.31f), new Vector3(.44f,1.51f,.44f), i * .52f + .4f);
                    crystal.Rock(p + new Vector3(.90f,.22f,-.32f), new Vector3(.34f,1.16f,.32f), i * .46f - .6f);
                    for (int chip = 0; chip < 5; chip++)
                    {
                        float a = chip * 1.26f + i * 1.62f;
                        var point = p + new Vector3(Mathf.Sin(a) * 1.51f,.03f,Mathf.Cos(a) * 1.51f);
                        chips.Rock(point, new Vector3(.15f,.18f + chip * .04f,.14f), a);
                    }
                }
                DressMesh(scenery, "Slate around the veins", rock.ToMesh("Crystal Ridge / dark bedrock"), motion,
                    LumenMaterials.GetSurface("stone", new Color(.36f,.32f,.51f), smoothness: .31f));
                DressMesh(scenery, "Amethyst crystal veins", crystal.ToMesh("Crystal Ridge / amethyst"), motion,
                    LumenMaterials.Get(materialKey + "amethyst", palette.Curb, .26f, .67f, .23f));
                DressMesh(scenery, "Bright splinters", chips.ToMesh("Crystal Ridge / mineral traces"), motion,
                    LumenMaterials.Get(materialKey + "mineral glints", new Color(.49f,.77f,.91f), .17f, .72f, .31f));
                AddRaceFlags(scenery, palette, materialKey, motion, new Vector3(-5,0,-4), new Vector3(10,0,2));
            }

            private static void DressMesh(Transform scenery, string name, Mesh mesh, CampusAmbientMotion motion, Material material)
            {
                motion.OwnMesh(mesh);
                RaceMesh(scenery, name, mesh, material);
            }

            private void AddRaceFlags(Transform scenery, RacePalette palette, string materialKey, CampusAmbientMotion motion,
                Vector3 first, Vector3 second)
            {
                var cloth = new CampusMeshDraft();
                var face = new Vector3(-.03f,0,0);
                cloth.Quad(face + new Vector3(0,0,-.06f), face + new Vector3(0,.85f,-.06f),
                    face + new Vector3(.64f,.72f,.09f), face + new Vector3(.64f,.27f,.09f), true);
                cloth.Triangle(face + new Vector3(.64f,.27f,.09f), face + new Vector3(.64f,.72f,.09f),
                    face + new Vector3(1.19f,.44f,.01f), true);
                Mesh flag = cloth.ToMesh("Racing signal pennant");
                foreach (var location in new[] { first, second })
                {
                    Shape("Wind flag mast", PrimitiveType.Cylinder, scenery, location + Vector3.up * 1.4f,
                        new Vector3(.12f,1.4f,.12f), palette.Gate, false, .32f);
                    var holder = new GameObject("Wind flag").transform;
                    holder.SetParent(scenery, false);
                    holder.localPosition = location + Vector3.up * 2.16f;
                    holder.localRotation = Quaternion.Euler(0, 31f + location.x * 8f, 0);
                    RaceMesh(holder, "Pennant cloth", flag, LumenMaterials.Get(materialKey + "pennant", palette.Curb, 0, .39f));
                    motion.AddWind(holder, location.x, 9f);
                }
                // The pennants share one mesh within a track.
                motion.OwnMesh(flag);
            }
        }
    }

    internal sealed class WindCanyonRotors : MonoBehaviour
    {
        private Transform[] rotors;
        private float angle;

        internal void Configure(Transform[] targets) => rotors = targets;

        private void Update()
        {
            if (rotors == null || WorldAnimation.Frozen) return;
            angle = (angle + Time.deltaTime * 94f) % 360f;
            for (int i = 0; i < rotors.Length; i++)
                if (rotors[i]) rotors[i].localRotation = Quaternion.Euler(0,0,angle + i * 41f);
        }
    }

    internal sealed class RaceLandmarkMotion : MonoBehaviour
    {
        private Vector3 axis;
        private float speed, currentAngle;

        internal void Configure(Vector3 spinAxis, float degreesPerSecond)
        {
            axis = spinAxis;
            speed = degreesPerSecond;
        }

        private void Update()
        {
            if (WorldAnimation.Frozen) return;
            currentAngle = Mathf.Repeat(currentAngle + Time.deltaTime * speed, 360f);
            transform.localRotation = Quaternion.AngleAxis(currentAngle, axis);
        }
    }
}
