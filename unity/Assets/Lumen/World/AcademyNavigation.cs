using UnityEngine;

namespace Lumen.World
{
    /// <summary>Landmark guidance over the academy's fixed island and bridge topology.</summary>
    public static class AcademyNavigation
    {
        private const int FountainCornerCount = 8;
        private const float FountainClearance = AcademyWorld.FountainRadius + .32f;
        // The eight chords stay outside the rim even with the avatar's skin and a turning companion.
        private const float FountainDetourRadius = AcademyWorld.FountainRadius + .85f;
        private static readonly Vector3 FountainCenter = Flat(AcademyWorld.FountainPosition);
        private static readonly Vector3[] FountainDetour = CreateFountainDetour();
        private static readonly float FountainEdgeLength = Distance(FountainDetour[0], FountainDetour[1]);
        private static readonly Vector3 RestGroveSeatCenter = AcademyWorld.PetRestGardenPosition + new Vector3(-.8f, 0, -1.4f);
        private static readonly Vector3[] WildGateApproach =
        {
            new Vector3(5, 0, 8),
            new Vector3(5, 0, 1.5f),
            new Vector3(10.5f, 0, .15f),
            new Vector3(11.7f, 0, -2.25f)
        };
        internal const int CompanionIsleArea = 10;

        public readonly struct Step
        {
            public readonly Vector3 Position;
            public readonly string Caption;
            public readonly bool Portal;
            public Step(Vector3 position, string caption, bool portal = false)
            { Position = Flat(position); Caption = caption; Portal = portal; }
        }

        public static float Distance(Vector3 a, Vector3 b) => Vector2.Distance(new Vector2(a.x, a.z), new Vector2(b.x, b.z));
        private static Vector3 Flat(Vector3 p) => new Vector3(p.x, 0, p.z);

        // 0 commons; 1..6 teaching islands; 7..9 expeditions; 10 companion isle; 20..25 causeways; -1 outside the floor plan.
        public static int Area(Vector3 point)
        {
            point = Flat(point);
            for (int i = 0; i < AcademyWorld.ExpeditionCenters.Length; i++)
                if (Distance(point, AcademyWorld.ExpeditionCenters[i]) <= AcademyMapGeometry.ExpeditionRadius + .2f) return 7 + i;
            if (Distance(point, AcademyWorld.CompanionIsleCenter) <= AcademyWorld.CompanionIsleRadius + .2f) return CompanionIsleArea;
            if (point.magnitude <= AcademyMapGeometry.CommonsRadius + .1f) return 0;
            for (int i = 0; i < AcademyWorld.SectionPositions.Length; i++)
                if (Distance(point, AcademyWorld.SectionPositions[i]) <= AcademyMapGeometry.SectionRadius + .1f) return 1 + i;
            for (int i = 0; i < AcademyWorld.SectionPositions.Length; i++)
            {
                AcademyMapGeometry.BridgeEndpoints(AcademyWorld.SectionPositions[i], out var start, out var end);
                if (Distance(point, ClosestOnSegment(point, start, end)) <= AcademyMapGeometry.BridgeWidth * .5f) return 20 + i;
            }
            return -1;
        }

        public static bool OnFloor(Vector3 point) => Area(point) >= 0;

        /// <summary>A click in empty sky selects the closest reachable floor, never a point over the void.</summary>
        public static Vector3 ClampToFloor(Vector3 requested)
        {
            requested = Flat(requested);
            if (!float.IsFinite(requested.x) || !float.IsFinite(requested.z))
                requested = FountainCenter;
            Vector3 best = ClampDisc(requested, Vector3.zero, AcademyMapGeometry.CommonsRadius - .9f);
            float distance = Distance(requested, best);
            for (int i = 0; i < AcademyWorld.SectionPositions.Length; i++)
            {
                Consider(requested, ClampDisc(requested, AcademyWorld.SectionPositions[i], AcademyMapGeometry.SectionRadius - .9f), ref best, ref distance);
                AcademyMapGeometry.BridgeEndpoints(AcademyWorld.SectionPositions[i], out var start, out var end);
                // Use the centre line: a free-form click cannot put the destination beside a rail.
                Consider(requested, ClosestOnSegment(requested, start, end), ref best, ref distance);
            }
            foreach (Vector3 center in AcademyWorld.ExpeditionCenters)
                Consider(requested, ClampDisc(requested, center, AcademyMapGeometry.ExpeditionRadius - .9f), ref best, ref distance);
            Consider(requested, ClampDisc(requested, AcademyWorld.CompanionIsleCenter, AcademyWorld.CompanionIsleRadius - .9f), ref best, ref distance);
            Vector3 outward = best - FountainCenter;
            if (outward.sqrMagnitude >= FountainClearance * FountainClearance) return best;
            // A click on the astrolabe marks the viewing spot on that side of its rim.
            return FountainCenter + (outward.sqrMagnitude > .0001f ? outward.normalized : Vector3.forward) * FountainDetourRadius;
        }

