using System.Collections.Generic;
using Lumen.Core;
using UnityEngine;

namespace Lumen.World
{
    public static partial class AcademyWorld
    {
        internal static IReadOnlyList<WildFieldSite> WildFieldSites => WildFieldCatalog.Sites;

        private static class WildFieldCatalog
        {
            public static readonly IReadOnlyList<WildFieldSite> Sites = System.Array.AsReadOnly(new[]
            {
                new WildFieldSite("wind-leaves", "Veterná vyhliadka", "Jazerný háj", WildWorldCenter,
                    new Vector2(10.35f, -2.8f), Color32From(78, 205, 177),
                    "Od vstupu sa drž východného brehu. Hľadaj smerovku medzi tyrkysovými kameňmi.",
                    "Tento model pripomína veternú smerovku. Vietor viac zatlačí na jej širšiu zadnú časť a otočí šípku tak, aby ukazovala, odkiaľ fúka.",
                    new Question
                    {
                        Id = "wild-observation-wind-leaves",
                        Prompt = "Smerovka ukazuje na sever. Odkiaľ fúka vietor?",
                        Options = new[] { "Zo severu", "Z juhu", "Zo západu" },
                        CorrectOption = 0,
                        Explanation = "Hrot smeruje proti vetru. Ak ukazuje na sever, vietor prichádza zo severu."
                    },
                    new Vector2(3, .65f), new Vector2(5, -.95f), new Vector2(7.15f, -1.55f), new Vector2(8.5f, -3.65f),
                    new Vector2(10.20f, -3.85f), new Vector2(10.75f, -1.1f), new Vector2(10.3f, 1.2f),
                    new Vector2(8.6f, 1.55f), new Vector2(5.8f, 1.85f), new Vector2(5.3f, 2.8f)),
                new WildFieldSite("copper-meridian", "Medený meridián", "Západné terasy", WildAnnexCenter,
                    new Vector2(-6.06f, 2.5f), Color32From(222, 157, 102),
                    "Za západným mostom hľadaj medené kruhy na západnej strane terás.",
                    "Dve kružnice majú spoločný stred. Tá vonkajšia má dvojnásobný polomer, preto má aj dvojnásobný obvod.",
                    new Question
                    {
                        Id = "wild-observation-copper-meridian",
                        Prompt = "Vnútorná kružnica má polomer 3 m, vonkajšia 6 m. Aký obvod má vonkajšia kružnica oproti vnútornej?",
                        Options = new[] { "Rovnaký", "Dvojnásobný", "Štvornásobný" },
                        CorrectOption = 1,
                        Explanation = "Obvod počítame ako 2πr. Keď polomer zdvojnásobíš, zdvojnásobí sa aj obvod."
                    },
                    new Vector2(-3.7f, 3.85f), new Vector2(-5.5f, 3.45f), new Vector2(-6.38f, 2.42f),
                    new Vector2(-5.63f, 1.72f), new Vector2(-4.85f, 1.74f)),
                new WildFieldSite("tide-crown", "Koruna prílivu", "Severné pobrežie", WildNorthCenter,
                    new Vector2(9.27f, 5.58f), Color32From(155, 172, 252),
                    "Na severnom ostrove sleduj fialové kamene pozdĺž východného pobrežia.",
                    "Hranol odkláňa svetlo na svojich plochách. Rôzne farby sa odklonia rôzne, preto sa biele svetlo môže rozložiť na farebné pásy.",
                    new Question
                    {
                        Id = "wild-observation-tide-crown",
                        Prompt = "Prečo za hranolom vidíš farebné pásy?",
                        Options = new[] { "Hranol vytvára nové farby.", "Všetky farby sa odkláňajú rovnako.", "Farby sa odkláňajú o rôzne uhly." },
                        CorrectOption = 2,
                        Explanation = "Každá zložka bieleho svetla sa v skle láme trochu inak. Za hranolom ich preto vidíš vedľa seba."
                    },
                    new Vector2(4.2f, 5.2f), new Vector2(6.9f, 5.1f), new Vector2(8.8f, 6.55f), new Vector2(10f, 4.4f),
                    new Vector2(8.9f, 3.28f), new Vector2(6.6f, 2.72f), new Vector2(5.3f, 2.1f))
            });
        }

        private static Color Color32From(byte r, byte g, byte b) => new Color32(r, g, b, 255);

