using Lumen.Core;
using Lumen.World;
using UnityEngine;
using UnityEngine.UI;

namespace Lumen.Runtime
{
    public sealed partial class LumenHud
    {
        private Text petCareStatus;
        private Text petCareFeedback;
        public void SetPetCareFeedback(string message)
        {
            if(FeaturePanel=="PET-CARE"&&petCareFeedback)
            {
                Put(petCareFeedback,message);
                Canvas.ForceUpdateCanvases();
                if(body)
                {
                    LayoutRebuilder.ForceRebuildLayoutImmediate(body);
                    var scroll=body.GetComponentInParent<LumenScrollRect>();
                    if(scroll)
                    {
                        Canvas.ForceUpdateCanvases();scroll.Rebuild(CanvasUpdate.PostLayout);scroll.StopMovement();
                        // At large UI scale the identity/status can be taller than the short viewport.
                        // Reveal the feedback itself instead of assuming it fits at the content's top.
                        Bounds feedback=RectTransformUtility.CalculateRelativeRectTransformBounds(body,petCareFeedback.rectTransform);
                        float hidden=Mathf.Max(0,body.rect.height-scroll.viewport.rect.height);
                        float offset=Mathf.Clamp(body.rect.yMax-feedback.center.y-scroll.viewport.rect.height*.5f,0,hidden);
                        scroll.verticalNormalizedPosition=hidden>.001f?1-offset/hidden:1;
                    }
                }
            }
            else game.Notify(message);
        }
        public void ShowPetCare()
        {
            var pet=game.Save.Companions.Equipped;
            if(pet==null){ShowPets();return;}
            var species=CompanionRules.Find(pet.SpeciesId);
            Open(pet.Nickname,"TVOJ SPOLOČNÍK / SPOLOČNÝ ČAS");FeaturePanel="PET-CARE";
            var identity=CSSRow(body,0,true);
            PetPortrait(identity,pet.SpeciesId,false,72);
            var info=TextColumn(identity);
            CompactLabel(info,species?.Name??pet.Nickname,23,Ink);
            CompactLabel(info,"Úroveň "+pet.Level+" · puto "+pet.Bond,16,Muted);
            petCareStatus=CompactLabel(body,game.CompanionStatus,17,Brass);
            petCareFeedback=CompactLabel(body,"",16,Brass);
            CompactLabel(body,"Počas zastavenia si oddýchne, poobzerá sa a preskúma okolie. Keď sa pohneš, opäť pôjde s tebou.",18,Muted);
            var first=CSSRow(body);
            CompactButton(first,"Pohladkať",()=>game.InteractCompanion(CompanionAction.Pet),Lime);
            CompactButton(first,"Hrať sa",()=>game.InteractCompanion(CompanionAction.Play),Lavender);
            var second=CSSRow(body);
            CompactButton(second,"Privolať k sebe",()=>game.InteractCompanion(CompanionAction.Recall),Lavender);
            CompactButton(second,"Chvíľu počkaj",()=>game.InteractCompanion(CompanionAction.Wait),Lavender);
            CompactButton(body,"Poď opäť so mnou",()=>game.InteractCompanion(CompanionAction.Follow),Cream);
            CompactLabel(body,"Tieto chvíle sú zadarmo. XP a odmeny získavaš riešením úloh a výpravami.",15,Muted);
            CompactButton(body,"Zbierka a výbava",ShowPets,Lavender);
            CompactButton(body,"Späť do sveta",CloseModal,Lime);
        }
    }
}
