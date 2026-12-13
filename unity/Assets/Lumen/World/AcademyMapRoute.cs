using System.Collections.Generic;
using Lumen.Core;
using UnityEngine;

namespace Lumen.World
{
    public static class AcademyMapPlaces
    {
        public readonly struct Place
        {
            public readonly string Id, Title, Description;
            public readonly Vector3 Position;
            public Place(string id, string title, string description, Vector3 position)
            { Id = id; Title = title; Description = description; Position = position; }
        }
        public static List<Place> ForCategory(WorldLayout world, int category)
        {
            var places = new List<Place>(9);
            if (world == null) return places;
            if (category == 0)
            {
                for (int i = 0; i < AcademyWorld.SchoolSubjectSlugs.Length; i++)
                    Add(places, world, "school-" + AcademyWorld.SchoolSubjectSlugs[i],
                        AcademyWorld.SchoolSubjectNames[i], AcademyWorld.SchoolDistrictNames[i] + " · učebnice a testy");
                for (int i = 0; i < AcademyWorld.SubjectIds.Length; i++)
                    Add(places, world, "section-" + AcademyWorld.SubjectIds[i], AcademyWorld.SubjectNames[i], "Matematika · cvičenie a tematická skúška");
            }
            else if (category == 1)
            {
                for (int i = 0; i < AcademyWorld.ExpeditionNames.Length; i++)
                    Add(places, world, "expedition-portal-" + i, AcademyWorld.ExpeditionNames[i], "Portál na námestí · vstup klávesom E alebo Objav");
                Add(places, world, AcademyWorld.CompanionIslePortalId, AcademyWorld.CompanionIsleName, "Portál pri štarte · sólo súboje petov");
                Add(places, world, "sky-course", "Nebeská dráha", "Vstup do pretekov · výber tratí");
                Add(places, world, "target-range", "Pulzná aréna", "Tréning a zápasy v aréne");
                Add(places, world, AcademyWorld.WildGateStationId, AcademyWorld.WildGateName, "Lov spoločníkov a spoločné výpravy v Divočine");
            }
            else
            {
                Add(places, world, "school-directory", "Mapa predmetov", "Sprievodca študijnými pavilónmi");
                Add(places, world, AcademyWorld.EmoteShopStationId, AcademyWorld.EmoteShopName, "Západné trhovisko · gestá a truhlice za mince");
                Add(places, world, "study-library", "Knižnica akadémie", "Všetky predmety, kapitoly a testy pre tvoj ročník");
                Add(places, world, AcademyWorld.ChronicleStationId, AcademyWorld.ChronicleStationName, "Kronika pri knižnici · príbeh a súboje");
                Add(places, world, "pet-rest-grove", "Oddychová záhrada", "Tiché miesto a výber spoločníka");
                Add(places, world, AcademyWorld.NurseryStationId, "Liaheň spoločníkov", "Zbierka, tréning a liahnutie");
                Add(places, world, "pet-arena", "Aréna spoločníkov", "Zostava a tréning pet duelov");
                Add(places, world, "artifact-workshop", "Dielňa artefaktov", "Získané odmeny a výbava tvojho spoločníka");
                Add(places, world, "style-studio", "Šatník", "Krajčírsky kút pri obchode na západnom trhovisku");
                Add(places, world, "npc-mira", "Mira · sprievodkyňa", "Prvé kroky a orientácia v akadémii");
                Add(places, world, "npc-tobi", "Tobi · mentor", "Pomoc s matematickým postupom");
                Add(places, world, "npc-ema", "Ema · aréna", "Taktika a vysvetlenie súbojov");
                foreach(var resident in CampusResidents.All)
                {
                    var mission = OfflineFieldExpeditionRules.Find(resident.FieldMission);
                    string destination = mission == null
                        ? (resident.GestureRole == 2 ? "spoločníci" : resident.GestureRole == 1 ? "učebnice" : "výpravy")
                        : (mission.AcademySection < 0 ? AcademyWorld.ExpeditionNames[mission.Island] : AcademyWorld.SubjectNames[mission.AcademySection]);
                    Add(places,world,resident.Id,resident.Name+" · "+destination,resident.Welcome);
                }
            }
            return places;
        }
        internal static InteractiveStation FindStation(WorldLayout world, string id)
        {
            if (world == null || string.IsNullOrEmpty(id)) return null;
            foreach (var station in world.Stations)
                if (station && station.Id == id)
                    return station;
            return null;
        }

        private static void Add(List<Place> places, WorldLayout world, string id, string title, string description)
        {
            var station = FindStation(world, id);
            if (station)
                places.Add(new Place(id, title, description, station.transform.position));
        }
    }

    /// <summary>Overview of the same landmark legs used by the walking arrow. Portal jumps remain explicit.</summary>
    public static class AcademyMapRoute
    {
        public readonly struct Leg
        {
            public readonly Vector3 From, To;
            public readonly bool Portal;
            public Leg(Vector3 from, Vector3 to, bool portal = false) { From = from; To = to; Portal = portal; }
        }
        public const int MaximumLegs = 16;
        public static bool Build(WorldLayout world, Vector3 player, Vector3 destination, List<Leg> output)
        {
            if (output == null) return false;
            output.Clear();
            if (!Finite(player) || !Finite(destination)) return false;
            // A player who jumped onto the basin starts the line at their actual position.
            Vector3 cursor = AcademyNavigation.OnFloor(player) ? new Vector3(player.x, 0, player.z) : AcademyNavigation.ClampToFloor(player);
            Vector3 goal = AcademyNavigation.ClampToFloor(destination);
            for (int i = 0; i < MaximumLegs; i++)
            {
                if (AcademyNavigation.Distance(cursor, goal) < .05f) return true;
                var next = AcademyNavigation.Next(world, cursor, goal);
                if (AcademyNavigation.Distance(cursor, next.Position) > .01f)
                    output.Add(new Leg(cursor, next.Position));
                if (next.Portal)
                {
                    int from = AcademyNavigation.Area(cursor), to = AcademyNavigation.Area(goal);
                    Vector3 arrival = from switch
                    {
                        AcademyNavigation.CompanionIsleArea => AcademyWorld.CompanionIsleHubArrival,
                        >= 7 and <= 9 => AcademyWorld.ExpeditionAnchors[3],
                        _ when to == AcademyNavigation.CompanionIsleArea => AcademyWorld.CompanionIsleArrival,
                        _ when to >= 7 && to <= 9 => AcademyWorld.ExpeditionAnchors[to - 7],
                        _ => cursor
                    };
                    arrival.y = 0;
                    if (AcademyNavigation.Distance(arrival, next.Position) < .01f) return false;
                    output.Add(new Leg(next.Position, arrival, true)); cursor = arrival;
                }
                else
                {
                    if (AcademyNavigation.Distance(cursor, next.Position) < .01f) return false;
                    cursor = next.Position;
                }
                if (output.Count >= MaximumLegs) return AcademyNavigation.Distance(cursor, goal) < .05f;
            }
            return false;
        }
        private static bool Finite(Vector3 p) => float.IsFinite(p.x) && float.IsFinite(p.y) && float.IsFinite(p.z);
    }
}
