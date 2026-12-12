using UnityEngine;

namespace Lumen.World
{
    public static partial class AcademyWorld
    {
        public const string EmoteShopStationId = "academy-emote-gallery";
        public const string EmoteShopName = "Obchod akadémie";
        public const float EmoteShopInteractionRadius = 2.65f;
        private static readonly Vector3 EmoteShopLocation = new Vector3(-10.6f, 0, 7.9f);
        private static readonly Quaternion EmoteShopFacing = Quaternion.Euler(0, 68, 0);
        public static readonly Vector3 EmoteShopEntrance = EmoteShopLocation + EmoteShopFacing * Vector3.forward * 1.34f;

        private sealed partial class Builder
        {
            private static Mesh emoteShopWood, emoteShopGold, emoteShopWine, emoteShopCloth, emoteShopSign;

            private void AcademyEmoteShop()
            {
                var shop = MathGroup("Academy / Emote gallery", root, EmoteShopLocation);
                shop.localRotation = EmoteShopFacing;
                var point = MathGroup("Interactive / Emote gallery counter", shop, Vector3.forward * 1.34f);
                var station = point.gameObject.AddComponent<InteractiveStation>();
                station.Id = EmoteShopStationId;
                station.Subject = "math";
                station.Mode = "emote-shop";
                station.Prompt = "Galéria gest · obchod";
                station.InteractionRadius = EmoteShopInteractionRadius;
                layout.Stations.Add(station);
                ExpeditionSolidBox(shop, "Gallery counter collision", new Vector3(0, .51f, .12f), new Vector3(2.64f, 1.02f, .65f));
                ExpeditionSolidBox(shop, "Gallery back wall collision", new Vector3(0, 1.16f, -.71f), new Vector3(2.7f, 2.32f, .18f));
                if (headless) return;

                Color timber = new Color32(70, 73, 64, 255);
                Color wine = new Color32(141, 64, 80, 255);
                Color canvas = new Color32(244, 223, 177, 255);
                if (!emoteShopWood) BuildEmoteShopMeshes();
                AddIslandMotifMesh(shop, "Carved walnut shelves and counter", emoteShopWood,
                    LumenMaterials.Get("emote gallery / dark timber", timber, .03f, .38f), Vector3.zero);
                AddIslandMotifMesh(shop, "Brass trim and register", emoteShopGold,
                    LumenMaterials.Get("emote gallery / brass", brass, .40f, .59f), Vector3.zero);
                AddIslandMotifMesh(shop, "Burgundy awning stripes and runner", emoteShopWine,
                    LumenMaterials.Get("emote gallery / wine cloth", wine, 0, .22f), Vector3.zero);
                AddIslandMotifMesh(shop, "Cream awning stripes and porcelain", emoteShopCloth,
                    LumenMaterials.Get("emote gallery / canvas", canvas, 0, .34f), Vector3.zero);
                RoutePlate(shop, new Vector3(0, 2.48f, .89f), "GALÉRIA GEST", "GESTÁ · ŠATNÍK", brass, 2.40f, true);
                ArrivalArrow(shop, "Open gallery approach", new Vector3(0, .023f, 2.32f), Vector3.back, brass);

                var crest = AddIslandMotifMesh(shop, "Orbit's rotating brass sign", emoteShopSign,
                    LumenMaterials.Get("emote gallery / inlaid highlight", new Color32(247, 198, 121, 255), .44f, .62f, .13f),
                    new Vector3(0, 3.21f, -.10f));
                crest.gameObject.AddComponent<EmoteGallerySignMotion>();
            }

