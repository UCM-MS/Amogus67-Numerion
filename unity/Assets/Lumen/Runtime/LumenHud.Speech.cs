using System.Collections.Generic;
using Lumen.World;
using UnityEngine;

namespace Lumen.Runtime
{
    public sealed partial class LumenHud
    {
        private NpcSpeechPresentation npcSpeech;
        private readonly List<RectTransform> npcSpeechAvoid = new List<RectTransform>(14);

        private void BuildNpcSpeech()
        { npcSpeech = NpcSpeechPresentation.Create(hudRoot,font,strongFont); }

        private void RefreshNpcSpeech()
        {
            if(!npcSpeech||game==null||game.Save==null)return;
            npcSpeechAvoid.Clear();
            AddSpeechObstacle(hudStats);AddSpeechObstacle(hudBrand);AddSpeechObstacle(hudGuide);
            AddSpeechObstacle(hudQuest);AddSpeechObstacle(hudMenu);AddSpeechObstacle(hudChat);
            AddSpeechObstacle(hudInteraction);AddSpeechObstacle(hudNotification);AddSpeechObstacle(hudQuickbar);
            AddSpeechObstacle(hudWallet);AddSpeechObstacle(hudAdventureActions);AddSpeechObstacle(hudCompanion);
            AddSpeechObstacle(navigationHud);
            var context=new NpcSpeechContext { TutorialActive=game.Save.Tutorial.Active&&!game.Save.Tutorial.Complete,
                TutorialStep=game.Save.Tutorial.Step,HasCompanion=game.Save.Companions.Equipped!=null,Grade=game.Profile.Grade };
            bool visible=!titleOpen&&!ModalOpen&&!game.PhotoMode&&game.Save.HasCreatedProfile
                &&(!context.TutorialActive||context.TutorialStep!=0)
                &&!(game.VR!=null&&game.VR.OwnsCamera);
            npcSpeech.Tick(game.ViewCamera,game.PlayerPosition,visible,game.Save.Options.ReduceMotion,
                interfaceScale,TouchInterface,context,npcSpeechAvoid,Time.unscaledTime,Time.unscaledDeltaTime);
        }
        private void AddSpeechObstacle(RectTransform rect)
        { if(rect&&rect.gameObject.activeInHierarchy)npcSpeechAvoid.Add(rect); }

        private void CleanupNpcSpeech()
        {
            if(npcSpeech)npcSpeech.HideAll();
            npcSpeech=null;npcSpeechAvoid.Clear();
        }
    }
}