        private sealed partial class Builder
        {
            private InteractiveStation[] BuildWildFieldSites(Transform grove)
            {
                var stations = new InteractiveStation[WildFieldSites.Count];
                for (int i = 0; i < WildFieldSites.Count; i++)
                {
                    WildFieldSite site = WildFieldSites[i];
                    var region = MathGroup("Terénne zápisky / " + site.Region, grove, site.Center - WildWorldCenter);
                    BuildWildFieldTrail(region, site);
                    BuildWildHeadland(region, site, i);

                    var note = MathGroup("Terénny zápis / " + site.Title, region, site.Position - site.Center);
                    Disc("Enamel trail seal", note, Vector3.up * .054f, .45f, .045f, site.Accent, false, .13f, .56f);
                    Ring(note, Vector3.up * .063f, .62f, new Color(.90f, .78f, .52f), Vector3.zero);
                    stations[i] = WildStation(note, site.StationId, "Prečítať zápis · " + site.Title, 1.55f);
                }
                return stations;
            }

            private static void BuildWildFieldTrail(Transform region, WildFieldSite site)
            {
                var gravel = new CampusMeshDraft();
                var marks = new CampusMeshDraft();
                for (int i = 1; i < site.Route.Count; i++)
                {
                    Vector2 from = site.Route[i - 1], to = site.Route[i];
                    Vector2 step = to - from;
                    Vector3 along = new Vector3(step.x, 0, step.y).normalized;
                    Vector3 across = Vector3.Cross(Vector3.up, along);
                    int pieces = Mathf.Max(2, Mathf.CeilToInt(step.magnitude / .68f));
                    float pieceHalfLength = step.magnitude / pieces * .38f;
                    for (int part = 0; part < pieces; part++)
                    {
                        var point = Vector2.Lerp(from, to, (part + .5f) / pieces);
                        var center = new Vector3(point.x, .045f, point.y);
                        float halfWidth = .37f + .06f * Mathf.Sin(part * 1.4f + i);
                        Vector3 forward = along * pieceHalfLength, side = across * halfWidth;
                        gravel.Quad(center - forward - side, center + forward - side,
                            center + forward + side * .93f, center - forward + side);
                        if ((part + i) % 3 == 0)
                        {
                            Vector3 mark = center + Vector3.up * .006f;
                            marks.Triangle(mark + along * .18f, mark - along * .075f + across * .12f,
                                mark - along * .075f - across * .12f);
                        }
                    }
                }
                AddIslandMotifMesh(region, "Hand-laid coastal stepping stones", gravel.ToMesh("Wild field trail stone"),
                    LumenMaterials.GetSurface("stone", Color.Lerp(new Color(.48f, .41f, .32f), site.Accent, .21f), 1.3f), Vector3.zero);
                AddIslandMotifMesh(region, "Field trail enamel arrows", marks.ToMesh("Wild field trail arrows"),
                    LumenMaterials.Get("wild-field-trail/" + site.StationId, site.Accent, .12f, .62f), Vector3.zero);
            }

            private void BuildWildHeadland(Transform region, WildFieldSite site, int style)
            {
                Vector3 outward = (site.Position - site.Center);
                outward.y = 0;
                outward.Normalize();
                var landmark = MathGroup("Panorama / " + site.Title, region, site.Position - site.Center + outward * 1.27f);
                landmark.localPosition -= Vector3.up * site.Position.y;
                landmark.localRotation = Quaternion.LookRotation(-outward);
                Color slate = Color32From(72, 92, 96), ivory = Color32From(227, 212, 176), copper = Color32From(181, 118, 76);
                Disc("Foundation slab", landmark, Vector3.up * .13f, .53f, .18f, slate, true, .08f);
                Disc("Ivory rim", landmark, Vector3.up * .166f, .46f, .043f, ivory, false, .15f, .55f);
                WorldLabels.Create(landmark, site.Title, new Vector3(0, 1.42f, .66f), .52f, cream);

                var stonework = new CampusMeshDraft();
                var ornament = new CampusMeshDraft();
                switch (style)
                {
                    case 0:
                        BuildWindLeaves(landmark, site, stonework, ornament);
                        break;
                    case 1:
                        BuildCopperMeridian(landmark, site, stonework, ornament);
                        break;
                    default:
                        BuildTideCrown(landmark, stonework, ornament);
                        break;
                }
                AddIslandMotifMesh(landmark, "Weathered landmark frame", stonework.ToMesh("Wild headland frame"),
                    LumenMaterials.GetSurface("stone", Color.Lerp(slate, ivory, .37f), 1.55f), Vector3.zero);
                AddIslandMotifMesh(landmark, "Inlaid landmark details", ornament.ToMesh("Wild headland enamel"),
                    LumenMaterials.Get("wild-field-sculpture/" + site.StationId, style == 1 ? copper : site.Accent, .26f, .72f, .07f), Vector3.zero);

                BuildWildCoastalLayers(region, site, style, outward);
            }