            private static void BuildEmoteShopMeshes()
            {
                var wood = new CampusMeshDraft();
                var gold = new CampusMeshDraft();
                var wine = new CampusMeshDraft();
                var cloth = new CampusMeshDraft();
                var sign = new CampusMeshDraft();

                wood.Box(new Vector3(0, .52f, .12f), new Vector3(2.64f, 1.04f, .65f));
                wood.Box(new Vector3(0, 1.16f, -.71f), new Vector3(2.7f, 2.32f, .18f));
                cloth.Box(new Vector3(0, 1.05f, .12f), new Vector3(2.82f, .12f, .75f));
                gold.Box(new Vector3(0, 1.01f, .449f), new Vector3(2.64f, .06f, .025f));
                for (int panel = -1; panel <= 1; panel++)
                {
                    float x = panel * .81f;
                    wine.Box(new Vector3(x, .55f, .451f), new Vector3(.72f, .62f, .026f));
                    gold.Box(new Vector3(x, .54f, .468f), new Vector3(.12f, .12f, .018f));
                    gold.Box(new Vector3(x, .25f, .468f), new Vector3(.68f, .025f, .018f));
                }
                for (int side = -1; side <= 1; side += 2)
                {
                    wood.Box(new Vector3(side * 1.34f, 1.15f, -.71f), new Vector3(.12f, 2.3f, .18f));
                    gold.Box(new Vector3(side * 1.34f, 2.36f, .11f), new Vector3(.075f, .075f, 1.78f));
                    gold.Box(new Vector3(side * 1.02f, 1.53f, -.59f), new Vector3(.51f, .06f, .22f));
                    cloth.Box(new Vector3(side * 1.02f, 1.66f, -.57f), new Vector3(.18f, .20f, .15f));
                }
                wood.Box(new Vector3(0, 1.20f, -.58f), new Vector3(2.48f, .08f, .27f));
                wood.Box(new Vector3(0, 1.88f, -.58f), new Vector3(2.48f, .08f, .27f));
                gold.Box(new Vector3(.72f, 1.20f, .05f), new Vector3(.31f, .22f, .27f));
                wine.Box(new Vector3(0, .012f, 1.38f), new Vector3(2.12f, .022f, 1.82f));
                gold.Box(new Vector3(-1.01f, .025f, 1.38f), new Vector3(.027f, .016f, 1.78f));
                gold.Box(new Vector3(1.01f, .025f, 1.38f), new Vector3(.027f, .016f, 1.78f));

                const int stripes = 9;
                for (int stripe = 0; stripe < stripes; stripe++)
                {
                    float left = Mathf.Lerp(-1.51f, 1.51f, (float)stripe / stripes);
                    float right = Mathf.Lerp(-1.51f, 1.51f, (stripe + 1f) / stripes);
                    var fabric = stripe % 2 == 0 ? wine : cloth;
                    for (int curve = 0; curve < 3; curve++)
                    {
                        float a = curve / 3f, b = (curve + 1f) / 3f;
                        fabric.Quad(Awning(left, a), Awning(left, b), Awning(right, b), Awning(right, a), true);
                    }
                    Vector3 lipA = Awning(left, 1), lipB = Awning(right, 1);
                    Vector3 scallop = (lipA + lipB) * .5f + Vector3.down * .12f;
                    fabric.Triangle(lipA, lipB, scallop, true);
                }

                // Two tilted rings and two orbiting facets make a readable three-dimensional silhouette.
                for (int ring = -1; ring <= 1; ring += 2)
                {
                    Quaternion tilt = Quaternion.Euler(15, ring * 31, 0);
                    for (int edge = 0; edge < 20; edge++)
                    {
                        float a = edge * Mathf.PI / 10, b = (edge + 1f) * Mathf.PI / 10;
                        Vector3 from = tilt * new Vector3(Mathf.Sin(a), Mathf.Cos(a), 0);
                        Vector3 to = tilt * new Vector3(Mathf.Sin(b), Mathf.Cos(b), 0);
                        sign.Quad(from * .36f, from * .31f, to * .31f, to * .36f, true);
                    }
                }
                sign.Rock(new Vector3(0, .015f, 0), new Vector3(.11f, .22f, .11f), .25f);
                sign.Rock(new Vector3(.32f, -.15f, .015f), new Vector3(.055f, .12f, .055f), .75f);

                emoteShopWood = wood.ToMesh("Emote gallery furniture");
                emoteShopGold = gold.ToMesh("Emote gallery inlay");
                emoteShopWine = wine.ToMesh("Emote gallery wine cloth");
                emoteShopCloth = cloth.ToMesh("Emote gallery cream cloth");
                emoteShopSign = sign.ToMesh("Orbit shop emblem");
            }

            private static Vector3 Awning(float x, float t)
                => new Vector3(x, 2.78f - .15f * t - .17f * t * t, Mathf.Lerp(-.78f, .96f, t));
        }
    }

    internal sealed class EmoteGallerySignMotion : MonoBehaviour
    {
        private void Update()
        {
            if (WorldAnimation.Frozen) return;
            transform.Rotate(0, 28 * Time.deltaTime, 0, Space.Self);
        }
    }
}
