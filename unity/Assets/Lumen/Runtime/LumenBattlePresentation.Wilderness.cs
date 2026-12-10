using Lumen.World;
using UnityEngine;

namespace Lumen.Runtime
{
    public enum WildBattleBiome { None, Grove, Marsh, Terraces, Forest, Basin }

    public sealed partial class LumenBattlePresentation
    {
        private WildBattleBiome fieldBiome;

        public static WildBattleBiome BiomeAt(Vector3 position)
        {
            position.y = 0f;
            float closest = (position - AcademyWorld.WildWorldCenter).sqrMagnitude;
            WildBattleBiome result = WildBattleBiome.Grove;
            ChooseBiome(position, AcademyWorld.WildNorthCenter, WildBattleBiome.Marsh, ref closest, ref result);
            ChooseBiome(position, AcademyWorld.WildAnnexCenter, WildBattleBiome.Terraces, ref closest, ref result);
            ChooseBiome(position, AcademyWorld.WildForestCenter, WildBattleBiome.Forest, ref closest, ref result);
            ChooseBiome(position, AcademyWorld.WildBasinCenter, WildBattleBiome.Basin, ref closest, ref result);
            return result;
        }

        private static void ChooseBiome(Vector3 position, Vector3 center, WildBattleBiome biome,
            ref float closest, ref WildBattleBiome result)
        {
            float distance = (position - center).sqrMagnitude;
            if (distance >= closest) return;
            closest = distance;
            result = biome;
        }

        private static Color FieldSky(WildBattleBiome biome) => biome switch
        {
            WildBattleBiome.Marsh => new Color(.53f, .72f, .73f),
            WildBattleBiome.Terraces => new Color(.88f, .68f, .50f),
            WildBattleBiome.Forest => new Color(.46f, .68f, .62f),
            WildBattleBiome.Basin => new Color(.61f, .70f, .87f),
            _ => new Color(.58f, .79f, .85f)
        };

        private void BuildWildClearing()
        {
            var floor = new CampusMeshDraft();
            var trail = new CampusMeshDraft();
            var strata = new CampusMeshDraft();
            var plants = new CampusMeshDraft();
            var landmarks = new CampusMeshDraft();
            var detail = new CampusMeshDraft();
            var distant = new CampusMeshDraft();

            floor.Box(new Vector3(0f, -.20f, 2.65f), new Vector3(ArenaRoomWidth, .30f, 10.7f));
            Horizon(distant, -6.6f, fieldBiome == WildBattleBiome.Basin ? 1.62f : 1.21f, (int)fieldBiome);
            Horizon(strata, -4.9f, .56f, (int)fieldBiome * .89f);

            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * 1.8f;
                Vector3 clearing = new Vector3(x, -.021f, .05f);
                trail.Fan(clearing, 1.39f, .9f, side * 23);
                PlanarBand(detail, clearing + Vector3.up * .013f, 1.15f, 1.18f, .83f, 28, true);

                for (int i = 0; i < 8; i++)
                {
                    float phase = side * .65f + i * 2.39996f;
                    Vector3 at = new Vector3(side * (2.96f + .19f * i), -.024f, -.65f - .34f * (i % 4));
                    strata.Rock(at - Vector3.forward * .25f, new Vector3(.16f, .11f + .05f * (i % 3), .20f), phase);
                    WildBattleGrass(plants, detail, at, .21f + .12f * (i % 3), phase, fieldBiome == WildBattleBiome.Grove);
                }
            }

            switch (fieldBiome)
            {
                case WildBattleBiome.Forest:
                    for (int i = 0; i < 8; i++)
                    {
                        float x = i < 4 ? -5.6f + i * 1.12f : 2.3f + (i - 4) * 1.12f;
                        Vector3 point = new Vector3(x, -.18f, -3.64f - (i % 3) * .42f);
                        float height = 1.65f + i % 3 * .45f;
                        float width = .66f + i % 2 * .13f;
                        landmarks.Stem(point, height, .066f);
                        for (int crown = 0; crown < 3; crown++)
                            WildTreeCrown(plants, point + Vector3.up * (height * (.37f + .18f * crown)), width - .14f * crown, height * .46f, i);
                    }
                    break;
                case WildBattleBiome.Marsh:
                    landmarks.Fan(new Vector3(0, -.028f, -2.9f), 3.38f, .37f, 14);
                    PlanarBand(detail, new Vector3(.15f, -.020f, -2.9f), .62f, .65f, .62f, 28, true);
                    for (int i = 0; i < 14; i++)
                    {
                        float a = i * Mathf.PI * 2 / 14f;
                        var at = new Vector3(Mathf.Sin(a) * 3.42f, 0f, -2.9f + Mathf.Cos(a) * 1.23f);
                        WildBattleGrass(plants, detail, at, .37f + i % 4 * .13f, a, true);
                    }
                    break;
                case WildBattleBiome.Basin:
                    for (int i = 0; i < 11; i++)
                    {
                        float x = i < 5 ? -5.1f + i * .59f : 2.6f + (i - 5) * .54f;
                        Vector3 at = new Vector3(x, -.01f, -2.2f - (i % 4) * .43f);
                        float height = .56f + i % 4 * .31f;
                        strata.Rock(at, new Vector3(.38f, .16f, .37f), i * .68f);
                        WildStageShard(landmarks, at + Vector3.up * .12f, .16f + .052f * (i % 3), height, i * 1.55f);
                    }
                    break;
                case WildBattleBiome.Terraces:
                    for (int i = 0; i < 10; i++)
                    {
                        float x = i < 5 ? -5.5f + i * .82f : 2.21f + (i - 5) * .82f;
                        var at = new Vector3(x, .21f, -2.1f - (i % 4) * .4f);
                        landmarks.Rock(at, new Vector3(.71f, .47f + .11f * (i % 4), .62f), i * .7f);
                        strata.Rock(at - Vector3.forward * .34f, new Vector3(.49f, .25f, .57f), i * .91f);
                    }
                    break;
                default:
                    for (int i = 0; i < 9; i++)
                    {
                        float x = -5.0f + i * 1.25f;
                        var at = new Vector3(x, -.06f, -2.76f - .35f * (i % 3));
                        landmarks.Rock(at, new Vector3(.46f, .27f + .089f * (i % 4), .5f), i * 2f);
                        WildBattleGrass(plants, detail, at + Vector3.forward * .28f, .37f + i % 3 * .07f, i * 2f, true);
                    }
                    break;
            }