            private void BuildWindLeaves(Transform landmark, WildFieldSite site, CampusMeshDraft stonework, CampusMeshDraft ornament)
            {
                stonework.Box(Vector3.up * .40f, new Vector3(.46f, .49f, .47f));
                stonework.Rock(Vector3.up * 1.25f, new Vector3(.27f, 1.30f, .23f), .81f);
                for (int i = 0; i < 3; i++)
                {
                    float side = i % 2 == 0 ? -1f : 1f;
                    Vector3 from = new Vector3(0, 1.35f + i * .31f, 0);
                    Vector3 to = new Vector3(side * (.80f - i * .11f), 2.08f + i * .32f, .07f * i);
                    ornament.Leaf(from, to - from, .26f - i * .035f);
                }
                var vane = MathGroup("Wind-runner", landmark, Vector3.up * 2.82f);
                var fins = new CampusMeshDraft();
                for (int i = 0; i < 3; i++)
                {
                    Vector3 direction = Quaternion.Euler(0, i * 120, 0) * Vector3.forward;
                    fins.Leaf(Vector3.zero, direction * (i == 0 ? .79f : .52f) + Vector3.up * .18f, .19f);
                }
                AddIslandMotifMesh(vane, "Three green wind vanes", fins.ToMesh("Wild wind vanes"),
                    LumenMaterials.Get("wild-wind-vanes", site.Accent, .24f, .68f, .09f), Vector3.zero);
                vane.gameObject.AddComponent<WildLandmarkMotion>().Initialize(31f);
            }

            private void BuildCopperMeridian(Transform landmark, WildFieldSite site, CampusMeshDraft stonework, CampusMeshDraft ornament)
            {
                stonework.Box(Vector3.up * .35f, new Vector3(.52f, .42f, .49f));
                for (int side = -1; side <= 1; side += 2)
                    stonework.Box(new Vector3(side * .29f, .76f, 0), new Vector3(.19f, .98f, .28f));
                Vector3 hub = Vector3.up * 1.9f;
                WildVerticalRing(stonework, hub, 1.05f, .94f);
                WildVerticalRing(ornament, hub + Vector3.forward * .066f, .95f, .87f);
                WildVerticalRing(ornament, hub + Vector3.forward * .068f, .475f, .418f);
                var pointer = MathGroup("Meridian needle", landmark, hub + Vector3.forward * .09f);
                var needle = new CampusMeshDraft();
                needle.Triangle(Vector3.up * .82f, new Vector3(-.12f, -.27f, 0), new Vector3(.12f, -.27f, 0), true);
                needle.Rock(Vector3.zero, Vector3.one * .16f, 0);
                AddIslandMotifMesh(pointer, "Copper needle", needle.ToMesh("Wild meridian needle"),
                    LumenMaterials.Get("wild-meridian-needle", site.Accent, .19f, .57f, .13f), Vector3.zero);
                pointer.localRotation = Quaternion.Euler(0, 0, -34);
            }

            private static void WildVerticalRing(CampusMeshDraft draft, Vector3 center, float outer, float inner)
            {
                const int segments = 32;
                for (int i = 0; i < segments; i++)
                {
                    float a = i * 2f * Mathf.PI / segments, b = (i + 1) * 2f * Mathf.PI / segments;
                    Vector3 p = new Vector3(Mathf.Sin(a), Mathf.Cos(a), 0), q = new Vector3(Mathf.Sin(b), Mathf.Cos(b), 0);
                    draft.Quad(center + p * inner, center + q * inner, center + q * outer, center + p * outer, true);
                }
            }

            private void BuildTideCrown(Transform landmark, CampusMeshDraft stonework, CampusMeshDraft ornament)
            {
                stonework.Rock(Vector3.up * .48f, new Vector3(.63f, .62f, .55f), .16f);
                for (int i = 0; i < 5; i++)
                {
                    float angle = i * Mathf.PI * .4f;
                    Vector3 direction = new Vector3(Mathf.Sin(angle), 0, Mathf.Cos(angle));
                    Vector3 foot = direction * .54f + Vector3.up * (.62f + .13f * (i % 3));
                    ornament.Rock(foot, new Vector3(.22f + .05f * (i % 3), .93f + .19f * i, .22f), angle);
                }
                var prism = MathGroup("Floating tide prism", landmark, Vector3.up * 2.48f);
                var facets = new CampusMeshDraft();
                facets.Rock(Vector3.zero, new Vector3(.43f, .71f, .43f), .39f);
                AddIslandMotifMesh(prism, "Mother-of-pearl prism", facets.ToMesh("Wild tide prism"),
                    LumenMaterials.Get("wild-tide-prism", new Color(.44f, .76f, .94f), .11f, .82f, .25f), Vector3.zero);
                prism.gameObject.AddComponent<WildLandmarkMotion>().Initialize(20f);
            }

