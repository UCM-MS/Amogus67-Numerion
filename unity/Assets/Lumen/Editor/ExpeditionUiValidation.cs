#if UNITY_EDITOR
using System;
using System.Collections.Generic;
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
    /// <summary>Production single-dossier expedition pages with synthetic journal states; never claims rewards.</summary>
    public static class ExpeditionUiValidation
    {
        private const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
        private static int checks, screens;

        [MenuItem("Numerion/Validate Expedition Interface")]
        public static void Run()
        {
            checks = screens = 0; GameObject root = null; LumenGame game = null;
            var errors = new List<string>();
            Application.LogCallback capture = (message, stack, type) =>
            { if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert) errors.Add(message); };
            Application.logMessageReceived += capture;
            try
            {
                root = new GameObject("Numerion expedition layout validation", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
                root.hideFlags = HideFlags.DontSave; root.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace;
                var hud = root.AddComponent<LumenHud>(); Set(hud, "canvas", root.GetComponent<Canvas>());
                var owner = new GameObject("Inactive expedition UI fixture owner"); owner.SetActive(false); owner.transform.SetParent(root.transform, false);
                game = owner.AddComponent<LumenGame>(); Set(hud, "game", game);
                var actor = new GameObject("Synthetic expedition location"); actor.transform.SetParent(owner.transform, false); Set(game, "offline", actor);
                var hudRoot = new GameObject("HUD root", typeof(RectTransform)).GetComponent<RectTransform>();
                hudRoot.SetParent(root.transform, false); Set(hud, "hudRoot", hudRoot);
                var font = Resources.Load<Font>("Fonts/BarlowSemiCondensed-Regular") ?? Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                var strong = Resources.Load<Font>("Fonts/BarlowSemiCondensed-SemiBold") ?? font;
                Set(hud, "font", font); Set(hud, "strongFont", strong); Set(hud, "headingFont", strong);
                foreach (var window in new[] { new Vector2(320, 568), new Vector2(844, 390), new Vector2(1024, 768) })
                    foreach (float scale in new[] { .85f, 1f, 1.2f })
                        for (int island = 0; island < 3; island++)
                            for (int state = 0; state < 3; state++)
                                CheckScreen(hud, root, game, actor, new Vector2(window.x, window.y - 48), scale, island, state);
                Require(errors.Count == 0, "No actual Unity expedition UI errors: " + string.Join(" | ", errors));
                Debug.Log("NUMERION_EXPEDITION_UI_PASSED: " + checks + " checks across " + screens
                    + " actual production layouts; 320x568, 844x390 and 1024x768 minus48 header at85/100/120%, three selected dossiers, fresh/claimable/claimed states,44px controls, readable captions, no stacked-section overlap and every action reachable through the real scroll. No profile writes, reward clicks or physical-device claim.");
            }
            finally
            {
                if (game) typeof(LumenGame).GetProperty("Save").SetValue(game, null);
                if (root) Object.DestroyImmediate(root);
                Application.logMessageReceived -= capture;
            }
        }

        private static void CheckScreen(LumenHud hud, GameObject root, LumenGame game, GameObject actor, Vector2 viewport, float scale, int island, int state)
        {
            screens++;
            var old = (GameObject)Get(hud, "modal"); if (old) Object.DestroyImmediate(old); Set(hud, "modal", null);
            var save = new GameSave { HasCreatedProfile = true }; save.Profile.Grade = 7 + island; ProfileRules.Normalize(save.Profile);
            if (state > 0)
            {
                ExpeditionFieldGuide.RecordVisit(save.Purchases, save.Profile.Grade, island);
                ExpeditionFieldGuide.RecordTextbook(save.Purchases, save.Profile.Grade, island);
                save.Profile.Progress.ClaimedQuestIds.Add("study.pass.g" + save.Profile.Grade + ".s" + (int)ExpeditionFieldGuide.Topic(island));
                if (state == 2) save.Purchases.Add(ExpeditionFieldGuide.RewardKey(save.Profile.Grade, island));
            }
            actor.transform.position = state == 2 ? AcademyWorld.ExpeditionCenters[island] + Vector3.up * .1f : Vector3.zero;
            typeof(LumenGame).GetProperty("Save").SetValue(game, save);
            Set(hud, "layoutPreviewSize", viewport); Set(hud, "interfaceScale", scale); Set(hud, "expeditionSelection", island);
            root.GetComponent<RectTransform>().sizeDelta = viewport / scale;
            hud.ShowExpeditions();
            var body = (RectTransform)Get(hud, "body"); var panel = (RectTransform)Get(hud, "modalPanel");
            for (int pass = 0; pass < 4; pass++)
            {
                Canvas.ForceUpdateCanvases(); LayoutRebuilder.ForceRebuildLayoutImmediate(panel); LayoutRebuilder.ForceRebuildLayoutImmediate(body);
            }
            var scroll = body.GetComponentInParent<LumenScrollRect>(); scroll.Rebuild(CanvasUpdate.PostLayout);
            string context = viewport.x + "x" + viewport.y + "@" + scale + "/island" + island + "/state" + state;
            Require(scroll && scroll.vertical && !scroll.horizontal && scroll.content == body, context + " real vertical scroll owns the dossier.");
            Require(scroll.viewport.rect.height * scale >= 44, context + " useful scroll viewport retains a full touch target.");
            var labels = body.GetComponentsInChildren<Text>();
            Require(labels.Count(t => t.text == game.Expeditions[island].Name) == 1, context + " exactly one chosen dossier title appears.");
            Require(game.Expeditions.Where(e => e.Index != island).All(e => !labels.Any(t => t.text == e.Name)), context + " other full dossiers do not crowd the page.");
            foreach (var label in labels)
                Require(label.preferredHeight <= label.rectTransform.rect.height + 1, context + " text fits its measured layout: " + label.text);
            var direct = new List<RectTransform>();
            for (int i = 0; i < body.childCount; i++)
                if (body.GetChild(i).gameObject.activeSelf && body.GetChild(i) is RectTransform child) direct.Add(child);
            for (int i = 1; i < direct.Count; i++)
            {
                Bounds above = RectTransformUtility.CalculateRelativeRectTransformBounds(body, direct[i - 1]);
                Bounds below = RectTransformUtility.CalculateRelativeRectTransformBounds(body, direct[i]);
                Require(below.max.y <= above.min.y + 1, context + " top-level content sections do not overlap: " + direct[i - 1].name + "/" + direct[i].name);
            }
            var buttons = body.GetComponentsInChildren<Button>();
            Require(buttons.Count(b => b.GetComponentInChildren<Text>().text.Contains("· Zlomky") || b.GetComponentInChildren<Text>().text.Contains("· Geometria") || b.GetComponentInChildren<Text>().text.Contains("· Rovnice")) == 3,
                context + " all three short destination selectors exist.");
            Require(buttons.Any(b => b.GetComponentInChildren<Text>().text == "Vyzdvihnúť odmenu") == (state == 1), context + " reward action only appears for the synthetic eligible state.");
            foreach (var button in buttons)
            {
                var rect = (RectTransform)button.transform; var caption = button.GetComponentInChildren<Text>();
                Require(rect.rect.height * scale >= 43.5f && rect.rect.width * scale >= 43.5f, context + " actual44 CSS action: " + caption.text);
                Require(caption.preferredHeight <= caption.rectTransform.rect.height + 1, context + " action caption fits: " + caption.text);
                if (caption.text.Contains("· Zlomky") || caption.text.Contains("· Geometria") || caption.text.Contains("· Rovnice"))
                    Require(caption.preferredHeight <= caption.fontSize * 1.6f, context + " short destination name remains one line: " + caption.text);
                var inContent = RectTransformUtility.CalculateRelativeRectTransformBounds(body, rect);
                Require(inContent.min.x >= body.rect.xMin - 1 && inContent.max.x <= body.rect.xMax + 1, context + " action stays inside horizontal content bounds.");
                Require(rect.rect.height <= scroll.viewport.rect.height + 1, context + " an entire action can fit inside the scroll viewport.");
                float hidden = Mathf.Max(0, body.rect.height - scroll.viewport.rect.height);
                float desired = Mathf.Clamp(body.rect.yMax - inContent.center.y - scroll.viewport.rect.height * .5f, 0, hidden);
                scroll.verticalNormalizedPosition = hidden > .001f ? 1 - desired / hidden : 1;
                Canvas.ForceUpdateCanvases();
                var visible = RectTransformUtility.CalculateRelativeRectTransformBounds(scroll.viewport, rect);
                Require(visible.min.y >= scroll.viewport.rect.yMin - 1 && visible.max.y <= scroll.viewport.rect.yMax + 1,
                    context + " scrolling can reveal the full action: " + caption.text);
            }
            Require(save.Profile.Progress.Coins == 0 && save.Purchases.Contains(ExpeditionFieldGuide.RewardKey(save.Profile.Grade, island)) == (state == 2),
                context + " inspecting the production page never applies a reward.");
        }

        private static object Get(object target, string field) => target.GetType().GetField(field, Private).GetValue(target);
        private static void Set(object target, string field, object value) => target.GetType().GetField(field, Private).SetValue(target, value);
        private static void Require(bool condition, string message)
        { checks++; if (!condition) throw new InvalidOperationException("Expedition UI validation: " + message); }
    }
}
#endif
