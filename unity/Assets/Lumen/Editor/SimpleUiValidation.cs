#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Lumen.Core;
using Lumen.Runtime;
using Lumen.World;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;
using Object=UnityEngine.Object;

namespace Lumen.Editor
{
    /// <summary>Exercises the production HUD and screen builders. GPU proofs render actual uGUI,
    /// with a synthetic local profile and no world, rather than pretending to be browser captures.</summary>
    public static class SimpleUiValidation
    {
        private const BindingFlags Private=BindingFlags.Instance|BindingFlags.NonPublic;
        private static int checks;

        // This exercises the real disk persistence path with a scratch profile.
        public static void RunArtifactChest()
        {
            if (!Environment.GetCommandLineArgs().Contains("-lumen-profile-directory") ||
                File.Exists(ProfileStore.SavePath) || File.Exists(ProfileStore.SavePath + ".backup"))
                throw new InvalidOperationException("Artifact chest validation needs a new -lumen-profile-directory.");
            checks = 0;
            using var fixture = new Fixture();
            fixture.Save.Profile.Grade = 7;
            fixture.Save.Profile.Progress.Coins = 24;
            fixture.Save.Profile.Progress.XP = 11;
            Require(fixture.Save.Purchases.Count == 0, "Legacy profiles start without unread reveal markers.");

            var viewports = new[] { new Vector2(1280, 720), new Vector2(390, 796), new Vector2(844, 342) };
            for (int i = 0; i < viewports.Length; i++)
            {
                string receipt = "question:qa-artifact-reveal-" + i;
                fixture.Game.GrantArtifact(receipt, Subject.Nature);
                fixture.Game.GrantArtifact(receipt, Subject.Nature);
                var reloaded = ProfileStore.Load();
                Property(fixture.Game, "Save", reloaded);
                Require(reloaded.Artifacts.DropSequence == i + 1 && reloaded.Artifacts.Items.Count == i + 1 &&
                    reloaded.Artifacts.Dust == 2 * (i + 1), "A repeated solve does not grant a second reward.");
                Require(reloaded.Purchases.Count(entry => entry.StartsWith("artifact-reveal:", StringComparison.Ordinal)) == 1,
                    "An unread reward survives loading without creating another award.");
                var item = reloaded.Artifacts.Items.Last();

                Vector2 view = viewports[i];
                fixture.Viewport(view, 1, i != 0);
                fixture.Clear();
                fixture.Hud.ShowArtifacts();
                fixture.Layout();
                var entry = fixture.Body.GetComponentsInChildren<Button>().Single(button => Caption(button) == "Pozrieť truhlicu");
                fixture.InvokeNavigation(entry);
                fixture.Layout();
                var illustration = fixture.Body.GetComponentsInChildren<MaskableGraphic>()
                    .Single(graphic => graphic.GetType().Name == "ArtifactChestIllustration");
                var populate = illustration.GetType().GetMethod("OnPopulateMesh", Private,
                    null, new[] { typeof(VertexHelper) }, null);
                using var closedMesh = new VertexHelper();
                populate.Invoke(illustration, new object[] { closedMesh });
                Require(closedMesh.currentVertCount > 120 && illustration.rectTransform.rect.width > 120,
                    "The closed chest art is laid out and fills a stable visible area.");

                var open = fixture.Body.GetComponentsInChildren<Button>().Single(button => Caption(button) == "Otvoriť truhlicu");
                Require(open.GetComponent<RectTransform>().rect.height >= 43.5f, "Chest opening keeps a 44 px touch target.");
                reloaded.Options.ReduceMotion = true;
                open.onClick.Invoke();
                fixture.Layout();
                using var openMesh = new VertexHelper();
                populate.Invoke(illustration, new object[] { openMesh });
                Require(openMesh.currentVertCount > closedMesh.currentVertCount, "The open chest shows an actual reward symbol.");

                var result = fixture.Body.GetComponentsInChildren<Text>().Single(label => label.text == ArtifactRules.SetName(item.Set));
                Require(fixture.Body.GetComponentsInChildren<Text>().Any(label =>
                    label.text == ArtifactRules.RarityName(item.Rarity) + " · " + ArtifactRules.SlotName(item.Slot)),
                    "The reveal identifies the awarded item's actual rarity and slot.");
                var scroll = fixture.Body.GetComponentInParent<ScrollRect>();
                scroll.verticalNormalizedPosition = 0;
                Canvas.ForceUpdateCanvases();
                Bounds bounds = RectTransformUtility.CalculateRelativeRectTransformBounds(scroll.viewport, result.rectTransform);
                Require(bounds.min.y >= scroll.viewport.rect.yMin - 1 && bounds.max.y <= scroll.viewport.rect.yMax + 1,
                    "The revealed reward can be reached by scrolling on a small viewport.");

                var confirmed = ProfileStore.Load();
                Require(confirmed.Purchases.All(entry => !entry.StartsWith("artifact-reveal:", StringComparison.Ordinal))
                    && confirmed.Artifacts.Items.Last().Id == item.Id && confirmed.Artifacts.Dust == 2 * (i + 1),
                    "Opening consumes only the visual marker and preserves the exact saved outcome.");
                Require(confirmed.Profile.Progress.Coins == 24 && confirmed.Profile.Progress.XP == 11,
                    "The chest neither charges nor grants a separate currency reward.");
                fixture.InvokeNavigation(open);
                fixture.Layout();
                Require(fixture.Hud.FeaturePanel == "ARTIFACTS" && fixture.Body.GetComponentsInChildren<Button>()
                    .All(button => Caption(button) != "Pozrieť truhlicu"), "Returning to the inventory cannot reopen the same item.");
            }
            Debug.Log("NUMERION_ARTIFACT_CHEST_PASSED: " + checks
                + " checks for persistent earned rewards, receipt deduplication, actual UI reveal and scrolling.");
        }

