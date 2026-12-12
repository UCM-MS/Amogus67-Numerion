using UnityEngine;

namespace Lumen.World
{
    public static partial class AcademyWorld
    {
        private sealed partial class Builder
        {
            private static void GroundFrontierCompanion(Transform model, Transform pivot, TextMesh label)
            {
                float sole = float.PositiveInfinity, crest = float.NegativeInfinity;
                foreach (Renderer renderer in model.GetComponentsInChildren<Renderer>())
                {
                    sole = Mathf.Min(sole, renderer.bounds.min.y);
                    crest = Mathf.Max(crest, renderer.bounds.max.y);
                }
                if (!float.IsFinite(sole)) return;
                float lift = .016f - sole;
                pivot.localPosition = Vector3.up * lift;
                float labelHeight = crest + lift - pivot.parent.position.y + .26f;
                label.transform.localPosition = Vector3.up * Mathf.Max(1.78f, labelHeight);
            }

            private void DressNewCompanionSite(Transform site, string species, Color accent)
            {
                switch (species)
                {
                    case "machor":
                        DressMossClearing(site, accent);
                        break;
                    case "kvapka":
                        DressReedCove(site);
                        break;
                    case "iskrovec":
                        DressAmberLedge(site, accent);
                        break;
                    case "krysolit":
                        DressCrystalFragments(site, accent);
                        break;
                }
            }

            private static void DressMossClearing(Transform site, Color accent)
            {
                var moss = new CampusMeshDraft();
                var stone = new CampusMeshDraft();
                var fern = new CampusMeshDraft();
                for (int i = 0; i < 7; i++)
                {
                    float angle = .25f + i * .76f;
                    Vector3 radial = new Vector3(Mathf.Sin(angle), 0, Mathf.Cos(angle));
                    Vector3 at = radial * (2.18f + .14f * (i % 3));
                    var size = new Vector3(.29f + .09f * (i % 2), .24f + .055f * (i % 3), .35f);
                    stone.Rock(at, size, angle);
                    moss.Fan(at + Vector3.up * (size.y * .93f), .137f + .022f * (i % 3), 1.14f, i);
                    for (int leaf = -1; leaf <= 1; leaf++)
                    {
                        Vector3 outward = Quaternion.Euler(0, leaf * 43f, 0) * radial;
                        fern.Leaf(at + outward * .24f, outward * .41f + Vector3.up * (.33f + i % 3 * .08f), .11f);
                    }
                }

                AddIslandMotifMesh(site, "Machor / stones", stone.ToMesh("Mossback slate"),
                    LumenMaterials.Get("wild-machor slate", new Color(.32f, .42f, .35f), 0, .34f), Vector3.zero);
                AddIslandMotifMesh(site, "Machor / moss", moss.ToMesh("Mossback stone caps"),
                    LumenMaterials.Get("wild-machor moss", accent, 0, .29f), Vector3.zero);
                AddIslandMotifMesh(site, "Machor / soft fern fronds", fern.ToMesh("Mossback ferns"),
                    LumenMaterials.Get("wild-machor ferns", new Color(.39f, .60f, .33f), 0, .34f), Vector3.zero);
            }

            private void DressReedCove(Transform site)
            {
                Transform pool = MathGroup("Kvapka / shallow reed pool", site, new Vector3(-.82f, -.029f, -.28f));
                Disc("Reed cove gravel", pool, Vector3.up * .024f, 1.32f, .034f,
                    new Color(.54f, .62f, .55f), false);
                Disc("Reed cove water", pool, Vector3.up * .043f, 1.18f, .025f,
                    new Color(.28f, .58f, .72f), false, .09f, .88f);
                var reeds = new CampusMeshDraft();
                var flowers = new CampusMeshDraft();
                for (int i = 0; i < 12; i++)
                {
                    float angle = 2.05f + i * .34f;
                    Vector3 outward = new Vector3(Mathf.Sin(angle), 0, Mathf.Cos(angle));
                    Vector3 at = outward * (1.25f + .13f * (i % 3));
                    float height = .33f + .084f * (i % 4);
                    reeds.Stem(at, height, .020f);
                    reeds.Leaf(at + Vector3.up * (height * .38f), outward * .22f + Vector3.up * .22f, .054f);
                    if (i % 3 == 0)
                        flowers.Flower(at + Vector3.up * height, .075f + i % 2 * .02f, angle);
                }
                AddIslandMotifMesh(pool, "Fine marsh reeds", reeds.ToMesh("Axolotl cove reeds"),
                    LumenMaterials.Get("wild-kvapka reeds", new Color(.51f, .69f, .38f), 0, .30f), Vector3.zero);
                AddIslandMotifMesh(pool, "Coral pink flowers", flowers.ToMesh("Axolotl cove blooms"),
                    LumenMaterials.Get("wild-kvapka blooms", new Color(.96f, .63f, .58f), 0, .38f), Vector3.zero);
            }

            private static void DressAmberLedge(Transform site, Color accent)
            {
                var slate = new CampusMeshDraft();
                var pieces = new CampusMeshDraft();
                for (int i = 0; i < 7; i++)
                {
                    float angle = -.74f + i * .31f;
                    Vector3 at = new Vector3(Mathf.Sin(angle) * 2.31f, 0, Mathf.Cos(angle) * 2.31f);
                    slate.Rock(at, new Vector3(.31f + .11f * (i % 3), .27f + .07f * (i % 4), .33f), angle);
                    pieces.Rock(at + new Vector3(.16f, .08f, -.12f),
                        new Vector3(.16f, .20f + .03f * (i % 3), .16f), angle + .31f);
                }
                AddIslandMotifMesh(site, "Iskrovec / weathered ledge", slate.ToMesh("Skink ledge rocks"),
                    LumenMaterials.Get("wild-iskrovec copper slate", new Color(.49f, .37f, .25f), 0, .35f), Vector3.zero);
                AddIslandMotifMesh(site, "Iskrovec / amber fragments", pieces.ToMesh("Skink amber scatter"),
                    LumenMaterials.Get("wild-iskrovec amber", accent, .15f, .62f, .065f), Vector3.zero);
            }

            private static void DressCrystalFragments(Transform site, Color accent)
            {
                var violet = new CampusMeshDraft();
                var glass = new CampusMeshDraft();
                for (int i = 0; i < 6; i++)
                {
                    float angle = .24f + i * .65f;
                    Vector3 at = new Vector3(Mathf.Sin(angle), 0, Mathf.Cos(angle)) * (2.39f + i % 2 * .11f);
                    violet.Rock(at, new Vector3(.27f + .05f * (i % 3), .54f + .11f * (i % 3), .25f), angle);
                    glass.Rock(at * 1.095f + Vector3.up * .11f,
                        new Vector3(.13f, .41f + .035f * (i % 4), .14f), angle + .24f);
                }
                AddIslandMotifMesh(site, "Krysolit / purple prisms", violet.ToMesh("Gecko crystal pieces"),
                    LumenMaterials.Get("wild-krysolit amethyst", accent, .18f, .65f, .09f), Vector3.zero);
                AddIslandMotifMesh(site, "Krysolit / pale prism splinters", glass.ToMesh("Gecko clear prism splinters"),
                    LumenMaterials.Get("wild-krysolit prism blue", new Color(.44f, .79f, .96f), .12f, .73f, .13f), Vector3.zero);
            }
        }
    }
}
