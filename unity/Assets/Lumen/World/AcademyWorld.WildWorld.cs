using Lumen.Core;
using UnityEngine;

namespace Lumen.World
{
    public static partial class AcademyWorld
    {
        internal const string WildWorldReturnId = "wild-world-return";
        internal const float WildWorldRadius = 12.6f;
        internal static readonly Vector3 WildWorldCenter = new Vector3(-72f, 0f, 0f);
        internal static readonly Vector3 WildWorldArrival = WildWorldCenter + new Vector3(0f, .15f, -8.6f);
        internal const float WildAnnexRadius = 8.5f;
        internal static readonly Vector3 WildAnnexCenter = new Vector3(-95.3f, 0f, 0f);
        internal static readonly Vector3 WildBridgeCenter = new Vector3(-86f, 0f, 0f);
        internal const float WildNorthRadius = 13f;
        internal static readonly Vector3 WildNorthCenter = new Vector3(-72f, 0f, 30f);
        internal static readonly Vector3 WildNorthBridgeCenter = new Vector3(-72f, 0f, 14.85f);
        internal const float WildNorthBridgeLength = 6.9f;
        internal static readonly Vector3 WildWorldExit = WildWorldCenter + new Vector3(-3.7f, 0f, -8.1f);
        private static readonly Vector3[] WildHabitatAnchors = {
            new Vector3(-5.4f, .04f, -.5f), new Vector3(5.3f, .05f, 2.8f), new Vector3(.6f, .04f, 7.2f),
            WildAnnexCenter - WildWorldCenter + new Vector3(-1.6f, .04f, 3.45f),
            WildAnnexCenter - WildWorldCenter + new Vector3(-1.2f, .04f, -4.2f),
            WildNorthCenter - WildWorldCenter + new Vector3(-5.1f, .04f, 4.1f),
            WildNorthCenter - WildWorldCenter + new Vector3(6f, .04f, -1.1f),
            WildForestCenter - WildWorldCenter + new Vector3(3.8f, .05f, -4f),
            new Vector3(-7.9f, .05f, -3.8f),
            WildAnnexCenter - WildWorldCenter + new Vector3(2.75f, .05f, 5.15f),
            WildBasinCenter - WildWorldCenter + new Vector3(7.2f, .05f, -5f)
        };
        private static readonly Color[] WildHabitatAccents = {
            new Color(.28f, .73f, .69f), new Color(.47f, .62f, .88f), new Color(.87f, .67f, .29f),
            new Color(.85f, .55f, .40f), new Color(.53f, .78f, .37f),
            new Color(.94f, .67f, .27f), new Color(.56f, .64f, .98f),
            new Color(.49f, .68f, .32f), new Color(.34f, .65f, .91f),
            new Color(.98f, .69f, .28f), new Color(.72f, .60f, .97f)
        };
        // These positions and the range are also used by web/worker/unity-wild-survey.mjs.
        internal const float WildSurveyRadius = 3.15f;
        private static readonly Vector3[] WildSurveyPoints = {
            new Vector3(-71f, .05f, -4f), new Vector3(-75.7f, .05f, 29.3f), new Vector3(-97.6f, .05f, -1.7f)
        };
        private static readonly string[] WildSurveyNames = { "Signál pri vstupe", "Signál severného ostrova", "Signál západných terás" };
        internal static int WildSurveyCount => WildSurveyPoints.Length;
        internal static Vector3 WildSurveyPosition(int index) => WildSurveyPoints[index];
        internal static string WildSurveyName(int index) => WildSurveyNames[index];

        internal static WildWorldStage BuildWildWorld(Transform parent) => new Builder(false).BuildWildWorldStage(parent);
        internal static Vector3 WildEncounterPosition(int index) => WildWorldCenter + WildHabitatAnchors[index];

