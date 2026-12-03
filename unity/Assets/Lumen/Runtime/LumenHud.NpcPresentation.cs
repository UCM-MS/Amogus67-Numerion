using System.Linq;
using Lumen.World;
using UnityEngine;
using UnityEngine.UI;

namespace Lumen.Runtime
{
    public sealed partial class LumenHud
    {
        private LumenCharacterPreview dialoguePreview;

        private void BuildNpcDialogueHeader(string id, string name, string role)
        {
            var row = CSSRow(body, 112, true);
            row.name = "Mentor conversation / live portrait";
            var portrait = new GameObject("Mentor portrait", typeof(RectTransform), typeof(RawImage), typeof(LayoutElement), typeof(LumenCharacterPreview));
            portrait.transform.SetParent(row, false);
            var size = portrait.GetComponent<LayoutElement>(); size.minWidth = 94; size.preferredWidth = 94; size.flexibleWidth = 0;
            size.minHeight = 112; size.preferredHeight = 112;
            var text = TextColumn(row);
            CompactLabel(text, name, 24, Brass);
            CompactLabel(text, role, 13, Muted);
            CompactLabel(text, CampusResidents.Find(id)?.Welcome??(id == "npc-tobi" ? "Najprv pochop postup. Potom ho skús sám."
                : id == "npc-ema" ? "Premyslený ťah sa začína dobrým plánom."
                : "Tvoja cesta akadémiou sa začína malým krokom."), 16, Ink);
            var source = game.World.Stations.FirstOrDefault(s => s && s.Id == id)?.GetComponent<AvatarVisual>();
            dialoguePreview = portrait.GetComponent<LumenCharacterPreview>();
            dialoguePreview.Initialize(source ? source.Appearance : new AvatarAppearance());
            dialoguePreview.ConfigureDialogue(CampusResidents.RoleIndex(id));
            NpcMentorMotion.SetTalking(id, true);
        }

        private void CleanupNpcPresentation()
        {
            if (dialoguePreview) dialoguePreview.Release();
            dialoguePreview = null;
            NpcMentorMotion.SetTalking(null, false);
        }
    }
}