        public static void RunChestReelPreview()
        {
            string[] args = Environment.GetCommandLineArgs();
            int output = Array.IndexOf(args, "-numerionUiProofDir");
            if (output < 0 || output + 1 >= args.Length || !args.Contains("-lumen-profile-directory") ||
                File.Exists(ProfileStore.SavePath) || File.Exists(ProfileStore.SavePath + ".backup"))
                throw new InvalidOperationException("Supply -numerionUiProofDir and a fresh -lumen-profile-directory.");
            if (GraphicsSettings.currentRenderPipeline != null || SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
                throw new InvalidOperationException("Capture the built-in Web projection with a GPU.");
            string directory = Directory.CreateDirectory(args[output + 1]).FullName;
            checks = 0;
            using var fixture = new Fixture();
            foreach (var view in new[] { new Vector2(1280, 720), new Vector2(390, 796) })
            {
                string prefix = (int)view.x + "x" + (int)view.y + "-chest-";
                fixture.Viewport(view, 1, view.x < 600);
                fixture.Game.GrantArtifact("question:preview-" + prefix, Subject.Mathematics);
                ArtifactItem item = fixture.Save.Artifacts.Items.Last();
                MaskableGraphic OpenScreen()
                {
                    fixture.Clear();
                    fixture.Hud.ShowArtifacts();
                    fixture.InvokeNavigation(ExplorerButton(fixture, "Pozrieť truhlicu"));
                    fixture.Layout();
                    return fixture.Body.GetComponentsInChildren<MaskableGraphic>()
                        .Single(graphic => graphic.GetType().Name == "ArtifactChestIllustration");
                }
                var art = OpenScreen();
                Capture(fixture, directory, prefix + "closed.png", view);
                ExplorerButton(fixture, "Otvoriť truhlicu").onClick.Invoke();
                fixture.Layout();
                Require(Get(art, "artifact") == item && fixture.Body.GetComponentsInChildren<Text>().Any(label =>
                    label.text == ArtifactRules.RarityName(item.Rarity) + " · " + ArtifactRules.SlotName(item.Slot)),
                    "The reveal uses the exact saved item and its slot.");
                Capture(fixture, directory, prefix + "final.png", view);

                // BeginOpening settles instantly in EditMode. Sample the actual wheel Update and
                // crop to the illustration so the already settled modal text stays out of this frame.
                int completed = 0, ticks = 0;
                Set(art, "revealComplete", (Action)(() => completed++));
                Set(art, "reelTick", (Action)(() => ticks++));
                float duration = (float)art.GetType().GetField("RevealDuration", BindingFlags.Static | BindingFlags.NonPublic).GetRawConstantValue();
                Set(art, "startedAt", Time.unscaledTime - duration * .45f);
                Call(art, "Update");
                Require((float)Get(art, "revealProgress") is > .3f and < .65f && ticks == 1 && completed == 0,
                    "An intermediate wheel step ticks without settling.");
                Capture(fixture, directory, prefix + "rolling-art.png", view, art.rectTransform);
                Call(art, "FinishOpening");
                Call(art, "FinishOpening");
                Require(completed == 1 && (float)Get(art, "revealProgress") == 1 && ProfileStore.Load().Artifacts.Items.Last().Id == item.Id,
                    "Repeated skips complete once and preserve the saved item.");

                // A restored overflow reward records its dust amount in its pending receipt.
                const int dust = 10;
                fixture.Save.Artifacts.Dust += dust;
                fixture.Save.Purchases.Add("artifact-reveal:dust:" + fixture.Save.Artifacts.DropSequence + ":" + dust);
                int balance = fixture.Save.Artifacts.Dust;
                art = OpenScreen();
                ExplorerButton(fixture, "Otvoriť truhlicu").onClick.Invoke();
                fixture.Layout();
                Require(Get(art, "artifact") == null && ProfileStore.Load().Artifacts.Dust == balance &&
                    fixture.Body.GetComponentsInChildren<Text>().Any(label => label.text == "+" + dust + " prachu"),
                    "The dust emblem and caption match the receipt without crediting it again.");
                Capture(fixture, directory, prefix + "dust.png", view);
            }
            Debug.Log("NUMERION_CHEST_REEL_PREVIEW_PASSED: " + checks + " checks, eight PNGs in " + directory);
        }

        public static void RunExplorerChest()
        {
            if (!Environment.GetCommandLineArgs().Contains("-lumen-profile-directory") ||
                File.Exists(ProfileStore.SavePath) || File.Exists(ProfileStore.SavePath + ".backup"))
                throw new InvalidOperationException("Explorer chest validation needs a new -lumen-profile-directory.");
            checks = 0;
            var rarities = Enumerable.Range(0, 100).Select(ArtifactRules.ExplorerChestRarity).ToArray();
            Require(rarities.Count(rarity => rarity == 1) == ArtifactRules.ExplorerChestCommonChance &&
                rarities.Count(rarity => rarity == 2) == ArtifactRules.ExplorerChestRareChance &&
                rarities.Count(rarity => rarity == 3) == ArtifactRules.ExplorerChestEpicChance,
                "Each displayed loot probability matches the actual 100-outcome table.");
            CheckExplorerChestCore();

            using var fixture = new Fixture();
            fixture.Viewport(new Vector2(390, 796), 1, true);
            fixture.Save.Profile.Progress.Coins = ArtifactRules.ExplorerChestCost;
            fixture.Save.Options.ReduceMotion = true;
            var player = (GameObject)Get(fixture.Game, "offline");
            player.transform.position = AcademyWorld.EmoteShopEntrance + Vector3.forward * 15;
            fixture.Hud.ShowAcademyShop();
            fixture.Layout();
            fixture.InvokeNavigation(ExplorerButton(fixture, "Truhlice"));
            fixture.Layout();
            var buy = ExplorerButton(fixture, "Kúpiť · 90 mincí");
            Require(!buy.interactable && ExplorerButton(fixture, "Obchod na mape").interactable,
                "A distant visitor can preview the box and locate the market, but cannot buy it.");
            buy.onClick.Invoke();
            Require(fixture.Save.Profile.Progress.Coins == 90 && fixture.Save.Artifacts.Items.Count == 0,
                "A disabled remote purchase leaves the save untouched.");

            player.transform.position = AcademyWorld.EmoteShopEntrance;
            fixture.Clear();
            fixture.Hud.ShowAcademyShopFromStation();
            fixture.Layout();
            fixture.InvokeNavigation(ExplorerButton(fixture, "Truhlice"));
            fixture.Layout();
            buy = ExplorerButton(fixture, "Kúpiť · 90 mincí");
            Require(buy.interactable && ((RectTransform)buy.transform).rect.height >= 43.5f,
                "The physical market accepts the exact balance and the touch button stays at least 44 CSS pixels.");
            buy.onClick.Invoke();
            Require(Caption(buy) == "Potvrdiť nákup · 90 mincí" && fixture.Save.Profile.Progress.Coins == 90,
                "The visible confirmation shows the full price before charging coins.");
            ExplorerButton(fixture, "Zrušiť").onClick.Invoke();
            Require(Caption(buy) == "Kúpiť · 90 mincí" && fixture.Save.Profile.Progress.Coins == 90 &&
                fixture.Save.Purchases.Count == 0, "Cancel consumes no coins and makes no reward receipt.");
            buy.onClick.Invoke();
            fixture.InvokeNavigation(buy);
            fixture.Layout();
            Require(ExplorerButton(fixture, "Otvoriť truhlicu").interactable, "The actual confirmation leads to the purchased opening.");

            var saved = ProfileStore.Load();
            var prize = saved.Artifacts.Items.Single();
            Require(saved.Profile.Progress.Coins == 0 && saved.Artifacts.Dust == 2 && saved.Artifacts.ClaimedKeys.Count == 1 &&
                saved.Artifacts.PityEpic == 0 && saved.Artifacts.PityLegendary == 0 &&
                saved.Purchases.Single() == "artifact-reveal:market:" + prize.Id,
                "The exact paid award, debit and unopened receipt persist in one save without changing study pity.");
            Property(fixture.Game, "Save", saved);
            fixture.Clear();
            fixture.Hud.ShowArtifacts();
            fixture.Layout();
            Require(!fixture.Body.GetComponentsInChildren<Text>().Any(label => label.text.Contains(ArtifactRules.Name(prize))),
                "The paid item stays hidden in the gear list until its chest is opened.");
            fixture.InvokeNavigation(ExplorerButton(fixture, "Pozrieť truhlicu"));
            fixture.Layout();
            ExplorerButton(fixture, "Otvoriť truhlicu").onClick.Invoke();
            fixture.Layout();
            Require(fixture.Body.GetComponentsInChildren<Text>().Any(label => label.text == ArtifactRules.SetName(prize.Set)) &&
                fixture.Body.GetComponentsInChildren<Text>().Any(label =>
                    label.text == ArtifactRules.RarityName(prize.Rarity) + " · " + ArtifactRules.SlotName(prize.Slot)),
                "The reveal displays the purchased item from the original save.");
            var opened = ProfileStore.Load();
            Require(opened.Purchases.Count == 0 && opened.Artifacts.Items.Single().Id == prize.Id &&
                opened.Artifacts.Dust == 2 && opened.Profile.Progress.Coins == 0,
                "Opening acknowledges one receipt and cannot debit coins or roll a second item.");
            Debug.Log("NUMERION_EXPLORER_CHEST_PASSED: " + checks + " checks for exact odds, local merchant, confirmation, persistence and reveal.");
        }

        private static Button ExplorerButton(Fixture fixture, string caption) =>
            fixture.Body.GetComponentsInChildren<Button>().Single(button => Caption(button) == caption);

        private static void CheckExplorerChestCore()
        {
            var inventory = new ArtifactInventory();
            var progress = new PlayerProgress { Coins = ArtifactRules.ExplorerChestCost - 1 };
            var receipt = Guid.Parse("d9d31936698242e5bbba78fc6dead0fa");
            Require(ArtifactRules.BuyExplorerChest(inventory, progress, receipt, out var noPrize) ==
                ArtifactChestPurchase.InsufficientCoins && noPrize == null && progress.Coins == 89 && inventory.Items.Count == 0,
                "Insufficient funds leave the purse and gear intact.");
            progress.Coins = ArtifactRules.ExplorerChestCost * 2;
            Require(ArtifactRules.BuyExplorerChest(inventory, progress, receipt, out var first) == ArtifactChestPurchase.Success &&
                first.Item != null && progress.Coins == 90 && inventory.Items.Count == 1,
                "A successful sale reserves one specific item and debits one price.");
            Require(ArtifactRules.BuyExplorerChest(inventory, progress, receipt, out var repeated) ==
                ArtifactChestPurchase.AlreadyBought && repeated == null && progress.Coins == 90 && inventory.Items.Count == 1,
                "A repeated transaction identifier cannot spend or roll twice.");
            for (int i = 1; i < ArtifactRules.MaximumItems; i++)
                inventory.Items.Add(new ArtifactItem { Id = "test-full-" + i, Rarity = 4 });
            Require(ArtifactRules.BuyExplorerChest(inventory, progress, Guid.NewGuid(), out _) ==
                ArtifactChestPurchase.InventoryFull && progress.Coins == 90, "The market keeps the purse intact when gear is full.");
            ArtifactRules.RewardCorrect(inventory, "question:held-explorer-chest", Subject.Mathematics, 7, new[] { first.Item.Id });
            Require(inventory.Items.Any(item => item.Id == first.Item.Id), "Earning a reward at capacity cannot recycle an unopened paid item.");
        }

        [MenuItem("Numerion/Validate Simple UI")]
        public static void RunDistrictLibrary()
        {
            using var fixture = new Fixture();
            var entry = new GameObject("Library interaction").AddComponent<InteractiveStation>();
            entry.transform.SetParent(fixture.Root.transform, false);
            Property(fixture.Game, "Target", entry);
            foreach (int grade in new[] { 7, 8, 9 })
            {
                fixture.Save.Profile.Grade = grade;
                fixture.Viewport(new Vector2(390,796), 1, true);
                entry.Id = "study-library"; entry.Mode = "study";
                fixture.Game.Interact();
                Require(fixture.Hud.FeaturePanel == "school-study", "The central lectern opens all school subjects.");
                var search = fixture.Body.GetComponentsInChildren<Button>().Single(b => Caption(b) == "Hľadať kapitolu");
                fixture.InvokeNavigation(search);
                var input = fixture.Body.GetComponentInChildren<InputField>();
                input.text = "CHEMIA";
                var matches = fixture.Body.GetComponentsInChildren<Button>();
                var expected = fixture.Game.LessonsFor(grade, Subject.Chemistry).Select(l => l.Title).ToArray();
                Require(matches.Length > 0 && matches.Select(Caption).SequenceEqual(expected),
                    "Searching without accents returns only chemistry books for the selected grade.");
                fixture.InvokeNavigation(matches[0]);
                Require(fixture.Hud.FeaturePanel == "lesson", "A search result opens a readable chapter.");
                fixture.InvokeNavigation((Button)Get(fixture.Hud, "modalClose"));
                input = fixture.Body.GetComponentInChildren<InputField>();
                Require(input.text == "CHEMIA", "Closing a chapter restores its catalogue query.");
                input.text = "xyzzzz";
                Require(fixture.Body.GetComponentsInChildren<Button>().Length == 0, "An empty result hides earlier matches.");
                fixture.Clear();
                entry.Mode = "study-subject";
                foreach (var slug in AcademyWorld.SchoolSubjectSlugs)
                {
                    entry.Subject = slug;
                    fixture.Game.Interact();
                    if (slug == "math")
                        Require(fixture.Hud.FeaturePanel == "study", "The math shelf opens math topics.");
                    else
                    {
                        CurriculumLabels.TrySchoolTopic(slug, out var topic);
                        var titles = fixture.Body.GetComponentsInChildren<Button>().Select(Caption).ToArray();
                        Require(fixture.Hud.FeaturePanel == "study-topic" && fixture.Game.LessonsFor(grade,topic).All(book => titles.Contains(book.Title)),
                            "The district shelf opens its own grade-appropriate chapters: " + slug);
                    }
                    fixture.Clear();
                }
                entry.Mode = "challenge"; entry.Subject = "physics";
                var active = fixture.Game.StudyTestsFor(Subject.Physics).CreateTest(fixture.Save.Profile, Subject.Physics, 71, 6);
                fixture.Save.ActiveStudyTest = active;
                fixture.Game.Interact();
                Require(fixture.Hud.FeaturePanel == "study-test" && fixture.Save.ActiveStudyTest == active,
                    "Returning to a district exam resumes the original set of questions.");
                fixture.Save.ActiveStudyTest = null;
                fixture.Clear();
            }
            Debug.Log("NUMERION_LIBRARY_VERIFIED: central catalogue, six district shelves and chapter return for grades 7, 8 and 9.");
        }

        public static void RunRaceLicence()
        {
            using var f = new Fixture();
            f.Viewport(new Vector2(390, 796), 1, true);
            var actor = (GameObject)Get(f.Game, "offline");
            Set(f.Game, "offlineController", actor.AddComponent<CharacterController>());
            bool Has(string text) => f.Body.GetComponentsInChildren<Text>().Any(label => label.text == text);
            int track = f.Game.SelectedTrack.Index;
            Require(RaceTracks.Count == RaceMementos.LicenceMaxLevel, "The licence covers the current courses.");
            f.Hud.ShowRaceHub();
            f.Layout();
            Require(Has("Jazdecká licencia 0/4 · Nováčik") &&
                Has("Dokonči okruh bez pečate, napr. " + RaceTracks.Get(0).Name + "."),
                "A new driver sees both the licence and a course to try in the actual race menu.");
            f.Clear();
            RaceMementos.TryAward(f.Save.Purchases, track, 1);
            Set(f.Game, "justAwardedRaceMemento", track);
            f.Hud.ShowRaceResult(100, 48, false);
            Require(Has("Nový stupeň licencie 1/4 · Jazdec"), "First finish shows the licence promotion.");
            f.Clear();
            Set(f.Game, "justAwardedRaceId", "another-race");
            f.Hud.ShowRaceResult(100, 48, false);
            Require(!Has("Nový stupeň licencie 1/4 · Jazdec"), "A previous online result cannot promote a solo run.");
            f.Clear();
            Set(f.Game, "justAwardedRaceMemento", -1);
            f.Hud.ShowRaceResult(95, 45, true);
            Require(!Has("Nový stupeň licencie 1/4 · Jazdec"), "A better repeat finish shows the record without promotion.");
            Debug.Log("NUMERION_RACE_LICENCE_UI_PASSED");
        }

        public static void Run()
        {
            RunRaceLicence();
            RunDistrictLibrary();
            checks=0;var errors=new List<string>();
            Application.LogCallback capture=(message,stack,type)=>{if(type==LogType.Error||type==LogType.Exception||type==LogType.Assert)errors.Add(message);};
            Application.logMessageReceived+=capture;
            try
            {
                using(var fixture=new Fixture())
                foreach(var view in new[]{new Vector2(1280,720),new Vector2(320,520),new Vector2(390,796),new Vector2(844,342)})
                foreach(float scale in new[]{.85f,1f,1.2f})
                {
                    fixture.Viewport(view,scale,view.x<1000);
                    fixture.Clear();fixture.Hud.ShowTitle();fixture.Layout();
                    var title=fixture.Body.GetComponentsInChildren<Button>();var captions=title.Select(Caption).ToArray();
                    Require(title.Length==3&&captions.Contains("Pokračovať")&&captions.Contains("Postava")&&captions.Contains("Nastavenia"),"Three clear title actions remain reachable.");
                    foreach(var b in title)Require(b.GetComponent<RectTransform>().rect.height*scale>=43.5f,"Title keeps44CSS actions.");
                    fixture.Clear(); fixture.Hud.ShowFirstPlayer(); fixture.Layout();
                    var firstPlayerActions = fixture.Body.GetComponentsInChildren<Button>();
                    Require(fixture.Body.GetComponentsInChildren<InputField>().Length == 1
                        && firstPlayerActions.Select(Caption).SequenceEqual(new[] { "7.", "8.", "9.", "Vstúpiť do akadémie" }),
                        "First setup shows only name, the three grades and one way into the tutorial.");
                    foreach (var button in firstPlayerActions)
                        Require(button.GetComponent<RectTransform>().rect.height * scale >= 43.5f, "First setup keeps 44 CSS px targets.");
                    fixture.Clear();fixture.Save.Tutorial.Active=false;fixture.RefreshHud();
                    foreach(string field in new[]{"hudBrand","hudControls","hudQuickbar","hudChat"})
                        Require(!((RectTransform)Get(fixture.Hud,field)).gameObject.activeInHierarchy,"Quiet solo HUD hides"+field);
                    var goal=(RectTransform)Get(fixture.Hud,"hudQuest");var menu=(RectTransform)Get(fixture.Hud,"hudMenu");
                    var map=(RectTransform)Get(fixture.Hud,"hudMinimap");var progress=(RectTransform)Get(fixture.Hud,"hudStats");
                    var wallet = (RectTransform)Get(fixture.Hud, "hudWallet");
                    var shortcuts = (RectTransform)Get(fixture.Hud, "hudAdventureActions");
                    var hudWidgets = new[] { goal, menu, map, progress, wallet, shortcuts };
                    foreach (var widget in hudWidgets)
                    {
                        Require(widget.gameObject.activeInHierarchy, $"{widget.name} remains visible in exploration.");
                        var rootRect = ((RectTransform)Get(fixture.Hud,"hudRoot")).rect;
                        var bounds = RectTransformUtility.CalculateRelativeRectTransformBounds((RectTransform)Get(fixture.Hud,"hudRoot"), widget);
                        Require(rootRect.Contains(bounds.min) && rootRect.Contains(bounds.max), $"{widget.name} stays inside the safe region.");
                        foreach (var other in hudWidgets)
                            if (widget != other) Require(!Overlap(widget, other), $"{widget.name} avoids {other.name} at {view} @ {scale}.");
                    }
                    int visibleLabels = hudWidgets.SelectMany(widget => widget.GetComponentsInChildren<Text>())
                        .Count(label => !string.IsNullOrWhiteSpace(label.text));
                    bool wideShortcutStrip = view.x >= 1000;
                    Require(visibleLabels <= (wideShortcutStrip ? 12 : 10),
                        "The default solo HUD keeps one concise label per action and progress amounts.");
                    Require(menu.rect.height*scale>=43.5f,"World menu remains a44CSS target.");
                    Require(map.rect.height*scale>=43.5f&&map.GetComponent<Button>().interactable,"The actual minimap meets the physical touch target.");
                    CheckAdventureActions(fixture, wallet, shortcuts, scale, wideShortcutStrip);
                    Set(fixture.Hud, "mapDestination", (Vector3?)new Vector3(30, 11, 40));
                    fixture.RefreshHud();
                    var distance = (Text)Get(fixture.Hud, "status");
                    Require(distance.gameObject.activeInHierarchy && distance.text == "50 m"
                        && !hudWidgets.Where(widget => widget != goal).Any(widget => Overlap(goal, widget)),
                        "A real pinned destination displays metres and fits with the other HUD elements.");
                    Set(fixture.Hud, "mapDestination", null);
                    fixture.RefreshHud();
                    Require(!distance.gameObject.activeInHierarchy, "Removing the map pin hides its distance.");
                    fixture.Save.Profile.Progress.XP = 183; fixture.RefreshHud();
                    Require(((Text)Get(fixture.Hud,"xp")).text=="33/150 XP"&&Mathf.Abs(((Image)Get(fixture.Hud,"xpFill")).fillAmount-.22f)<.001f
                        &&((Text)Get(fixture.Hud,"level")).text=="ÚR. 2","XP and the rank use live profile progression.");
                    fixture.Save.Profile.Progress.XP = 0;
                    fixture.InvokeNavigation(map.GetComponent<Button>());fixture.Layout();
                    Require(fixture.Hud.FeaturePanel=="MAP","The minimap opens the real atlas.");
                    fixture.Clear();fixture.RefreshHud();
                    fixture.InvokeNavigation(goal.GetComponent<Button>());fixture.Layout();
                    Require(fixture.Hud.FeaturePanel=="QUEST-JOURNAL","Selecting the objective opens the real journal.");
                    fixture.Clear();fixture.RefreshHud();
                    var station = new GameObject("UI fixture nearby station").AddComponent<InteractiveStation>();
                    station.transform.SetParent(fixture.Root.transform, false); station.Prompt = "Matematický kvíz";
                    Property(fixture.Game,"Target",station); fixture.RefreshHud();
                    var nearby=(GameObject)Get(fixture.Hud,"targetCard");
                    Require(goal.gameObject.activeInHierarchy && nearby.activeInHierarchy && !Overlap(goal,(RectTransform)nearby.transform),
                        "A nearby interaction and the active goal remain visible in separate rows.");
                    Property(fixture.Game,"Target",null); Object.DestroyImmediate(station.gameObject);
                    fixture.Save.Tutorial.Active=true;fixture.RefreshHud();
                    var guide=(RectTransform)Get(fixture.Hud,"hudGuide");
                    Require(guide.gameObject.activeInHierarchy&&!goal.gameObject.activeInHierarchy,"Tutorial replaces the current goal rather than stacking another goal.");
                    Require(!hudWidgets.Where(widget => widget != goal && widget.gameObject.activeInHierarchy)
                        .Any(widget => Overlap(guide, widget)), "The current tutorial instruction stays clear of the atlas, wallet and quick controls.");
                    Require(guide.GetComponentsInChildren<Button>().Length == 0,
                        "First movement lesson is taught in-world, without a competing action button.");
                    Call(fixture.Hud,"ShowMenuGroup",0); fixture.Layout();
                    var worldActions = fixture.Body.GetComponentsInChildren<Button>().Select(Caption).ToArray();
                    Require(Array.IndexOf(worldActions,"Idem sa prejsť") < Array.IndexOf(worldActions,"Mapa")
                        && worldActions.Contains("Idem sa prejsť") && worldActions.Any(action => action.StartsWith("Denník úloh", StringComparison.Ordinal))
                        && worldActions.Contains("Preteky") && !worldActions.Contains("Späť do sveta"),
                        "The current guide action leads the world menu, with race and journal available and no duplicate close button.");
                    fixture.Save.Tutorial.Active=false;
                    CheckStudy(fixture,scale,view);
                    Require(fixture.Save.Profile.Progress.Coins==0&&fixture.Save.Profile.Progress.XP==0,"UI inspection never awards learning progression.");
                }
                Require(errors.Count==0,"No actual Unity errors:"+string.Join(" | ",errors));
                Debug.Log("NUMERION_SIMPLE_UI_PASSED: "+checks+" production title/adventure HUD/tutorial/study checks at four viewports and three scales; live coins and XP, map and objectives, real shortcuts, 44CSS actions and reachable study content. Headless layout evidence; no GPU/browser/device claim.");
            }
            finally{Application.logMessageReceived-=capture;}
        }

        private static void CheckAdventureActions(Fixture fixture, RectTransform wallet, RectTransform shortcuts,
            float scale, bool wideShortcutStrip)
        {
            var balance = (Text)Get(fixture.Hud, "adventureCoins");
            Require(balance && balance.transform.IsChildOf(wallet) && balance.gameObject.activeInHierarchy,
                "The exploration wallet visibly contains the profile coin balance.");
            Require(wallet.GetComponentsInChildren<Text>().Any(label => label.text == "Mince"),
                "The wallet identifies the amount as coins.");
            foreach (int coins in new[] { 0, 1234, 1171, 0 })
            {
                fixture.Save.Profile.Progress.Coins = coins;
                fixture.RefreshHud();
                string digits = string.Concat(balance.text.Where(char.IsDigit));
                Require(digits == coins.ToString() && balance.preferredWidth <= balance.rectTransform.rect.width + .5f,
                    "The wallet shows the full current balance after a credit or debit: " + balance.text);
            }

            var buttons = shortcuts.GetComponentsInChildren<Button>();
            var routes = new[]
            {
                (Name: "Príbeh", Heading: "Príbeh Akadémie"),
                (Name: "Obchod", Heading: "Obchod akadémie"),
                (Name: "Spoločníci", Heading: "Spoločníci"),
                (Name: "Postava", Heading: "Tvoja postava"),
                (Name: "Učivo", Heading: "Knižnica akadémie"),
                (Name: "Výbava", Heading: "Artefakty vedomostí")
            };
            int available = wideShortcutStrip ? routes.Length : 4;
            Require(buttons.Length == available,
                "Exploration exposes six actions on wide desktop and four on compact or touch layouts.");
            foreach (var route in routes.Take(available))
            {
                var button = buttons.Single(action => action.name.EndsWith(route.Name, StringComparison.Ordinal));
                var rect = button.GetComponent<RectTransform>();
                Require(button.interactable && rect.rect.width * scale >= 43.5f && rect.rect.height * scale >= 43.5f,
                    "Each shortcut has a real touch-sized action: " + route.Name);
                var caption = button.GetComponentInChildren<Text>();
                Require(caption && caption.preferredWidth <= caption.rectTransform.rect.width + .5f
                    && caption.preferredHeight <= caption.rectTransform.rect.height + .5f,
                    $"Each destination caption is fully readable: {route.Name}, scale {scale}, "
                    + $"preferred {caption?.preferredWidth}×{caption?.preferredHeight}, slot {caption?.rectTransform.rect.size}.");
                fixture.InvokeNavigation(button);
                fixture.Layout();
                string heading = ((Text)Get(fixture.Hud, "modalHeading")).text;
                Require(heading.StartsWith(route.Heading, StringComparison.OrdinalIgnoreCase),
                    "Selecting " + route.Name + " opens its actual screen: " + heading);
                fixture.Clear();
                fixture.RefreshHud();
            }
        }

        [MenuItem("Numerion/Capture Simple UI Proof")]
        public static void CaptureAll()
        {
            if(GraphicsSettings.currentRenderPipeline!=null||SystemInfo.graphicsDeviceType==GraphicsDeviceType.Null)
                throw new InvalidOperationException("Use the built-in Web projection with a real GPU and omit -nographics.");
            string directory=Path.GetFullPath(Path.Combine(Application.dataPath,"../Artifacts/simple-ui-proof"));
            string[] args=Environment.GetCommandLineArgs();for(int i=0;i+1<args.Length;i++)if(args[i]=="-numerionUiProofDir")directory=Path.GetFullPath(args[i+1]);
            Directory.CreateDirectory(directory);var captures=new List<string>();
            using(var fixture=new Fixture())
            foreach(var view in new[]{new Vector2(1280,720),new Vector2(390,796),new Vector2(844,342)})
            {
                fixture.Viewport(view,1,view.x<1000);
                string prefix=((int)view.x)+"x"+((int)view.y)+"-";
                fixture.Clear();fixture.Hud.ShowTitle();fixture.Layout();Capture(fixture,directory,prefix+"title.png",view);captures.Add(prefix+"title.png");
                fixture.Clear();fixture.Save.Tutorial.Active=false;fixture.RefreshHud();Capture(fixture,directory,prefix+"hud.png",view);captures.Add(prefix+"hud.png");
                fixture.Clear();Call(fixture.Hud,"ShowMenu");fixture.Layout();Capture(fixture,directory,prefix+"menu.png",view);captures.Add(prefix+"menu.png");
                fixture.Clear();fixture.Hud.ShowQuestion(fixture.Catalog.Questions.OrderByDescending(q=>q.Prompt.Length).First());fixture.Layout();Capture(fixture,directory,prefix+"question.png",view);captures.Add(prefix+"question.png");
                fixture.Clear();fixture.Hud.ShowStudy();fixture.Layout();Capture(fixture,directory,prefix+"study.png",view);captures.Add(prefix+"study.png");
                fixture.Clear();Call(fixture.Hud,"ShowStudyTopic",fixture.Catalog.Sections[0].Subject);fixture.Layout();Capture(fixture,directory,prefix+"study-topic.png",view);captures.Add(prefix+"study-topic.png");
            }
            string report="{\n  \"scope\":\"Actual production uGUI builders rendered by Unity Editor GPU on a world-space canvas; synthetic local profile, no game world, not browser or physical-device evidence\",\n  \"engine\":\""+Application.unityVersion+"\",\n  \"graphics\":\""+SystemInfo.graphicsDeviceType+"\",\n  \"frames\":"+captures.Count+",\n  \"files\":["+string.Join(",",captures.Select(f=>"\""+f+"\""))+"]\n}\n";
            File.WriteAllText(Path.Combine(directory,"ui-capture.json"),report);
            Debug.Log("NUMERION_SIMPLE_UI_GPU_PROOF_PASSED: "+captures.Count+" actual UI frames in"+directory);
        }

        private static void CheckStudy(Fixture f,float scale,Vector2 view)
        {
            f.Clear();f.Hud.ShowStudy();f.Layout();
            Require(f.Hud.FeaturePanel=="study"&&((Text)Get(f.Hud,"modalHeading")).text=="Učivo","Study starts with one clear topic index.");
            var buttons=f.Body.GetComponentsInChildren<Button>();
            var grades=Enumerable.Range(7,3).Select(g=>buttons.Single(b=>b.name=="Study grade "+g&&Caption(b)==g+".")).ToArray();
            Require(f.Body.GetComponentsInChildren<Text>().Single(t=>t.name=="Selected study grade").text.Contains(CurriculumLabels.Grade(f.Save.Profile.Grade)),
                "The compact selector shows the actual selected grade above the row.");
            var row=grades[0].transform.parent.GetComponent<RectTransform>();
            Require(grades.All(b=>b.transform.parent==row),"Grade selectors share one row.");
            foreach(var a in grades)
            {
                var rect=a.GetComponent<RectTransform>();
                Require(Mathf.Abs(rect.anchoredPosition.y-grades[0].GetComponent<RectTransform>().anchoredPosition.y)<1,"Grade selectors stay horizontal at"+view+" scale"+scale);
                var caption=a.GetComponentInChildren<Text>();
                Require(caption.preferredWidth<=caption.rectTransform.rect.width+.5f,"Each grade number fits inside its touch target.");
                foreach(var b in grades)if(a!=b)Require(!Overlap(rect,b.GetComponent<RectTransform>()),"Grade selectors do not overlap.");
            }
            var topics=buttons.Where(b=>f.Catalog.Sections.Any(s=>s.Name==Caption(b))).ToArray();
            Require(topics.Length==f.Catalog.Sections.Count&&f.Catalog.Sections.All(s=>topics.Count(b=>Caption(b)==s.Name)==1),"Every actual catalog topic appears exactly once.");
            int extra=buttons.Except(grades).Except(topics).Count();
            Require(extra==(f.Save.ActiveStudyTest==null?0:1),"Only an existing test adds a resume action to the topic index.");
            CheckReachable(f,scale,"study index "+view);
            foreach(var section in f.Catalog.Sections)
            {
                f.Clear();f.Hud.ShowStudy();f.Layout();
                var link=f.Body.GetComponentsInChildren<Button>().Single(b=>Caption(b)==section.Name);
                f.InvokeNavigation(link);f.Layout();
                Require(f.Hud.FeaturePanel=="study-topic"&&((Text)Get(f.Hud,"modalHeading")).text==section.Name,"Actual topic callback opens the selected subject:"+section.Name);
                var actions=f.Body.GetComponentsInChildren<Button>().Select(Caption).ToArray();
                Require(actions.Contains("Test")&&actions.Contains("Precvičovať"),"Selected subject keeps test and practice actions.");
                var lessons=f.Game.LessonsFor(f.Save.Profile.Grade,section.Subject);
                Require(lessons.All(lesson=>actions.Contains(lesson.Title)),"Textbook links name the actual chapters.");
                Require(!f.Body.GetComponentsInChildren<Text>().Any(t=>f.Catalog.Sections.Any(s=>s.Subject!=section.Subject&&t.text==s.Name)),"Selected topic does not stack unrelated subject panels.");
                CheckReachable(f,scale,"study topic "+section.Name+" "+view);
                Require(f.Save.Profile.Progress.Coins==0&&f.Save.Profile.Progress.XP==0&&f.Save.ActiveStudyTest==null,"Topic navigation does not answer a question,start a test or award progression.");
            }
            CheckTextbook(f,scale,view);
        }

        private static void CheckTextbook(Fixture f,float scale,Vector2 viewport)
        {
            var subject = f.Catalog.Sections[0].Subject;
            var lesson = f.Game.LessonsFor(f.Save.Profile.Grade, subject).First();
            var pages = LessonBook.Create(lesson, f.Catalog.Questions);
            f.Clear();
            Call(f.Hud, "ShowStudyTopic", subject);
            f.Layout();
            var chapter = f.Body.GetComponentsInChildren<Button>().Single(button => Caption(button) == lesson.Title);
            f.InvokeNavigation(chapter);
            f.Layout();

            var panel = (RectTransform)Get(f.Hud, "modalPanel");
            var controls = panel.Find("Textbook page controls");
            var number = controls.GetComponentsInChildren<Text>().Single(text => text.name == "Textbook page number");
            var previous = controls.Find("Textbook previous page").GetComponent<Button>();
            var contents = controls.Find("Textbook contents toggle").GetComponent<Button>();
            var next = controls.Find("Textbook next page").GetComponent<Button>();
            Require(f.Hud.FeaturePanel == "lesson" && number.text == "1 / " + pages.Length,
                "Chapter link opens the first page of a real book.");
            Require(f.Body.GetComponentInParent<LumenScrollRect>().viewport.rect.height * scale >= 44,
                "Book can scroll on " + viewport + " at " + scale);
            foreach (var button in new[] { previous, contents, next })
                Require(((RectTransform)button.transform).rect.height * scale >= 43.5f,
                    "Every pinned book control still has a 44CSS touch target.");
            Require(!previous.interactable && next.interactable, "The first page exposes only available paging directions.");
            next.onClick.Invoke();
            f.Layout();
            Require(number.text == "2 / " + pages.Length, "Next page reads the next real page.");

            contents.onClick.Invoke();
            f.Layout();
            var chapterIndex = f.Body.Find("Textbook contents");
            Require(chapterIndex.gameObject.activeInHierarchy && !previous.interactable && !next.interactable,
                "Chapter contents keeps its own controls while hiding paging directions.");
            CheckReachable(f,scale,"book index "+viewport);
            contents.onClick.Invoke();
            Require(number.text == "2 / " + pages.Length, "Closing contents preserves the current page.");

            contents.onClick.Invoke();
            int exercise = Array.FindIndex(pages, page => page.Options.Length > 0);
            if (lesson.Id == "lesson-g7-s0")
            {
                int example = Array.FindIndex(pages, page => page.Label == "Riešený príklad" && page.Text.StartsWith("1/3 + 1/6\n"));
                Require(example >= 0, "The seventh-grade chapter contains the illustrated addition example.");
                chapterIndex.Find("Textbook section " + example).GetComponent<Button>().onClick.Invoke();
                f.Layout();
                var strip = f.Body.GetComponentsInChildren<Image>().Single(image => image.name == "Six equal parts");
                var pieces = strip.GetComponentsInChildren<Image>().Where(image => image.name.StartsWith("Sixth ")).ToArray();
                var advance = f.Body.GetComponentsInChildren<Button>().Single(button => Caption(button) == "Ďalší krok");
                Require(pieces.Length == 6 && pieces.All(piece => piece.color == pieces[5].color), "A whole has six equal unmarked parts.");
                advance.onClick.Invoke();
                Require(pieces.Count(piece => piece.color != pieces[5].color) == 2, "One third covers two sixths.");
                advance.onClick.Invoke();
                Require(pieces.Count(piece => piece.color != pieces[5].color) == 3 && pieces[2].color != pieces[1].color,
                    "Adding a sixth shows the third piece in a separate color.");
                advance.onClick.Invoke();
                Require(pieces.All(piece => piece.color == pieces[5].color), "The illustration resets without changing the page.");
                foreach (string suffix in new[] { "one", "two", "three" })
                    Require(Resources.Load<AudioClip>("Audio/lesson-sixths-" + suffix)?.length > 1, "Recorded Slovak narration is present.");
                contents.onClick.Invoke();
            }
            Require(exercise >= 0, "A curriculum chapter has an active exercise.");
            chapterIndex.Find("Textbook section " + exercise).GetComponent<Button>().onClick.Invoke();
            f.Layout();
            Require(!chapterIndex.gameObject.activeInHierarchy && number.text == (exercise + 1) + " / " + pages.Length,
                "Index jumps straight to the chapter's practice.");
            var options = f.Body.GetComponentsInChildren<Button>();
            Require(options.Length == pages[exercise].Options.Length, "Practice shows the exercise options before feedback.");
            var wrong = (pages[exercise].CorrectOption + 1) % options.Length;
            options[wrong].onClick.Invoke();
            f.Layout();
            Require(options.All(b => !b.interactable), "An incorrect chapter answer exposes feedback.");
            var retry = f.Body.GetComponentsInChildren<Button>().Single(b => Caption(b) == "Skúsiť úlohu znova");
            retry.onClick.Invoke();
            f.Layout();
            Require(options.All(b => b.interactable) && !retry.gameObject.activeInHierarchy,
                "A pupil can answer again on the same textbook page.");
            options[pages[exercise].CorrectOption].onClick.Invoke();
            f.Layout();
            Require(!options.Any(button => button.interactable)
                && f.Body.GetComponentsInChildren<Text>().Any(text => text.text.StartsWith("Správne.", StringComparison.Ordinal)),
                "An in-book answer reveals its worked feedback and is locked.");
            CheckReachable(f,scale,"book practice "+viewport);

            while (next.interactable) next.onClick.Invoke();
            f.Layout();
            Require(number.text == pages.Length + " / " + pages.Length && f.Body.Find("Chapter study actions").gameObject.activeInHierarchy,
                "The final page links to practice and the graded test.");
            f.InvokeNavigation((Button)Get(f.Hud, "modalClose"));
            Require(f.Hud.FeaturePanel == "study-topic", "Reader back returns to the subject.");
        }

        public static void RunStudyCorrection()
        {
            using var f = new Fixture();
            f.Viewport(new Vector2(390, 796), 1, true);
            void Click(string caption)
            {
                f.Layout();
                f.InvokeNavigation(f.Body.GetComponentsInChildren<Button>().Single(b => Caption(b) == caption));
            }
            void Answer(int option)
            {
                f.Layout();
                f.InvokeNavigation(f.Body.GetComponentsInChildren<Button>().Single(b => b.name == "Answer " + (char)('A' + option)));
            }
            var editable = LessonAuthoringFile.ReadCurriculum(LessonAuthoringFile.ReadLessons());
            foreach (var chapter in AcademyStoryRules.Chapters.TakeWhile(item => item != AcademyStoryRules.FirstGuardian))
                f.Save.Purchases.Add(chapter.Receipt);
            foreach (var trial in new[] {
                (7, Subject.Mathematics, "g7-s0-strazcova-nadrz", "Preskúmať vodnú komoru"),
                (8, Subject.Nature, "g8-s2-vahy-v-brane", "Vyvážiť zámok brány"),
                (9, Subject.History, "g9-s3-lano-nad-roklinou", "Zamerať lanovku") })
            {
                f.Save.Profile.Grade = trial.Item1;
                var authored = editable.LessonsFor(trial.Item1, trial.Item2).Single(l => l.Id == "lesson-" + trial.Item3);
                var example = editable.Catalog.Find("math-" + trial.Item3 + "-1");
                Require(example != null, "The teacher's editable catalog has the guardian field exercise.");
                f.Clear();
                Call(f.Hud, "ShowAcademyStoryChapter", AcademyStoryRules.FirstGuardian);
                Click(trial.Item4);
                Click("Postup v učebnici");
                Require(f.Body.GetComponentsInChildren<Text>().Any(label => label.text == authored.Title),
                    "A guardian clue opens its matching editable book for grade " + trial.Item1);
                f.InvokeNavigation((Button)Get(f.Hud, "modalClose"));
                Answer(example.CorrectOption);
                Require(f.Body.GetComponentsInChildren<Button>().Any(button => Caption(button) == "Stretnúť Strážcu"),
                    "Solving the field challenge exposes the first guardian encounter.");
            }
            f.Clear();
            f.Save.Profile.Grade = 8;
            var missed = f.Catalog.Find("math-g8-s2-vahy-v-brane-1");
            var transfer = f.Catalog.Find("math-g8-s2-vahy-v-brane-2");
            bool returned = false;
            Call(f.Hud, "ShowStudyCorrection", missed, new[] { missed.Id }, (Action)(() => returned = true));
            Answer((missed.CorrectOption + 1) % 4);
            Click("Skúsiť úlohu znova");
            Answer(missed.CorrectOption);
            Click("Skúsiť novú úlohu");
            Require(f.Body.GetComponentsInChildren<Text>().Any(t => t.name == "Question prompt" && t.text == transfer.Prompt),
                "Correction offers the other unasked exercise from the same grade and authored chapter.");
            Answer(transfer.CorrectOption);
            Click("Späť na rozbor");
            Require(returned && f.Save.Profile.Progress.XP == 0 && f.Save.Profile.Progress.Coins == 0
                && f.Save.ActiveStudyTest == null, "Rehearsal returns to its source without changing the score or test.");
            Debug.Log("NUMERION_STUDY_CORRECTION_PASSED: three teacher-editable guardian trials with book and encounter links, wrong answer, retry, new chapter exercise and return on mobile.");
        }

        private static void CheckReachable(Fixture f,float scale,string context)
        {
            var body=f.Body;var scroll=body.GetComponentInParent<LumenScrollRect>();
            Require(scroll&&scroll.viewport.rect.height*scale>=44,context+" has a useful viewport.");
            foreach(var button in body.GetComponentsInChildren<Button>())
            {
                var rect=button.GetComponent<RectTransform>();var text=button.GetComponentInChildren<Text>();
                Require(rect.rect.height*scale>=43.5f&&rect.rect.width*scale>=43.5f,context+" keeps44CSS targets:"+Caption(button));
                Require(text.preferredHeight<=text.rectTransform.rect.height+1,context+" caption fits:"+Caption(button));
                var bounds=RectTransformUtility.CalculateRelativeRectTransformBounds(body,rect);
                Require(bounds.min.x>=body.rect.xMin-1&&bounds.max.x<=body.rect.xMax+1,context+" has no horizontal overflow.");
                float hidden=Mathf.Max(0,body.rect.height-scroll.viewport.rect.height);
                float offset=Mathf.Clamp(body.rect.yMax-bounds.center.y-scroll.viewport.rect.height*.5f,0,hidden);
                scroll.StopMovement();scroll.verticalNormalizedPosition=hidden>.001f?1-offset/hidden:1;Canvas.ForceUpdateCanvases();
                var visible=RectTransformUtility.CalculateRelativeRectTransformBounds(scroll.viewport,rect);
                Require(visible.min.y>=scroll.viewport.rect.yMin-1&&visible.max.y<=scroll.viewport.rect.yMax+1,context+" scroll reaches:"+Caption(button));
            }
        }

        private static void Capture(Fixture f,string directory,string name,Vector2 view,RectTransform crop=null)
        {
            var cameraOwner=new GameObject("Actual UI proof camera");cameraOwner.hideFlags=HideFlags.DontSave;
            var camera=cameraOwner.AddComponent<Camera>();camera.orthographic=true;camera.orthographicSize=view.y*.5f;camera.transform.position=new Vector3(0,0,-10);
            camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.12f,.16f,.17f);camera.nearClipPlane=.1f;camera.farClipPlane=30;
            if (crop)
            {
                f.Layout();
                var corners = new Vector3[4];
                crop.GetWorldCorners(corners);
                Vector3 midpoint = (corners[0] + corners[2]) * .5f;
                camera.transform.position = new Vector3(midpoint.x, midpoint.y, -10);
                view = new Vector2(Mathf.Max(1, Mathf.RoundToInt(corners[2].x - corners[0].x)),
                    Mathf.Max(1, Mathf.RoundToInt(corners[2].y - corners[0].y)));
                camera.orthographicSize = view.y * .5f;
            }
            var texture=new RenderTexture((int)view.x,(int)view.y,24,RenderTextureFormat.ARGB32);texture.Create();var previous=RenderTexture.active;
            Texture2D read=null;
            try
            {
                camera.targetTexture=texture;f.Layout();Canvas.ForceUpdateCanvases();camera.Render();RenderTexture.active=texture;
                read=new Texture2D(texture.width,texture.height,TextureFormat.RGB24,false);read.ReadPixels(new Rect(0,0,texture.width,texture.height),0,0);read.Apply();
                var pixels=read.GetPixels32();var colours=new HashSet<uint>();foreach(var p in pixels)colours.Add(((uint)p.r<<16)|((uint)p.g<<8)|p.b);
                if(colours.Count<24)throw new InvalidOperationException("GPU UI proof is blank or incomplete:"+name+" colours"+colours.Count);
                File.WriteAllBytes(Path.Combine(directory,name),read.EncodeToPNG());
            }
            finally{camera.targetTexture=null;RenderTexture.active=previous;if(read)Object.DestroyImmediate(read);texture.Release();Object.DestroyImmediate(texture);Object.DestroyImmediate(cameraOwner);}
        }