        // Keep this horizontal envelope in sync with updateWildPose in web/worker/unity-wild.mjs.
        internal static bool IsInsideWildRegion(float x, float z, float padding = 1.5f)
        {
            var position = new Vector2(x, z);
            float groveRadius = WildWorldRadius + padding, annexRadius = WildAnnexRadius + padding, northRadius = WildNorthRadius + padding;
            return (position - new Vector2(WildWorldCenter.x, WildWorldCenter.z)).sqrMagnitude <= groveRadius * groveRadius
                || (position - new Vector2(WildAnnexCenter.x, WildAnnexCenter.z)).sqrMagnitude <= annexRadius * annexRadius
                || (position - new Vector2(WildNorthCenter.x, WildNorthCenter.z)).sqrMagnitude <= northRadius * northRadius
                || (x >= -88.5f && x <= -82f && Mathf.Abs(z) <= 2.4f)
                || (Mathf.Abs(x + 72f) <= 2.55f && z >= 11.4f && z <= 18.3f)
                || IsInsideWildFrontier(position, padding);
        }

        private sealed partial class Builder
        {
            public WildWorldStage BuildWildWorldStage(Transform parent)
            {
                var grove = MathGroup("Divočina / Companion habitats", parent, WildWorldCenter);
                Disc("Meadow", grove, Vector3.zero, WildWorldRadius, 1.45f, new Color(.27f, .51f, .32f), true);
                IslandStonework(grove, WildWorldRadius, new Color(.25f, .50f, .51f));
                DressWildGrove(grove);
                BuildWildAnnex(grove);
                BuildWildNorth(grove);
                BuildWildFrontier(grove);
                BuildWildAmbience(grove);
                Vector3[] trees = {
                    new Vector3(-6.8f, 0f, -6.5f), new Vector3(6.7f, 0f, -6.7f), new Vector3(9.1f, 0f, -2.3f),
                    new Vector3(9f, 0f, 4.4f), new Vector3(-9.5f, 0f, 5.7f), new Vector3(-5.7f, 0f, 7.1f),
                    new Vector3(4.1f, 0f, 8.1f)
                };
                for (int i = 0; i < trees.Length; i++)
                    CompanionIsleTree(grove, trees[i], .6f + .07f * (i % 3), i % 3);

                var stations = new InteractiveStation[WildWorldRules.Encounters.Count + 1];
                var habitats = new WildCompanionHabitat[WildWorldRules.Encounters.Count];
                GameObject rareRevelation = null;
                TextMesh rareLabel = null;
                var portal = MathGroup("Return arch", grove, WildWorldExit - WildWorldCenter);
                for (int side = -1; side <= 1; side += 2)
                    Shape("Return arch stone column", PrimitiveType.Cube, portal, new Vector3(side * .93f, 1.08f, 0f),
                        new Vector3(.34f, 2.16f, .47f), stone, true);
                Shape("Return arch stone lintel", PrimitiveType.Cube, portal, new Vector3(0f, 2.24f, 0f),
                    new Vector3(2.2f, .27f, .51f), stone, true);
                Ring(portal, new Vector3(0f, 1.14f, 0f), .72f, WildHabitatAccents[0], new Vector3(90f, 0f, 0f));
                var returnSign = MathGroup("Wild return / Destination label", portal, Vector3.up * 2.68f);
                RoutePlate(returnSign, Vector3.zero, "NÁVRAT DO AKADÉMIE", "", brass, 2.68f, true);
                stations[0] = WildStation(portal, WildWorldReturnId, "Návrat do akadémie", 2.75f);

                ArrivalPost(grove, "Wild / Arrival guide", new Vector3(3.10f, 0, -5.7f), Vector3.forward,
                    "DIVOČINA", "Chodník vedie k prvým spoločníkom", WildHabitatAccents[0], 3.96f);
                ArrivalArrow(grove, "Wild habitat direction arrow", new Vector3(.10f, .052f, -7.42f),
                    new Vector3(.28f, 0, 1f), WildHabitatAccents[0]);
                ArrivalArrow(grove, "Wild return direction arrow", new Vector3(-1.85f, .050f, -8.08f),
                    Vector3.left, brass);
                for (int i = 0; i < WildWorldRules.Encounters.Count; i++)
                {
                    var encounter = WildWorldRules.Encounters[i];
                    Color accent = WildHabitatAccents[i];
                    var site = MathGroup("Habitat / " + encounter.Habitat, grove, WildHabitatAnchors[i]);
                    DressNewCompanionSite(site, encounter.SpeciesId, accent);
                    var track = MathGroup("Habitat / Footprint marker", site, Vector3.zero);
                    Ring(track, new Vector3(0f, .024f, 0f), 1.32f, accent, Vector3.zero);
                    var label = WorldLabels.Create(site, encounter.Species.Name, Vector3.up * 1.78f, .40f, cream);
                    Transform modelParent = site;
                    bool rare = encounter == WildWorldRules.Trail[WildWorldRules.Trail.Count - 1].Encounter;
                    bool raisedRig = !CompanionRules.IsHatcherySpecies(encounter.SpeciesId);
                    if (rare)
                    {
                        var revelation = MathGroup("Prisma constellation", site, Vector3.zero);
                        Ring(revelation, Vector3.up * .035f, 1.65f, brass, Vector3.zero);
                        for (int shard = 0; shard < 5; shard++)
                        {
                            float angle = shard * Mathf.PI * 2f / 5f;
                            var crystal = Shape("Constellation crystal", PrimitiveType.Cube, revelation,
                                new Vector3(Mathf.Cos(angle) * 1.52f, .18f + shard % 2 * .08f, Mathf.Sin(angle) * 1.52f),
                                new Vector3(.16f, .16f, .16f), accent, false, .34f, .75f, .65f);
                            crystal.transform.localRotation = Quaternion.Euler(45f, shard * 31f, 45f);
                        }
                        modelParent = revelation;
                        rareRevelation = revelation.gameObject;
                        rareLabel = label;
                        rareLabel.text = encounter.Habitat + " · stopa";
                        rareRevelation.SetActive(false);
                    }
                    else if (raisedRig) modelParent = MathGroup("Grounded companion rig", site, Vector3.zero);
                    var model = CompanionModels.Build(modelParent, encounter.Species.Visual, accent);
                    model.localScale = Vector3.one * 1.34f;
                    model.localRotation = Quaternion.Euler(0f, 145f + i * 36f, 0f);
                    if (raisedRig) GroundFrontierCompanion(model, modelParent, label);
                    var reaction = MathGroup("Wild companion / Attention", modelParent, Vector3.zero);
                    Shape("Attention spark", PrimitiveType.Cube, reaction, Vector3.zero,
                        new Vector3(.14f, .20f, .14f), accent, false, .08f, .74f, .60f)
                        .transform.localRotation = Quaternion.Euler(0f, 25f, 45f);
                    Transform young = null;
                    if (encounter.SpeciesId == "zlomko")
                    {
                        young = CompanionModels.Build(modelParent, encounter.Species.Visual, accent);
                        young.name = "Habitat companion / Young Zlomko";
                        young.localScale = Vector3.one * .87f;
                        young.localRotation = Quaternion.Euler(0f, 207f, 0f);
                    }
                    habitats[i] = new WildCompanionHabitat(site, model, young, label,
                        track.gameObject, reaction, encounter.SpeciesId, i, rare);
                    stations[i + 1] = WildStation(site, encounter.StationId, "Pozorovať: " + encounter.Species.Name, 3.15f);
                }
                var survey = new WildSurveySignal[WildSurveyCount];
                for (int i = 0; i < survey.Length; i++) survey[i] = BuildWildSurveySignal(grove, i);
                var fieldSites = BuildWildFieldSites(grove);
                grove.gameObject.SetActive(false);
                return new WildWorldStage(grove.gameObject, stations, survey, fieldSites, habitats, rareRevelation, rareLabel);
            }

