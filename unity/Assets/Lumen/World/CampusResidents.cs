using UnityEngine;

namespace Lumen.World
{
    /// <summary>Authored residents give local guidance and field assignments.</summary>
    public static class CampusResidents
    {
        public sealed class Resident
        {
            public readonly string Id, Name, Role, Welcome;
            public readonly Vector3 Home;
            public readonly int GestureRole, FieldMission;
            public readonly AvatarAppearance Appearance;
            public readonly string[] Lines;
            public Resident(string id,string name,string role,string welcome,Vector3 home,int gesture,AvatarAppearance appearance,string[] lines,int fieldMission=-1)
            {Id=id;Name=name;Role=role;Welcome=welcome;Home=home;GestureRole=gesture;Appearance=appearance;Lines=lines;FieldMission=fieldMission;}
        }
        public static readonly Resident[] All={
            new Resident("npc-nela","Nela","OPATROVATEĽKA SPOLOČNÍKOV","Každý spoločník má svoj vlastný rytmus.",new Vector3(11.6f,.30f,5),2,
                new AvatarAppearance{ColorIndex=3,SkinIndex=2,Hair=2,Hat=0,Backpack=1},
                new[]{"Keď si oddýchneš, tvoj pet preskúma okolie. Skús sa s ním pohrať.","Spoločný čas nájdeš v zbierke petov alebo na klávese P.","Petom prospieva pestrý tím. Každý sa vyzná v inej matematike.","Pohladenie je zadarmo. Výbavu a skúsenosti získavate učením."}),
            new Resident("npc-klara","Klára","SPRÁVKYŇA KNIŽNICE","Vedomosti rastú, keď si ich vyskúšaš.",new Vector3(-12.8f,.05f,-4.5f),1,
                new AvatarAppearance{ColorIndex=4,SkinIndex=1,Hair=1,Hat=2,Backpack=0},
                new[]{"Vyber si jednu kapitolu. Prečítaj vzor a potom skús vlastný príklad.","Najprv si odhadni výsledok. Ľahšie potom odhalíš chybu.","Krátky tematický test ukáže, ktorý krok si ešte zopakovať.","Nesprávna odpoveď je príležitosť pozrieť sa na vysvetlenie."}),
            new Resident("npc-viktor","Viktor","SPRÁVCA VÝPRAV","Dobrý plán je prvý krok k objavu.",new Vector3(-11,.05f,-9.5f),0,
                new AvatarAppearance{ColorIndex=5,SkinIndex=3,Hair=0,Hat=1,Backpack=2},
                new[]{"Výprava spája krátku lekciu, skúšku a jednu odmenu.","Na mape vyber portál. Šípka ukáže cestu cez akadémiu.","Pred výpravou si skontroluj učivo a zostavu spoločníkov.","Po skúške sa vráť k denníku výpravy a pozri svoj ďalší krok."}),
            new Resident("npc-lina", "Lina", "STRÁŽKYŇA PRÍLIVU", "Príliv stúpa. Zmeraj hladinu pri bazéne a prepočítaj ju podľa zápisu v archíve.",
                AcademyWorld.ExpeditionCenters[0] + new Vector3(2.25f,.05f,-3.6f), 1,
                new AvatarAppearance { ColorIndex=2, SkinIndex=3, Hair=2, Hat=0, Backpack=1 },
                new[] { "V archíve B porovnaj štvrtiny a osminy. Pri sčítaní musia mať diely rovnakú veľkosť.",
                    "Menovateľ hovorí, na koľko rovnakých dielov je rozdelený celok.",
                    "Zlomok sa nezmení, keď čitateľa aj menovateľa vynásobíš rovnakým nenulovým číslom." }, 0),
            new Resident("npc-adam", "Adam", "GEODET RUÍN", "Potrebujem nový plán ruín. Zmeraj základňu a skontroluj mierku náčrtu.",
                AcademyWorld.ExpeditionCenters[1] + new Vector3(2.25f,.05f,-3.6f), 0,
                new AvatarAppearance { ColorIndex=1, SkinIndex=2, Hair=1, Hat=2, Backpack=2 },
                new[] { "Pri bode B hľadaj stranu oproti pravému uhlu. Pri zmene mierky použi rovnaký násobok na každú stranu.",
                    "Strana oproti pravému uhlu je prepona. V pravouhlom trojuholníku je najdlhšia.",
                    "Bod B nájdeš za ruinami. Na mape si k nemu môžeš zapnúť šípku." }, 1),
            new Resident("npc-sara", "Sára", "TECHNIČKA OBSERVATÓRIA", "Váhy ukazujú neznámu hodnotu. Porovnaj prístroj so zápisom v archíve a dopočítaj ju.",
                AcademyWorld.ExpeditionCenters[2] + new Vector3(2.25f,.05f,3.6f), 2,
                new AvatarAppearance { ColorIndex=0, SkinIndex=1, Hair=3, Hat=1, Backpack=0 },
                new[] { "V archíve B sa pokús nechať neznámu na jednej strane. Každú operáciu urob na oboch stranách.",
                    "Začni odstránením čísla, ktoré sa k výrazu s neznámou pripočítava.",
                    "Keď máš výsledok, dosaď ho späť do pôvodnej rovnice a porovnaj obe strany." }, 2),
            new Resident("npc-zora", "Zora", "ZÁSOBOVAČKA", "Chystám výpravu. Prepočítaj pomer zásob a cenu po zľave, aby nám mince vystačili.",
                AcademyWorld.SectionPositions[1] + new Vector3(-1.75f,.10f,7.25f), 0,
                new AvatarAppearance { ColorIndex = 5, SkinIndex = 2, Hair = 3, Hat = 1, Backpack = 2 },
                new[] { "Začni pri guľkách. Modré a zlaté zásoby balím v pomere 2 : 3.",
                    "Cenník je na druhej strane pavilónu. Porovnaj cenu pred zľavou a po nej.",
                    "Ak si nevieš rady, zapni šípku k ďalšiemu modelu." }, 3),
            new Resident("npc-daniel", "Daniel", "STAVITEĽ MODELOV", "Hľadám vhodnú debnu na výbavu. Porovnaj kocku a kváder podľa ich rozmerov.",
                AcademyWorld.SectionPositions[3] + new Vector3(-1.75f,.10f,7.25f), 1,
                new AvatarAppearance { ColorIndex = 1, SkinIndex = 3, Hair = 0, Hat = 2, Backpack = 1 },
                new[] { "Na modrej kocke si všimni hranu a steny.",
                    "Pri kvádri má každá z troch hrán iný rozmer.",
                    "Povrch mi povie, koľko materiálu potrebujem. Objem zas, čo sa zmestí dovnútra." }, 4),
            new Resident("npc-iva", "Iva", "VÝSKUMNÍČKA", "Dve skúšky mi dali zvláštne výsledky. Prever stĺpce meraní a vrecko so žetónmi.",
                AcademyWorld.SectionPositions[4] + new Vector3(-1.75f,.10f,7.25f), 2,
                new AvatarAppearance { ColorIndex = 2, SkinIndex = 0, Hair = 2, Hat = 0, Backpack = 1 },
                new[] { "V meraniach hľadaj hodnotu, ktorá sa opakuje.",
                    "Pred ťahom spočítaj všetky žetóny vo vrecku.",
                    "Po vytiahnutí bez vrátenia sa zmení počet možností." }, 5)
        };
        public static Resident Find(string id){for(int i=0;i<All.Length;i++)if(All[i].Id==id)return All[i];return null;}
        public static Resident GuideForMission(int mission)
        {
            if (mission < 0) return null;
            foreach (var resident in All)
                if (resident.FieldMission == mission) return resident;
            return null;
        }
        public static int RoleIndex(string id) => Find(id)?.GestureRole ?? (id switch
        {
            "npc-tobi" or AcademyWorld.CompanionIsleTrainerPrefix + "tobi" or AcademyWorld.CompanionIsleTrainerPrefix + "klara" => 1,
            "npc-ema" or AcademyWorld.CompanionIsleTrainerPrefix + "ema" => 2,
            _ => 0
        });

        public static string Name(string id) => Find(id)?.Name ?? AcademyWorld.TrainerForCompanionIsleStation(id)?.Name
            ?? (id == "npc-tobi" ? "Tobi" : id == "npc-ema" ? "Ema" : "Mira");

        public static string Speech(string id, int line)
        {
            var resident = Find(id);
            if (resident != null) return resident.Lines[((line % resident.Lines.Length) + resident.Lines.Length) % resident.Lines.Length];
            var trainer = AcademyWorld.TrainerForCompanionIsleStation(id);
            if (trainer == null) return null;
            return line % 2 == 0 ? "Priblíž sa a vyzvi ma na súboj." : trainer.Introduction;
        }
    }
}
