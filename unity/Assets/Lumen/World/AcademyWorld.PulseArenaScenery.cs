using UnityEngine;

namespace Lumen.World
{
    public static partial class AcademyWorld
    {
        private sealed partial class Builder
        {
            private const float VistaEnd = 22.65f;
            private static readonly ArenaVista[] ArenaVistas = new ArenaVista[PulseArenaStage.MapCount];

            private sealed class ArenaVista
            {
                public Mesh Shell;
                public Mesh Trim;
                public Mesh Accent;
                public Mesh Rotor;
            }

            private void DressArenaVista(Transform area, PulseArenaStage stage)
            {
                int map = stage.Map;
                ArenaVista vista = ArenaVistas[map] ?? (ArenaVistas[map] = PrepareArenaVista(map));
                string landmark = map == 1 ? "Tide gate" : map == 2 ? "Amethyst quarry" : "Solar grandstand";
                Color trim = map == 1 ? new Color(.52f, .75f, .76f) :
                    map == 2 ? new Color(.58f, .39f, .70f) : new Color(.72f, .54f, .27f);
                Color accent = map == 1 ? new Color(.29f, .79f, .80f) :
                    map == 2 ? new Color(.65f, .48f, .88f) : new Color(.88f, .68f, .35f);

                var scenery = new GameObject("Arena vista / " + landmark).transform;
                scenery.SetParent(area, false);
                RaceMesh(scenery, "Landmark shell", vista.Shell, LumenMaterials.Get(landmark + " shell", ArenaInk, .12f, .37f));
                RaceMesh(scenery, "Landmark trim", vista.Trim, LumenMaterials.Get(landmark + " trim", trim, .22f, .49f));
                RaceMesh(scenery, "Landmark accents and court inlays", vista.Accent,
                    LumenMaterials.Get(landmark + " accents", accent, .09f, .40f, .12f));

                if (!vista.Rotor) return;
                var vanes = LumenMaterials.Get(landmark + " rotor", trim, .33f, .58f, .18f);
                for (int side = -1; side <= 1; side += 2)
                {
                    var wheel = new GameObject("Tide gate wheel").transform;
                    wheel.SetParent(scenery, false);
                    wheel.localPosition = new Vector3(side * 6.5f, 4.3f, side * (VistaEnd - .32f));
                    wheel.localRotation = Quaternion.Euler(90, 0, 0);
                    RaceMesh(wheel, "Turbine vanes", vista.Rotor, vanes);
                    stage.AddMotion(wheel, side * 18f);
                }
            }

            private static ArenaVista PrepareArenaVista(int map)
            {
                var shell = new CampusMeshDraft();
                var trim = new CampusMeshDraft();
                var accent = new CampusMeshDraft();
                for (int side = -1; side <= 1; side += 2)
                {
                    float extramuralZ = side * VistaEnd;
                    switch (map)
                    {
                        case 1: TideGate(shell, trim, accent, side * 6.5f, extramuralZ); break;
                        case 2: AmethystQuarry(shell, trim, accent, side * 8.1f, extramuralZ); break;
                        default: SolarGrandstand(shell, trim, accent, extramuralZ); break;
                    }

                    // Flush directional inlays leave launch circles and existing route lines clear.
                    for (int segment = 0; segment < 4; segment++)
                    {
                        var at = new Vector3(side * (7.0f + 1.08f * segment), .043f, side * 10.2f);
                        float tip = map == 1 ? .31f : .22f;
                        accent.Quad(at + new Vector3(-.29f, 0, -.36f), at + new Vector3(-.29f + tip, 0, .36f),
                            at + new Vector3(-.06f + tip, 0, .36f), at + new Vector3(-.06f, 0, -.36f));
                    }
                }

                return new ArenaVista
                {
                    Shell = shell.ToMesh("arena vista shell " + map), Trim = trim.ToMesh("arena vista trim " + map),
                    Accent = accent.ToMesh("arena vista accent " + map), Rotor = map == 1 ? MakeTideVanes() : null
                };
            }

            private static void SolarGrandstand(CampusMeshDraft shell, CampusMeshDraft trim, CampusMeshDraft accent, float z)
            {
                float innerFace = z - Mathf.Sign(z) * .34f;
                shell.Box(new Vector3(0, .32f, z), new Vector3(22, .96f, 1.3f));
                trim.Box(new Vector3(0, .84f, z), new Vector3(22.3f, .10f, 1.42f));
                for (int side = -1; side <= 1; side += 2)
                {
                    float x = side * 8.9f;
                    shell.Box(new Vector3(x, 2.27f, z), new Vector3(1.35f, 3.12f, 1.18f));
                    trim.Box(new Vector3(x, 3.85f, z), new Vector3(1.60f, .18f, 1.32f));
                    ArenaVistaBeam(shell, new Vector3(x, 3.85f, z), new Vector3(side * 4.4f, 6.1f, z), 1.12f, .73f);
                    ArenaVistaBeam(trim, new Vector3(x, 4.3f, z), new Vector3(side * 4.4f, 6.55f, z), .14f, .86f);
                    ArenaVistaBeam(accent, new Vector3(x, 3.75f, innerFace), new Vector3(side * 4.4f, 6f, innerFace), .14f, .82f);
                }
                shell.Box(new Vector3(0, 6.1f, z), new Vector3(9.0f, .74f, 1.08f));
                trim.Box(new Vector3(0, 6.55f, z), new Vector3(9.0f, .15f, 1.24f));
                for (int step = 0; step < 3; step++)
                {
                    Vector3 at = new Vector3(0, 6.31f + step * .33f, z);
                    trim.Box(at, new Vector3(3.45f - step * .75f, .35f, .86f));
                }
                ArenaVistaBeam(accent, new Vector3(-1.55f, 5.98f, z), new Vector3(1.55f, 5.98f, z), .15f, 1.12f);
            }