        public static Step Next(WorldLayout layout, Vector3 player, Vector3 destination)
        {
            int from = Area(player), to = Area(destination);
            if (from == CompanionIsleArea)
                return from == to ? new Step(destination, "K vybranému cieľu")
                    : new Step(AcademyWorld.CompanionIsleReturn, "Návrat do akadémie · E", true);
            if (from >= 7 && from <= 9)
            {
                if (from == to) return new Step(destination, "K vybranému cieľu");
                return new Step(PortalPosition(layout, from - 7, true), "Návrat do akadémie · E", true);
            }
            int desiredSection = to >= 1 && to <= 6 ? to - 1 : to >= 20 && to <= 25 ? to - 20 : -1;
            if (from >= 1 && from <= 6)
            {
                int section = from - 1;
                if (to == from) return new Step(destination, "K vybranému cieľu");
                Vector3 direction = AcademyWorld.SectionPositions[section].normalized;
                float lateral = Mathf.Abs(Vector3.Cross(Flat(player), direction).y);
                Vector3 outer = OuterLanding(section);
                if (lateral > 1.15f && Distance(player, outer) > 1.15f)
                    return new Step(outer, "K vstupu na most");
                if (to == 20 + section) return new Step(destination, "Po moste k cieľu");
                return new Step(InnerLanding(section), "Po moste na námestie");
            }
            if (from >= 20 && from <= 25)
            {
                int section = from - 20;
                if (to == from) return new Step(destination, "Po moste k cieľu");
                return desiredSection == section
                    ? new Step(OuterLanding(section), "Po moste k ostrovu")
                    : new Step(InnerLanding(section), "Po moste na námestie");
            }
            if (from < 0) return new Step(ClampToFloor(player), "Vráť sa na pevnú cestu");
            Step step;
            if (desiredSection >= 0)
            {
                Vector3 direction = AcademyWorld.SectionPositions[desiredSection].normalized;
                float lateral = Mathf.Abs(Vector3.Cross(Flat(player), direction).y);
                float outward = Vector3.Dot(Flat(player), direction);
                if (lateral > 1.15f || outward < 17.8f)
                    step = new Step(InnerLanding(desiredSection), "K vstupu na most");
                else step = to >= 20
                    ? new Step(destination, "Po moste k cieľu")
                    : new Step(OuterLanding(desiredSection), "Po moste k ostrovu");
            }
            else if (to >= 7 && to <= 9)
                step = new Step(PortalPosition(layout, to - 7, false), "Portál: " + AcademyWorld.ExpeditionNames[to - 7] + " · E", true);
            else if (to == CompanionIsleArea)
                step = new Step(AcademyWorld.CompanionIsleHubPortal, "Portál: Ostrov spoločníkov · E", true);
            else step = Distance(destination, AcademyWorld.WildGateEntrance) < .2f
                ? NextToWildGate(Flat(player), destination)
                : new Step(destination, "K vybranému cieľu");
            return BypassFountain(Flat(player), step);
        }

        private static Step NextToWildGate(Vector3 player, Vector3 destination)
        {
            var entrance = new Step(destination, "K bráne Divočiny");
            if (WildGateSegmentClear(player, destination)) return entrance;

            // From the arrival lawn, join the surveyed path before passing the arena.
            Vector3 first = WildGateApproach[0];
            if (player.x < first.x && player.z > first.z && Distance(player, first) > .8f
                && WildGateSegmentClear(player, first))
                return new Step(first, "Chodník k Divočine");

            for (int i = WildGateApproach.Length - 1; i >= 0; i--)
            {
                Vector3 bend = WildGateApproach[i];
                if (Distance(player, bend) > .8f && WildGateSegmentClear(player, bend))
                    return new Step(bend, "Chodník popri aréne");
            }
            return entrance;
        }