            var (ground, path, stone, leaf, landmark, flower) = FieldPalette(fieldBiome);
            Color sky = FieldSky(fieldBiome);
            string key = "wild-battle-" + fieldBiome;
            MeshObject("Wild clearing floor", floor, LumenMaterials.GetSurface("grass", ground, 3.9f));
            MeshObject("Worn footprints", trail, LumenMaterials.GetSurface("stone", path, 2.3f));
            MeshObject("Far island ridge", distant, LumenMaterials.Get(key + "-sky", Color.Lerp(sky, stone, .34f), 0f, .14f, .28f));
            MeshObject("Low weathered ledges", strata, LumenMaterials.Get(key + "-rock", stone, 0f, .32f));
            MeshObject("Clearing plants", plants, LumenMaterials.Get(key + "-plant", leaf, 0f, .29f));
            MeshObject("Native biome landmarks", landmarks, LumenMaterials.Get(key + "-landmark", landmark, .1f, .44f,
                fieldBiome == WildBattleBiome.Basin ? .25f : 0f));
            MeshObject("Petals, stems and field marks", detail, LumenMaterials.Get(key + "-detail", flower, 0f, .4f, .12f));
        }

        private static (Color Ground, Color Path, Color Stone, Color Leaf, Color Landmark, Color Flower) FieldPalette(WildBattleBiome biome) =>
            biome switch
            {
                WildBattleBiome.Forest => (new Color(.26f,.44f,.32f), new Color(.52f,.60f,.44f), new Color(.39f,.52f,.46f),
                    new Color(.22f,.48f,.37f), new Color(.44f,.35f,.26f), new Color(.86f,.77f,.47f)),
                WildBattleBiome.Basin => (new Color(.43f,.52f,.64f), new Color(.65f,.66f,.78f), new Color(.43f,.51f,.69f),
                    new Color(.45f,.67f,.68f), new Color(.45f,.75f,.94f), new Color(.72f,.86f,.98f)),
                WildBattleBiome.Marsh => (new Color(.36f,.47f,.34f), new Color(.55f,.61f,.39f), new Color(.46f,.55f,.47f),
                    new Color(.37f,.59f,.43f), new Color(.36f,.64f,.67f), new Color(.87f,.71f,.38f)),
                WildBattleBiome.Terraces => (new Color(.57f,.43f,.32f), new Color(.69f,.55f,.40f), new Color(.59f,.44f,.35f),
                    new Color(.50f,.62f,.34f), new Color(.71f,.50f,.38f), new Color(.92f,.72f,.43f)),
                _ => (new Color(.36f,.56f,.35f), new Color(.60f,.61f,.43f), new Color(.45f,.61f,.52f),
                    new Color(.34f,.60f,.41f), new Color(.53f,.63f,.52f), new Color(.97f,.64f,.49f))
            };

        private static void WildBattleGrass(CampusMeshDraft leaves, CampusMeshDraft paint, Vector3 position,
            float height, float phase, bool bloom)
        {
            for (int i = 0; i < 5; i++)
            {
                float a = phase + i * 2.39996f;
                Vector3 outwards = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a));
                leaves.Leaf(position, outwards * (.14f + i * .027f) + Vector3.up * (height - .027f * i), .045f);
            }
            if (!bloom) return;
            leaves.Stem(position, height, .009f);
            paint.Flower(position + Vector3.up * height, .058f, phase);
        }

        private static void WildTreeCrown(CampusMeshDraft mesh, Vector3 origin, float width, float height, float phase)
        {
            for (int i = 0; i < 7; i++)
            {
                float a = phase + i * Mathf.PI * 2 / 7f, b = phase + (i + 1) * Mathf.PI * 2 / 7f;
                Vector3 start = origin + new Vector3(Mathf.Sin(a) * width, i % 2 * .04f, Mathf.Cos(a) * width);
                Vector3 end = origin + new Vector3(Mathf.Sin(b) * width, (i + 1) % 2 * .04f, Mathf.Cos(b) * width);
                mesh.Triangle(start, end, origin + Vector3.up * height, true);
            }
        }

        private static void WildStageShard(CampusMeshDraft mesh, Vector3 origin, float width, float height, float phase)
        {
            Vector3 lean = new Vector3(Mathf.Sin(phase) * .15f, height, Mathf.Cos(phase) * .11f);
            for (int i = 0; i < 6; i++)
            {
                float a = phase + i * Mathf.PI / 3, b = phase + (i + 1) * Mathf.PI / 3;
                Vector3 start = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)) * width;
                Vector3 end = new Vector3(Mathf.Sin(b), 0f, Mathf.Cos(b)) * width;
                Vector3 shoulder = lean * .75f;
                mesh.Quad(origin + start * .70f, origin + end * .70f, origin + end + shoulder, origin + start + shoulder);
                mesh.Triangle(origin + start + shoulder, origin + end + shoulder, origin + lean);
            }
        }
    }
}
