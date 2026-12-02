using UnityEngine;

namespace Lumen.World
{
    public static partial class AcademyWorld
    {
        private sealed partial class Builder
        {
            private void PetArenaExhibit()
            {
                var exhibit = new GameObject("Arena / Knowledge companions").transform;
                exhibit.SetParent(root, false);
                exhibit.localPosition = new Vector3(12, .12f, 4);
                Disc("Duel dais", exhibit, Vector3.zero, 3.8f, .14f, cream, true);
                Disc("Slate arena inlay", exhibit, Vector3.up * .16f, 3.5f, .035f, new Color(.48f,.52f,.56f), true);
                ArenaTrainingCollision(exhibit);
                if (!headless) ArenaTrainingCraft(exhibit);
                for (int i = 0; i < 2; i++)
                {
                    var podium = new GameObject("Companion showcase").transform; podium.SetParent(exhibit, false);
                    podium.localPosition = new Vector3(i == 0 ? -1.8f : 1.8f, .3f, 0);
                    podium.localRotation = Quaternion.Euler(0, i == 0 ? 55 : -55, 0);
                    Disc("Companion podium", podium, Vector3.zero, 1.12f, .12f, cream, true);
                    if (headless) continue;
                    var pet = CompanionModels.Build(podium, i == 0 ? 4 : 7, i == 0 ? new Color(.45f,.58f,.52f) : new Color(.55f,.51f,.46f));
                    if (pet)
                    {
                        pet.localScale *= 1.5f;
                        // Ground each actual silhouette on the podium, rather than giving all ten
                        // species the same root offset (their authored feet have different heights).
                        float lowest = float.PositiveInfinity;
                        foreach (var renderer in pet.GetComponentsInChildren<MeshRenderer>())
                            lowest = Mathf.Min(lowest, renderer.bounds.min.y);
                        if (float.IsFinite(lowest)) pet.position += Vector3.up * (podium.position.y + .12f - lowest);
                    }
                    WorldLabels.Create(podium, i == 0 ? "ZLOMKO" : "GEORA", new Vector3(0, 1.9f, 0), .4f, stone);
                }
                if (headless) return;
                WorldLabels.Create(exhibit, "ARÉNA VEDOMOSTÍ", new Vector3(0, 3.35f, 0), .72f, stone);
                WorldLabels.Create(exhibit, "VYRIEŠ  ·  ZVOĽ ŤAH  ·  OBJAV", new Vector3(0, .6f, 3), .3f, stone);
            }

            private static void ArenaTrainingCollision(Transform exhibit)
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    RestGroveBox(exhibit, "Arena frame base collision", new Vector3(side * 2.1f, .30f, -1.8f), new Vector3(.48f, .60f, .48f));
                    RestGroveBox(exhibit, "Arena timber post collision", new Vector3(side * 2.1f, 1.67f, -1.8f), new Vector3(.13f, 2.75f, .13f));
                    RestGroveBox(exhibit, "Arena training bench collision", new Vector3(side * 2.6f, .48f, .55f), new Vector3(.40f, .13f, 1.35f));
                }
                RestGroveBox(exhibit, "Arena rear lintel collision", new Vector3(0, 2.94f, -1.8f), new Vector3(4.4f, .15f, .16f));
            }

