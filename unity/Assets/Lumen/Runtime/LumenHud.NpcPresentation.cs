using System.Linq;
using Lumen.World;
using UnityEngine;
using UnityEngine.UI;

namespace Lumen.Runtime
{
    public sealed partial class LumenHud
    {
        private LumenCharacterPreview dialoguePreview;

        private void BuildNpcDialogueHeader(string id, string role, string message)
        {
            var row = CSSRow(body, 78, true);
            row.name = "Mentor conversation / live portrait";
            var portrait = new GameObject("Mentor portrait", typeof(RectTransform), typeof(RawImage), typeof(LayoutElement), typeof(LumenCharacterPreview));
            portrait.transform.SetParent(row, false);
            var size = portrait.GetComponent<LayoutElement>(); size.minWidth = 64; size.preferredWidth = 64; size.flexibleWidth = 0;
            size.minHeight = 78; size.preferredHeight = 78;
            var text = TextColumn(row);
            CompactLabel(text, role, 13, Muted);
            if (!string.IsNullOrEmpty(message)) CompactLabel(text, message, 18, Ink);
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
