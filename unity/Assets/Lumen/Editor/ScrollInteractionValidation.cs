#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using Lumen.Runtime;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Lumen.Editor
{
    /// <summary>Actual touch ownership, wheel handover, draggable thumb and child interaction regressions.</summary>
    public static class ScrollInteractionValidation
    {
        private static int checks;
        private const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
        private sealed class Page
        { public LumenScrollRect Scroll; public RectTransform View, Content, Track; public Scrollbar Bar; }

        [MenuItem("Numerion/Validate Scroll Interactions")]
        public static void Run()
        {
            checks = 0; GameObject root = null, eventsOwner = null; EventSystem events = null; bool registered = false;
            var errors = new List<string>();
            Application.LogCallback capture = (message, stack, type) =>
            { if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert) errors.Add(message); };
            Application.logMessageReceived += capture;
            try
            {
                root = new GameObject("Numerion actual scroll interactions", typeof(RectTransform), typeof(Canvas));
                root.hideFlags = HideFlags.DontSave; root.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace;
                ((RectTransform)root.transform).sizeDelta = new Vector2(1200, 900);
                eventsOwner = new GameObject("Scroll interaction events", typeof(EventSystem), typeof(InputSystemUIInputModule));
                eventsOwner.hideFlags = HideFlags.DontSave; events = eventsOwner.GetComponent<EventSystem>();
                var registry = (IList)typeof(EventSystem).GetField("m_EventSystems", BindingFlags.Static | BindingFlags.NonPublic).GetValue(null);
                registered = !registry.Contains(events);
                if (registered) typeof(EventSystem).GetMethod("OnEnable", Private).Invoke(events, null);
                EventSystem.current = events;
                var module = eventsOwner.GetComponent<InputSystemUIInputModule>(); module.scrollDeltaPerTick = 6;
                typeof(EventSystem).GetField("m_CurrentInputModule", Private).SetValue(events, module);
                CheckOwnedDrag(root.transform, events);
                foreach (float scale in new[] { .85f, 1f, 1.2f }) CheckThumb(root.transform, events, scale);
                CheckChildInteractions(root.transform, events);
                Require(errors.Count == 0, "No actual Unity interaction errors: " + string.Join(" | ", errors));
                Debug.Log("NUMERION_SCROLL_INTERACTION_PASSED: " + checks
                    + " actual uGUI checks; one-finger drag ownership, second-touch/release rejection, wheel handover, disable/reopen, usable thumb at 85/100/120% scale, end-to-end thumb drag, nested scroll routing, button taps and character-orbit/text-input handler isolation. No physical-touch-device claim.");
            }
            finally
            {
                if (root) Object.DestroyImmediate(root);
                if (events && registered) typeof(EventSystem).GetMethod("OnDisable", Private).Invoke(events, null);
                if (eventsOwner) Object.DestroyImmediate(eventsOwner);
                Application.logMessageReceived -= capture;
            }
        }

        private static void CheckOwnedDrag(Transform root, EventSystem events)
        {
            var p = CreatePage(root, 1); p.Content.anchoredPosition = new Vector2(0, 300); Rebuild(p);
            var first = Pointer(events, 101, new Vector2(100, 100));
            p.Scroll.OnInitializePotentialDrag(first); p.Scroll.OnBeginDrag(first);
            Require(p.Scroll.ContentDragActive, "First real pointer owns the content drag.");
            first.position = new Vector2(100, 150); p.Scroll.OnDrag(first); Near(p.Content.anchoredPosition.y, 350, "First finger moves the list 1:1.");
            var second = Pointer(events, 202, new Vector2(200, 200));
            p.Scroll.OnInitializePotentialDrag(second); p.Scroll.OnBeginDrag(second);
            second.position = new Vector2(200, 20); p.Scroll.OnDrag(second);
            Near(p.Content.anchoredPosition.y, 350, "A second finger cannot replace the first drag anchor.");
            first.position = new Vector2(100, 200); p.Scroll.OnDrag(first); Near(p.Content.anchoredPosition.y, 400, "Original finger keeps its original stable anchor.");
            p.Scroll.OnEndDrag(second); Require(p.Scroll.ContentDragActive, "Releasing another finger cannot end the active drag.");
            var right = Pointer(events, 101, first.position); right.button = PointerEventData.InputButton.Right;
            p.Scroll.OnEndDrag(right); Require(p.Scroll.ContentDragActive, "A different mouse button cannot release the left-button drag.");
            var wheel = Pointer(events, -1, Vector2.zero); wheel.scrollDelta = new Vector2(0, -6);
            p.Scroll.OnScroll(wheel); Near(p.Content.anchoredPosition.y, 400, "An active finger keeps priority over a simultaneous wheel event.");
            Require(wheel.scrollDelta == new Vector2(0, -6), "Ignoring a competing wheel preserves its event data.");
            first.position = new Vector2(100, 230); p.Scroll.OnDrag(first); Near(p.Content.anchoredPosition.y, 430, "No jump back after a competing wheel gesture.");
            first.position = new Vector2(float.NaN, 100); p.Scroll.OnDrag(first); Near(p.Content.anchoredPosition.y, 430, "Invalid cursor coordinates cannot poison the anchored position.");
            p.Scroll.OnEndDrag(first); Require(!p.Scroll.ContentDragActive, "Original finger releases ownership.");
            p.Scroll.velocity = new Vector2(0, 500); p.Scroll.OnScroll(wheel);
            Near(p.Content.anchoredPosition.y, 474, "After release a physical wheel notch scrolls normally.");
            Require(p.Scroll.velocity == Vector2.zero, "Wheel handover stops the old flick velocity.");
            first.position = new Vector2(100, 100); p.Scroll.OnBeginDrag(first); p.Scroll.enabled = false;
            Require(!p.Scroll.ContentDragActive, "Closing/disabling a page clears drag ownership.");
            p.Scroll.enabled = true; var next = Pointer(events, 303, new Vector2(100, 100)); p.Scroll.OnBeginDrag(next);
            next.position = new Vector2(100, 150); p.Scroll.OnDrag(next); Near(p.Content.anchoredPosition.y, 524, "Reopened content takes a new pointer without stale offsets.");
            p.Scroll.OnEndDrag(next); Object.DestroyImmediate(p.Scroll.gameObject);
        }

        private static void CheckThumb(Transform root, EventSystem events, float scale)
        {
            var p = CreatePage(root, scale); p.Content.sizeDelta = new Vector2(0, 20000 / scale); Rebuild(p);
            float thumb = p.Bar.handleRect.rect.height * scale;
            Require(thumb >= 43.5f, "Long-page thumb has a real 44 CSS px target at scale " + scale + ": " + thumb);
            Require(p.Bar.handleRect.rect.height <= p.Track.rect.height + .1f, "Thumb fits its track at scale " + scale);
            p.Bar.value = 1; p.Scroll.RefreshScrollbarTargets();
            Vector2 start = RectTransformUtility.WorldToScreenPoint(null, p.Bar.handleRect.TransformPoint(p.Bar.handleRect.rect.center));
            var drag = Pointer(events, 404, start); drag.pointerPressRaycast = new RaycastResult { screenPosition = start, gameObject = p.Bar.handleRect.gameObject };
            p.Bar.OnInitializePotentialDrag(drag); p.Bar.OnBeginDrag(drag);
            Vector3 end = p.Track.TransformPoint(new Vector3(p.Track.rect.center.x, p.Track.rect.yMin + p.Bar.handleRect.rect.height * .5f, 0));
            drag.position = RectTransformUtility.WorldToScreenPoint(null, end); p.Bar.OnDrag(drag);
            Require(p.Bar.value <= .005f && p.Scroll.verticalNormalizedPosition <= .005f, "Dragging the larger real thumb reaches the actual list end at scale " + scale);
            p.Content.sizeDelta = new Vector2(0, 100 / scale); Rebuild(p);
            Require(p.Bar.size >= .999f, "Short page returns to a full thumb at scale " + scale);
            p.Content.sizeDelta = new Vector2(0, 20000 / scale); p.Track.sizeDelta = new Vector2(p.Track.sizeDelta.x, 100 / scale);
            Rebuild(p); Require(p.Bar.handleRect.rect.height * scale >= 43.5f, "Resized track recalculates the target at scale " + scale);
            Object.DestroyImmediate(p.Scroll.gameObject);
        }

        private static void CheckChildInteractions(Transform root, EventSystem events)
        {
            var outer = CreatePage(root, 1); outer.Scroll.vertical = outer.Scroll.horizontal = false;
            // Match the real fixed chat/profile parent: it detaches the outer bar
            // and stretches its content to the viewport before adding an inner list.
            outer.Scroll.verticalScrollbar = null; outer.Bar.gameObject.SetActive(false);
            outer.Content.anchorMin = Vector2.zero; outer.Content.anchorMax = Vector2.one;
            outer.Content.offsetMin = outer.Content.offsetMax = Vector2.zero;
            Rebuild(outer);
            var inner = CreatePage(outer.Content, 1);
            ((RectTransform)inner.Scroll.transform).sizeDelta = new Vector2(300, 220);
            inner.Scroll.transform.localPosition = Vector3.zero; Rebuild(inner);
            inner.Scroll.verticalNormalizedPosition = 1; inner.Scroll.StopMovement(); Rebuild(inner);
            Near(inner.Content.anchoredPosition.y, 0, "Production-shaped nested fixture begins at the top. Normalized="
                + inner.Scroll.verticalNormalizedPosition + ", view=" + inner.View.rect + ", content=" + inner.Content.rect);
            Vector2 outside = outer.Content.anchoredPosition;
            var wheel = Pointer(events, -1, Vector2.zero); wheel.scrollDelta = new Vector2(0, -6);
            var handler = ExecuteEvents.GetEventHandler<IScrollHandler>(inner.Content.gameObject);
            Require(handler == inner.Scroll.gameObject, "Nested character/chat options receive their own wheel events.");
            ExecuteEvents.Execute(handler, wheel, ExecuteEvents.scrollHandler);
            Near(inner.Content.anchoredPosition.y, 44, "Nested list uses the normalized actual wheel input.");
            Require(outer.Content.anchoredPosition == outside, "Disabled outer panel does not scroll its fixed preview/header.");
            var buttonRect = Rect("Actual choice button", inner.Content, new Vector2(180, 44));
            var button = buttonRect.gameObject.AddComponent<Button>(); int taps = 0; button.onClick.AddListener(() => taps++);
            var tap = Pointer(events, 505, Vector2.zero); tap.eligibleForClick = true;
            inner.Scroll.OnInitializePotentialDrag(tap);
            ExecuteEvents.Execute(button.gameObject, tap, ExecuteEvents.pointerDownHandler);
            ExecuteEvents.Execute(button.gameObject, tap, ExecuteEvents.pointerUpHandler);
            ExecuteEvents.Execute(button.gameObject, tap, ExecuteEvents.pointerClickHandler);
            Require(taps == 1 && tap.eligibleForClick && !inner.Scroll.ContentDragActive, "A button tap still invokes exactly once without starting a list drag.");
            var orbit = Rect("Character orbit child", inner.Content, new Vector2(100, 100)); orbit.gameObject.AddComponent<RawImage>();
            var preview = orbit.gameObject.AddComponent<LumenCharacterPreview>();
            var orbitData = Pointer(events, 606, new Vector2(20, 20)); orbitData.delta = new Vector2(80, 0);
            Require(ExecuteEvents.GetEventHandler<IDragHandler>(orbit.gameObject) == orbit.gameObject, "Avatar orbit remains the nearest independent drag handler.");
            float before = inner.Content.anchoredPosition.y;
            ExecuteEvents.ExecuteHierarchy(orbit.gameObject, orbitData, ExecuteEvents.beginDragHandler);
            ExecuteEvents.ExecuteHierarchy(orbit.gameObject, orbitData, ExecuteEvents.dragHandler);
            ExecuteEvents.ExecuteHierarchy(orbit.gameObject, orbitData, ExecuteEvents.endDragHandler);
            Require(Mathf.Abs(preview.Rotation) > 10 && !inner.Scroll.ContentDragActive, "Horizontal character orbit works without claiming list ownership.");
            Near(inner.Content.anchoredPosition.y, before, "Orbiting the avatar cannot move the options list.");
            var input = Rect("Actual name input", inner.Content, new Vector2(160, 44)).gameObject.AddComponent<InputField>();
            input.shouldActivateOnSelect = false;
            Require(ExecuteEvents.GetEventHandler<IDragHandler>(input.gameObject) == input.gameObject, "Text selection keeps its own drag handler; no keyboard/page shortcut was added.");
            Object.DestroyImmediate(outer.Scroll.gameObject);
        }

        private static Page CreatePage(Transform parent, float scale)
        {
            var surface = Rect("Actual scroll page", parent, new Vector2(400, 300) / scale);
            var scroll = surface.gameObject.AddComponent<LumenScrollRect>(); scroll.vertical = true; scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped; scroll.scrollSensitivity = 44;
            var view = Rect("Viewport", surface, Vector2.zero); view.anchorMin = Vector2.zero; view.anchorMax = Vector2.one;
            view.offsetMin = Vector2.zero; view.offsetMax = new Vector2(-48 / scale, 0);
            view.gameObject.AddComponent<RectMask2D>(); view.gameObject.AddComponent<Image>().color = Color.clear;
            var content = Rect("Actual long content", view, Vector2.zero); content.anchorMin = new Vector2(0, 1); content.anchorMax = Vector2.one;
            content.pivot = new Vector2(.5f, 1); content.sizeDelta = new Vector2(0, 1400 / scale); content.anchoredPosition = Vector2.zero;
            var track = Rect("44 CSS target track", surface, new Vector2(44 / Mathf.Min(1, scale), 0));
            track.anchorMin = new Vector2(1, 0); track.anchorMax = Vector2.one; track.anchoredPosition = new Vector2(-track.sizeDelta.x * .5f, 0);
            var handle = Rect("Actual draggable thumb", track, Vector2.zero); handle.anchorMin = Vector2.zero; handle.anchorMax = Vector2.one;
            var graphic = handle.gameObject.AddComponent<Image>();
            var bar = track.gameObject.AddComponent<Scrollbar>(); bar.direction = Scrollbar.Direction.BottomToTop; bar.handleRect = handle; bar.targetGraphic = graphic;
            scroll.viewport = view; scroll.content = content; scroll.verticalScrollbar = bar;
            var result = new Page { Scroll = scroll, View = view, Content = content, Track = track, Bar = bar }; Rebuild(result); return result;
        }
        private static void Rebuild(Page p)
        { Canvas.ForceUpdateCanvases(); p.Scroll.Rebuild(CanvasUpdate.PostLayout); p.Scroll.RefreshScrollbarTargets(); Canvas.ForceUpdateCanvases(); }
        private static RectTransform Rect(string name, Transform parent, Vector2 size)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>(); rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.one * .5f; rect.sizeDelta = size; return rect;
        }
        private static PointerEventData Pointer(EventSystem events, int id, Vector2 position)
        { return new PointerEventData(events) { pointerId = id, button = PointerEventData.InputButton.Left, position = position }; }
        private static void Near(float actual, float expected, string message)
        { Require(float.IsFinite(actual) && Mathf.Abs(actual - expected) < .12f, message + " Actual=" + actual + ", expected=" + expected); }
        private static void Require(bool condition, string message)
        { checks++; if (!condition) throw new InvalidOperationException("Scroll interaction validation: " + message); }
    }
}
#endif
