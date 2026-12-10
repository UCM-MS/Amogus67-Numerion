using System.Collections.Generic;

namespace Lumen.Runtime
{
    public sealed partial class LumenHud
    {
        private const int RememberedPageLimit = 64;
        private readonly Dictionary<(string Title, string Eyebrow, string Context), float> modalScrollOffsets = new();
        private LumenScrollRect modalScroll;
        private (string Title, string Eyebrow, string Context) modalScrollKey;

        private void AttachModalScroll(LumenScrollRect scroll, string title, string eyebrow)
        {
            modalScroll = scroll;
            modalScrollKey = (title, eyebrow, "");
            SetModalScrollContext("");
        }

        // Rebuilding the same category keeps its position. Each new category can supply its own identity.
        private void SetModalScrollContext(string context)
        {
            modalScrollKey.Context = context;
            if (!modalScroll) return;
            // Null opts out for a page with its own scroll behavior or a new exercise every time.
            float? offset = context != null && modalScrollOffsets.TryGetValue(modalScrollKey, out float saved) ? saved : null;
            modalScroll.QueueVerticalOffset(offset);
        }

        private void RememberModalScroll()
        {
            if (!modal || !modalScroll || !modalScroll.isActiveAndEnabled || !modalScroll.vertical
                || modalScrollKey.Context == null || FeaturePanel is "lesson" or "FIELD-QUESTION" or "FIELD-ANSWER"
                    or "WILD-ENCOUNTER" or "WILD-RESULT") return;

            float offset = modalScroll.CaptureVerticalOffset();
            if (offset <= .5f)
            {
                modalScrollOffsets.Remove(modalScrollKey);
                return;
            }

            if (modalScrollOffsets.Count == RememberedPageLimit && !modalScrollOffsets.ContainsKey(modalScrollKey))
            {
                var entries = modalScrollOffsets.Keys.GetEnumerator();
                if (entries.MoveNext()) modalScrollOffsets.Remove(entries.Current);
            }
            modalScrollOffsets[modalScrollKey] = offset;
        }
    }
}
