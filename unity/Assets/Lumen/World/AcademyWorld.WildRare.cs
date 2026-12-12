using Lumen.Core;
using UnityEngine;

namespace Lumen.World
{
    public static partial class AcademyWorld
    {
        private static readonly Vector3[] RareWildAnchors =
        {
            new Vector3(-132f, .045f, -18f),
            new Vector3(-126f, .045f, 35f)
        };

        internal static RareWildSite[] BuildRareWildSites(Transform wildRoot) => new Builder(false).CreateRareWildSites(wildRoot);
        internal static Vector3 WildRarePosition(int index) => RareWildAnchors[index];

        private sealed partial class Builder
        {
            public RareWildSite[] CreateRareWildSites(Transform wildRoot)
            {
                var sites = new RareWildSite[WildRareRules.Sightings.Count];
                for (int index = 0; index < sites.Length; index++)
                {
                    WildRareSighting sighting = WildRareRules.Sightings[index];
                    bool electrical = index == 0;
                    Color accent = electrical ? new Color(.34f, 1f, .88f) : new Color(1f, .80f, .37f);
                    Color earth = electrical ? new Color(.25f, .48f, .39f) : new Color(.56f, .42f, .60f);
                    var site = MathGroup("Vzácne nálezisko / " + sighting.SiteName, wildRoot, RareWildAnchors[index] - WildWorldCenter);
                    var rests = new CampusMeshDraft();
                    var stones = new CampusMeshDraft();
                    for (int post = 0; post < 6; post++)
                    {
                        float angle = (post + .4f) * Mathf.PI / 3;
                        Vector3 basePoint = new Vector3(Mathf.Cos(angle) * 1.77f, 0, Mathf.Sin(angle) * 1.77f);
                        float height = .08f + post % 3 * .07f;
                        rests.Rock(basePoint, new Vector3(.32f, height, .26f), angle);
                        if (post % 2 == 0)
                            stones.Rock(basePoint + Vector3.up * height * .80f, new Vector3(.14f, .17f, .12f), angle);
                    }
                    AddIslandMotifMesh(site, "Weathered field stones", rests.ToMesh("rare weathered field stones"),
                        LumenMaterials.Get("rare field stone/" + sighting.SpeciesId, earth, 0f, .32f), Vector3.zero);
                    AddIslandMotifMesh(site, "Colored facets", stones.ToMesh("rare field stone facets"),
                        LumenMaterials.Get("rare colored stone/" + sighting.SpeciesId, accent * .56f, .12f, .66f), Vector3.zero);

                    var sign = MathGroup("Rare field signal", site, new Vector3(0, 1.07f, -.71f));
                    var signal = new CampusMeshDraft();
                    if (electrical)
                    {
                        signal.Triangle(new Vector3(-.28f, .02f, 0), new Vector3(.02f, .43f, 0), new Vector3(.10f, .02f, 0), true);
                        signal.Triangle(new Vector3(.28f, .05f, 0), new Vector3(-.02f, -.40f, 0), new Vector3(-.10f, .05f, 0), true);
                    }
                    else
                    {
                        Vector3[] points = { Vector3.up * .44f, Vector3.right * .29f, Vector3.down * .44f, Vector3.left * .29f };
                        for (int point = 0; point < points.Length; point++)
                        {
                            var outer = points[point];
                            var next = points[(point + 1) % points.Length];
                            signal.Triangle(Vector3.zero, outer, (outer + next) * .28f, true);
                            signal.Triangle(Vector3.zero, (outer + next) * .28f, next, true);
                        }
                    }
                    var signalMaterial = LumenMaterials.Get("rare field beacon/" + sighting.SpeciesId, accent, .2f, .57f, .75f);
                    AddIslandMotifMesh(sign, "Glowing habitat symbol", signal.ToMesh("rare field signal"), signalMaterial, Vector3.zero);
                    var spin = sign.gameObject.AddComponent<MathExhibitMotion>();
                    spin.Add(sign, Vector3.up, 28f, .17f, 1.65f, spin: 35f);
                    sign.gameObject.SetActive(false);

                    var presence = MathGroup("Roaming creature", site, Vector3.zero);
                    var pet = CompanionModels.Build(presence, sighting.Species.Visual, accent);
                    pet.localScale = Vector3.one * 1.27f;
                    pet.localRotation = Quaternion.Euler(0f, 61f + index * 145f, 0f);
                    TextMesh label = WorldLabels.Create(site, "Vzácny výskyt · " + sighting.Species.Name,
                        Vector3.up * 1.8f, .46f, accent);
                    var mark = MathGroup("Contact trace", site, Vector3.zero);
                    Ring(mark, Vector3.up * .02f, 1.38f, accent * .72f, Vector3.zero);
                    var spark = MathGroup("Wild companion / Attention", presence, Vector3.zero);
                    var flash = Shape("Reaction starlight", PrimitiveType.Cube, spark, Vector3.zero, Vector3.one * .17f,
                        accent, false, .06f, .56f, .74f);
                    flash.transform.localRotation = Quaternion.Euler(45f, 30f, 45f);
                    var habitat = new WildCompanionHabitat(site, pet, null, label, mark.gameObject, spark, sighting.SpeciesId, index + 2, true);
                    InteractiveStation station = WildStation(pet, "wild-rare-" + sighting.SpeciesId, "Chytiť · " + sighting.Species.Name, 3.35f);
                    presence.gameObject.SetActive(false);
                    sites[index] = new RareWildSite(sighting, site, sign.gameObject, presence.gameObject, label, station, habitat);
                }
                return sites;
            }
        }
    }

    internal sealed class RareWildSite
    {
        public readonly WildRareSighting Sighting;
        public readonly InteractiveStation Station;
        private readonly Transform clearing;
        private readonly GameObject signal, presence;
        private readonly TextMesh label;
        private readonly WildCompanionHabitat habitat;

        public RareWildSite(WildRareSighting sighting, Transform clearing, GameObject signal, GameObject presence,
            TextMesh label, InteractiveStation station, WildCompanionHabitat habitat)
        {
            Sighting = sighting;
            this.clearing = clearing;
            this.signal = signal;
            this.presence = presence;
            this.label = label;
            Station = station;
            this.habitat = habitat;
        }

        public bool Registered { get; set; }

        public bool Advance(Vector3 player, float deltaTime, bool allowed)
        {
            Vector3 relative = player - clearing.position;
            float horizontalDistance = relative.x * relative.x + relative.z * relative.z;
            bool emerges = allowed && WildRareRules.ShouldEmerge(presence.activeSelf, horizontalDistance, relative.y);
            SetActive(signal, allowed && horizontalDistance < 400f && Mathf.Abs(relative.y) < 3f);
            SetActive(presence, emerges);
            if (emerges) habitat.Advance(player, deltaTime);
            else if (label.gameObject.activeSelf) label.gameObject.SetActive(false);
            return emerges;
        }

        public bool IsWithinReach(Vector3 player, float margin = 0)
        {
            float reach = Station.InteractionRadius + margin;
            return presence.activeInHierarchy && Station.gameObject.activeInHierarchy
                && (player - Station.transform.position).sqrMagnitude <= reach * reach;
        }

        public void Hide()
        {
            SetActive(presence, false);
            SetActive(signal, false);
            SetActive(label.gameObject, false);
        }

        private static void SetActive(GameObject node, bool active)
        {
            if (node.activeSelf != active) node.SetActive(active);
        }
    }
}
