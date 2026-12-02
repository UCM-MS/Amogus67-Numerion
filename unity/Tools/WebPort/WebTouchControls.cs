using System;
using System.Collections;
using UnityEngine;

namespace Lumen.Runtime
{
    /// <summary>Browser bridge only. Native and Web use the same direct touch controller.</summary>
    public sealed class LumenWebTouchControls : MonoBehaviour
    {
        private bool choiceReceived, requested;
        private Vector2 cssViewport;
        private float keyboardInset;
        private bool keyboardVisible;
        private LumenTouchControls controls;
        [Serializable] private sealed class Viewport { public float width, height, keyboardInset; public bool keyboardVisible; }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot() { new GameObject("LUMEN Web Controls").AddComponent<LumenWebTouchControls>(); }
        private IEnumerator Start()
        {
            LumenGame game;
            while ((game = FindFirstObjectByType<LumenGame>()) == null) yield return null;
            controls = game.GetComponent<LumenTouchControls>() ?? game.gameObject.AddComponent<LumenTouchControls>();
            controls.Initialize(game);
            controls.SetEnabled(choiceReceived && requested);
            if (cssViewport.x > 0) controls.SetViewport(cssViewport,keyboardInset,keyboardVisible);
        }
        public void SetEnabled(string value)
        {
            choiceReceived = true; requested = value == "1"; LumenWebPlatform.TouchViewport = requested;
            if (controls) controls.SetEnabled(requested);
        }
        public void SetViewport(string json)
        {
            try
            {
                var view = JsonUtility.FromJson<Viewport>(json);
                if (view == null || !Valid(view.width) || !Valid(view.height)) return;
                cssViewport = new Vector2(view.width, view.height);
                keyboardInset = float.IsNaN(view.keyboardInset)||float.IsInfinity(view.keyboardInset)?0:Mathf.Clamp(view.keyboardInset,0,view.height);
                keyboardVisible = view.keyboardVisible;
                LumenWebPlatform.CssViewportWidth = view.width; LumenWebPlatform.CssViewportHeight = view.height;
                if (controls) controls.SetViewport(cssViewport,keyboardInset,keyboardVisible);
            }
            catch (ArgumentException) { }
        }
        public void ReleaseInput() { if (controls) controls.ReleaseInput(); }
        private void OnApplicationFocus(bool focused) { if (!focused) ReleaseInput(); }
        private void OnApplicationPause(bool paused) { if (paused) ReleaseInput(); }
        private static bool Valid(float value) => value > 0 && !float.IsNaN(value) && !float.IsInfinity(value);
    }
}
