#if UNITY_EDITOR
using System;
using System.Linq;
using System.Reflection;
using Lumen.Core;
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
                var parts = actor.GetComponentsInChildren<Transform>();
                foreach (string id in LumenEmotes.Ids)
                {
                    float duration = LumenEmotes.Duration(id);
                    Check(actor.PlayEmote(id), "Supported gesture starts: " + id);
                    for (int frame = 0; frame < Mathf.FloorToInt((duration - .1f) / .02f); frame++)
                    {
                        actor.Tick(.02f, false);
                        foreach (Transform part in parts)
                        {
                            Check(Finite(part.localPosition) && Finite(part.localScale) && part.localScale.sqrMagnitude < 100, "Finite bounded rig: " + id);
                            Check(float.IsFinite(part.localRotation.x) && float.IsFinite(part.localRotation.w), "Finite rotation: " + id);
                        }
                    }
                    Check(actor.ActiveEmote == id && actor.transform.position == position && actor.transform.rotation == rotation, "Gestures never move the authoritative root.");
                    float before = actor.EmoteTime; WorldAnimation.Frozen = true; actor.Tick(.1f, false);
                    Check(actor.EmoteTime == before, "Photo/reduced-motion freezes gesture time."); WorldAnimation.Frozen = false;
                    actor.Tick(.02f, true); Check(actor.ActiveEmote == "", "Movement cancels gesture immediately.");
                    actor.PlayEmote(id);
                    for (int i = 0; i < Mathf.CeilToInt((duration + .2f) / .02f); i++) actor.Tick(.02f, false);
                    Check(actor.ActiveEmote == "", "Short gestures end without looping forever.");
                    var clip = Resources.Load<AudioClip>("Audio/emote-" + id);
                    bool compact = id is "copper-step" or "portal-groove" or "field-flute" or "star-sketch";
                    Check(clip && clip.channels == (compact ? 1 : 2) && clip.frequency == (compact ? 24000 : 44100)
                        && clip.length >= .74f && clip.length <= duration + .01f, "Original cue imports within the gesture: " + id);
                    if ((id is "shuffle" or "moonwalk" or "robot" or "spin" or "highfive" or "bow") || AcademyUnlocks.FindEmote(id) != null)
                        Check(Mathf.Abs(clip.length - duration) < .01f, "New cue matches the choreographed timeline: " + id);
                    var samples = new float[clip.samples * clip.channels]; Check(clip.GetData(samples, 0), "Real imported PCM is readable.");
                    double mean = 0, energy = 0; float peak = 0;
                    foreach (float sample in samples) { Check(float.IsFinite(sample), "Finite PCM."); mean += sample; energy += sample * sample; peak = Mathf.Max(peak, Mathf.Abs(sample)); }
                    Check(peak > .03f && peak < .8f && Math.Abs(mean / samples.Length) < .01 && energy / samples.Length > .00001, "Audible nonclipping/non-DC source.");
                    Check(Mathf.Abs(samples[0]) < .001f && Mathf.Abs(samples[samples.Length - 1]) < .001f, "Cue fades avoid boundary clicks.");
                }
                CheckGestureProps(actor);
                Check(!actor.PlayEmote("unknown"), "Unknown network gesture does not change the rig.");
                CheckUi();
                Debug.Log("NUMERION_EMOTE_EXPERIENCE_PASSED: " + checks + " checks; " + LumenEmotes.Ids.Length
                    + " body gestures, bounded rigs, movement cancellation, synchronized audio and 54 compact category pages.");
            }
            finally { WorldAnimation.Frozen = frozen; if (actor) Object.DestroyImmediate(actor.gameObject); }
        }
        private static void CheckGestureProps(AvatarVisual actor)
        {
            actor.PlayEmote("field-flute");
            for (int frame = 0; frame < 30; frame++) actor.Tick(.02f, false);
            var flute = actor.GetComponentsInChildren<Transform>().Single(part => part.name == "Field flute");
            actor.PlayEmote("star-sketch");
            Check(!flute.gameObject.activeSelf, "A new gesture hides the previous prop immediately.");
            for (int frame = 0; frame < 110; frame++) actor.Tick(.02f, false);
            var sketch = actor.GetComponentsInChildren<Transform>().Single(part => part.name == "Drawn constellation");
            Check(sketch.childCount == 7, "The constellation has four stars and three drawn strokes.");
            actor.Tick(.02f, true);
            Check(!sketch.gameObject.activeSelf, "Moving hides the drawing and clears the pose.");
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
                foreach (int category in new[] { 0, 1, 2 })
                {
                    type.GetMethod("Viewport").Invoke(fixture, new object[] { view, scale, view.x < 1000 });
                    type.GetMethod("Clear").Invoke(fixture, null);
                    typeof(LumenHud).GetMethod("ShowEmotePage", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(hud, new object[] { category });
                    type.GetMethod("Layout").Invoke(fixture, null);
                    var body = (RectTransform)type.GetProperty("Body").GetValue(fixture); var buttons = body.GetComponentsInChildren<Button>();
                    int gestures = category == 0 ? 6 : 9;
                    Check(buttons.Length == gestures + 4 && body.GetComponentsInChildren<LumenEmoteGraphic>().Length == gestures,
                        "Three category tabs, the full gesture catalogue and an entry into the Academy shop.");
                    foreach (var button in buttons)
                    {
                        var rect = (RectTransform)button.transform; var caption = button.GetComponentInChildren<Text>();
                        Check(rect.rect.width * scale >= 43.5f && rect.rect.height * scale >= 43.5f, "44CSS gesture action.");
                        Check(caption.preferredHeight <= caption.rectTransform.rect.height + 1, "Full gesture caption fits: " + caption.text + " / " + view + "@" + scale);
                    }
                }
                type.GetMethod("Viewport").Invoke(fixture, new object[] { new Vector2(390, 796), 1f, true });
                type.GetMethod("Clear").Invoke(fixture, null);
                var save = (GameSave)type.GetField("Save").GetValue(fixture);
                save.Profile.Progress.Coins = 400;
                hud.ShowAcademyShop();
                type.GetMethod("Layout").Invoke(fixture, null);
                var shop = (RectTransform)type.GetProperty("Body").GetValue(fixture);
                var buy = shop.GetComponentsInChildren<Button>().Single(b => b.GetComponentInChildren<Text>().text == "Kúpiť · 55 mincí");
                buy.onClick.Invoke();
                Check(save.Profile.Progress.Coins == 400 && buy.GetComponentInChildren<Text>().text == "Potvrdiť · 55 mincí",
                    "Selecting a purchase asks for confirmation without debiting coins or rebuilding the item panel.");
                shop.GetComponentsInChildren<Button>().Single(b => b.GetComponentInChildren<Text>().text == "Zrušiť").onClick.Invoke();
                Check(save.Purchases.Count == 0 && buy.GetComponentInChildren<Text>().text == "Kúpiť · 55 mincí", "Cancel retains balance and selection.");
                save.Profile.Progress.XP = 600;
                var orbit = shop.GetComponentsInChildren<Button>().Single(b => b.GetComponentInChildren<Text>().text == "Orbita");
                orbit.onClick.Invoke();
                Check(shop.GetComponentsInChildren<Text>().Any(t => t.text.StartsWith("Len v Galérii gest", StringComparison.Ordinal))
                    && !shop.GetComponentsInChildren<Button>().Any(b => b.GetComponentInChildren<Text>().text == "Kúpiť · 165 mincí"),
                    "The featured dance is on display remotely but is bought only at the physical gallery.");
                var game = (LumenGame)type.GetField("Game").GetValue(fixture);
                var player = (GameObject)typeof(LumenGame).GetField("offline", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(game);
                player.transform.position = AcademyWorld.EmoteShopEntrance;
                type.GetMethod("Clear").Invoke(fixture, null);
                hud.ShowAcademyShopFromStation();
                type.GetMethod("Layout").Invoke(fixture, null);
                var gallery = (RectTransform)type.GetProperty("Body").GetValue(fixture);
                Check(gallery.GetComponentsInChildren<Button>().Any(b => b.GetComponentInChildren<Text>().text == "Kúpiť · 165 mincí"),
                    "The physical gallery displays the featured dance and accepts an eligible visitor.");
                Check(AcademyUnlocks.GrantEmote(save.Purchases, AcademyUnlocks.WildQuestEmote), "Fixture receives the rare quest gesture.");
                type.GetMethod("Clear").Invoke(fixture, null);
                typeof(LumenHud).GetMethod("ShowEmotePage", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(hud, new object[] { 1 });
                var owned = (RectTransform)type.GetProperty("Body").GetValue(fixture);
                Check(owned.GetComponentsInChildren<LumenEmoteGraphic>().Any(g => g.EmoteId == AcademyUnlocks.WildQuestEmote),
                    "A quest reward is immediately usable from the gesture menu.");
            }
            finally { ((IDisposable)fixture).Dispose(); }
        }
        private static bool Finite(Vector3 p) => float.IsFinite(p.x) && float.IsFinite(p.y) && float.IsFinite(p.z);
        private static void Check(bool pass, string message) { checks++; if (!pass) throw new InvalidOperationException("Emotes: " + message); }
    }
}
#endif
