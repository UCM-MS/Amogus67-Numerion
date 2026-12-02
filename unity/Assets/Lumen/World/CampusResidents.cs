using UnityEngine;

namespace Lumen.World
{
    /// <summary>Authored residents have distinct jobs; their rewards stay in the learning systems.</summary>
    public static class CampusResidents
    {
        public sealed class Resident
        {
            public readonly string Id, Name, Role, Welcome;
            public readonly Vector3 Home;
            public readonly int GestureRole;
            public readonly AvatarAppearance Appearance;
            public readonly string[] Lines;
            public Resident(string id,string name,string role,string welcome,Vector3 home,int gesture,AvatarAppearance appearance,string[] lines)
            {Id=id;Name=name;Role=role;Welcome=welcome;Home=home;GestureRole=gesture;Appearance=appearance;Lines=lines;}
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
                new[]{"Výprava spája krátku lekciu, skúšku a jednu odmenu.","Na mape vyber portál. Šípka ukáže cestu cez akadémiu.","Pred výpravou si skontroluj učivo a zostavu spoločníkov.","Po skúške sa vráť k denníku výpravy a pozri svoj ďalší krok."})
        };
        public static Resident Find(string id){for(int i=0;i<All.Length;i++)if(All[i].Id==id)return All[i];return null;}
        public static int RoleIndex(string id)=>Find(id)?.GestureRole??(id=="npc-tobi"?1:id=="npc-ema"?2:0);
        public static string Name(string id)=>Find(id)?.Name??(id=="npc-tobi"?"Tobi":id=="npc-ema"?"Ema":"Mira");
        public static string Speech(string id,int line){var r=Find(id);return r==null?null:r.Lines[((line%r.Lines.Length)+r.Lines.Length)%r.Lines.Length];}
    }
}