        private static bool WildGateSegmentClear(Vector3 from, Vector3 to) =>
            Distance(AcademyWorld.DuelCourtCenter, ClosestOnSegment(AcademyWorld.DuelCourtCenter, from, to)) >= AcademyWorld.DuelCourtRadius + .4f
            && Distance(RestGroveSeatCenter, ClosestOnSegment(RestGroveSeatCenter, from, to)) >= 1.12f;

        private static Step BypassFountain(Vector3 player, Step step)
        {
            // A player can jump onto the fountain. Let them leave it directly instead of
            // insisting on a route that starts outside the basin.
            if (Distance(player, FountainCenter) <= FountainClearance ||
                Distance(step.Position, FountainCenter) <= FountainClearance ||
                ClearsFountain(player, step.Position)) return step;

            float bestLength = float.PositiveInfinity;
            Vector3 best = step.Position;
            for (int entry = 0; entry < FountainCornerCount; entry++)
            {
                Vector3 first = FountainDetour[entry];
                float approach = Distance(player, first);
                if (approach < .02f || !ClearsFountain(player, first)) continue;

                for (int exit = 0; exit < FountainCornerCount; exit++)
                {
                    Vector3 last = FountainDetour[exit];
                    if (!ClearsFountain(last, step.Position)) continue;
                    int gap = Mathf.Abs(entry - exit);
                    int edges = Mathf.Min(gap, FountainCornerCount - gap);
                    float length = approach + edges * FountainEdgeLength + Distance(last, step.Position);
                    if (length >= bestLength - .001f) continue;
                    bestLength = length;
                    best = first;
                }
            }
            return float.IsPositiveInfinity(bestLength) ? step : new Step(best, "Obíď fontánu");
        }

        private static bool ClearsFountain(Vector3 from, Vector3 to) =>
            (FountainCenter - ClosestOnSegment(FountainCenter, from, to)).sqrMagnitude >= FountainClearance * FountainClearance;

        private static Vector3[] CreateFountainDetour()
        {
            var corners = new Vector3[FountainCornerCount];
            // Each edge of the octagon leaves room for the player's capsule beside the basin.
            for (int i = 0; i < corners.Length; i++)
            {
                float angle = i * (Mathf.PI * 2 / corners.Length);
                corners[i] = FountainCenter + new Vector3(-Mathf.Cos(angle), 0, Mathf.Sin(angle)) * FountainDetourRadius;
            }
            return corners;
        }

        public static Vector3 InnerLanding(int section) => AcademyWorld.SectionPositions[section].normalized * 18.5f;
        public static Vector3 OuterLanding(int section)
        {
            Vector3 center = AcademyWorld.SectionPositions[section];
            return center - center.normalized * 14f;
        }

        public static Vector3 PortalPosition(WorldLayout layout, int expedition, bool returning)
        {
            string id = (returning ? "expedition-return-" : "expedition-portal-") + expedition;
            if (layout != null)
                foreach (var station in layout.Stations)
                    if (station && station.Id == id) return Flat(station.transform.position);
            return returning
                ? AcademyWorld.ExpeditionCenters[expedition] + new Vector3(5, 0, expedition == 2 ? 6 : -6)
                : new Vector3(-5 + (expedition - 1) * 3.1f, 0, -8.7f);
        }

        private static Vector3 ClampDisc(Vector3 p, Vector3 center, float radius)
        { Vector3 delta = Flat(p - center); return Flat(center) + Vector3.ClampMagnitude(delta, radius); }
        private static Vector3 ClosestOnSegment(Vector3 p, Vector3 a, Vector3 b)
        { Vector3 d = b - a; return a + d * Mathf.Clamp01(Vector3.Dot(p - a, d) / Mathf.Max(.0001f, d.sqrMagnitude)); }
        private static void Consider(Vector3 point, Vector3 candidate, ref Vector3 best, ref float distance)
        { float next = Distance(point, candidate); if (next < distance) { best = candidate; distance = next; } }
    }
}
