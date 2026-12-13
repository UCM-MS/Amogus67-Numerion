using System;
using System.Linq;
using Lumen.Core;
using UnityEngine;

namespace Lumen.Runtime
{
    public sealed partial class LumenHud
    {
        public void ShowNpc(string id)
        {
            if (!game.Save.HasCreatedProfile) { ShowProfile(true); return; }
            if (ShowCampusResident(id)) return;
            string name = id == "npc-tobi" ? "Tobi" : id == "npc-ema" ? "Ema" : "Mira";
            string role = id == "npc-tobi" ? "MATEMATICKÝ MENTOR" : id == "npc-ema" ? "STRATÉGKA ARÉNY" : "SPRIEVODKYŇA AKADÉMIE";
            var tutorial = game.Save.Tutorial;
            Open(name, ""); FeaturePanel = "NPC";
            if (id == "npc-tobi")
            {
                BuildNpcDialogueHeader(id, role, "Vyber si tému. Ukážem ti jeden postup a ty si ho vyskúšaš.");
                CompactButton(body, "Vybrať učivo", () => ShowGuideTopics(id), Lime);
            }
            else if (id == "npc-ema")
            {
                BuildNpcDialogueHeader(id, role, "Chceš skúsiť arénu? Najprv ti ukážem, ako funguje jeden ťah.");
                CompactButton(body, "Ako sa bojuje", () => ShowGuideBranch(id, "battle"), Lime);
            }
            else if (tutorial.Active && tutorial.Step == 2)
            {
                BuildNpcDialogueHeader(id, role, MiraDialogue.Partner.Text);
                game.Audio?.SpeakMira(MiraDialogue.Partner);
                CompactButton(body, "Vybrať spoločníka", ShowPets, Lime);
                ApplyViewportLayout(true);
                return;
            }
            else
            {
                BuildNpcDialogueHeader(id, role, MiraDialogue.Guide.Text);
                game.Audio?.SpeakMira(MiraDialogue.Guide);
                if (tutorial.TalkedToMira && game.FirstJourney != FirstJourneyStage.Complete)
                    CompactButton(body, game.FirstJourney == FirstJourneyStage.Inactive ? "Začať Mirinu výpravu" : "Pokračovať v Mirinej výprave",
                        SelectFirstJourney, Lime);
                else CompactButton(body, "Sprievodca akadémiou", ShowTutorial, Lime);
            }
            CompactButton(body, "Ďalšie možnosti", () => ShowGuideOptions(id, name), Lavender);
            ApplyViewportLayout(true);
        }

        private void ShowGuideOptions(string id, string name)
        {
            Open(name + " · možnosti", ""); FeaturePanel = "NPC";
            if (id == "npc-tobi")
            {
                CompactButton(body, "Vyzvať Tobiho na súboj", () => ShowOfflineTrainer("tobi"), Lime);
                CompactButton(body, "Ako riešiť slovnú úlohu", () => ShowGuideBranch(id, "reading"), Lavender);
                CompactButton(body, "Ako sa učiť z chýb", () => ShowGuideBranch(id, "mistakes"), Lavender);
                CompactButton(body, "Učebnice a testy", ShowStudy, Lavender);
            }
            else if (id == "npc-ema")
            {
                CompactButton(body, "Vyzvať Emu na súboj", () => ShowOfflineTrainer("ema"), Lime);
                CompactButton(body, "Typy spoločníkov", () => ShowGuideBranch(id, "affinity"), Lavender);
                CompactButton(body, "Výbava a artefakty", () => ShowGuideBranch(id, "artifacts"), Lavender);
                CompactButton(body, "Otvoriť arénu", ShowArena, Lavender);
            }
            else
            {
                CompactButton(body, "Ovládanie a interakcia", () => ShowGuideBranch(id, "controls"), Lime);
                CompactButton(body, "Mapa, knižnica a mince", () => ShowGuideBranch(id, "places"), Lavender);
                CompactButton(body, "Spoločníci", ShowPets, Lavender);
                if (!game.Save.Tutorial.Complete)
                    CompactButton(body, "Pokračovať v prvých krokoch", game.ResumeTutorial, Lavender);
            }
            CompactButton(body, "Späť k rozhovoru", () => ShowNpc(id), Cream);
            ApplyViewportLayout(true);
        }