            private void ArenaTrainingCraft(Transform exhibit)
            {
                var motion = exhibit.gameObject.AddComponent<CampusAmbientMotion>();
                var limestone = new CampusMeshDraft(); var bronze = new CampusMeshDraft(); var timber = new CampusMeshDraft();
                // Low, open rear framing leaves the actors and the approach from the arena station visible.
                for (int side = -1; side <= 1; side += 2)
                {
                    float x = side * 2.1f;
                    limestone.Box(new Vector3(x, .30f, -1.8f), new Vector3(.48f, .60f, .48f));
                    timber.Box(new Vector3(x, 1.67f, -1.8f), new Vector3(.13f, 2.75f, .13f));
                    bronze.Box(new Vector3(x, 3.12f, -1.8f), new Vector3(.20f, .09f, .20f));
                    bronze.Stem(new Vector3(x, 3.16f, -1.8f), .16f, .055f);
                    // Worn benches and equipment trays give the training circle a lived-in scale.
                    timber.Box(new Vector3(side * 2.6f, .48f, .55f), new Vector3(.40f, .13f, 1.35f));
                    for (int foot = -1; foot <= 1; foot += 2)
                        bronze.Box(new Vector3(side * 2.6f, .25f, .55f + foot * .43f), new Vector3(.28f, .42f, .08f));
                    limestone.Box(new Vector3(side * 2.75f, .24f, 1.65f), new Vector3(.52f, .08f, .42f));
                    for (int marker = 0; marker < 3; marker++)
                        bronze.Rock(new Vector3(side * 2.75f + (marker - 1) * .12f, .32f, 1.65f), new Vector3(.055f, .07f, .055f), marker);
                }
                timber.Box(new Vector3(0, 2.94f, -1.8f), new Vector3(4.4f, .15f, .16f));
                bronze.Box(new Vector3(0, 3.035f, -1.8f), new Vector3(4.4f, .025f, .19f));
                for (int ring = 0; ring < 2; ring++)
                    for (int tick = 0; tick < 24; tick++)
                    {
                        float angle = tick * Mathf.PI / 12;
                        float radius = ring == 0 ? 3.12f : .68f;
                        bronze.Rock(new Vector3(Mathf.Sin(angle) * radius, .20f, Mathf.Cos(angle) * radius),
                            new Vector3(.025f, .008f, tick % 3 == 0 ? .12f : .065f), angle);
                    }
                ArenaCraftMesh("Arena / dressed limestone and practice trays", exhibit, limestone,
                    LumenMaterials.GetSurface("stone", cream, 1, 0, .30f), motion);
                ArenaCraftMesh("Arena / bronze measuring marks and fittings", exhibit, bronze,
                    LumenMaterials.Get("arena-worn-bronze", new Color(.62f, .49f, .29f), .45f, .48f), motion);
                ArenaCraftMesh("Arena / training benches and timber frame", exhibit, timber,
                    LumenMaterials.GetSurface("wood", new Color(.37f, .29f, .21f), 1, 0, .28f), motion);
                for (int side = -1; side <= 1; side += 2)
                {
                    var cloth = new CampusMeshDraft();
                    for (int strip = 0; strip < 5; strip++)
                    {
                        float x0 = -.42f + strip * .168f, x1 = x0 + .168f;
                        cloth.Quad(new Vector3(x0, .57f, 0), new Vector3(x0, -.45f + Mathf.Abs(x0) * .28f, 0),
                            new Vector3(x1, -.45f + Mathf.Abs(x1) * .28f, 0), new Vector3(x1, .57f, 0), true);
                    }
                    var flag = ArenaCraftMesh("Arena / woven trainer pennant", exhibit, cloth,
                        LumenMaterials.Get("arena-linen-" + side, side < 0 ? new Color(.35f, .48f, .43f) : new Color(.64f, .47f, .29f), 0, .23f), motion);
                    flag.transform.localPosition = new Vector3(side * 1.90f, 2.31f, -1.70f);
                    motion.AddCloth(flag.GetComponent<MeshFilter>(), side * 1.6f);
                }
            }

            private static GameObject ArenaCraftMesh(string title, Transform parent, CampusMeshDraft draft, Material material, CampusAmbientMotion motion)
            {
                var item = new GameObject(title, typeof(MeshFilter), typeof(MeshRenderer)); item.transform.SetParent(parent, false);
                Mesh mesh = draft.ToMesh(title); motion.OwnMesh(mesh); item.GetComponent<MeshFilter>().sharedMesh = mesh;
                var renderer = item.GetComponent<MeshRenderer>(); renderer.sharedMaterial = material;
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                renderer.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
                renderer.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
                return item;
            }
        }
    }
}