            private static void BuildWildCoastalLayers(Transform region, WildFieldSite site, int style, Vector3 outward)
            {
                float edge = style == 0 ? WildWorldRadius : style == 1 ? WildAnnexRadius : WildNorthRadius;
                float centerAngle = Mathf.Atan2(outward.x, outward.z);
                var strata = new CampusMeshDraft();
                var growth = new CampusMeshDraft();
                var tracedGrass = new CampusMeshDraft();
                for (int i = 0; i < 16; i++)
                {
                    float angle = centerAngle + (i - 7.5f) * .057f;
                    float next = angle + .057f;
                    Vector3 radial = new Vector3(Mathf.Sin(angle), 0, Mathf.Cos(angle));
                    Vector3 n = new Vector3(Mathf.Sin(next), 0, Mathf.Cos(next));
                    Vector3 outside = radial * (edge - .14f), outsideNext = n * (edge - .14f);
                    Vector3 lip = outside - radial * (.36f + .07f * (i % 4));
                    Vector3 lipNext = outsideNext - n * (.36f + .07f * ((i + 1) % 4));
                    tracedGrass.Quad(lip + Vector3.up * .011f, outside + Vector3.up * .011f,
                        outsideNext + Vector3.up * .011f, lipNext + Vector3.up * .011f);
                    Vector3 rock = radial * (edge - .16f) + Vector3.down * (.38f + .017f * (i % 4));
                    strata.Rock(rock, new Vector3(.38f + .11f * (i % 3), .43f + .14f * (i % 3), .34f), angle);
                    if (i % 3 == 0)
                    {
                        Vector3 basePoint = radial * (edge - .48f) + Vector3.up * .02f;
                        for (int leaf = 0; leaf < 3; leaf++)
                            growth.Leaf(basePoint, Quaternion.Euler(0, leaf * 92f, 0) * radial * .22f +
                                Vector3.up * (.24f + .105f * leaf), .045f + leaf * .016f);
                    }
                }
                AddIslandMotifMesh(region, "Weathered headland strata", strata.ToMesh("Wild coastal layered outcrops"),
                    LumenMaterials.GetSurface("stone", Color.Lerp(new Color(.40f, .45f, .43f), site.Accent, .24f), 1.35f), Vector3.zero);
                AddIslandMotifMesh(region, "Shoreline turf ribbon", tracedGrass.ToMesh("Wild coastal turf edge"),
                    LumenMaterials.GetSurface("grass", Color.Lerp(new Color(.25f, .45f, .33f), site.Accent, .37f), 1.7f), Vector3.zero);
                AddIslandMotifMesh(region, "Silhouette of coastal plants", growth.ToMesh("Wild coastal plants"),
                    LumenMaterials.Get("wild-coastal-leaves/" + site.StationId, Color.Lerp(new Color(.26f, .50f, .32f), site.Accent, .46f)), Vector3.zero);
            }
        }
    }

    internal sealed class WildFieldSite
    {
        internal WildFieldSite(string id, string title, string region, Vector3 center, Vector2 position,
            Color accent, string routeHint, string observation, Question observationCheck, params Vector2[] route)
        {
            StationId = "wild-world-field-" + id;
            Receipt = "wild-field-note:" + id;
            Title = title;
            Region = region;
            Center = center;
            Position = center + new Vector3(position.x, .045f, position.y);
            Accent = accent;
            RouteHint = routeHint;
            Observation = observation;
            ObservationCheck = observationCheck;
            Route = System.Array.AsReadOnly(route);
        }

        public const int XP = 15;
        public const int Coins = 20;
        public string StationId { get; }
        public string Receipt { get; }
        public string Title { get; }
        public string Region { get; }
        public string RouteHint { get; }
        public string Observation { get; }
        public Question ObservationCheck { get; }
        public Vector3 Position { get; }
        public Vector3 Center { get; }
        public Color Accent { get; }
        public IReadOnlyList<Vector2> Route { get; }

        public Vector3 RoutePoint(int index)
        {
            Vector2 point = Route[index];
            return Center + new Vector3(point.x, .045f, point.y);
        }
    }

    internal sealed class WildLandmarkMotion : MonoBehaviour
    {
        private float degreesPerSecond;

        public void Initialize(float turns) => degreesPerSecond = turns;

        private void Update()
        {
            if (!WorldAnimation.Frozen) transform.Rotate(0f, degreesPerSecond * Time.deltaTime, 0f);
        }
    }
}
