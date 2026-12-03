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
            var tabs = CSSRow(body, 44, true);
            CompactButton(tabs, "Rozhovor", () => ShowEmotePage(0), category == 0 ? Lime : Lavender, 16);
            CompactButton(tabs, "Oslava", () => ShowEmotePage(1), category == 1 ? Lime : Lavender, 16);
            CompactLabel(body, "Pohyb ukončí gesto.", 16, Muted);
            string[] ids = category == 0 ? new[] { "wave", "heart", "laugh", "think", "gg", "point" } : new[] { "cheer", "dance", "clap", "salute" };
            RectTransform row = null;
            for (int i = 0; i < ids.Length; i++)
            {
                if (i % 2 == 0) row = CSSRow(body, 70, true);
                string id = ids[i];
                var button = CompactButton(row, LumenEmotes.Label(id), () => game.PerformEmote(id), Lavender, 17);
                var art = new GameObject("Gesture preview / " + id, typeof(RectTransform), typeof(CanvasRenderer), typeof(LumenEmoteGraphic));
                art.transform.SetParent(button.transform, false);
                var rect = (RectTransform)art.transform; rect.anchorMin = rect.anchorMax = new Vector2(0, .5f); rect.anchoredPosition = new Vector2(25, 0); rect.sizeDelta = new Vector2(30, 30);
                var graphic = art.GetComponent<LumenEmoteGraphic>(); graphic.EmoteId = id; graphic.Animate = true; graphic.ReduceMotion = game.Save.Options.ReduceMotion; graphic.raycastTarget = false;
                var label = ButtonText(button); label.fontSize = Mathf.RoundToInt(16 / Mathf.Max(.5f, interfaceScale)); label.rectTransform.offsetMin = new Vector2(48, 3); label.rectTransform.offsetMax = new Vector2(-5, -3);
            }
            CompactButton(body, "Späť do sveta", CloseModal, Lime);
            ApplyViewportLayout(true);
        }
    }
}
