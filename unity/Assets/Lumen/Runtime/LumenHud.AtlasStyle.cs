using UnityEngine;
using UnityEngine.UI;

namespace Lumen.Runtime
{
    public sealed partial class LumenHud
    {
        private static readonly Color FieldMuted = new Color32(194, 215, 204, 255);
        private static readonly Color BrassInk = new Color32(112, 74, 29, 255);
        private static readonly Color PaperHighlight = new Color32(252, 248, 232, 255);
        private static readonly Color Seal = new Color32(42, 86, 87, 255);
        private Texture2D atlasVignette;
        private Font atlasTitleFont;
        private enum AtlasMark { Compass, Book, Race, Gates, Gestures, Shop }

        private static Color AtlasTextColor(Transform parent, Color requested)
        {
            if (requested != Ink && requested != Muted && requested != Chalk && requested != Brass && requested != Purple)
                return requested;
            for (var current = parent; current; current = current.parent)
            {
                if (!current.TryGetComponent<Image>(out var image) || image.color.a < .55f) continue;
                if (image.color.grayscale > .48f)
                {
                    if (requested == Chalk) return Ink;
                    if (requested == Brass) return BrassInk;
                    return requested;
                }
                if (requested == Ink || requested == Purple) return Chalk;
                if (requested == Muted) return FieldMuted;
                return requested;
            }
            return requested;
        }

        private void DecorateAtlasPage(Image panel)
        {
            var frame = panel.gameObject.AddComponent<Outline>();
            frame.effectColor = Frame;
            frame.effectDistance = new Vector2(1, -1);
            frame.useGraphicAlpha = true;

            var decoration = new GameObject("Gilded paper corners", typeof(RectTransform), typeof(LayoutElement)).GetComponent<RectTransform>();
            decoration.SetParent(panel.transform, false);
            decoration.GetComponent<LayoutElement>().ignoreLayout = true;
            Stretch(decoration, Vector2.zero, Vector2.one);
            foreach (var corner in new[] { Vector2.up, Vector2.one, Vector2.zero, Vector2.right })
            {
                var inward = new Vector2(corner.x > .5f ? -1 : 1, corner.y > .5f ? -1 : 1);
                var stroke = AtlasStroke(decoration, "Gold folio corner", Brass);
                Anchor(stroke, corner, corner, inward * 8, new Vector2(17, 1));
                stroke = AtlasStroke(decoration, "Gold folio corner", Brass);
                Anchor(stroke, corner, corner, inward * 8, new Vector2(1, 17));
                var stone = AtlasStroke(decoration, "Folio stud", Seal);
                Anchor(stone, corner, new Vector2(.5f,.5f), inward * 8, new Vector2(4,4));
                stone.localRotation = Quaternion.Euler(0, 0, 45);
            }
            if (Application.isPlaying && game.Save?.Options?.ReduceMotion != true)
                panel.gameObject.AddComponent<LumenFolioEntrance>();
        }

        private void AtlasHeaderRule(Transform parent)
        {
            var rule = ImageNode("Atlas divider", parent, Color.clear).rectTransform;
            rule.GetComponent<Image>().raycastTarget = false;
            SetHeight(rule, 8);
            var line = AtlasStroke(rule, "Engraved gold rule", Brass);
            Stretch(line, new Vector2(0,.5f), new Vector2(1,.5f));
            line.offsetMin = new Vector2(0,-.5f);
            line.offsetMax = new Vector2(0,.5f);
            foreach (float x in new[] { .025f, .975f })
            {
                var lozenge = AtlasStroke(rule, "Insignia", Seal);
                Anchor(lozenge, new Vector2(x,.5f), new Vector2(.5f,.5f), Vector2.zero, new Vector2(5,5));
                lozenge.localRotation = Quaternion.Euler(0,0,45);
            }
        }

        private void StyleAtlasTitle()
        {
            modal.GetComponent<Image>().color = new Color32(13, 39, 43, 27);
            var veil = new GameObject("Title vignette", typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>();
            veil.transform.SetParent(modal.transform, false);
            veil.transform.SetSiblingIndex(0);
            Stretch(veil.rectTransform, Vector2.zero, Vector2.one);
            veil.raycastTarget = false;
            if (!atlasVignette)
            {
                const int size = 64;
                var pixels = new Color32[size * size];
                for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float along = x / (size - 1f);
                    float up = y / (size - 1f);
                    float alpha = (1f - Mathf.SmoothStep(0f, 1f, along))
                        * (1f - Mathf.SmoothStep(0f, 1f, up)) * .68f;
                    pixels[y * size + x] = new Color32(16, 45, 49, (byte)Mathf.RoundToInt(alpha * 255f));
                }
                atlasVignette = new Texture2D(size,size,TextureFormat.RGBA32,false)
                {
                    name = "Numerion title vignette",
                    wrapMode = TextureWrapMode.Clamp,
                    filterMode = FilterMode.Bilinear
                };
                atlasVignette.SetPixels32(pixels);
                atlasVignette.Apply(false,true);
            }
            veil.texture = atlasVignette;

            modalPanel.GetComponent<Image>().color = PaperHighlight;
            if (!atlasTitleFont) atlasTitleFont = Resources.Load<Font>("Fonts/CormorantSC-SemiBold");
            modalHeading.color = Ink;
            modalHeading.fontSize = 56;
            modalHeading.font = ChooseFont(modalHeading.text, atlasTitleFont ? atlasTitleFont : headingFont);
            modalKicker.color = BrassInk;
            modalKicker.alignment = TextAnchor.MiddleLeft;
            modalKicker.gameObject.SetActive(!TouchInterface);
        }