            private static void TideGate(CampusMeshDraft shell, CampusMeshDraft trim, CampusMeshDraft accent, float x, float z)
            {
                shell.Box(new Vector3(x, .43f, z), new Vector3(7.0f, 1.18f, 1.58f));
                trim.Box(new Vector3(x, 1.07f, z), new Vector3(7.12f, .14f, 1.72f));
                for (int side = -1; side <= 1; side += 2)
                {
                    float pillar = x + side * 3.15f;
                    shell.Box(new Vector3(pillar, 3.01f, z), new Vector3(.88f, 4.0f, 1.20f));
                    trim.Box(new Vector3(pillar, 5.1f, z), new Vector3(1.03f, .20f, 1.41f));
                    ArenaVistaBeam(shell, new Vector3(pillar, 5.11f, z), new Vector3(x + side * 1.43f, 6.92f, z), .69f, 1.18f);
                    ArenaVistaBeam(trim, new Vector3(pillar, 5.38f, z), new Vector3(x + side * 1.43f, 7.19f, z), .17f, 1.26f);
                    ArenaVistaBeam(shell, new Vector3(pillar, 1.14f, z), new Vector3(x + side * 1.14f, 3.03f, z), .45f, .49f);
                    accent.Box(new Vector3(pillar, 2.6f, z), new Vector3(.28f, 1.8f, 1.27f));
                }
                shell.Box(new Vector3(x, 6.92f, z), new Vector3(3.08f, .63f, 1.17f));
                trim.Box(new Vector3(x, 7.2f, z), new Vector3(3.08f, .15f, 1.27f));

                var center = new Vector3(x, 4.3f, z);
                const int facets = 20;
                for (int i = 0; i < facets; i++)
                {
                    Vector3 from = center + ArenaVistaCircle(i, facets) * 1.76f;
                    Vector3 to = center + ArenaVistaCircle(i + 1, facets) * 1.76f;
                    ArenaVistaBeam(trim, from, to, .27f, .46f);
                    if (i % 5 == 0) ArenaVistaBeam(accent, from, to, .15f, .50f);
                }
            }

            private static Mesh MakeTideVanes()
            {
                var draft = new CampusMeshDraft();
                for (int blade = 0; blade < 6; blade++)
                {
                    Vector3 spoke = TideVaneDirection(blade);
                    Vector3 outer = spoke * 1.56f;
                    Vector3 heel = outer - spoke * .42f;
                    Vector3 sweep = TideVaneDirection(blade + 1) * .58f;
                    draft.Quad(spoke * .19f, outer, heel + sweep, spoke * .22f + sweep * .19f, true);
                }
                draft.Box(Vector3.zero, new Vector3(.48f, .40f, .48f));
                return draft.ToMesh("tide gate vanes");
            }

            private static void AmethystQuarry(CampusMeshDraft shell, CampusMeshDraft trim, CampusMeshDraft accent, float x, float z)
            {
                shell.Box(new Vector3(x, .26f, z), new Vector3(10.8f, .84f, 2.45f));
                for (int shard = -2; shard <= 2; shard++)
                {
                    float at = shard * 1.7f;
                    shell.Rock(new Vector3(x + at, .70f, z), new Vector3(1.6f, 1.20f, 1.25f), .37f * shard);
                    Vector3 foot = new Vector3(x + at, .91f, z);
                    float height = 5.5f - Mathf.Abs(shard) * 1.44f;
                    Vector3 drift = new Vector3(shard * .36f, 0, Mathf.Sign(z) * (.21f + shard * .12f));
                    Vector3 crown = foot + Vector3.up * height + drift;
                    const int sides = 5;
                    for (int face = 0; face < sides; face++)
                    {
                        Vector3 a = ArenaVistaCircle(face, sides);
                        Vector3 b = ArenaVistaCircle(face + 1, sides);
                        a = new Vector3(a.x, 0, a.y);
                        b = new Vector3(b.x, 0, b.y);
                        Vector3 waist = Vector3.Lerp(foot, crown, .74f);
                        Vector3 edgeA = waist + a * .71f;
                        Vector3 edgeB = waist + b * .71f;
                        trim.Quad(foot + a * .42f, edgeA, edgeB, foot + b * .42f);
                        (face == 1 || face == 4 ? accent : trim).Triangle(edgeA, crown, edgeB);
                    }
                }
            }

            private static Vector3 ArenaVistaCircle(int index, int count)
            {
                float radians = 2 * Mathf.PI * index / count;
                return new Vector3(Mathf.Cos(radians), Mathf.Sin(radians), 0);
            }

            private static Vector3 TideVaneDirection(int blade)
            {
                Vector3 direction = ArenaVistaCircle(blade, 6);
                return new Vector3(direction.x, 0, direction.y);
            }

            private static void ArenaVistaBeam(CampusMeshDraft draft, Vector3 from, Vector3 to, float width, float depth)
            {
                Vector3 cross = Vector3.Cross(to - from, Vector3.forward).normalized * (width * .5f);
                Vector3 front = Vector3.forward * (depth * .5f);
                Vector3 a = from + cross + front, b = from - cross + front;
                Vector3 c = to - cross + front, d = to + cross + front;
                Vector3 back = front * 2;
                draft.Quad(a, d, c, b);
                draft.Quad(a - back, b - back, c - back, d - back);
                draft.Quad(a, b, b - back, a - back);
                draft.Quad(d, d - back, c - back, c);
                draft.Quad(a, a - back, d - back, d);
                draft.Quad(b, c, c - back, b - back);
            }
        }
    }
}