        private sealed class Fixture:IDisposable
        {
            public readonly GameObject Root;public readonly GameObject CanvasRoot;public readonly LumenHud Hud;
            public readonly LumenGame Game;public readonly GameSave Save;public readonly ContentCatalog Catalog;
            private readonly LumenTouchControls touch,previousTouch;
            public RectTransform Body=>(RectTransform)Get(Hud,"body");
            public Fixture()
            {
                previousTouch=LumenTouchControls.Instance;Root=new GameObject("Simple UI production fixture");Root.hideFlags=HideFlags.DontSave;
                var touchOwner=new GameObject("Proof touch context");touchOwner.transform.SetParent(Root.transform,false);touch=touchOwner.AddComponent<LumenTouchControls>();touch.Initialize(null);
                CanvasRoot=new GameObject("Production UI canvas",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler));CanvasRoot.transform.SetParent(Root.transform,false);
                CanvasRoot.GetComponent<Canvas>().renderMode=RenderMode.WorldSpace;Hud=CanvasRoot.AddComponent<LumenHud>();Set(Hud,"canvas",CanvasRoot.GetComponent<Canvas>());
                var owner=new GameObject("Inactive proof owner");owner.SetActive(false);owner.transform.SetParent(Root.transform,false);Game=owner.AddComponent<LumenGame>();
                Save=new GameSave{HasCreatedProfile=true};ProfileRules.Normalize(Save.Profile);Save.Tutorial.Active=false;
                Catalog=Lumen.Content.UnityCurriculum.Current.Catalog;Property(Game,"Save",Save);Property(Game,"Catalog",Catalog);Property(Game,"Learning",new LearningService(Catalog));Property(Game,"Hud",Hud);Property(Game,"Touch",touch);Property(Game,"Toast","");
                var actor=new GameObject("Proof actor position");actor.transform.SetParent(owner.transform,false);Set(Game,"offline",actor);Set(Hud,"game",Game);touch.Initialize(Game);
                Font font=Resources.Load<Font>("Fonts/BarlowSemiCondensed-Regular")??Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                Set(Hud,"font",font);Set(Hud,"strongFont",Resources.Load<Font>("Fonts/BarlowSemiCondensed-SemiBold")??font);Set(Hud,"headingFont",Get(Hud,"strongFont"));
                Call(Hud,"CreateRoundedSprite");Call(Hud,"BuildHud");
            }
            public void Viewport(Vector2 view,float scale,bool mobile)
            {
                Save.Options.InterfaceScale=scale;Set(Hud,"layoutPreviewSize",view);Set(Hud,"interfaceScale",scale);
                var rect=CanvasRoot.GetComponent<RectTransform>();rect.sizeDelta=view/scale;CanvasRoot.transform.localScale=Vector3.one*scale;
                touch.SetEnabled(mobile);touch.SetViewport(view,0,false);touch.ControlCanvas.renderMode=RenderMode.WorldSpace;
                touch.ConfigureLayout(view,view,new Rect(Vector2.zero,view));
                // Separate production touch surface from the UI-only proof camera. Mobile input/layout
                // is still exercised by MobileExperienceValidation; these images isolate main HUD.
                touch.ControlCanvas.transform.position=new Vector3(0,0,200);
                Call(Hud,"ApplyViewportLayout",true);
            }
            public void Clear()
            {
                Hud.CleanupProfilePreview();var modal=(GameObject)Get(Hud,"modal");if(modal)Object.DestroyImmediate(modal);
                Set(Hud,"modal",null);Set(Hud,"body",null);Set(Hud,"titleOpen",false);Set(Hud,"profileRequired",false);Set(Hud,"nextRefresh",0f);
                typeof(LumenHud).GetProperty("FeaturePanel").SetValue(Hud,"");
            }
            public void RefreshHud(){Set(Hud,"nextRefresh",0f);Hud.Refresh();Layout();}
            public void InvokeNavigation(Button button)
            {
                // Execute the real callback while taking responsibility for the old Editor fixture
                // surface. Runtime Open uses deferred Destroy, which is not an EditMode operation.
                var previous=(GameObject)Get(Hud,"modal");Set(Hud,"modal",null);if(previous)previous.SetActive(false);
                try{button.onClick.Invoke();}finally{if(previous)Object.DestroyImmediate(previous);}
            }
            public void Layout()
            {
                Call(Hud,"ApplyViewportLayout",true);
                for(int i=0;i<4;i++)
                {
                    Canvas.ForceUpdateCanvases();foreach(var b in Hud.GetComponentsInChildren<MonoBehaviour>(true))
                        if(b&&(b.GetType().Name=="LumenMenuTabLayout"||b.GetType().Name=="LumenBookGestures"))Call(b,"LateUpdate");
                    var panel=(RectTransform)Get(Hud,"modalPanel");if(panel)LayoutRebuilder.ForceRebuildLayoutImmediate(panel);if(Body)LayoutRebuilder.ForceRebuildLayoutImmediate(Body);
                }
            }
            public void Dispose(){Property(Game,"Save",null);Object.DestroyImmediate(Root);if(previousTouch)typeof(LumenTouchControls).GetProperty("Instance").SetValue(null,previousTouch);}
        }
        private static bool Overlap(RectTransform a,RectTransform b)
        {var r=RectTransformUtility.CalculateRelativeRectTransformBounds(a,b);return r.min.x<a.rect.xMax-.5f&&r.max.x>a.rect.xMin+.5f&&r.min.y<a.rect.yMax-.5f&&r.max.y>a.rect.yMin+.5f;}
        private static string Caption(Button b)=>b.GetComponentInChildren<Text>().text;
        private static object Get(object o,string n)=>o.GetType().GetField(n,Private).GetValue(o);
        private static void Set(object o,string n,object v)=>o.GetType().GetField(n,Private).SetValue(o,v);
        private static void Property(object o,string n,object v)=>o.GetType().GetProperty(n).SetValue(o,v);
        private static object Call(object o,string n,params object[] args)=>o.GetType().GetMethod(n,Private).Invoke(o,args);
        private static void Require(bool value,string message){checks++;if(!value)throw new InvalidOperationException("Simple UI:"+message);}
    }
}
#endif
