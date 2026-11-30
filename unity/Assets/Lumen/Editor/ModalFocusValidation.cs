#if UNITY_EDITOR
using System;
using System.Collections;
using System.Reflection;
using Lumen.Runtime;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Lumen.Editor
{
    /// <summary>Exercises actual EventSystem selection and real clipped uGUI button geometry.</summary>
    public static class ModalFocusValidation
    {
        private static int checks;
        [MenuItem("Numerion/Validate Modal Navigation Focus")]
        public static void Run()
        {
            checks = 0; GameObject fixture = null, eventsOwner = null;
            EventSystem events = null; bool registeredManually = false;
            try
            {
                fixture = new GameObject("Modal focus validation", typeof(RectTransform), typeof(Canvas));
                fixture.hideFlags = HideFlags.DontSave;
                fixture.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace;
                ((RectTransform)fixture.transform).sizeDelta = new Vector2(800, 600);
                eventsOwner = new GameObject("Modal focus events", typeof(EventSystem)); eventsOwner.hideFlags = HideFlags.DontSave;
                events = eventsOwner.GetComponent<EventSystem>();
                // EventSystem is deliberately not ExecuteAlways. Batch EditMode does not
                // call its runtime OnEnable, so activate that real lifecycle explicitly.
                var registry = (IList)typeof(EventSystem).GetField("m_EventSystems", BindingFlags.Static | BindingFlags.NonPublic).GetValue(null);
                registeredManually = !registry.Contains(events);
                if (registeredManually) typeof(EventSystem).GetMethod("OnEnable", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(events, null);
                EventSystem.current = events;
                var modal = Rect("Current modal", fixture.transform, new Vector2(620, 460), Vector2.zero);
                var focus = modal.gameObject.AddComponent<LumenModalFocus>();
                var viewport = Rect("Actual clipped viewport", modal, new Vector2(560, 280), Vector2.zero);
                var mask = viewport.gameObject.AddComponent<RectMask2D>(); focus.Configure(viewport);
                var inactive = ButtonAt("Inactive", viewport, new Vector2(0, 80)); inactive.gameObject.SetActive(false);
                var disabled = ButtonAt("Disabled", viewport, new Vector2(0, 80)); disabled.interactable = false;
                ButtonAt("Offscreen below viewport", viewport, new Vector2(0, -220));
                ButtonAt("Partially clipped at top", viewport, new Vector2(0, 135));
                var first = ButtonAt("First fully visible action", viewport, new Vector2(0, 80));
                var second = ButtonAt("Second visible action", viewport, new Vector2(0, 15));
                Canvas.ForceUpdateCanvases();
                Require(!focus.TryFocus(false) && !events.currentSelectedGameObject, "No navigation intent cannot select anything or summon an input keyboard.");
                bool seeded = focus.TryFocus(true);
                Require(seeded && events.currentSelectedGameObject == first.gameObject,
                    "Actual selection skips inactive, disabled, offscreen and partly clipped buttons. "
                    + "Seeded=" + seeded + "; selected=" + (events.currentSelectedGameObject ? events.currentSelectedGameObject.name : "<null>")
                    + "; currentEventSystem=" + (EventSystem.current ? EventSystem.current.name : "<null>")
                    + "; helperEnabled=" + focus.enabled + "; helperActive=" + focus.isActiveAndEnabled
                    + "; buttonActive=" + first.IsActive() + "; buttonInteractable=" + first.IsInteractable()
                    + "; canvasRect=" + ((RectTransform)fixture.transform).rect + "; viewportRect=" + viewport.rect + "; buttonRect=" + ((RectTransform)first.transform).rect);
                events.SetSelectedGameObject(second.gameObject);
                Require(!focus.TryFocus(true) && events.currentSelectedGameObject == second.gameObject, "Existing pointer/button selection is preserved.");
                var inputRect = Rect("Existing text input", viewport, new Vector2(180, 44), new Vector2(0, -65));
                var input = inputRect.gameObject.AddComponent<InputField>(); input.shouldActivateOnSelect = false;
                events.SetSelectedGameObject(input.gameObject);
                Require(!focus.TryFocus(true) && events.currentSelectedGameObject == input.gameObject, "Current InputField selection is never replaced.");
                events.SetSelectedGameObject(null); first.gameObject.SetActive(false); second.gameObject.SetActive(false);
                Require(!focus.TryFocus(true) && !events.currentSelectedGameObject, "An input-only page never auto-selects its InputField or a clipped button.");
                first.gameObject.SetActive(true); second.gameObject.SetActive(true);
                var oldModal = Rect("Previous modal", fixture.transform, new Vector2(600, 440), Vector2.zero);
                var oldButton = ButtonAt("Old selection", oldModal, Vector2.zero); events.SetSelectedGameObject(oldButton.gameObject);
                oldModal.gameObject.SetActive(false);
                Require(focus.TryFocus(true) && events.currentSelectedGameObject == first.gameObject, "A deactivated previous modal cannot strand navigation focus.");
                events.SetSelectedGameObject(null); focus.enabled = false;
                Require(!focus.TryFocus(true) && !events.currentSelectedGameObject, "A disabled focus helper cannot steal selection."); focus.enabled = true;
                // The padded mask's top is 90. First action extends to 102; second remains fully inside.
                mask.padding = new Vector4(0, 0, 0, 50); Canvas.ForceUpdateCanvases();
                Require(focus.TryFocus(true) && events.currentSelectedGameObject == second.gameObject, "Real RectMask2D padding excludes the clipped first action.");
                events.SetSelectedGameObject(null); mask.padding = Vector4.zero;
                var navigation = first.navigation; navigation.mode = Navigation.Mode.None; first.navigation = navigation;
                Require(focus.TryFocus(true) && events.currentSelectedGameObject == second.gameObject, "Pointer-only buttons do not trap keyboard/gamepad navigation.");
                events.SetSelectedGameObject(null); modal.anchoredPosition = new Vector2(1000, 0); Canvas.ForceUpdateCanvases();
                Require(!focus.TryFocus(true) && !events.currentSelectedGameObject, "A modal positioned outside the actual canvas cannot seed offscreen focus.");
                Debug.Log("NUMERION_MODAL_FOCUS_PASSED: " + checks
                    + " actual EventSystem/uGUI checks; navigation intent, visible enabled actions, preserved pointer/InputField selection, old modal cleanup, clipping/padding and canvas bounds. No physical gamepad or mobile keyboard claim.");
            }
            finally
            {
                if (fixture) Object.DestroyImmediate(fixture);
                if (events && registeredManually) typeof(EventSystem).GetMethod("OnDisable", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(events, null);
                if (eventsOwner) Object.DestroyImmediate(eventsOwner);
            }
        }

        private static RectTransform Rect(string name, Transform parent, Vector2 size, Vector2 position)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false); rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.one * .5f;
            rect.sizeDelta = size; rect.anchoredPosition = position; return rect;
        }
        private static Button ButtonAt(string name, Transform parent, Vector2 position)
        { return Rect(name, parent, new Vector2(180, 44), position).gameObject.AddComponent<Button>(); }
        private static void Require(bool condition, string message)
        { checks++; if (!condition) throw new InvalidOperationException("Modal navigation focus: " + message); }
    }
}
#endif
