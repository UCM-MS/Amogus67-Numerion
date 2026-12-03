using System.Collections.Generic;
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
                for (int i = 0; i < AcademyWorld.SubjectIds.Length; i++)
                    Add(places, world, "section-" + AcademyWorld.SubjectIds[i], AcademyWorld.SubjectNames[i], "Pavilón · cvičenie a tematická skúška");
            else if (category == 1)
            {
                for (int i = 0; i < AcademyWorld.ExpeditionNames.Length; i++)
                    Add(places, world, "expedition-portal-" + i, AcademyWorld.ExpeditionNames[i], "Portál na námestí · vstup klávesom E alebo Objav");
                Add(places, world, "sky-course", "Nebeská dráha", "Skoky a kontrolné body");
            }
            else
            {
                Add(places, world, "study-library", "Matematická knižnica", "Učebnice a tematické testy");
                Add(places, world, "pet-rest-grove", "Oddychová záhrada", "Tiché miesto a výber spoločníka");
                Add(places, world, "companion-garden", "Záhrada spoločníkov", "Zbierka, tréning a liahnutie");
                Add(places, world, "pet-arena", "Aréna spoločníkov", "Zostava a tréning pet duelov");
                Add(places, world, "artifact-workshop", "Dielňa artefaktov", "Výbava za správne riešenia");
                Add(places, world, "style-studio", "Štúdio postavy", "Tvoja postava v 3D");
                Add(places, world, "npc-mira", "Mira · sprievodkyňa", "Prvé kroky a orientácia v akadémii");
                Add(places, world, "npc-tobi", "Tobi · mentor", "Pomoc s matematickým postupom");
                Add(places, world, "npc-ema", "Ema · aréna", "Taktika a vysvetlenie súbojov");
                foreach(var resident in CampusResidents.All)
                    Add(places,world,resident.Id,resident.Name+" · "+(resident.GestureRole==2?"spoločníci":resident.GestureRole==1?"učebnice":"výpravy"),resident.Welcome);
            }
            return places;
        }
        private static void Add(List<Place> places, WorldLayout world, string id, string title, string description)
        {
            foreach (var station in world.Stations)
                if (station && station.Id == id)
                { places.Add(new Place(id, title, description, station.transform.position)); return; }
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
            Vector3 cursor = AcademyNavigation.ClampToFloor(player), goal = AcademyNavigation.ClampToFloor(destination);
            for (int i = 0; i < MaximumLegs; i++)
            {
                if (AcademyNavigation.Distance(cursor, goal) < .05f) return true;
                var next = AcademyNavigation.Next(world, cursor, goal);
                if (AcademyNavigation.Distance(cursor, next.Position) > .01f)
                    output.Add(new Leg(cursor, next.Position));
                if (next.Portal)
                {
                    int from = AcademyNavigation.Area(cursor), to = AcademyNavigation.Area(goal);
                    Vector3 arrival = from >= 7 && from <= 9 ? AcademyWorld.ExpeditionAnchors[3]
                        : to >= 7 && to <= 9 ? AcademyWorld.ExpeditionAnchors[to - 7] : cursor;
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
