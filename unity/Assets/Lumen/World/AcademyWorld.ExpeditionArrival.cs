using Lumen.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace Lumen.World
{
    public static partial class AcademyWorld
    {
        private sealed partial class Builder
        {
            private static readonly string[] arrivalInstrumentNames =
            {
                "Tidal gauge", "Three-four-five survey frame", "Equinox balance"
            };

            private static readonly Color[] arrivalSlate =
            {
                new Color(.23f, .45f, .43f), new Color(.48f, .33f, .23f), new Color(.29f, .34f, .49f)
            };

            private static readonly Color[] arrivalGlaze =
            {
                new Color(.38f, .85f, .73f), new Color(.97f, .68f, .35f), new Color(.71f, .77f, .99f)
            };

            private void BuildExpeditionArrivalCraft(Transform island, int index, float facing)
            {
                // Work in the player's forward orientation so the Observatory follows the same plan.
                // This is decoration only. The approach, desks and portal collision layout stay intact.
                var trail = MathGroup("Expedition arrival / cut-stone trail", island, Vector3.zero);
                trail.localRotation = Quaternion.Euler(0, facing > 0 ? 0 : 180, 0);
                var beds = new CampusMeshDraft();
                var seams = new CampusMeshDraft();
                var inlays = new CampusMeshDraft();
                for (int tile = 0; tile < 5; tile++)
                {
                    float z = -5.8f + tile * 1.3f;
                    beds.Box(new Vector3(0, .02f, z), new Vector3(2.1f, .035f, .92f));
                    for (int side = -1; side <= 1; side += 2)
                    {
                        // The return branch crosses the first slab and the study branches cross the last.
                        // Leave those junctions plain so the inlay never shares a plane with either apron.
                        if (tile == 4 || (tile == 0 && side * facing > 0)) continue;
                        // Leave the center strip for the shared directional arrows.
                        float x = side * .85f;
                        seams.Box(new Vector3(side * .99f, .038f, z), new Vector3(.05f, .005f, .76f));
                        switch (index)
                        {
                            case 0:
                                for (int notch = 0; notch < 3; notch++)
                                    inlays.Box(new Vector3(side * (.69f + .055f * notch), .038f, z + (notch - 1) * .15f),
                                        new Vector3(.18f, .009f, .05f));
                                break;
                            case 1:
                                inlays.Triangle(new Vector3(x - .11f, .043f, z - .14f), new Vector3(x, .043f, z + .17f),
                                    new Vector3(x + .11f, .043f, z - .14f));
                                break;
                            default:
                                for (int sign = -1; sign <= 1; sign += 2)
                                    inlays.Box(new Vector3(x, .038f, z + sign * .074f), new Vector3(.19f, .009f, .047f));
                                break;
                        }
                    }
                }
                ArrivalCraftMesh(trail, beds, "stone beds", index, Color.Lerp(arrivalSlate[index], new Color(.72f, .66f, .52f), .72f), false);
                ArrivalCraftMesh(trail, seams, "stone borders", index, arrivalSlate[index], false);
                ArrivalCraftMesh(trail, inlays, "topic glyphs", index, arrivalGlaze[index], false);

                // On the left shoulder, between rock placements and outside the guided walking lane.
                Vector3 apron = index == 2 ? new Vector3(-6.35f, 0, -2.65f) : new Vector3(-7.25f, 0, -3.05f);
                var instrument = MathGroup("Expedition arrival / " + arrivalInstrumentNames[index], trail, apron);
                instrument.localRotation = Quaternion.Euler(0, 26, 0);
                var stonework = new CampusMeshDraft();
                var metalwork = new CampusMeshDraft();
                var enamel = new CampusMeshDraft();
                stonework.Box(new Vector3(0, .08f, 0), new Vector3(2.15f, .16f, .84f));
                stonework.Box(new Vector3(0, .21f, 0), new Vector3(1.9f, .15f, .64f));
                metalwork.Box(new Vector3(0, .294f, 0), new Vector3(1.85f, .028f, .56f));
                switch (index)
                {
                    case 0: DraftTidalGauge(stonework, metalwork, enamel); break;
                    case 1: DraftSurveyFrame(stonework, metalwork, enamel); break;
                    default: DraftEquinoxBalance(stonework, metalwork, enamel); break;
                }
                ArrivalCraftMesh(instrument, stonework, "instrument masonry", index, arrivalSlate[index], true);
                ArrivalCraftMesh(instrument, metalwork, "instrument fittings", index, new Color(.82f, .66f, .39f), true);
                ArrivalCraftMesh(instrument, enamel, "instrument enamel", index, arrivalGlaze[index], true);
            }

            private static void DraftTidalGauge(CampusMeshDraft stonework, CampusMeshDraft metalwork, CampusMeshDraft enamel)
            {
                var dial = new Vector3(0, 1.26f, -.015f);
                stonework.Box(new Vector3(0, .50f, .10f), new Vector3(.35f, .47f, .47f));
                for (int i = 0; i < 8; i++)
                {
                    float a = i * Mathf.PI / 4, b = a + Mathf.PI / 4;
                    ArrivalRingArc(metalwork, dial, .73f, .81f, a, b, 5);
                    ArrivalBeam(metalwork, ArrivalPolar(dial, .60f, a), ArrivalPolar(dial, .84f, a), .04f);
                    if (i >= 3) continue;
                    ArrivalRingArc(enamel, dial, .21f, .70f, a + .05f, b - .05f, 5);
                }
                ArrivalBeam(enamel, dial + Vector3.left * .13f, dial + Vector3.right * .13f, .17f);
                for (int side = -1; side <= 1; side += 2)
                    ArrivalBeam(stonework, new Vector3(side * .64f, .31f, .08f), new Vector3(side * .47f, .70f, .08f), .13f);
            }

            private static void DraftSurveyFrame(CampusMeshDraft stonework, CampusMeshDraft metalwork, CampusMeshDraft enamel)
            {
                var a = new Vector3(-.61f, .47f, 0);
                var b = a + Vector3.right * 1.20f;
                var c = a + Vector3.up * .90f;
                ArrivalBeam(stonework, a - Vector3.up * .17f, a, .16f);
                ArrivalBeam(stonework, b - Vector3.up * .17f, b, .16f);
                ArrivalTicks(metalwork, enamel, a, b, 4);
                ArrivalTicks(metalwork, enamel, a, c, 3);
                ArrivalTicks(metalwork, enamel, c, b, 5);
                ArrivalBeam(enamel, a + new Vector3(.16f, .05f, -.025f), a + new Vector3(.16f, .16f, -.025f), .035f);
                ArrivalBeam(enamel, a + new Vector3(.16f, .16f, -.025f), a + new Vector3(.05f, .16f, -.025f), .035f);
            }

            private static void DraftEquinoxBalance(CampusMeshDraft stonework, CampusMeshDraft metalwork, CampusMeshDraft enamel)
            {
                var hub = new Vector3(0, 1.40f, .02f);
                ArrivalBeam(stonework, new Vector3(0, .30f, .07f), hub, .21f);
                ArrivalRingArc(metalwork, hub, .43f, .49f, 0, Mathf.PI * 2, 24);
                ArrivalBeam(metalwork, new Vector3(-.96f, 1.14f, -.04f), new Vector3(.96f, 1.14f, -.04f), .10f);
                for (int side = -1; side <= 1; side += 2)
                {
                    float x = side * .73f;
                    var tip = new Vector3(x, 1.09f, -.04f);
                    ArrivalBeam(metalwork, tip, new Vector3(x - .18f, .71f, -.04f), .024f);
                    ArrivalBeam(metalwork, tip, new Vector3(x + .18f, .71f, -.04f), .024f);
                    ArrivalBeam(metalwork, new Vector3(x - .21f, .69f, -.04f), new Vector3(x + .21f, .69f, -.04f), .06f);
                    enamel.Triangle(new Vector3(x - .11f, .73f, -.065f), new Vector3(x + .11f, .73f, -.065f),
                        new Vector3(x, .89f, -.065f), true);
                    var mark = hub + new Vector3(0, side * .075f, -.038f);
                    ArrivalBeam(enamel, mark + Vector3.left * .15f, mark + Vector3.right * .15f, .05f);
                }
            }

            private static void ArrivalTicks(CampusMeshDraft metalwork, CampusMeshDraft enamel, Vector3 a, Vector3 b, int count)
            {
                ArrivalBeam(metalwork, a, b, .08f);
                Vector3 normal = Vector3.Cross(Vector3.forward, (b - a).normalized) * .072f;
                for (int i = 0; i < count; i++)
                {
                    var p = Vector3.Lerp(a, b, (i + .5f) / count) + Vector3.back * .02f;
                    ArrivalBeam(enamel, p - normal, p + normal, .037f);
                }
            }

            private static Vector3 ArrivalPolar(Vector3 origin, float radius, float angle) =>
                origin + new Vector3(Mathf.Cos(angle) * radius, Mathf.Sin(angle) * radius, 0);

            private static void ArrivalRingArc(CampusMeshDraft draft, Vector3 hub, float inner, float outer, float a, float b, int steps)
            {
                for (int i = 0; i < steps; i++)
                {
                    float x = Mathf.Lerp(a, b, i / (float)steps), y = Mathf.Lerp(a, b, (i + 1f) / steps);
                    draft.Quad(ArrivalPolar(hub, inner, x), ArrivalPolar(hub, outer, x), ArrivalPolar(hub, outer, y),
                        ArrivalPolar(hub, inner, y), true);
                }
            }

            private static void ArrivalBeam(CampusMeshDraft draft, Vector3 a, Vector3 b, float width)
            {
                var normal = Vector3.Cross(Vector3.forward, (b - a).normalized) * width * .5f;
                draft.Quad(a - normal, b - normal, b + normal, a + normal, true);
            }

            private static void ArrivalCraftMesh(Transform parent, CampusMeshDraft draft, string name, int index, Color color, bool instrument)
            {
                var piece = MathGroup(name, parent, Vector3.zero);
                piece.gameObject.AddComponent<MeshFilter>().sharedMesh = draft.ToMesh(name);
                var renderer = piece.gameObject.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = LumenMaterials.Get("expedition-arrival-" + index + "-" + name, color,
                    name == "instrument fittings" ? .40f : .05f, instrument ? .48f : .24f);
                renderer.shadowCastingMode = ShadowCastingMode.Off;
            }
        }
    }
}
