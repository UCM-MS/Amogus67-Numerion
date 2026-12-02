using System.Collections.Generic;
using Lumen.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace Lumen.World
{
    public static partial class AcademyWorld
    {
        private sealed partial class Builder
        {
            /// <summary>New observations share the existing department ground and leave all original island anchors intact.</summary>
            private void AcademyFieldMissions()
            {
                foreach (var mission in OfflineFieldExpeditionRules.Missions)
                {
                    if (mission.AcademySection < 0 || mission.AcademySection >= SectionPositions.Length) continue;
                    var region = MathGroup("Academy field mission / " + mission.Island, root, SectionPositions[mission.AcademySection]);
                    ExpeditionFieldPoints(region, mission.Island);
                    if (headless) continue;
                    var art = MathGroup("Measured field models / " + mission.Island, region, Vector3.zero);
                    var labels = MathGroup("Field model descriptions / " + mission.Island, region, Vector3.zero);
                    foreach (var point in mission.Points)
                    {
                        Vector3 offset = new Vector3(point.LocalX, 0, point.LocalZ - 1.1f);
                        var model = MathGroup("Field model / " + mission.Island + " / " + point.Step, art, offset);
                        var caption = MathGroup("Field caption / " + mission.Island + " / " + point.Step, labels, offset);
                        MathPart("Field limestone display slab", PrimitiveType.Cube, model, new Vector3(0,.61f,0), new Vector3(1.85f,.12f,.94f), cream);
                        MathPart("Field display shadow plinth", PrimitiveType.Cube, model, new Vector3(0,.29f,0), new Vector3(1.5f,.58f,.72f), ink);
                        if (mission.Island == 3) FieldRatioModel(model, caption, point.Step);
                        else if (mission.Island == 4) FieldSolidModel(model, caption, point.Step);
                        else if (mission.Island == 5) FieldDataModel(model, caption, point.Step);
                    }
                    foreach (var renderer in art.GetComponentsInChildren<MeshRenderer>())
                    { renderer.shadowCastingMode = ShadowCastingMode.Off; renderer.receiveShadows = true; }
                    StaticBatchingUtility.Combine(art.gameObject);
                }
            }

            private void FieldRatioModel(Transform model, Transform labels, int step)
            {
                if (step == 0)
                {
                    for (int i = 0; i < 5; i++)
                        MathPart(i < 2 ? "Ratio / blue supply token" : "Ratio / gold supply token", PrimitiveType.Sphere, model,
                            new Vector3((i - 2) * .31f,.89f,0), Vector3.one * .25f, i < 2 ? tideBlue : brass);
                    WorldLabels.Create(labels, "2 : 3", new Vector3(0,1.45f,.1f), 1.7f, ink);
                    WorldLabels.Create(labels, "2 MODRÉ · 3 ZLATÉ", new Vector3(0,.43f,.52f), .68f, cream);
                }
                else
                {
                    MathPart("Discount / slate price board", PrimitiveType.Cube, model, new Vector3(0,1.24f,-.12f), new Vector3(1.7f,1.05f,.08f), teal);
                    WorldLabels.Create(labels, "80  −  25 %", new Vector3(0,1.52f,-.04f), 1.1f, cream);
                    WorldLabels.Create(labels, "80 − 20 = 60", new Vector3(0,1.11f,-.03f), 1.05f, cream);
                    WorldLabels.Create(labels, "CENA BALÍKA · HERNÉ MINCE", new Vector3(0,.43f,.52f), .49f, cream);
                }
            }

            private void FieldSolidModel(Transform model, Transform labels, int step)
            {
                Vector3 dimensions = step == 0 ? Vector3.one * .76f : new Vector3(.6f,.8f,1);
                Vector3 center = new Vector3(0,.68f + dimensions.y * .5f,-.04f);
                MathPart(step == 0 ? "Solids / cube edge 2 cm" : "Solids / cuboid 3 by 4 by 5 cm", PrimitiveType.Cube, model, center, dimensions, tideBlue);
                // Twelve fine contrasting edges make front, top and side faces readable as a solid.
                for (int a = -1; a <= 1; a += 2)
                    for (int b = -1; b <= 1; b += 2)
                    {
                        MathPart("Solid / measured x edge", PrimitiveType.Cube, model, center + new Vector3(0,a * dimensions.y*.5f,b * dimensions.z*.5f), new Vector3(dimensions.x,.018f,.018f), brass);
                        MathPart("Solid / measured y edge", PrimitiveType.Cube, model, center + new Vector3(a * dimensions.x*.5f,0,b * dimensions.z*.5f), new Vector3(.018f,dimensions.y,.018f), brass);
                        MathPart("Solid / measured z edge", PrimitiveType.Cube, model, center + new Vector3(a * dimensions.x*.5f,b * dimensions.y*.5f,0), new Vector3(.018f,.018f,dimensions.z), brass);
                    }
                WorldLabels.Create(labels, step == 0 ? "a = 2 cm" : "3 × 4 × 5 cm", new Vector3(0,1.91f,.08f), 1.1f, ink);
                WorldLabels.Create(labels, step == 0 ? "6 STIEN · MODEL KOCKY" : "MODEL KVÁDRA", new Vector3(0,.43f,.52f), .61f, cream);
            }

            private void FieldDataModel(Transform model, Transform labels, int step)
            {
                if (step == 0)
                {
                    int[] values = {2,4,4,6};
                    for (int i = 0; i < values.Length; i++)
                    {
                        float height = values[i] * .13f, x = (i - 1.5f) * .37f;
                        MathPart("Statistics / column value " + values[i], PrimitiveType.Cube, model,
                            new Vector3(x,.69f + height * .5f,0), new Vector3(.25f,height,.36f), i == 3 ? brass : tideBlue);
                        WorldLabels.Create(labels, values[i].ToString(), new Vector3(x,.82f + height,.1f), .74f, ink);
                    }
                    WorldLabels.Create(labels, "ŠTYRI MERANIA", new Vector3(0,.43f,.52f), .68f, cream);
                }
                else
                {
                    for (int i = 0; i < 5; i++)
                        MathPart(i < 3 ? "Probability / blue draw token" : "Probability / gold draw token", PrimitiveType.Sphere, model,
                            new Vector3((i - 2) * .3f,.86f,0), new Vector3(.24f,.24f,.24f), i < 3 ? tideBlue : brass);
                    MathPart("Probability / open sample tray", PrimitiveType.Cube, model, new Vector3(0,.7f,.2f), new Vector3(1.7f,.09f,.65f), gardenMint);
                    WorldLabels.Create(labels, "3 MODRÉ + 2 ZLATÉ", new Vector3(0,1.44f,.08f), .95f, ink);
                    WorldLabels.Create(labels, "JEDEN ŤAH · BEZ VRÁTENIA", new Vector3(0,.43f,.52f), .56f, cream);
                }
            }
        }
    }
}
