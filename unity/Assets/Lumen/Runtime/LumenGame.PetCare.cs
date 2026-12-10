using Lumen.World;

namespace Lumen.Runtime
{
    public sealed partial class LumenGame
    {
        private CompanionLife LocalCompanionLife()
        {
            var avatar=offlineAvatar;
            if(Connected&&peers.TryGetValue(Session.LocalPlayer,out var networkAvatar))avatar=networkAvatar;
            return avatar?avatar.CompanionBehaviour:null;
        }
        public string CompanionStatus=>LocalCompanionLife()?.Status??"Pripravuje sa na výpravu";
        public void InteractCompanion(CompanionAction action)
        {
            if(Save.Companions.Equipped==null){Hud.ShowPets();return;}
            if(WorldAnimation.Frozen){Hud.SetPetCareFeedback("Animované reakcie sú pozastavené fotorežimom alebo obmedzením pohybu.");return;}
            var life=LocalCompanionLife();
            if(!life||!life.Interact(action)){Hud.SetPetCareFeedback("Počkaj chvíľu a priblíž sa k svojmu spoločníkovi.");return;}
            Audio?.CompanionResponse(action);
            Hud.CloseModal();
            string name=Save.Companions.Equipped.Nickname;
            string message=action==CompanionAction.Pet?" si užíva tvoju pozornosť.":action==CompanionAction.Play?" má chuť na hru!"
                :action==CompanionAction.Wait?" na chvíľu počká pri tebe.":action==CompanionAction.Recall?" sa vracia k tebe.":" ide opäť s tebou.";
            Notify(name+message);
        }
    }
}