        private void ShowGuideTopics(string npcId)
        {
            Open("Tobi · učivo", "UČENIE / " + CurriculumLabels.Grade(game.Profile.Grade).ToUpperInvariant()); FeaturePanel = "NPC";
            BuildNpcDialogueHeader(npcId, "MATEMATICKÝ MENTOR", "Vyber si kapitolu alebo test pre " + game.Profile.Grade + ". ročník.");
            foreach (var section in game.Catalog.Sections)
            {
                var topic = section.Subject;
                var lesson = game.LessonsFor(game.Profile.Grade, topic).FirstOrDefault();
                var card = CompactCard(body, Cream);
                Label(card, section.Name, 29, Purple);
                Label(card, lesson?.Takeaway ?? section.Description, 25, Ink);
                if (lesson != null) ButtonNode(card, "Vysvetli mi postup", () => ShowLesson(lesson), Lavender, Ink, 24);
                ButtonNode(card, "Vyskúšať tematický test", () => game.BeginStudyTest(topic), Mint, Ink, 24);
            }
            CompactButton(body, "Späť k rozhovoru", () => ShowNpc(npcId), Cream);
        }

        private void ShowGuideBranch(string id, string branch)
        {
            string name = id == "npc-tobi" ? "Tobi" : id == "npc-ema" ? "Ema" : "Mira";
            Open(name + " · rada", "AKADÉMIA / ROZHOVOR"); FeaturePanel = "NPC";
            BuildNpcDialogueHeader(id, "TVOJ SPRIEVODCA", "");
            if (branch == "controls")
            {
                GuideNote("Rozhliadni sa a urob prvý krok", "WASD alebo šípky ťa pohybujú, Shift zrýchli chôdzu a medzerník skočí. Kameru otáčaš pravým tlačidlom myši; kolieskom meníš vzdialenosť.");
                GuideNote("Všímaj si blízke postavy a stanice", "Priblíž sa, kým sa objaví výzva, a stlač E. Mapu otvoríš klávesom M, denník klávesom J a menu cez Esc. Na gamepade sa pohybuješ ľavou páčkou a interaguješ tlačidlom X.");
                CompactButton(body, "Otvoriť sprievodcu", ShowTutorial, Lime);
            }
            else if (branch == "places")
            {
                GuideNote("Knižnica na námestí", "Otvorená kniha pri tabuli KNIŽNICA sprístupní učebnice a testy pre tvoj ročník. Priblíž sa ku knihe a použi interakciu.");
                GuideNote("Mince za objavovanie", "Na učebných ostrovoch hľadaj malé žiariace kryštály. Zoberieš ich tak, že k nim prídeš. Každý nový kryštál ti pridá aj mincu.");
                CompactButton(body, "Označiť knižnicu na mape", ShowLibraryRoute, Lavender);
                CompactButton(body, "Otvoriť knižnicu", ShowStudy, Lime);
                CompactButton(body, "Hrať spolu", ShowMultiplayer, Mint);
            }
            else if (branch == "reading")
            {
                GuideNote("1 · Povedz si, čo hľadáš", "Prečítaj zadanie ešte raz. Pomenuj neznámu veličinu a zapíš známe údaje aj s jednotkami. Dôležitý údaj si oddeľ od príbehu.");
                GuideNote("2 · Vyber postup", "Rozhodni, či počítaš časť celku, zmenu, pomer, neznáme číslo, rozmer alebo pravdepodobnosť. Pomôže jednoduchý náčrt alebo krátky zápis.");
                GuideNote("3 · Skontroluj výsledok", "Najprv odhadni približnú veľkosť. Po výpočte over jednotku, znamienko a to, či výsledok odpovedá na pôvodnú otázku. Až potom vyber odpoveď.");
                CompactButton(body, "Vybrať tému s Tobim", () => ShowGuideTopics(id), Lime);
            }
            else if (branch == "mistakes")
            {
                GuideNote("Chyba ukazuje ďalší krok", "Po odpovedi dostaneš vysvetlenie. Porovnaj svoj postup s riešením a nájdi prvé miesto, kde sa líšia. Zameraj sa na dôvod, nielen na správne písmeno.");
                GuideNote("Precvičuj rozumne", "Vráť sa ku kapitole a vyrieš nový príklad. Opakovaná otázka slúži na tréning; prvá odmena sa za tú istú úlohu nepripisuje znovu. V tematickom teste si potom pozrieš celý rozbor.");
                CompactButton(body, "Otvoriť učebnice a testy", ShowStudy, Lime);
            }
            else if (branch == "battle")
            {
                GuideNote("Začni bezpečným tréningom", "V aréne vyber najviac troch spoločníkov. Každé kolo zvolíš ťah a súper svoj ťah potvrdí tiež. Výmena, štít, liečenie a sústredenie majú odlišnú prioritu.");
                GuideNote("Vedieť počítať sa oplatí", "Správne riešenie aktivuje silnú schopnosť. Chyba spotrebuje ťah a doplní jednu energiu. Rýchly výpad spôsobí základných " + PetBattleRules.QuickStrikePower + " poškodenia bez otázky, ale neprinesie matematický artefakt ani účasť na vedomostnej odmene.");
                GuideNote("Plánuj ďalšie kolo", "Sleduj energiu a zostávajúce použitia. Štít zachytí " + PetBattleRules.GuardShield + " poškodenia v danom kole; obnova má obmedzené použitia a prestávku. Včas vymeň peta, ktorý už nemôže bezpečne pokračovať.");
                CompactButton(body, "Otvoriť zostavu a tréning", ShowArena, Lime);
            }
            else if (branch == "affinity")
            {
                GuideNote("Typ rozhoduje o výhodnom súperovi", "Každý pet patrí do jednej z troch bojových skupín. Výhodný typ zosilní útok; nevýhodný ho oslabí. Pri karte spoločníka v aréne nájdeš jeho konkrétne výhody.");
                GuideNote("Téma je ďalšia príležitosť", "Správne vyriešená úloha zo špecializácie aktívneho peta zosilní jeho silný útok o 20 %. Tím s rôznymi špecializáciami ti dá viac možností. Slabý výpad tento bonus nepoužíva.");
                CompactButton(body, "Porovnať moju zostavu", ShowArena, Lime);
            }
            else
            {
                GuideNote("Výbava za pochopenie", "Za nové správne matematické riešenia získavaš artefakty. Majú slot, vzácnosť, hlavnú vlastnosť, vedľajšie vlastnosti a tematický set. Vybav ich petovi, vylepši za prach alebo rozober nepotrebný kus.");
                GuideNote("Férový online duel", "Výbava v tréningu pridá najviac +20 HP a +3 sila. Online aréna začína pre oboch hráčov rovnakými základnými štatistikami. Rozhodujú ťahy a riešenie úloh.");
                CompactButton(body, "Prezrieť artefakty", ShowArtifacts, Lime);
            }
            CompactButton(body, "Mám ďalšiu otázku", () => ShowNpc(id), Lavender);
            CompactButton(body, "Späť do sveta", CloseModal, Cream);
        }

