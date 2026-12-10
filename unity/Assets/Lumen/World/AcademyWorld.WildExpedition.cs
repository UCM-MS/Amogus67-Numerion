using Lumen.Core;
using UnityEngine;

namespace Lumen.World
{
    public static partial class AcademyWorld
    {
        private static readonly Vector3[] ExpeditionMarkers =
        {
            new Vector3(-69.9f, 0f, -7.4f),
            Vector3.zero,
            new Vector3(-120f, 0f, -9f),
            new Vector3(-114f, 0f, 24f),
            new Vector3(-111f, 0f, 27.8f)
        };

        internal static Vector3 WildExpeditionMarkerPosition(int index) => ExpeditionMarkers[index];

        internal static InteractiveStation[] BuildWildExpeditionMarkers(Transform wilderness) =>
            new Builder(false).BuildExpeditionMarkers(wilderness);

        internal static AcademyNavigation.Step WildExpeditionRoute(Vector3 player, Vector3 destination)
        {
            int from = WildExpeditionArea(player);
            int to = WildExpeditionArea(destination);
            if (from == to || to < 0)
                return new AcademyNavigation.Step(destination, "K cieľu výpravy");

            Vector3 oldWest = WildBridgeCenter + Vector3.right * 3.1f;
            Vector3 oldAnnex = WildBridgeCenter + Vector3.left * 3.1f;
            var forestBridge = WildFrontierCrossings[0];
            var basinBridge = WildFrontierCrossings[1];
            var northBridge = WildFrontierCrossings[2];
            Vector3 groveNorth = WildNorthBridgeCenter + Vector3.back * (WildNorthBridgeLength * .5f);
            Vector3 oldNorth = WildNorthBridgeCenter + Vector3.forward * (WildNorthBridgeLength * .5f);
            if (from < 0)
            {
                if (TryBridgeExit(player, destination, oldWest, oldAnnex, 2.4f, out var step)
                    || TryBridgeExit(player, destination, groveNorth, oldNorth, 2.55f, out step)) return step;
                foreach (var crossing in WildFrontierCrossings)
                    if (TryBridgeExit(player, destination, crossing.Start, crossing.End, crossing.Width * .5f, out step)) return step;
                return new AcademyNavigation.Step(destination, "K cieľu výpravy");
            }

            switch (from)
            {
                case 0:
                    return to <= 2
                        ? BridgeStep(player, oldWest, oldAnnex, "Cez most na Medené terasy")
                        : BridgeStep(player, groveNorth, oldNorth, "Severným mostom k pobrežiu");
                case 1:
                    return to is 2 or 4
                        ? BridgeStep(player, forestBridge.Start, forestBridge.End, "Cez most do Hmlistého lesa")
                        : BridgeStep(player, oldAnnex, oldWest, "Cez most do Vstupného hája");
                case 2:
                    return to is 3 or 4
                        ? BridgeStep(player, basinBridge.Start, basinBridge.End, "Severným mostom do kotliny")
                        : BridgeStep(player, forestBridge.End, forestBridge.Start, "Cez most na Medené terasy");
                case 3:
                    return to is 2 or 4
                        ? BridgeStep(player, northBridge.Start, northBridge.End, "Cez dlhý most do kotliny")
                        : BridgeStep(player, oldNorth, groveNorth, "Severným mostom do Vstupného hája");
                default:
                    return to is 1 or 2
                        ? BridgeStep(player, basinBridge.End, basinBridge.Start, "Južným mostom do lesa")
                        : BridgeStep(player, northBridge.End, northBridge.Start, "Cez dlhý most k pobrežiu");
            }
        }

        private static AcademyNavigation.Step BridgeStep(Vector3 player, Vector3 start, Vector3 end, string instruction)
        {
            Vector3 direction = end - start;
            float along = Vector3.Dot(player - start, direction) / direction.sqrMagnitude;
            Vector3 offset = player - start - direction * along;
            offset.y = 0f;
            return new AcademyNavigation.Step(along >= -.02f && offset.sqrMagnitude < 2.5f ? end : start, instruction);
        }