        private void AtlasMenuAction(Transform parent, string label, System.Action action, AtlasMark mark)
        {
            var button = CompactButton(parent, label, action, mark is AtlasMark.Book or AtlasMark.Shop ? Mint : PaperHighlight, 17);
            var caption = ButtonText(button);
            caption.rectTransform.offsetMin = new Vector2(43,6);
            caption.rectTransform.offsetMax = new Vector2(-8,-6);
            var stamp = AtlasStroke(button.transform,"Navigation icon plate", Seal);
            Anchor(stamp, new Vector2(0,.5f), new Vector2(0,.5f), new Vector2(8,0), new Vector2(26,26));
            DrawAtlasMark(stamp, mark);
        }

        private void DrawAtlasMark(RectTransform stamp, AtlasMark mark)
        {
            switch (mark)
            {
                case AtlasMark.Compass:
                    AtlasGlyph(stamp, Vector2.zero, new Vector2(13,2), 45);
                    AtlasGlyph(stamp, Vector2.zero, new Vector2(13,2), -45);
                    AtlasGlyph(stamp, new Vector2(0,5), new Vector2(3,3), 45);
                    break;
                case AtlasMark.Book:
                    AtlasGlyph(stamp, new Vector2(-3,0), new Vector2(5,10), -12);
                    AtlasGlyph(stamp, new Vector2(3,0), new Vector2(5,10), 12);
                    break;
                case AtlasMark.Race:
                    AtlasGlyph(stamp, new Vector2(-5,-1), new Vector2(2,13), 0);
                    AtlasGlyph(stamp, new Vector2(-2,5), new Vector2(4,4), 0);
                    AtlasGlyph(stamp, new Vector2(2,1), new Vector2(4,4), 0);
                    AtlasGlyph(stamp, new Vector2(6,5), new Vector2(4,4), 0);
                    break;
                case AtlasMark.Gates:
                    AtlasGlyph(stamp, new Vector2(-5,-1), new Vector2(2,13), 0);
                    AtlasGlyph(stamp, new Vector2(5,-1), new Vector2(2,13), 0);
                    AtlasGlyph(stamp, new Vector2(0,6), new Vector2(14,2), 0);
                    AtlasGlyph(stamp, Vector2.zero, new Vector2(4,4), 45);
                    break;
                case AtlasMark.Gestures:
                    AtlasGlyph(stamp, Vector2.zero, new Vector2(2,16), 0);
                    AtlasGlyph(stamp, Vector2.zero, new Vector2(12,2), 0);
                    AtlasGlyph(stamp, new Vector2(6,6), new Vector2(3,3), 45);
                    break;
                case AtlasMark.Shop:
                    AtlasGlyph(stamp, new Vector2(0,-3), new Vector2(12,7), 0);
                    AtlasGlyph(stamp, new Vector2(0,5), new Vector2(14,3), 0);
                    AtlasGlyph(stamp, new Vector2(0,0), new Vector2(3,6), 0, Seal);
                    break;
            }
        }

        private void AtlasGlyph(Transform parent, Vector2 point, Vector2 size, float angle, Color? tint = null)
        {
            var mark = AtlasStroke(parent, "Emblem stroke", tint ?? PaperHighlight);
            Anchor(mark,new Vector2(.5f,.5f),new Vector2(.5f,.5f),point,size);
            mark.localRotation = Quaternion.Euler(0,0,angle);
        }

        private RectTransform AtlasStroke(Transform parent, string name, Color tint)
        {
            var art = ImageNode(name, parent, tint);
            art.sprite = null;
            art.type = Image.Type.Simple;
            art.raycastTarget = false;
            return art.rectTransform;
        }

        private void ReleaseAtlasStyle()
        {
            if (atlasVignette) Destroy(atlasVignette);
        }
    }

    [RequireComponent(typeof(CanvasGroup))]
    internal sealed class LumenFolioEntrance : MonoBehaviour
    {
        private CanvasGroup page;
        private float start;

        private void Awake()
        {
            page = GetComponent<CanvasGroup>();
            page.alpha = .55f;
            start = Time.unscaledTime;
        }

        private void Update()
        {
            float progress = Mathf.Clamp01((Time.unscaledTime - start) / .18f);
            page.alpha = Mathf.SmoothStep(.55f, 1f, progress);
            if (progress >= 1f) enabled = false;
        }
    }
}
