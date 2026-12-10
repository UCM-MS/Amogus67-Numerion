using Lumen.World;
using UnityEngine;

namespace Lumen.Runtime
{
    public sealed partial class LumenBattlePresentation
    {
        private int chronicleChapter = -1;
        private Transform chronicleOrrery;
        private float chronicleClock;

        private Color ChronicleSky() => chronicleChapter switch
        {
            0 => new Color(.37f, .63f, .70f),
            1 => new Color(.095f, .14f, .30f),
            _ => new Color(.23f, .12f, .25f),
        };

        private void BuildChronicleCourt()
        {
            var platform = new CampusMeshDraft();
            var inlay = new CampusMeshDraft();
            var relief = new CampusMeshDraft();
            var facets = new CampusMeshDraft();
            var horizon = new CampusMeshDraft();
            var orrery = new CampusMeshDraft();
            platform.Box(new Vector3(0, -.19f, .66f), new Vector3(21, .35f, 5.3f));
            platform.Box(new Vector3(0, -.10f, -1.98f), new Vector3(21, .21f, .39f));
            inlay.Box(new Vector3(0, .012f, -1.81f), new Vector3(21, .006f, .031f));
            Horizon(horizon, -6.14f, chronicleChapter == 0 ? 1.42f : .72f, chronicleChapter * 2.13f);
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 center = new Vector3(side * 1.80f, .002f, .02f);
                relief.Fan(center, 1.23f, .78f, 4);
                PlanarBand(inlay, center + Vector3.up * .005f, 1.05f, 1.109f, .80f, 36);
                PlanarBand(facets, center + Vector3.up * .008f, .87f, .92f, .77f, 24, true);
                for (int i = 0; i < 4; i++)
                {
                    float angle = Mathf.PI * (.25f + .5f * i);
                    Vector3 edge = center + new Vector3(Mathf.Sin(angle) * 1.12f, .01f, Mathf.Cos(angle) * .91f);
                    inlay.Rock(edge, new Vector3(.060f, .019f, .060f), angle);
                }
            }
            for (int i = 0; i < 6; i++)
            {
                float x = (i - 2.5f) * .135f;
                inlay.Box(new Vector3(x, .013f, .13f), new Vector3(.03f, .008f, .32f - Mathf.Abs(x) * .45f));
            }
            switch (chronicleChapter)
            {
                case 0: BuildFountainRelief(platform, inlay, relief, facets); break;
                case 1: BuildDomeRelief(platform, inlay, relief, facets); break;
                default: BuildThresholdRelief(platform, inlay, relief, facets); break;
            }
            string key = "chronicle-court-" + chronicleChapter;
            Color floor = chronicleChapter == 0 ? new Color(.45f, .69f, .64f)
                : chronicleChapter == 1 ? new Color(.32f, .42f, .58f) : new Color(.34f, .21f, .36f);
            Color metal = chronicleChapter == 2 ? new Color(1f, .46f, .38f) : new Color(.95f, .73f, .43f);
            Color light = chronicleChapter == 0 ? new Color(.32f, .96f, .90f)
                : chronicleChapter == 1 ? new Color(.51f, .70f, 1f) : new Color(1f, .46f, .75f);
            MeshObject("Chronicle / dressed stone", platform, LumenMaterials.Get(key + "-stone", floor, .05f, .33f));
            MeshObject("Chronicle / bronze engravings", inlay, LumenMaterials.Get(key + "-metal", metal, .18f, .40f, .20f));
            MeshObject("Chronicle / engraved slate", relief, LumenMaterials.Get(key + "-base", floor * .57f, 0, .23f));
            MeshObject("Chronicle / geometry of light", facets, LumenMaterials.Get(key + "-light", light, .09f, .34f, .48f));
            MeshObject("Chronicle / horizon", horizon, LumenMaterials.Get(key + "-horizon", Color.Lerp(ChronicleSky(), floor, .42f), 0, .11f, .38f));

            float radius = chronicleChapter == 2 ? .79f : .52f;
            UprightBand(orrery, Vector3.zero, radius - .032f, radius, true);
            orrery.Rock(Vector3.zero, new Vector3(.12f, .29f, .093f), .51f);
            for (int i = 0; i < 4; i++)
            {
                float angle = Mathf.PI * i * .5f;
                Vector3 center = new Vector3(Mathf.Sin(angle), Mathf.Cos(angle), 0) * (radius + .09f);
                orrery.Rock(center, new Vector3(.057f, .093f, .050f), angle);
            }
            chronicleOrrery = MeshObject("Chronicle / rotating celestial seal", orrery,
                LumenMaterials.Get(key + "-seal", light, .22f, .44f, .72f));
            chronicleOrrery.localPosition = new Vector3(0, 1.03f, -2.72f);
            chronicleClock = 0;
        }