            private WildSurveySignal BuildWildSurveySignal(Transform grove, int index)
            {
                var node = MathGroup("Survey signal " + (index + 1), grove, WildSurveyPosition(index) - WildWorldCenter);
                Color trim = new Color(.65f, .48f, .23f);
                Disc("Survey foundation", node, Vector3.up * .02f, .59f, .04f, stone, false);
                Shape("Signal pedestal", PrimitiveType.Cylinder, node, Vector3.up * .36f,
                    new Vector3(.44f, .34f, .44f), stone, false, .18f);
                Shape("Bronze receiver", PrimitiveType.Cube, node, Vector3.up * .76f,
                    new Vector3(.44f, .14f, .44f), trim, false, .51f).transform.localRotation = Quaternion.Euler(0, 45f, 0);
                var prism = Shape("Tuned signal crystal", PrimitiveType.Cube, node, Vector3.up * 1.07f,
                    new Vector3(.37f, .37f, .37f), new Color(.25f, .94f, .82f), false, .18f, .68f, .72f);
                prism.transform.localRotation = Quaternion.Euler(45f, 0f, 45f);
                Ring(node, Vector3.up * .02f, .67f, trim, Vector3.zero);
                var label = WorldLabels.Create(node, (index + 1) + " · " + WildSurveyName(index),
                    Vector3.up * 1.75f, .42f, cream);
                var station = WildStation(node, "wild-survey-" + index, WildSurveyName(index), WildSurveyRadius);
                prism.SetActive(false);
                node.gameObject.SetActive(false);
                return new WildSurveySignal(station, label, prism);
            }