        private void GuideNote(string title, string text)
        {
            var card = CompactCard(body, Cream); CompactLabel(card, title, 20, Purple); CompactLabel(card, text, 17, Ink);
        }

        private void ShowLibraryRoute()
        {
            var library = game.World?.Stations.FirstOrDefault(station => station && station.Id == "study-library");
            if (library) SelectMapDestination(library.transform.position);
            ShowMap();
        }

        private bool battleHelper;
        public void ShowPetHelper()
        {
            string previous = FeaturePanel;
            battleHelper = previous == "BATTLE";
            Question question = null;
            Action back = CloseModal;
            if (previous == "BATTLE") { if (game.BattleQuestionOpen) question = game.BattleQuestion; back = ShowBattle; }
            else if (previous == "study-test") { question = game.StudyTests.CurrentQuestion(game.Save.ActiveStudyTest); back = ShowStudyTest; }
            else if (previous == "QUESTION") { question = game.CurrentQuestion; back = () => ShowQuestion(game.CurrentQuestion); }
            else if (previous == "study" || previous == "lesson") back = ShowStudy;
            var companion = game.Save.Companions.Equipped;
            Open(companion == null ? "Tvoj sprievodca učením" : companion.Nickname + " · tvoj pomocník", "SPOLOČNÍK / POMÔCKA"); FeaturePanel = "PET-HELPER";
            if (companion != null)
            {
                var hello = Row(body, 158); PetPortrait(hello, companion.SpeciesId);
                Label(hello, companion.Nickname + " ťa sprevádza v akadémii. Spolu si pripomenieme postup; odpoveď vyberieš sám.", 27, Ink);
            }
            else CompactLabel(body, "Aj ťažšia úloha sa dá rozdeliť na malé kroky. Prvého vlastného spoločníka si vyberieš zadarmo v zbierke.", 18, Ink);
            if (question != null)
            {
                CompactLabel(body, CurriculumLabels.Grade(question.Grade) + " · " + game.TopicName(question.Subject), 17, Purple);
                GuideNote("Ako na túto tému", HelperPrinciple(question.Subject));
                var lesson = game.LessonsFor(question.Grade, question.Subject).FirstOrDefault();
                if (lesson != null) GuideNote("Pamätaj na princíp", lesson.Takeaway);
                GuideNote("Pred potvrdením", "Povedz si vlastnými slovami, čo hľadáš. Zapíš údaje a jednotky, zvoľ postup a urob odhad. Potom skontroluj výsledok. Táto pomôcka nemení tvoju odpoveď, skóre ani odmenu.");
                if (previous == "BATTLE" && game.IsOnlineBattle) CompactLabel(body, "Online kolo pokračuje podľa času servera aj počas čítania pomôcky.", 16, Purple);
            }
            else
            {
                var tutorial = game.Save.Tutorial;
                if (!tutorial.Complete)
                {
                    int step = Math.Clamp(tutorial.Step, 0, AcademyTutorial.Titles.Length - 1);
                    GuideNote("Tvoj ďalší krok · " + AcademyTutorial.Titles[step], AcademyTutorial.Instructions[step]);
                    CompactButton(body, "Pokračovať so sprievodcom", () => game.ResumeTutorial(), Lime);
                }
                else GuideNote("Kam sa dnes vydáme?", "Vyber si kapitolu svojho ročníka, vyrieš tematický test alebo skús taktiku v tréningovej aréne. Nové správne riešenia pomáhajú rozvíjať tvoju zbierku.");
                CompactButton(body, "Učebnice a testy", ShowStudy, Lavender);
                CompactButton(body, "Zostava a aréna", ShowArena, Mint);
                if (companion == null) CompactButton(body, "Vybrať spoločníka", ShowPets, Lime);
            }
            CompactButton(body, question == null ? "Vrátiť sa" : "Späť k mojej úlohe", back, Lime);
        }

