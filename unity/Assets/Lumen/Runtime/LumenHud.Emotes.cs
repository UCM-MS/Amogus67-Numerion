using Lumen.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Lumen.Runtime
{
    public sealed partial class LumenHud
    {
        public void ShowEmotes()
        { ShowEmotePage(0); }

        private void ShowEmotePage(int category)
        {
            Open("Gestá", ""); FeaturePanel = "EMOTES";
            SetModalScrollContext("emotes/" + category);
            var tabs = CSSRow(body, 44, true);
            CompactButton(tabs, "Rozhovor", () => ShowEmotePage(0), category == 0 ? Lime : Lavender, 16);
            CompactButton(tabs, "Oslava", () => ShowEmotePage(1), category == 1 ? Lime : Lavender, 16);
            CompactButton(tabs, "Tanec", () => ShowEmotePage(2), category == 2 ? Lime : Lavender, 16);
            CompactLabel(body, "Pohyb ukončí gesto.", 16, Muted);
            string[] ids = category switch
            {
                0 => new[] { "wave", "heart", "laugh", "think", "gg", "point" },
                1 => new[] { "cheer", "clap", "salute", "highfive", "bow", "victory", "starlight", "field-flute", "star-sketch" },
                _ => new[] { "dance", "shuffle", "moonwalk", "robot", "spin", "drumroll", "orbit", "copper-step", "portal-groove" }
            };
            RectTransform row = null;
            for (int i = 0; i < ids.Length; i++)
            {
                if (i % 2 == 0) row = CSSRow(body, 70, true);
                string id = ids[i];
                bool available = game.CanPerformEmote(id);
                string cue = id == AcademyUnlocks.WildQuestEmote ? "Výprava" : "V obchode";
                string caption = available ? LumenEmotes.Label(id) : LumenEmotes.Label(id) + "\n" + cue;
                var button = CompactButton(row, caption, () =>
                {
                    if (game.CanPerformEmote(id)) game.PerformEmote(id);
                    else ShowGestureOffer(id);
                }, available ? Lavender : Cream, 17);
                DecorateGestureButton(button, id, available);
            }
            CompactButton(body, "Obchod akadémie", () => ShowAcademyShopPage(0), Lime);
            ApplyViewportLayout(true);
        }

        private void DecorateGestureButton(Button button, string id, bool animate)
        {
            var node = new GameObject("Gesture preview / " + id, typeof(RectTransform), typeof(CanvasRenderer), typeof(LumenEmoteGraphic));
            node.transform.SetParent(button.transform, false);
            var rect = (RectTransform)node.transform;
            Anchor(rect, new Vector2(0, .5f), new Vector2(.5f, .5f), new Vector2(21, 0), new Vector2(26, 26));
            var graphic = node.GetComponent<LumenEmoteGraphic>();
            graphic.EmoteId = id;
            graphic.Animate = animate;
            graphic.ReduceMotion = game.Save.Options.ReduceMotion;
            graphic.raycastTarget = false;
            var label = ButtonText(button);
            label.fontSize = Mathf.RoundToInt(16 / Mathf.Max(.5f, interfaceScale));
            label.rectTransform.offsetMin = new Vector2(42, 3);
            label.rectTransform.offsetMax = new Vector2(-5, -3);
        }
    }
}