        private static void BuildFountainRelief(CampusMeshDraft platform, CampusMeshDraft inlay,
            CampusMeshDraft relief, CampusMeshDraft facets)
        {
            for (int side = -1; side <= 1; side += 2)
            {
                for (int i = 0; i < 3; i++)
                {
                    float x = side * (1.31f + i * .86f);
                    platform.Box(new Vector3(x, .22f, -2.05f), new Vector3(.57f, .40f, .49f));
                    inlay.Box(new Vector3(x, .45f, -2.03f), new Vector3(.61f, .064f, .52f));
                    relief.Box(new Vector3(x, .24f, -1.79f), new Vector3(.38f, .25f, .025f));
                    for (int leaf = 0; leaf < 4; leaf++)
                    {
                        float offset = (leaf - 1.5f) * .105f;
                        facets.Rock(new Vector3(x + offset, .52f, -2.0f),
                            new Vector3(.10f, .21f + .06f * (leaf % 2), .072f), leaf * .69f);
                    }
                }
            }
            platform.Box(new Vector3(0, .25f, -2.57f), new Vector3(1.72f, .34f, .52f));
            inlay.Box(new Vector3(0, .47f, -2.55f), new Vector3(1.54f, .07f, .54f));
            for (int i = 0; i < 8; i++)
            {
                float x = (i - 3.5f) * .175f;
                facets.Quad(new Vector3(x, .45f, -2.27f), new Vector3(x + .10f, .45f, -2.27f),
                    new Vector3(x + .067f, .10f, -2.12f), new Vector3(x - .026f, .10f, -2.12f), true);
            }
        }

        private static void BuildDomeRelief(CampusMeshDraft platform, CampusMeshDraft inlay,
            CampusMeshDraft relief, CampusMeshDraft facets)
        {
            UprightBand(inlay, new Vector3(0, .23f, -3.25f), 1.89f, 1.94f);
            UprightBand(relief, new Vector3(0, .25f, -3.43f), 2.25f, 2.38f);
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * 2.17f;
                platform.Box(new Vector3(x, .76f, -2.86f), new Vector3(.25f, 1.51f, .44f));
                inlay.Box(new Vector3(x, .77f, -2.626f), new Vector3(.07f, 1.13f, .022f));
                for (int i = 0; i < 5; i++)
                {
                    Vector3 star = new Vector3(side * (.49f + .42f * i), .90f + .46f * Mathf.Sin(i * .91f), -3.19f);
                    facets.Rock(star, new Vector3(.029f, .067f, .022f), .18f * i);
                }
            }
        }

        private static void BuildThresholdRelief(CampusMeshDraft platform, CampusMeshDraft inlay,
            CampusMeshDraft relief, CampusMeshDraft facets)
        {
            UprightBand(relief, new Vector3(0, .98f, -3.40f), 1.18f, 1.44f, true);
            UprightBand(facets, new Vector3(0, .98f, -3.11f), .95f, 1.01f, true);
            for (int side = -1; side <= 1; side += 2)
            {
                for (int i = 0; i < 4; i++)
                {
                    float x = side * (1.68f + i * .57f);
                    platform.Box(new Vector3(x, .12f, -2.27f), new Vector3(.46f, .27f, .52f));
                    relief.Rock(new Vector3(x, .48f, -2.42f), new Vector3(.32f, .66f - .10f * i, .35f), i * 1.12f);
                    facets.Rock(new Vector3(x + side * .045f, .82f - .087f * i, -2.18f),
                        new Vector3(.15f, .38f - .045f * i, .095f), .35f + i);
                    inlay.Rock(new Vector3(x - side * .08f, .32f, -1.98f),
                        new Vector3(.068f, .17f, .057f), .82f);
                }
            }
        }

        private void AnimateChronicleCourt(float deltaTime, bool still)
        {
            if (!chronicleOrrery || still) return;
            chronicleClock += Mathf.Min(deltaTime, .05f);
            chronicleOrrery.localPosition = new Vector3(0, 1.03f + .08f * Mathf.Sin(chronicleClock * 1.55f), -2.72f);
            chronicleOrrery.localRotation = Quaternion.Euler(5 * Mathf.Sin(chronicleClock), 18 * Mathf.Sin(chronicleClock * .62f), chronicleClock * 11);
        }
    }
}