        private static string HelperPrinciple(Subject topic)
        {
            switch (topic)
            {
                case Subject.Mathematics: return "Skontroluj znamienka a poradie operácií. Pri sčítaní zlomkov zjednoť menovatele; pri násobení a delení použi ich vlastné pravidlá. Pred finálnym výberom výsledok skráť alebo odhadni.";
                case Subject.Science: return "Najprv pomenuj základ alebo celý počet dielov. Percento je stotina základu. V pomere spočítaj diely; pri mierke zjednoť jednotky. Rozlíš priamu a nepriamu úmernosť.";
                case Subject.Nature: return "Dodrž poradie operácií. Pri rovnici rob rovnakú povolenú úpravu na oboch stranách a neznámu nakoniec over dosadením. So záporným násobkom pri nerovnici sa mení smer znamienka.";
                case Subject.History: return "Nakresli si náčrt a označ známe rozmery. Rozlíš obvod, obsah, povrch a objem. Zjednoť jednotky; štvorcové a kubické jednotky prevádzaj podľa ich rozmeru.";
                case Subject.Languages: return "Najprv si ujasni, čo predstavuje jeden údaj alebo jeden možný výsledok. Pri priemere delíš súčet počtom údajov. Pri pravdepodobnosti porovnaj priaznivé a všetky rovnako možné prípady.";
                default: return "Oddeľ potrebné údaje od príbehu a napíš ich s jednotkami. Zisti, či sa pýta na časť, rozdiel, cenu alebo zmenu. Po výpočte skontroluj, či veľkosť výsledku dáva zmysel v skutočnej situácii.";
            }
        }
    }
}
