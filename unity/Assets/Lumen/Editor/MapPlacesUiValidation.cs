#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Lumen.Core;
using Lumen.Runtime;
using Lumen.World;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Lumen.Editor
{
    /// <summary>Exercises the actual named destination picker, including narrow category captions.</summary>
    public static class MapPlacesUiValidation
    {
        private const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
        private static int checks, screens, liveResizes;

        [MenuItem("Numerion/Validate Map Destination Picker")]
        public static void Run()
        {
            checks = screens = liveResizes = 0; GameObject root = null, eventsOwner = null; LumenGame game = null; WorldLayout world = null;
            EventSystem events = null, previousEvents = EventSystem.current; bool registered = false;
            var errors = new List<string>();
            Application.LogCallback capture = (message, stack, type) =>
            { if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert) errors.Add(message); };
            Application.logMessageReceived += capture;
            try
            {
                root = new GameObject("Actual map destination picker validation", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
                root.hideFlags = HideFlags.DontSave; root.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace;
                eventsOwner = new GameObject("Map picker focus events", typeof(EventSystem)); events = eventsOwner.GetComponent<EventSystem>();
                var registry = (IList)typeof(EventSystem).GetField("m_EventSystems", BindingFlags.Static | BindingFlags.NonPublic).GetValue(null);
                registered = !registry.Contains(events);
                if (registered) typeof(EventSystem).GetMethod("OnEnable", Private).Invoke(events, null);
                EventSystem.current = events;
                var hud = root.AddComponent<LumenHud>(); Set(hud, "canvas", root.GetComponent<Canvas>());
                var owner = new GameObject("Inactive map picker fixture owner"); owner.SetActive(false); owner.transform.SetParent(root.transform, false);
                game = owner.AddComponent<LumenGame>(); Set(hud, "game", game);
                var save = new GameSave { HasCreatedProfile = true }; ProfileRules.Normalize(save.Profile);
                typeof(LumenGame).GetProperty("Save").SetValue(game, save);
                var actor = new GameObject("Synthetic map picker player"); actor.transform.SetParent(owner.transform, false); Set(game, "offline", actor);
                world = AcademyWorld.Build(true); world.Root.transform.SetParent(owner.transform, false); Set(game, "world", world);
                var hudRoot = new GameObject("HUD root", typeof(RectTransform)).GetComponent<RectTransform>();
                hudRoot.SetParent(root.transform, false); Set(hud, "hudRoot", hudRoot);
                var font = Resources.Load<Font>("Fonts/BarlowSemiCondensed-Regular") ?? Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                var strong = Resources.Load<Font>("Fonts/BarlowSemiCondensed-SemiBold") ?? font;
                Set(hud, "font", font); Set(hud, "strongFont", strong); Set(hud, "headingFont", strong);
                foreach (Vector2 viewport in new[] { new Vector2(320, 520), new Vector2(844, 342), new Vector2(1024, 720) })
                    foreach (float scale in new[] { .85f, 1f, 1.2f })
                    {
                        CheckMapLabels(hud, root, viewport, scale);
                        for (int category = 0; category < 3; category++)
                            CheckScreen(hud, root, game, viewport, scale, category, events);
                    }
                Require(errors.Count == 0, "No actual Unity picker errors: " + string.Join(" | ", errors));
                Require(save.Profile.Progress.Coins == 0 && save.Profile.Progress.XP == 0 && save.Purchases.Count == 0,
                    "Inspecting destinations must not grant progression or write receipts.");
                Debug.Log("NUMERION_MAP_PLACES_UI_PASSED: " + checks + " checks across " + screens
                    + " actual production destination pickers; 320x568,844x390,1024x768 minus48 browser header at85/100/120%,all3categories, single-line measured category captions,44CSS targets,horizontal containment and every action reachable through the real scroll. No profile writes, navigation clicks or physical-device claim.");
                Debug.Log("NUMERION_MAP_PLACES_RESIZE_PASSED: " + liveResizes
                    + " same-page844-to320-to844 orientation changes across85/100/120% andall3categories; measured one-line captions, unchanged modal/content, retained actual selected button and scroll offset.");
            }
            finally
            {
                if (game) typeof(LumenGame).GetProperty("Save").SetValue(game, null);
                if (root) Object.DestroyImmediate(root);
                // The normal path parents the world under root; handle an earlier fixture failure too.
                if (world?.Root) Object.DestroyImmediate(world.Root);
                if (events && registered) typeof(EventSystem).GetMethod("OnDisable", Private).Invoke(events, null);
                if (eventsOwner) Object.DestroyImmediate(eventsOwner);
                if (previousEvents) EventSystem.current = previousEvents;
                Application.logMessageReceived -= capture;
            }
        }

        private static void CheckMapLabels(LumenHud hud, GameObject root, Vector2 viewport, float scale)
        {
            var previous = (GameObject)Get(hud, "modal");
            if (previous) Object.DestroyImmediate(previous);
            Set(hud, "modal", null);
            Set(hud, "layoutPreviewSize", viewport);
            Set(hud, "interfaceScale", scale);
            root.GetComponent<RectTransform>().sizeDelta = viewport / scale;
            hud.ShowMap();
            var panel = (RectTransform)Get(hud, "modalPanel");
            var body = (RectTransform)Get(hud, "body");
            for (int pass = 0; pass < 4; pass++)
            {
                Canvas.ForceUpdateCanvases();
                LayoutRebuilder.ForceRebuildLayoutImmediate(panel);
                LayoutRebuilder.ForceRebuildLayoutImmediate(body);
                hud.RefreshMap();
            }
            var labels = (List<Text>)Get(hud, "mapPlaceLabels");
            var frames = (List<RectTransform>)Get(hud, "mapPlaceFrames");
            var chart = (RectTransform)Get(hud, "mapFrame");
            string context = viewport.x + "x" + viewport.y + "@" + scale + " chart";
            Require(labels.Count == 12 && frames.Count == labels.Count, context + " keeps all named plaques.");
            using var generator = new TextGenerator();
            for (int i = 0; i < labels.Count; i++)
            {
                Text label = labels[i];
                Rect rect = label.rectTransform.rect;
                generator.Populate(label.text, label.GetGenerationSettings(rect.size));
                Require(generator.lineCount == label.text.Count(character => character == '\n') + 1 &&
                    label.preferredWidth <= rect.width + 1 && label.preferredHeight <= rect.height + 1,
                    context + " has room for the complete label: " + label.text);
                Bounds bounds = RectTransformUtility.CalculateRelativeRectTransformBounds(chart, frames[i]);
                Require(bounds.min.x >= chart.rect.xMin - 1 && bounds.max.x <= chart.rect.xMax + 1 &&
                    bounds.min.y >= chart.rect.yMin - 1 && bounds.max.y <= chart.rect.yMax + 1,
                    context + " keeps the plaque inside the chart: " + label.text);
            }
        }

        private static void CheckScreen(LumenHud hud, GameObject root, LumenGame game, Vector2 viewport, float scale, int category, EventSystem events)
        {
            screens++;
            var previous = (GameObject)Get(hud, "modal"); if (previous) Object.DestroyImmediate(previous); Set(hud, "modal", null);
            Set(hud, "layoutPreviewSize", viewport); Set(hud, "interfaceScale", scale);
            root.GetComponent<RectTransform>().sizeDelta = viewport / scale;
            typeof(LumenHud).GetMethod("ShowMapPlaces", Private).Invoke(hud, new object[] { category });
            var body = (RectTransform)Get(hud, "body"); var panel = (RectTransform)Get(hud, "modalPanel");
            for (int pass = 0; pass < 4; pass++)
            {
                Canvas.ForceUpdateCanvases(); LayoutRebuilder.ForceRebuildLayoutImmediate(panel); LayoutRebuilder.ForceRebuildLayoutImmediate(body);
            }
            var scroll = body.GetComponentInParent<LumenScrollRect>(); scroll.Rebuild(CanvasUpdate.PostLayout);
            string context = viewport.x + "x" + viewport.y + "@" + scale + "/category" + category;
            Require(scroll && scroll.vertical && !scroll.horizontal && scroll.content == body, context + " actual vertical scroll owns the picker.");
            Require(scroll.viewport.rect.height * scale >= 44, context + " usable viewport retains a complete touch target.");
            var tabs = (RectTransform)body.Find("Map categories");
            var selectors = tabs.GetComponentsInChildren<Button>();
            string[] expected = viewport.x < 480 ? new[] { "Učivo", "Cesty", "Hub" } : new[] { "Učenie", "Výpravy", "Zázemie" };
            Require(selectors.Length == 3 && selectors.Select(b => b.GetComponentInChildren<Text>().text).SequenceEqual(expected), context + " three responsive category captions remain present.");
            using (var generator = new TextGenerator())
                foreach (Button selector in selectors)
                {
                    Text caption = selector.GetComponentInChildren<Text>();
                    generator.Populate(caption.text, caption.GetGenerationSettings(caption.rectTransform.rect.size));
                    Require(generator.lineCount == 1, context + " category caption must render on exactly one line: " + caption.text + " width=" + caption.rectTransform.rect.width);
                }
            var labels = body.GetComponentsInChildren<Text>();
            foreach (Text label in labels)
                Require(label.preferredHeight <= label.rectTransform.rect.height + 1, context + " actual label has enough measured height: " + label.text);
            var buttons = body.GetComponentsInChildren<Button>();
            var destinationButtons = buttons.Where(button => button.name.StartsWith("Map destination ", StringComparison.Ordinal)).ToArray();
            var destinations = AcademyMapPlaces.ForCategory(game.World, category);
            Require(destinationButtons.Length == destinations.Count &&
                destinations.All(place => destinationButtons.Any(button => button.name == "Map destination " + place.Id &&
                    button.GetComponentInChildren<Text>().text.StartsWith(place.Title + " · ", StringComparison.Ordinal))),
                context + " every named station has a direct pin action.");
            Require(buttons.Any(b => b.GetComponentInChildren<Text>().text == "Späť na mapu"), context + " back action remains at the page end.");
            foreach (Button button in buttons)
            {
                var rect = (RectTransform)button.transform; var caption = button.GetComponentInChildren<Text>();
                Require(rect.rect.height * scale >= 43.5f && rect.rect.width * scale >= 43.5f, context + " full44CSS control: " + caption.text);
                Require(caption.preferredHeight <= caption.rectTransform.rect.height + 1, context + " control caption fits: " + caption.text);
                Bounds inContent = RectTransformUtility.CalculateRelativeRectTransformBounds(body, rect);
                Require(inContent.min.x >= body.rect.xMin - 1 && inContent.max.x <= body.rect.xMax + 1, context + " control stays inside horizontal content: " + caption.text);
                Require(rect.rect.height <= scroll.viewport.rect.height + 1, context + " full control can fit in scroll viewport: " + caption.text);
                float hidden = Mathf.Max(0, body.rect.height - scroll.viewport.rect.height);
                float desired = Mathf.Clamp(body.rect.yMax - inContent.center.y - scroll.viewport.rect.height * .5f, 0, hidden);
                scroll.verticalNormalizedPosition = hidden > .001f ? 1 - desired / hidden : 1;
                Canvas.ForceUpdateCanvases();
                Bounds visible = RectTransformUtility.CalculateRelativeRectTransformBounds(scroll.viewport, rect);
                Require(visible.min.y >= scroll.viewport.rect.yMin - 1 && visible.max.y <= scroll.viewport.rect.yMax + 1,
                    context + " real scrolling reaches the entire action: " + caption.text);
            }
            scroll.verticalNormalizedPosition = 0; Canvas.ForceUpdateCanvases();
            var last = buttons.Single(b => b.GetComponentInChildren<Text>().text == "Späť na mapu");
            Bounds bottom = RectTransformUtility.CalculateRelativeRectTransformBounds(scroll.viewport, last.transform);
            Require(bottom.min.y >= scroll.viewport.rect.yMin - 1 && bottom.max.y <= scroll.viewport.rect.yMax + 1,
                context + " full scroll end reveals the back button.");
            if (Mathf.Abs(viewport.x - 844) < .1f) CheckLiveOrientation(hud, root, body, scroll, selectors, scale, category, events);
        }

        private static void CheckLiveOrientation(LumenHud hud, GameObject root, RectTransform body, LumenScrollRect scroll,
            Button[] selectors, float scale, int category, EventSystem events)
        {
            var modal = (GameObject)Get(hud, "modal"); var panel = (RectTransform)Get(hud, "modalPanel");
            var selected = selectors[1].gameObject; events.SetSelectedGameObject(selected);
            foreach (Vector2 viewport in new[] { new Vector2(320, 520), new Vector2(844, 342) })
            {
                liveResizes++;
                scroll.verticalNormalizedPosition = .4f; Canvas.ForceUpdateCanvases();
                float previousOffset = body.anchoredPosition.y;
                Set(hud, "layoutPreviewSize", viewport); root.GetComponent<RectTransform>().sizeDelta = viewport / scale;
                typeof(LumenHud).GetMethod("ApplyViewportLayout", Private).Invoke(hud, new object[] { true });
                hud.RefreshMap();
                for (int pass = 0; pass < 4; pass++)
                {
                    Canvas.ForceUpdateCanvases(); LayoutRebuilder.ForceRebuildLayoutImmediate(panel); LayoutRebuilder.ForceRebuildLayoutImmediate(body);
                }
                scroll.Rebuild(CanvasUpdate.PostLayout);
                string context = "live" + viewport.x + "x" + viewport.y + "@" + scale + "/category" + category;
                Require(ReferenceEquals(Get(hud, "modal"), modal) && ReferenceEquals(Get(hud, "body"), body) && scroll.content == body,
                    context + " rotation must update captions without rebuilding the page.");
                Require(events.currentSelectedGameObject == selected, context + " rotation retains actual EventSystem button focus.");
                float hidden = Mathf.Max(0, body.rect.height - scroll.viewport.rect.height);
                Require(Mathf.Abs(body.anchoredPosition.y - Mathf.Clamp(previousOffset, 0, hidden)) < 1.5f,
                    context + " rotation retains the list offset within its resized physical bounds. Before " + previousOffset
                        + ", after " + body.anchoredPosition.y + ", maximum " + hidden);
                string[] names = viewport.x < 480 ? new[] { "Učivo", "Cesty", "Hub" } : new[] { "Učenie", "Výpravy", "Zázemie" };
                using (var generator = new TextGenerator())
                    for (int i = 0; i < selectors.Length; i++)
                    {
                        var caption = selectors[i].GetComponentInChildren<Text>(); var rect = (RectTransform)selectors[i].transform;
                        Require(caption.text == names[i], context + " responsive category text switches in place.");
                        generator.Populate(caption.text, caption.GetGenerationSettings(caption.rectTransform.rect.size));
                        Require(generator.lineCount == 1, context + " rotated category caption remains on one line: " + caption.text);
                        Require(rect.rect.height * scale >= 43.5f && rect.rect.width * scale >= 43.5f, context + " rotation keeps44CSS category controls.");
                    }
                foreach (var button in body.GetComponentsInChildren<Button>())
                {
                    Bounds bounds = RectTransformUtility.CalculateRelativeRectTransformBounds(body, button.transform);
                    Require(bounds.min.x >= body.rect.xMin - 1 && bounds.max.x <= body.rect.xMax + 1,
                        context + " rotated destination controls stay inside horizontal content.");
                }
            }
            events.SetSelectedGameObject(null);
        }
        private static object Get(object target, string field) => target.GetType().GetField(field, Private).GetValue(target);
        private static void Set(object target, string field, object value) => target.GetType().GetField(field, Private).SetValue(target, value);
        private static void Require(bool condition, string message)
        { checks++; if (!condition) throw new InvalidOperationException("Map destination picker: " + message); }
    }
}
#endif
