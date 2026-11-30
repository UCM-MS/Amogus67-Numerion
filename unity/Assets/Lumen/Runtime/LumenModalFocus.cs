using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Lumen.Runtime
{
    /// <summary>Seeds gamepad/keyboard navigation after a dynamic page has built its real buttons.</summary>
    public sealed class LumenModalFocus : MonoBehaviour
    {
        private readonly Vector3[] corners = new Vector3[4];
        private Transform preferredRoot;

        public void Configure(Transform content) { preferredRoot = content; }

        private void LateUpdate()
        {
            if (!NavigationIntent()) return;
            TryFocus(true);
        }

        private static bool NavigationIntent()
        {
            var pad = Gamepad.current;
            if (pad != null && (pad.dpad.ReadValue().sqrMagnitude > .2f || pad.leftStick.ReadValue().sqrMagnitude > .25f
                || pad.buttonSouth.wasPressedThisFrame || pad.startButton.wasPressedThisFrame)) return true;
            var keys = Keyboard.current;
            return keys != null && (keys.upArrowKey.wasPressedThisFrame || keys.downArrowKey.wasPressedThisFrame
                || keys.leftArrowKey.wasPressedThisFrame || keys.rightArrowKey.wasPressedThisFrame
                || keys.tabKey.wasPressedThisFrame || keys.enterKey.wasPressedThisFrame || keys.numpadEnterKey.wasPressedThisFrame);
        }

        /// <summary>Production selection path, also callable by real uGUI regression fixtures.</summary>
        public bool TryFocus(bool navigationIntent)
        {
            var events = EventSystem.current;
            if (!navigationIntent || !isActiveAndEnabled || !events) return false;
            var selected = events.currentSelectedGameObject;
            // Preserve pointer selection, InputFields and deliberate selection by another UI.
            // Never select an InputField here: opening a page must not summon a mobile keyboard.
            if (selected && selected.activeInHierarchy) return false;
            Canvas.ForceUpdateCanvases();
            Transform search = preferredRoot && preferredRoot.IsChildOf(transform) ? preferredRoot : transform;
            if (FocusIn(search, events)) return true;
            return search != transform && FocusIn(transform, events);
        }

        private bool FocusIn(Transform search, EventSystem events)
        {
            // Enumerated only after actual navigation intent and only while selection is absent.
            foreach (var button in search.GetComponentsInChildren<Button>(false))
            {
                if (!button.IsActive() || !button.IsInteractable() || button.navigation.mode == Navigation.Mode.None) continue;
                var rect = button.transform as RectTransform;
                if (!rect || rect.rect.width < 1 || rect.rect.height < 1 || !FullyVisible(rect)) continue;
                events.SetSelectedGameObject(button.gameObject);
                return events.currentSelectedGameObject == button.gameObject;
            }
            return false;
        }

        private bool FullyVisible(RectTransform target)
        {
            target.GetWorldCorners(corners);
            if (transform is RectTransform modal && !Inside(modal, modal.rect)) return false;
            var canvas = GetComponentInParent<Canvas>();
            if (canvas && canvas.rootCanvas.transform is RectTransform canvasRect && !Inside(canvasRect, canvasRect.rect)) return false;
            for (Transform parent = target.parent; parent; parent = parent.parent)
            {
                var mask = parent.GetComponent<RectMask2D>();
                if (!mask || !mask.isActiveAndEnabled) continue;
                Rect clip = mask.rectTransform.rect; Vector4 padding = mask.padding;
                clip.xMin += padding.x; clip.yMin += padding.y; clip.xMax -= padding.z; clip.yMax -= padding.w;
                if (!Inside(mask.rectTransform, clip)) return false;
            }
            return true;
        }

        private bool Inside(RectTransform container, Rect bounds)
        {
            if (bounds.width <= 0 || bounds.height <= 0) return false;
            for (int i = 0; i < corners.Length; i++)
            {
                Vector3 point = container.InverseTransformPoint(corners[i]);
                if (point.x < bounds.xMin - .5f || point.x > bounds.xMax + .5f
                    || point.y < bounds.yMin - .5f || point.y > bounds.yMax + .5f) return false;
            }
            return true;
        }
    }
}