        private static int WildExpeditionArea(Vector3 point)
        {
            if (Inside(point, WildWorldCenter, WildWorldRadius)) return 0;
            if (Inside(point, WildAnnexCenter, WildAnnexRadius)) return 1;
            if (Inside(point, WildForestCenter, WildForestRadius)) return 2;
            if (Inside(point, WildNorthCenter, WildNorthRadius)) return 3;
            if (Inside(point, WildBasinCenter, WildBasinRadius)) return 4;
            return -1;
        }

        private static bool TryBridgeExit(Vector3 point, Vector3 destination, Vector3 start, Vector3 end, float radius,
            out AcademyNavigation.Step step)
        {
            Vector3 direction = end - start;
            float along = Vector3.Dot(point - start, direction) / direction.sqrMagnitude;
            if (along < 0f || along > 1f || !Inside(point, start + direction * along, radius))
            { step = default; return false; }
            bool towardsEnd = AcademyNavigation.Distance(destination, end) < AcademyNavigation.Distance(destination, start);
            step = new AcademyNavigation.Step(towardsEnd ? end : start, "Pokračuj cez most");
            return true;
        }

        private static bool Inside(Vector3 point, Vector3 center, float radius)
        {
            Vector3 offset = point - center;
            offset.y = 0f;
            return offset.sqrMagnitude <= radius * radius;
        }

        private sealed partial class Builder
        {
            public InteractiveStation[] BuildExpeditionMarkers(Transform wilderness)
            {
                var stations = new InteractiveStation[WildExpeditionRules.Stages.Count];
                for (int step = 0; step < stations.Length; step++)
                {
                    if (step == WildExpeditionRules.CatchStep) continue;
                    var stage = WildExpeditionRules.Stages[step];
                    Transform marker = MathGroup("Prieskumná stanica / " + stage.Id, wilderness, Vector3.zero);
                    marker.position = ExpeditionMarkers[step];
                    Color accent = step switch
                    {
                        2 => new Color(.36f, .83f, .56f),
                        3 => new Color(.52f, .72f, .99f),
                        4 => new Color(.88f, .62f, .31f),
                        _ => new Color(.37f, .83f, .80f)
                    };
                    Disc("Kameň hliadky", marker, new Vector3(0f, .03f, 0f), .56f, .055f, stone, false);
                    Shape("Drevený stojan", PrimitiveType.Cylinder, marker, Vector3.up * .52f, new Vector3(.15f, .48f, .15f), trunk, false);
                    if (step == stations.Length - 1)
                    {
                        Disc("Mosadzný kompas", marker, Vector3.up * 1.01f, .55f, .10f, brass, false);
                        Disc("Kompasová ružica", marker, Vector3.up * 1.07f, .47f, .045f, ink, false);
                        for (int point = 0; point < 8; point++)
                        {
                            Quaternion turn = Quaternion.Euler(0f, point * 45f, 0f);
                            var needle = Shape("Smer kompasu", PrimitiveType.Cube, marker, Vector3.up * 1.105f + turn * Vector3.forward * .23f,
                                new Vector3(.038f, .02f, .28f), point % 2 == 0 ? cream : accent, false);
                            needle.transform.localRotation = turn;
                        }
                    }
                    else
                    {
                        var book = Shape("Kožená väzba", PrimitiveType.Cube, marker, Vector3.up * 1.02f, new Vector3(.68f, .085f, .48f), accent, false, .12f);
                        book.transform.localRotation = Quaternion.Euler(24f, 0f, 0f);
                        Shape("Terénny list", PrimitiveType.Cube, book.transform, new Vector3(0f, .54f, 0f), new Vector3(.84f, .14f, .80f), cream, false);
                    }
                    Vector3 crown = Vector3.up * 1.43f;
                    var beacon = Shape("Vrchol značky", PrimitiveType.Cube, marker, crown, Vector3.one * .18f, accent, false, .1f, .6f, .55f);
                    beacon.transform.localRotation = Quaternion.Euler(43f, 45f, 0f);
                    WorldLabels.Create(marker, stage.Title, Vector3.up * 1.72f, .72f, cream);
                    stations[step] = WildStation(marker, "wild-expedition-" + stage.Id, "Prečítať · " + stage.Title, 2.15f);
                }
                return stations;
            }
        }
    }
}
