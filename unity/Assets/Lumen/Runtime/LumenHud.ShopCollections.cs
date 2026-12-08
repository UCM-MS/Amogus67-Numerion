using System.Linq;
using Lumen.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Lumen.Runtime
{
    public sealed partial class LumenHud
    {
        private static readonly (string Tab, string Name, string ChapterId, Color32 Accent)[] ChronicleShopSets =
        {
            ("Príliv", "Prílivová hliadka", "weir", new Color32(24, 72, 69, 255)),
            ("Archív", "Výstroj zrkadlového archívu", "mirror", new Color32(54, 49, 83, 255)),
            ("Signály", "Strážcovia poludníka", "signal", new Color32(80, 49, 38, 255))
        };

        private static WardrobeItem[] ChronicleWardrobe(int collection)
        {
            string chapter = ChronicleShopSets[collection].ChapterId;
            return WardrobeCatalog.Items.Where(item => item.ChapterId == chapter).OrderBy(item => item.Cost).ToArray();
        }

        private void BuildChronicleShopBanner(out Image surface, out Text title, out Text status)
        {
            var banner = CompactCard(body, ShopBand);
            banner.name = "Chronicle collection banner";
            surface = banner.GetComponent<Image>();
            var caption = CSSRow(banner, MinimumTargetSize);
            var captionLayout = caption.GetComponent<LumenAdaptiveRow>();
            captionLayout.MinimumHorizontalWidth = 402;
            captionLayout.StackMixedContent = true;
            title = CompactLabel(caption, "", 23, PaperHighlight);
            var story = CompactButton(caption, "Otvoriť príbeh", ShowAcademyStory, PaperHighlight, 15);
            SetWidth((RectTransform)story.transform, 125);
            CenterShopButton(story);
            status = CompactLabel(banner, "", 16, PaperHighlight);
            var border = AtlasStroke(banner, "Collection brass edge", Brass);
            border.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            border.anchorMin = new Vector2(0, 0);
            border.anchorMax = new Vector2(1, 0);
            border.pivot = new Vector2(.5f, 0);
            border.sizeDelta = new Vector2(-20, 1.8f);
            border.anchoredPosition = new Vector2(0, 3);
        }
    }
}
