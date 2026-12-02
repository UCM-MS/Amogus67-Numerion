#if UNITY_EDITOR
using System;
using System.Linq;
using System.Reflection;
using Lumen.Runtime;
using Lumen.World;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Lumen.Editor
{
    public static class EmoteExperienceValidation
    {
        private static int checks;
        [MenuItem("Numerion/Validate Original Emotes")]
        public static void Run()
        {
            checks = 0; bool frozen = WorldAnimation.Frozen; AvatarVisual actor = null;
            try
            {
                WorldAnimation.Frozen = false; actor = AvatarFactory.Create("Original gesture fixture");
                Check(OnlineAcademyClient.EmoteIds.SequenceEqual(LumenEmotes.Ids), "Every body gesture is accepted by the shared-room client.");
                Vector3 position = actor.transform.position; Quaternion rotation = actor.transform.rotation;
                foreach (string id in LumenEmotes.Ids)
                {
                    Check(actor.PlayEmote(id), "Supported gesture starts: " + id);
                    for (int frame = 0; frame < 90; frame++)
                    {
                        actor.Tick(.02f, false);
                        foreach (Transform part in actor.GetComponentsInChildren<Transform>())
                        {
                            Check(Finite(part.localPosition) && Finite(part.localScale) && part.localScale.sqrMagnitude < 100, "Finite bounded rig: " + id);
                            Check(float.IsFinite(part.localRotation.x) && float.IsFinite(part.localRotation.w), "Finite rotation: " + id);
                        }
                    }
                    Check(actor.ActiveEmote == id && actor.transform.position == position && actor.transform.rotation == rotation, "Gestures never move the authoritative root.");
                    float before = actor.EmoteTime; WorldAnimation.Frozen = true; actor.Tick(.1f, false);
                    Check(actor.EmoteTime == before, "Photo/reduced-motion freezes gesture time."); WorldAnimation.Frozen = false;
                    actor.Tick(.02f, true); Check(actor.ActiveEmote == "", "Movement cancels gesture immediately.");
                    actor.PlayEmote(id); for (int i = 0; i < 150; i++) actor.Tick(.02f, false);
                    Check(actor.ActiveEmote == "", "Short gestures end without looping forever.");
                    var clip = Resources.Load<AudioClip>("Audio/emote-" + id);
                    Check(clip && clip.channels == 2 && clip.frequency == 44100 && clip.length >= .74f && clip.length <= 2.81f, "Original stereo cue imports correctly: " + id);
                    var samples = new float[clip.samples * clip.channels]; Check(clip.GetData(samples, 0), "Real imported PCM is readable.");
                    double mean = 0, energy = 0; float peak = 0;
                    foreach (float sample in samples) { Check(float.IsFinite(sample), "Finite PCM."); mean += sample; energy += sample * sample; peak = Mathf.Max(peak, Mathf.Abs(sample)); }
                    Check(peak > .03f && peak < .8f && Math.Abs(mean / samples.Length) < .01 && energy / samples.Length > .00001, "Audible nonclipping/non-DC source.");
                    Check(Mathf.Abs(samples[0]) < .001f && Mathf.Abs(samples[samples.Length - 1]) < .001f, "Cue fades avoid boundary clicks.");
                }
                Check(!actor.PlayEmote("unknown"), "Unknown network gesture does not change the rig.");
                CheckUi();
                Debug.Log("NUMERION_EMOTE_EXPERIENCE_PASSED: " + checks + " checks; ten original body gestures, finite/root-safe rigs, movement cancellation, freeze/end, ten real stereo44.1kHz PCM cues and36 production compact category pages. No subjective listening or live network-session claim.");
            }
            finally { WorldAnimation.Frozen = frozen; if (actor) Object.DestroyImmediate(actor.gameObject); }
        }
        private static void CheckUi()
        {
            Type type = typeof(SimpleUiValidation).GetNestedType("Fixture", BindingFlags.NonPublic);
            var fixture = Activator.CreateInstance(type, true);
            try
            {
                var hud = (LumenHud)type.GetField("Hud").GetValue(fixture);
                foreach (var view in new[] { new Vector2(320, 520), new Vector2(390, 796), new Vector2(844, 342), new Vector2(1280, 720), new Vector2(768, 976), new Vector2(600, 342) })
                foreach (float scale in new[] { .85f, 1f, 1.2f })
                foreach (int category in new[] { 0, 1 })
                {
                    type.GetMethod("Viewport").Invoke(fixture, new object[] { view, scale, view.x < 1000 });
                    type.GetMethod("Clear").Invoke(fixture, null);
                    typeof(LumenHud).GetMethod("ShowEmotePage", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(hud, new object[] { category });
                    type.GetMethod("Layout").Invoke(fixture, null);
                    var body = (RectTransform)type.GetProperty("Body").GetValue(fixture); var buttons = body.GetComponentsInChildren<Button>();
                    Check(buttons.Length == (category == 0 ? 9 : 7) && body.GetComponentsInChildren<LumenEmoteGraphic>().Length == (category == 0 ? 6 : 4), "Two category tabs, explicit gestures and one world return.");
                    foreach (var button in buttons)
                    {
                        var rect = (RectTransform)button.transform; var caption = button.GetComponentInChildren<Text>();
                        Check(rect.rect.width * scale >= 43.5f && rect.rect.height * scale >= 43.5f, "44CSS gesture action.");
                        Check(caption.preferredHeight <= caption.rectTransform.rect.height + 1, "Full gesture caption fits: " + caption.text + " / " + view + "@" + scale);
                    }
                }
            }
            finally { ((IDisposable)fixture).Dispose(); }
        }
        private static bool Finite(Vector3 p) => float.IsFinite(p.x) && float.IsFinite(p.y) && float.IsFinite(p.z);
        private static void Check(bool pass, string message) { checks++; if (!pass) throw new InvalidOperationException("Emotes: " + message); }
    }
}
#endif
