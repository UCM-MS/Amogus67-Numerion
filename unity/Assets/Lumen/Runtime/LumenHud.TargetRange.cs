using System;
using Lumen.World;
using UnityEngine;
using UnityEngine.UI;

namespace Lumen.Runtime
{
    public sealed partial class LumenHud
    {
        private int targetRangeBest;
        private int selectedActivity;

        public void ShowActivityZones()
        {
            Open("Kam vyrazíš?", "");
            FeaturePanel = "ACTIVITY-ZONES";
            var choices = new[]
            {
                (Tab:"Výpravy", Heading:"Matematické výpravy", Description:"Preskúmaj Príliv zlomkov, Geometrické ruiny alebo Observatórium rovníc. Na ostrove nájdeš terénnu úlohu, učebnicu aj test.",
                    Action:"Vybrať výpravu", Open:(Action)ShowExpeditions, Station:"expedition-portal-0", Accent:new Color(.40f,.74f,.70f)),
                (Tab:"Divočina", Heading:"Divočina", Description:"Hľadaj divokých spoločníkov, skús ich získať a preskúmaj ostrovy aj s priateľmi.",
                    Action:"Otvoriť Divočinu", Open:(Action)ShowWildWorld, Station:AcademyWorld.WildGateStationId, Accent:new Color(.53f,.77f,.42f)),
                (Tab:"Preteky", Heading:"Preteky oblakmi", Description:"Vyber si trať a motokáru. Hraj proti jazdcom z akadémie alebo vytvor preteky s priateľmi.",
                    Action:"Vybrať trať", Open:(Action)ShowRaceHub, Station:"sky-course", Accent:new Color(.96f,.67f,.36f)),
                (Tab:"Pulzná aréna", Heading:"Pulzná aréna", Description:"Vyskúšaj 3D zápas proti trénerom alebo hraj s priateľmi v spoločnej miestnosti.",
                    Action:"Vybrať zápas", Open:(Action)ShowPulseArena, Station:"target-range", Accent:new Color(.66f,.70f,.95f)),
                (Tab:"Pet duely", Heading:"Ostrov spoločníkov", Description:"Na ostrove čakajú tréneri. V súboji vyberieš ťah a správnym riešením posilníš útok svojho spoločníka.",
                    Action:"Vstúpiť na ostrov", Open:(Action)game.EnterCompanionIsle, Station:AcademyWorld.CompanionIslePortalId, Accent:new Color(.65f,.83f,.55f))
            };
            RectTransform row = null;
            for (int i = 0; i < choices.Length; i++)
            {
                if (i % 2 == 0) row = CSSRow(body, MinimumTargetSize, true);
                int index = i;
                var tab = CompactButton(row, choices[i].Tab, () => { selectedActivity = index; ShowActivityZones(); },
                    index == selectedActivity ? Selected : Lavender, 17);
                tab.GetComponent<LumenButtonFocus>()?.MarkActive(index == selectedActivity);
            }
            var choice = choices[selectedActivity];
            var detail = CompactCard(body, Mint);
            Rule(detail, choice.Accent);
            CompactLabel(detail, choice.Heading, 24, Ink);
            CompactLabel(detail, choice.Description, 17, Muted);
            CompactButton(detail, choice.Action, choice.Open, Lime, 18);
            if (!game.WildWorldActive && AcademyMapPlaces.FindStation(game.World, choice.Station))
                CompactButton(detail, "Ukázať cestu", () => GuideToAcademyStation(choice.Station), Lavender, 16);
            ApplyViewportLayout(true);
        }

        public void ShowTargetRange()
        {
            Open("Pulzná strelnica", "");
            FeaturePanel = "TARGET-RANGE";
            var counter = CompactLabel(body, "", 19, Chalk);
            var arena = new GameObject("Three-lane pulse gallery", typeof(RectTransform), typeof(LayoutElement), typeof(LumenTargetRange));
            arena.transform.SetParent(body, false);
            var sizing = arena.GetComponent<LayoutElement>();
            sizing.minHeight = sizing.preferredHeight = Mathf.Max(118, MinimumTargetSize * 2.5f);
            var session = arena.GetComponent<LumenTargetRange>();
            var actions = CSSRow(body, MinimumTargetSize, true);
            var lanes = new Button[3];
            for (int index = 0; index < lanes.Length; index++)
            {
                int lane = index;
                lanes[index] = CompactButton(actions, (index + 1).ToString(), () => session.Fire(lane), Lavender, 18);
            }
            var controls = CSSRow(body, MinimumTargetSize, true);
            var begin = CompactButton(controls, "Štart", session.StartRound, Lime, 18);
            CompactButton(controls, "Herné zóny", ShowActivityZones, Lavender, 16);
            var feedback = CompactLabel(body, "", 15, Muted);
            session.Configure(counter, feedback, begin, lanes, game.Save.Options.ReduceMotion,
                targetRangeBest, (score) => targetRangeBest = Mathf.Max(targetRangeBest, score),
                hit => game.Audio?.Answer(hit));
            ApplyViewportLayout(true);
        }
    }
}
