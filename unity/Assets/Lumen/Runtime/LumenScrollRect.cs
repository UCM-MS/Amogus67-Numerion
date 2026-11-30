using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Lumen.Runtime
{
    /// <summary>
    /// Scroll sensitivity is measured in UI pixels per physical wheel tick.
    /// The Input System's configurable event multiplier must not multiply it again.
    /// Fractional ticks from precision trackpads remain fractional; touch dragging
    /// and unscaled-time inertia continue to use Unity's regular ScrollRect.
    /// </summary>
    [AddComponentMenu("Numerion/Scroll Rect")]
    public sealed class LumenScrollRect : ScrollRect
    {
        private int dragPointer = int.MinValue;
        private readonly Vector3[] scrollbarCorners = new Vector3[4];
        public bool ContentDragActive => dragPointer != int.MinValue;

        public override void OnScroll(PointerEventData data)
        {
            if (data == null || !IsActive() || !horizontal && !vertical || ContentDragActive) return;
            Vector2 original = data.scrollDelta;
            var module = data.currentInputModule;
            Vector2 ticks = module ? module.ConvertPointerEventScrollDeltaToTicks(original) : original;
            Vector2 size = viewport ? viewport.rect.size : ((RectTransform)transform).rect.size;
            Vector2 normalized = LumenScrollMath.BoundedTicks(ticks, scrollSensitivity, size, horizontal, vertical);
            if (normalized.sqrMagnitude == 0) return;
            // A new wheel gesture takes over from an earlier touch flick rather
            // than adding a second independent velocity to the same content.
            StopMovement();
            data.scrollDelta = normalized;
            try { base.OnScroll(data); }
            finally { data.scrollDelta = original; }
            RefreshScrollbarTargets();
        }

        public override void OnInitializePotentialDrag(PointerEventData data)
        {
            if (data == null || ContentDragActive && data.pointerId != dragPointer) return;
            base.OnInitializePotentialDrag(data);
        }

        public override void OnBeginDrag(PointerEventData data)
        {
            if (data == null || data.button != PointerEventData.InputButton.Left || !IsActive() || !horizontal && !vertical
                || !Finite(data.position) || ContentDragActive && data.pointerId != dragPointer) return;
            base.OnBeginDrag(data); dragPointer = data.pointerId;
        }

        public override void OnDrag(PointerEventData data)
        {
            if (data == null || data.pointerId != dragPointer || !Finite(data.position)) return;
            base.OnDrag(data);
        }

        public override void OnEndDrag(PointerEventData data)
        {
            if (data == null || data.button != PointerEventData.InputButton.Left || data.pointerId != dragPointer) return;
            base.OnEndDrag(data); dragPointer = int.MinValue;
        }

        protected override void OnDisable()
        {
            dragPointer = int.MinValue;
            base.OnDisable();
        }

        public override void Rebuild(CanvasUpdate executing)
        {
            base.Rebuild(executing);
            if (executing == CanvasUpdate.PostLayout) RefreshScrollbarTargets();
        }

        protected override void LateUpdate()
        {
            base.LateUpdate(); RefreshScrollbarTargets();
        }

        /// <summary>A long page must not shrink the real draggable thumb below its touch target.</summary>
        public void RefreshScrollbarTargets()
        {
            if (!content) return;
            RefreshScrollbarTarget(verticalScrollbar, true);
            RefreshScrollbarTarget(horizontalScrollbar, false);
        }

        private void RefreshScrollbarTarget(Scrollbar bar, bool isVertical)
        {
            if (!bar || !bar.handleRect) return;
            var track = bar.transform as RectTransform;
            if (!track) return;
            float length = isVertical ? track.rect.height : track.rect.width;
            if (!float.IsFinite(length) || length <= 0) return;
            // The existing 44px-wide track already grows with the interface's minimum
            // touch target at 85% scale. Use that same local size for the thumb length.
            float minimum = Mathf.Max(44, isVertical ? track.rect.width : track.rect.height);
            float ratio = bar.size;
            var view = viewport ? viewport : (RectTransform)transform;
            if (movementType == MovementType.Clamped)
            {
                // Recover the true page ratio after any viewport change instead of
                // retaining a previously enlarged thumb as if it were the page size.
                content.GetWorldCorners(scrollbarCorners);
                float low = float.PositiveInfinity, high = float.NegativeInfinity;
                for (int i = 0; i < scrollbarCorners.Length; i++)
                {
                    var point = view.InverseTransformPoint(scrollbarCorners[i]);
                    float coordinate = isVertical ? point.y : point.x;
                    low = Mathf.Min(low, coordinate); high = Mathf.Max(high, coordinate);
                }
                float extent = high - low, page = isVertical ? view.rect.height : view.rect.width;
                if (!float.IsFinite(extent) || !float.IsFinite(page)) return;
                ratio = extent > 0 ? Mathf.Clamp01(page / extent) : 1;
            }
            if (float.IsFinite(ratio)) bar.size = Mathf.Clamp01(Mathf.Max(ratio, minimum / length));
        }

        private static bool Finite(Vector2 value) => float.IsFinite(value.x) && float.IsFinite(value.y);
    }

    public static class LumenScrollMath
    {
        /// <summary>One event cannot move more than 75% of a page or 240 UI pixels.</summary>
        public static Vector2 BoundedTicks(Vector2 ticks, float pixelsPerTick, Vector2 viewportSize, bool horizontal, bool vertical)
        {
            if (!Finite(pixelsPerTick) || pixelsPerTick <= 0) return Vector2.zero;
            return new Vector2(horizontal ? Axis(ticks.x, pixelsPerTick, viewportSize.x) : 0,
                vertical ? Axis(ticks.y, pixelsPerTick, viewportSize.y) : 0);
        }

        private static float Axis(float ticks, float step, float viewport)
        {
            if (!Finite(ticks) || !Finite(viewport) || viewport <= 0) return 0;
            float maxPixels = Mathf.Min(240f, viewport * .75f);
            return Mathf.Clamp(ticks, -maxPixels / step, maxPixels / step);
        }

        private static bool Finite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
    }
}