            private static InteractiveStation WildStation(Transform node, string id, string prompt, float radius)
            {
                var station = node.gameObject.AddComponent<InteractiveStation>();
                station.Id = id;
                station.Subject = "math";
                station.Mode = "wild-world";
                station.Prompt = prompt;
                station.InteractionRadius = radius;
                return station;
            }
        }
    }

    internal sealed class WildWorldStage
    {
        public readonly GameObject Root;
        public readonly InteractiveStation[] Stations;
        public readonly WildSurveySignal[] Survey;
        public readonly InteractiveStation[] FieldNotes;
        private readonly WildCompanionHabitat[] habitats;
        private readonly GameObject rareRevelation;
        private readonly TextMesh rareLabel;

        public WildWorldStage(GameObject root, InteractiveStation[] stations, WildSurveySignal[] survey,
            InteractiveStation[] fieldNotes, WildCompanionHabitat[] habitats, GameObject rareRevelation, TextMesh rareLabel)
        {
            Root = root; Stations = stations; Survey = survey; FieldNotes = fieldNotes;
            this.habitats = habitats;
            this.rareRevelation = rareRevelation; this.rareLabel = rareLabel;
        }

        public void RevealRareCompanion(bool revealed)
        {
            if (!rareRevelation || !rareLabel) return;
            var encounter = WildWorldRules.Trail[WildWorldRules.Trail.Count - 1].Encounter;
            rareRevelation.SetActive(revealed);
            rareLabel.text = revealed ? encounter.Species.Name : encounter.Habitat + " · stopa";
        }

        internal Transform EngagedCreature { get; set; }

        public void AdvanceHabitatLife(Vector3 explorer, float deltaTime)
        {
            foreach (var habitat in habitats)
                habitat.Advance(explorer, habitat.CaptureTarget == EngagedCreature ? 0f : deltaTime);
        }

        public Transform CaptureTarget(int index) => habitats[index].CaptureTarget;

        public void PlayCapturedRetreat(int index) => habitats[index].PlayCapturedRetreat();
    }

    internal sealed class WildSurveySignal
    {
        public readonly InteractiveStation Station;
        private readonly TextMesh label;
        private readonly GameObject glow;

        public WildSurveySignal(InteractiveStation station, TextMesh label, GameObject glow)
        { Station = station; this.label = label; this.glow = glow; }

        public void SetTuned(int index, bool tuned)
        {
            glow.SetActive(tuned);
            Station.Prompt = tuned ? "Naladené · " + AcademyWorld.WildSurveyName(index) : "Naladiť · " + AcademyWorld.WildSurveyName(index);
            label.text = (index + 1) + " · " + AcademyWorld.WildSurveyName(index) + (tuned ? " ✓" : "");
            label.color = tuned ? new Color(.40f, .95f, .84f) : new Color(.94f, .91f, .83f);
        }
    }

}
