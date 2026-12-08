using System;
using System.Globalization;
using Lumen.Core;
using Lumen.World;
using UnityEngine;
using UnityEngine.UI;

namespace Lumen.Runtime
{
    public sealed partial class LumenHud
    {
        private RectTransform hudMinimap;
        private RectTransform hudCompanion, adventureCompanionPortrait;
        private RectTransform hudWallet, hudAdventureActions;
        private Text adventureWalletLabel, adventureCoins;
        private LumenAdventureGlyph adventureWalletGlyph;
        private LumenButtonFocus adventureStoryShortcut;
        private bool adventureStoryWasTracked;
        private readonly Text[] adventureActionLabels = new Text[ExpandedAdventureActions];
        private readonly LumenAdventureGlyph[] adventureActionGlyphs = new LumenAdventureGlyph[ExpandedAdventureActions];
        private Text adventureCompanionName, adventureCompanionLevel;
        private string adventureCompanionSpecies;
        private LumenAdventureMapChart adventureMapChart;
        private LumenNavigationArrow minimapPlayer;
        private RectTransform minimapDestination;
        private Button adventureObjectiveButton;
        private Image adventureObjectiveEdge, adventureObjectiveCenter;
        private int adventureShownXp = -1;
        private int adventureShownCoins = -1;
        private const int AcademyLevelXp = 150;
        private const int CompactAdventureActions = 4, ExpandedAdventureActions = 6;
        private const float AdventureMargin = 12, AdventureGap = 8;
        private const float AdventureActionHeight = 48, AdventureActionGap = 6;
        private const float AdventureGoalWithStatusHeight = 66;
        private static readonly Color AdventureShadow = new Color32(17, 37, 46, 219);
        private static readonly Color AdventureLine = new Color32(215, 184, 119, 158);
        private static readonly Color AdventureGold = new Color32(255, 214, 135, 255);
        private static readonly Color AdventureAqua = new Color32(169, 231, 220, 255);
        private static readonly CultureInfo AdventureCoinLocale = CultureInfo.GetCultureInfo("sk-SK");

        private void BuildAdventureMap()
        {
            var chart = new GameObject("Minimapa · otvor mapu", typeof(RectTransform), typeof(LumenAdventureMapChart), typeof(Button));
            chart.transform.SetParent(hudRoot, false);
            adventureMapChart = chart.GetComponent<LumenAdventureMapChart>();
            hudMinimap = adventureMapChart.rectTransform;
            var button = chart.GetComponent<Button>();
            button.targetGraphic = adventureMapChart;
            var colors = button.colors;
            colors.highlightedColor = new Color(1f, .95f, .78f);
            colors.selectedColor = colors.highlightedColor;
            colors.pressedColor = new Color(.78f, .84f, .78f);
            button.colors = colors;
            button.onClick.AddListener(() => { game.Audio?.Click(); ShowMap(); });

            var player = new GameObject("Smer hráča", typeof(RectTransform), typeof(LumenNavigationArrow));
            player.transform.SetParent(hudMinimap, false);
            minimapPlayer = player.GetComponent<LumenNavigationArrow>();
            minimapPlayer.color = Color.white;
            minimapPlayer.raycastTarget = false;
            AddOutline(minimapPlayer.gameObject);

            var destination = ImageNode("Cieľ na minimape", hudMinimap, AdventureGold);
            destination.sprite = null;
            destination.raycastTarget = false;
            minimapDestination = destination.rectTransform;
            minimapDestination.localRotation = Quaternion.Euler(0, 0, 45);
            AddOutline(destination.gameObject);
            minimapDestination.gameObject.SetActive(false);

        }

        private void BuildAdventureChrome()
        {
            var wallet = ImageNode("Stav mincí", hudRoot, AdventureShadow);
            wallet.raycastTarget = false;
            hudWallet = wallet.rectTransform;
            adventureWalletGlyph = CreateAdventureGlyph(hudWallet, LumenAdventureGlyph.Kind.Coin, AdventureGold);
            adventureWalletLabel = Label(hudWallet, "Mince", 12, AdventureGold);
            adventureCoins = Label(hudWallet, "0", 16, Chalk);
            adventureCoins.font = strongFont ?? font;

            var actions = new GameObject("Rýchly prístup", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            actions.transform.SetParent(hudRoot, false);
            hudAdventureActions = actions.GetComponent<RectTransform>();
            var layout = actions.GetComponent<HorizontalLayoutGroup>();
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = true;
            adventureStoryShortcut = BuildAdventureAction(0, "Príbeh", LumenAdventureGlyph.Kind.Chronicle, ShowAcademyStory)
                .GetComponent<LumenButtonFocus>();
            BuildAdventureAction(1, "Obchod", LumenAdventureGlyph.Kind.Shop, ShowAcademyShop);
            BuildAdventureAction(2, "Spoločníci", LumenAdventureGlyph.Kind.Companions, ShowPets);
            BuildAdventureAction(3, "Postava", LumenAdventureGlyph.Kind.Profile, () => ShowProfile(!game.Save.HasCreatedProfile));
            BuildAdventureAction(4, "Učivo", LumenAdventureGlyph.Kind.Study, ShowSchoolStudy);
            BuildAdventureAction(5, "Výbava", LumenAdventureGlyph.Kind.Equipment, ShowArtifacts);
        }

        private Button BuildAdventureAction(int index, string name, LumenAdventureGlyph.Kind kind, Action action)
        {
            var button = ButtonNode(hudAdventureActions, name, action, AdventureShadow, Chalk, 12);
            var caption = ButtonText(button);
            caption.font = strongFont ?? font;
            caption.raycastTarget = false;
            caption.verticalOverflow = VerticalWrapMode.Truncate;
            adventureActionLabels[index] = caption;
            adventureActionGlyphs[index] = CreateAdventureGlyph(button.transform, kind, index == 0 ? AdventureGold : AdventureAqua);
            return button;
        }

        private static LumenAdventureGlyph CreateAdventureGlyph(Transform parent, LumenAdventureGlyph.Kind kind, Color tint)
        {
            var node = new GameObject(kind + " · ikona", typeof(RectTransform), typeof(LumenAdventureGlyph));
            node.transform.SetParent(parent, false);
            var glyph = node.GetComponent<LumenAdventureGlyph>();
            glyph.SetKind(kind);
            glyph.color = tint;
            return glyph;
        }

        private void BuildAdventureCompanion()
        {
            var surface = ImageNode("Aktívny spoločník", hudRoot, AdventureShadow);
            hudCompanion = surface.rectTransform;
            var button = surface.gameObject.AddComponent<Button>();
            button.targetGraphic = surface;
            button.onClick.AddListener(() => { game.Audio?.Click(); ShowBattlePartySetup(); });
            adventureCompanionName = Label(hudCompanion, "", 15, Chalk);
            adventureCompanionName.font = strongFont ?? font;
            adventureCompanionName.verticalOverflow = VerticalWrapMode.Truncate;
            adventureCompanionLevel = Label(hudCompanion, "", 12, AdventureGold);
            var focus = surface.gameObject.AddComponent<Outline>();
            focus.effectDistance = new Vector2(.6f, -.6f);
            surface.gameObject.AddComponent<LumenButtonFocus>().Initialize(button, adventureCompanionName, focus, false, AdventureGold, AdventureLine);
            hudCompanion.gameObject.SetActive(false);
        }

        private void RefreshAdventureCompanion()
        {
            var companion = game.Save.Companions?.Equipped;
            float cssHeight = hudRoot.rect.height * interfaceScale;
            float cssWidth = hudRoot.rect.width * interfaceScale;
            bool room = cssWidth >= 590 || cssHeight >= 415;
            bool visible = companion != null && game.Save.Tutorial.Complete && room;
            hudCompanion.gameObject.SetActive(visible);
            if (!visible) return;

            if (adventureCompanionSpecies != companion.SpeciesId)
            {
                adventureCompanionSpecies = companion.SpeciesId;
                if (adventureCompanionPortrait)
                {
                    adventureCompanionPortrait.gameObject.SetActive(false);
                    Destroy(adventureCompanionPortrait.gameObject);
                }
                adventureCompanionPortrait = PetPortrait(hudCompanion, companion.SpeciesId, false, 64);
                LayoutAdventureCompanionPortrait();
            }
            Put(adventureCompanionName, string.IsNullOrWhiteSpace(companion.Nickname)
                ? CompanionRules.Find(companion.SpeciesId)?.Name ?? "Spoločník" : companion.Nickname);
            Put(adventureCompanionLevel, $"Úr. {companion.Level} · {game.BattleParty().Length}/3");
        }

        private void LayoutAdventureCompanionPortrait()
        {
            if (!adventureCompanionPortrait) return;
            float unit = 1f / Mathf.Max(.5f, interfaceScale);
            Anchor(adventureCompanionPortrait, new Vector2(1, .5f), Vector2.one * .5f,
                new Vector2(-23f * unit, 0), new Vector2(140, 64));
            adventureCompanionPortrait.localScale = Vector3.one * (.63f * unit);
        }

        private static void AddOutline(GameObject root)
        {
            var outline = root.AddComponent<Outline>();
            outline.effectColor = new Color(.07f, .17f, .18f, .9f);
            outline.effectDistance = new Vector2(.75f, -.75f);
        }

        private void ConfigureAdventureObjective()
        {
            var surface = hudQuest.GetComponent<Image>();
            surface.color = AdventureShadow;
            surface.raycastTarget = true;
            adventureObjectiveButton = hudQuest.gameObject.AddComponent<Button>();
            adventureObjectiveButton.targetGraphic = surface;
            adventureObjectiveButton.onClick.AddListener(OpenAdventureObjective);
            adventureObjectiveEdge = ImageNode("Značka úlohy", hudQuest, AdventureGold);
            adventureObjectiveEdge.sprite = null;
            adventureObjectiveEdge.raycastTarget = false;
            adventureObjectiveEdge.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            adventureObjectiveEdge.rectTransform.localRotation = Quaternion.Euler(0, 0, 45);
            adventureObjectiveCenter = ImageNode("Stred značky", adventureObjectiveEdge.transform, AdventureShadow);
            adventureObjectiveCenter.sprite = null;
            adventureObjectiveCenter.raycastTarget = false;
            var focus = surface.gameObject.AddComponent<Outline>();
            focus.effectDistance = new Vector2(.6f, -.6f);
            surface.gameObject.AddComponent<LumenButtonFocus>().Initialize(adventureObjectiveButton, objective, focus, false, AdventureGold, AdventureLine);
            objective.font = strongFont ?? font;
        }

        private void OpenAdventureObjective()
        {
            game.Audio?.Click();
            if (game.WildWorldActive) ShowWildWorld();
            else if (HasAdventureStoryObjective) ShowAcademyStory();
            else if (game.ActiveExpeditionIndex >= 0 && string.IsNullOrEmpty(trackedQuestId)) ShowCurrentExpedition();
            else ShowQuestJournal();
        }

        private bool HasAdventureStoryObjective => game.StoryTracked && string.IsNullOrEmpty(trackedQuestId);

        private void LayoutAdventureHud(float safeWidth, float safeHeight)
        {
            float unit = 1f / Mathf.Max(.5f, interfaceScale);
            var region = AdventureHudGeometry(safeWidth / unit, safeHeight / unit, TouchInterface, game.PulseArenaActive);
            float mapSize = region.MapSize;
            float progressWidth = region.Progress.width;
            Vector2 topLeft = Vector2.up;
            PlaceAdventurePanel(hudMenu, region.Menu, unit);
            PlaceAdventurePanel(hudWallet, region.Wallet, unit);
            PlaceAdventurePanel(hudAdventureActions, region.Actions, unit);
            LayoutAdventureChrome(region.Wallet.width, region.Actions.width, region.ActionCount, unit);
            bool centralProgress = !TouchInterface && safeWidth / unit >= 680;
            if (centralProgress)
                Anchor(hudStats, new Vector2(.5f, 0), new Vector2(.5f, 0), new Vector2(0, AdventureMargin) * unit, region.Progress.size * unit);
            else PlaceAdventurePanel(hudStats, region.Progress, unit);
            Anchor(hudMinimap, topLeft, topLeft, new Vector2(AdventureMargin, -AdventureMargin) * unit, Vector2.one * mapSize * unit);
            Anchor(minimapPlayer.rectTransform, Vector2.one * .5f, Vector2.one * .5f, Vector2.zero, Vector2.one * 13 * unit);
            Anchor(minimapDestination, Vector2.one * .5f, Vector2.one * .5f, Vector2.zero, Vector2.one * 6 * unit);

            Vector2 goalPosition = new Vector2(region.Goal.x, -region.Goal.y) * unit;
            Anchor(hudQuest, topLeft, topLeft, goalPosition, new Vector2(region.Goal.width, 48) * unit);
            Anchor(hudNotification, topLeft, topLeft, goalPosition, new Vector2(region.Goal.width, 64) * unit);
            Anchor(adventureObjectiveEdge.rectTransform, new Vector2(0, .5f), new Vector2(.5f, .5f),
                new Vector2(16 * unit, 0), Vector2.one * 9 * unit);
            Anchor(adventureObjectiveCenter.rectTransform, Vector2.one * .5f, Vector2.one * .5f,
                Vector2.zero, Vector2.one * 4 * unit);

            var questStack = hudQuest.GetComponent<VerticalLayoutGroup>();
            questStack.padding = new RectOffset(Mathf.RoundToInt(30 * unit), Mathf.RoundToInt(12 * unit),
                Mathf.RoundToInt(6 * unit), Mathf.RoundToInt(6 * unit));
            questStack.spacing = 2 * unit;
            objective.fontSize = Mathf.RoundToInt(16 * unit);
            status.fontSize = Mathf.RoundToInt(13 * unit);
            objective.verticalOverflow = VerticalWrapMode.Truncate;
            objective.GetComponent<LayoutElement>().minHeight = 35 * unit;
            status.GetComponent<LayoutElement>().minHeight = 17 * unit;

            bool fitRank = progressWidth >= 100;
            level.gameObject.SetActive(fitRank);
            float progressTextY = region.Progress.height <= 32 ? -2 : -4;
            HudStatLabel(level, new Vector2(9, progressTextY) * unit, new Vector2(42, 20) * unit, 12, unit, TextAnchor.MiddleLeft);
            HudStatLabel(xp, new Vector2(6, progressTextY) * unit, new Vector2(progressWidth - 15, 20) * unit,
                12, unit, fitRank ? TextAnchor.MiddleRight : TextAnchor.MiddleCenter);
            Anchor(xpFill.rectTransform.parent.GetComponent<RectTransform>(), Vector2.zero, Vector2.zero,
                new Vector2(9, 7) * unit, new Vector2(progressWidth - 18, 3) * unit);
            hudMenuCaption.alignment = TextAnchor.MiddleCenter;
            hudMenuCaption.fontSize = Mathf.RoundToInt(15 * unit);
            hudMenuCaption.font = strongFont ?? font;

            float companionWidth = region.Companion.width;
            PlaceAdventurePanel(hudCompanion, region.Companion, unit);
            HudStatLabel(adventureCompanionName, new Vector2(8, -4) * unit, new Vector2(companionWidth - 55, 23) * unit,
                14, unit, TextAnchor.MiddleRight);
            adventureCompanionName.horizontalOverflow = HorizontalWrapMode.Wrap;
            HudStatLabel(adventureCompanionLevel, new Vector2(8, -25) * unit, new Vector2(companionWidth - 55, 16) * unit,
                11, unit, TextAnchor.MiddleRight);
            LayoutAdventureCompanionPortrait();
        }

        private static void PlaceAdventurePanel(RectTransform panel, Rect position, float unit)
            => Anchor(panel, Vector2.up, Vector2.up, new Vector2(position.x, -position.y) * unit, position.size * unit);

        private void LayoutAdventureChrome(float walletWidth, float actionsWidth, int actionCount, float unit)
        {
            Anchor(adventureWalletGlyph.rectTransform, new Vector2(0, .5f), Vector2.one * .5f,
                new Vector2(21, 0) * unit, Vector2.one * 24 * unit);
            HudStatLabel(adventureWalletLabel, new Vector2(38, -4) * unit, new Vector2(walletWidth - 43, 13) * unit,
                11, unit, TextAnchor.MiddleLeft);
            HudStatLabel(adventureCoins, new Vector2(38, -17) * unit, new Vector2(walletWidth - 43, 23) * unit,
                17, unit, TextAnchor.MiddleLeft);
            adventureCoins.horizontalOverflow = HorizontalWrapMode.Wrap;
            adventureCoins.verticalOverflow = VerticalWrapMode.Truncate;
            adventureCoins.resizeTextForBestFit = true;
            adventureCoins.resizeTextMinSize = Mathf.RoundToInt(9 * unit);
            adventureCoins.resizeTextMaxSize = adventureCoins.fontSize;

            hudAdventureActions.GetComponent<HorizontalLayoutGroup>().spacing = AdventureActionGap * unit;
            int captionSize = actionsWidth < 210 ? 10 : 12;
            for (int i = 0; i < adventureActionLabels.Length; i++)
            {
                var caption = adventureActionLabels[i];
                caption.transform.parent.gameObject.SetActive(i < actionCount);
                caption.alignment = TextAnchor.MiddleCenter;
                caption.fontSize = Mathf.RoundToInt(captionSize * unit);
                Stretch(caption.rectTransform, Vector2.zero, Vector2.right);
                caption.rectTransform.offsetMin = new Vector2(1, 2) * unit;
                caption.rectTransform.offsetMax = new Vector2(-1, 22) * unit;
                Anchor(adventureActionGlyphs[i].rectTransform, new Vector2(.5f, 1), new Vector2(.5f, 1),
                    new Vector2(0, -2) * unit, Vector2.one * 24 * unit);
            }
        }

        private static (float MapSize, Rect Menu, Rect Wallet, Rect Actions, Rect Progress, Rect Companion, Rect Goal, int ActionCount)
            AdventureHudGeometry(float width, float height, bool touch, bool arena)
        {
            const float menuHeight = 46;
            bool narrow = width < 560;
            bool stacked = height >= 420 || narrow;
            float mapSize = height < 415 || width < 290 ? 78 : width < 600 ? 92 : touch ? 102 : 116;
            float menuWidth = width < 600 ? 78 : 86;
            float mapRight = AdventureMargin + mapSize;
            var menu = new Rect(width - AdventureMargin - menuWidth, AdventureMargin, menuWidth, menuHeight);
            float walletWidth = Mathf.Clamp(menu.x - mapRight - AdventureGap * 2, 70, 128);
            var wallet = new Rect(menu.x - AdventureGap - walletWidth, AdventureMargin, walletWidth, menuHeight);
            bool actionsOnTop = width >= 780;
            int actionCount = !touch && width >= 960 ? ExpandedAdventureActions : CompactAdventureActions;
            float actionGaps = (actionCount - 1) * AdventureActionGap;
            float actionWidth = actionsOnTop ? width >= 840 ? 66 : 60
                : Mathf.Clamp((width - AdventureMargin - mapRight - AdventureGap - actionGaps) / actionCount, 44, 56);
            float stripWidth = actionCount * actionWidth + actionGaps;
            float stripRight = actionsOnTop ? wallet.x - AdventureGap : width - AdventureMargin;
            float stripTop = actionsOnTop ? AdventureMargin : menu.yMax + AdventureGap;
            if (!actionsOnTop && stripRight - stripWidth < mapRight + AdventureGap)
                stripTop = AdventureMargin + mapSize + AdventureGap;
            var actions = new Rect(stripRight - stripWidth, stripTop, stripWidth, AdventureActionHeight);

            float companionWidth = width < 400 ? 124 : 138;
            var companion = new Rect(width - AdventureMargin - companionWidth, actions.yMax + AdventureGap, companionWidth, menuHeight);
            bool centralProgress = !touch && width >= 680;
            float progressWidth = centralProgress ? Mathf.Min(248, width * .24f) : Mathf.Min(134, width - companionWidth - 2 * AdventureMargin - AdventureGap);
            var progress = new Rect(AdventureMargin, Mathf.Max(AdventureMargin + mapSize, actions.yMax) + AdventureGap, progressWidth, 32);
            if (!narrow)
            {
                float progressRight = (actionsOnTop ? companion.x : actions.x) - AdventureGap;
                progress = new Rect(progressRight - progressWidth, actionsOnTop ? companion.y : actions.y, progressWidth, 38);
            }
            if (centralProgress)
                progress = new Rect((width - progressWidth) * .5f, height - AdventureMargin - 32, progressWidth, 32);

            float x = stacked || arena ? AdventureMargin : AdventureMargin + mapSize + AdventureGap;
            float topLimit = Mathf.Max(AdventureMargin + mapSize, actions.yMax);
            if (narrow) topLimit = Mathf.Max(topLimit, progress.yMax, companion.yMax);
            float y = stacked && !arena ? topLimit + AdventureGap : AdventureMargin;
            float right = arena ? menu.x - AdventureGap
                : stacked ? width - AdventureMargin
                : Mathf.Min(actions.x, wallet.x) - AdventureGap;
            if (!arena && !stacked && progress.y < y + AdventureGoalWithStatusHeight)
                right = Mathf.Min(right, progress.x - AdventureGap);
            float maxGoal = arena ? 350 : 312;
            float goalWidth = Mathf.Max(44, Mathf.Min(maxGoal, right - x));
            var goal = new Rect(x, y, goalWidth, 48);
            return (mapSize, menu, wallet, actions, progress, companion, goal, actionCount);
        }

        private static void HudStatLabel(Text label, Vector2 position, Vector2 size, int pixels, float unit, TextAnchor alignment)
        {
            Anchor(label.rectTransform, Vector2.up, Vector2.up, position, size);
            label.fontSize = Mathf.RoundToInt(pixels * unit);
            label.alignment = alignment;
            label.horizontalOverflow = HorizontalWrapMode.Overflow;
        }

        private void RefreshAdventureVisibility()
        {
            bool visible = !titleOpen && !ModalOpen && !game.RaceActive && !game.PulseArenaActive && !game.PhotoMode
                && !(game.VR != null && game.VR.OwnsCamera);
            hudMinimap.gameObject.SetActive(visible);
            hudStats.gameObject.SetActive(visible);
            hudWallet.gameObject.SetActive(visible);
            hudAdventureActions.gameObject.SetActive(visible && !game.CourseActive);
            if (visible) RefreshAdventureCompanion();
            else hudCompanion.gameObject.SetActive(false);
            hudQuickbar.gameObject.SetActive(visible && game.Save.Tutorial.Complete && !TouchInterface);
            bool interactive = visible && !game.CourseActive;
            adventureObjectiveButton.enabled = interactive;
            hudQuest.GetComponent<Image>().raycastTarget = interactive;
            adventureObjectiveEdge.gameObject.SetActive(interactive);
            hudQuest.GetComponent<Outline>().enabled = interactive;
        }

        private void RefreshAdventureProgress(int totalXp, int rank, int coins)
        {
            if (adventureShownCoins != coins)
            {
                adventureShownCoins = coins;
                Put(adventureCoins, coins.ToString("N0", AdventureCoinLocale));
            }
            if (adventureStoryWasTracked != game.StoryTracked)
            {
                adventureStoryWasTracked = game.StoryTracked;
                adventureStoryShortcut.MarkActive(adventureStoryWasTracked);
            }
            if (adventureShownXp == totalXp) return;
            adventureShownXp = totalXp;
            int current = totalXp % AcademyLevelXp;
            Put(level, "ÚR. " + rank);
            Put(xp, current + "/" + AcademyLevelXp + " XP");
            xpFill.fillAmount = (float)current / AcademyLevelXp;
        }

        private void RefreshAdventureMinimap()
        {
            if (!hudMinimap || !hudMinimap.gameObject.activeInHierarchy || game.RaceActive || game.PulseArenaActive
                || game.PhotoMode || ModalOpen) return;
            bool wilderness = game.WildWorldActive;
            adventureMapChart.ShowWilderness(wilderness);
            Rect frame = hudMinimap.rect;
            minimapPlayer.rectTransform.anchoredPosition = LumenAdventureMapChart.Pin(game.PlayerPosition, wilderness, frame);
            minimapPlayer.rectTransform.localRotation = Quaternion.Euler(0, 0, -game.PlayerYaw);
            if (Time.unscaledTime < nextRefresh) return;
            Vector3? destination = AdventureWaypoint();
            minimapDestination.gameObject.SetActive(destination.HasValue);
            if (destination.HasValue)
                minimapDestination.anchoredPosition = LumenAdventureMapChart.Pin(destination.Value, wilderness, frame);
        }

        private Vector3? AdventureWaypoint() => game.WildWorldActive
            ? WildAtlasPin?.Position ?? WildMapWaypoint() : mapDestination;

        private void RefreshAdventureObjectiveStatus(string networkStatus)
        {
            Vector3? destination = game.CourseActive || game.PhotoMode ? null : AdventureWaypoint();
            string distance = destination.HasValue
                ? Mathf.CeilToInt(AcademyNavigation.Distance(game.PlayerPosition, destination.Value)) + " m" : "";
            string caption = string.IsNullOrEmpty(networkStatus) ? distance
                : string.IsNullOrEmpty(distance) ? networkStatus : distance + " · " + networkStatus;
            Put(status, caption);
            status.color = destination.HasValue ? AdventureGold : Chalk;
            status.gameObject.SetActive(!string.IsNullOrEmpty(caption));
        }
    }

    [RequireComponent(typeof(CanvasRenderer))]
    internal sealed class LumenAdventureMapChart : LumenMapGraphic, ICanvasRaycastFilter
    {
        private static readonly Color Sea = new Color32(18, 39, 56, 255);
        private static readonly Color Shelves = new Color32(43, 100, 105, 255);
        private static readonly Color Coast = new Color32(231, 204, 142, 255);
        private static readonly Color ChartLine = new Color32(132, 201, 193, 49);
        private static readonly Color Paths = new Color32(234, 197, 113, 255);
        private bool wilderness;

        public bool IsRaycastLocationValid(Vector2 location, Camera camera) =>
            RectTransformUtility.ScreenPointToLocalPointInRectangle(rectTransform, location, camera, out var point)
            && (point - rectTransform.rect.center).sqrMagnitude <= Mathf.Pow(OuterRadius(rectTransform.rect), 2);

        internal void ShowWilderness(bool value)
        {
            if (wilderness == value) return;
            wilderness = value;
            SetVerticesDirty();
        }

        internal static Vector2 Pin(Vector3 world, bool inWilderness, Rect bounds)
        {
            Vector2 projected = Project(world, inWilderness, bounds) - bounds.center;
            return Vector2.ClampMagnitude(projected, Mathf.Max(0, OuterRadius(bounds) - 11));
        }

        private static float OuterRadius(Rect bounds) => Mathf.Min(bounds.width, bounds.height) * .5f;
        private static float Scale(Rect bounds, bool inWilderness) =>
            Mathf.Max(0, OuterRadius(bounds) - (inWilderness ? 12 : 9)) / (inWilderness ? LumenWildMap.OverviewRadius : 114f);
        private static Vector2 Project(Vector3 world, bool inWilderness, Rect bounds)
        {
            Vector2 offset = new Vector2(world.x, world.z);
            if (inWilderness) offset -= LumenWildMap.OverviewCenter;
            return bounds.center + offset * Scale(bounds, inWilderness);
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            Rect bounds = rectTransform.rect;
            float radius = OuterRadius(bounds);
            if (radius < 14) return;

            Vector2 center = bounds.center;
            float line = Mathf.Max(.6f, radius / 58);
            Disc(mesh, center, radius - .5f, Shelves, 56, Sea);
            Ring(mesh, center, radius - line, 1.15f * line, Coast, 56);
            Ring(mesh, center, radius - 4 * line, line, ChartLine, 48);
            Ring(mesh, center, radius * .67f, .7f * line, ChartLine, 36);
            Ring(mesh, center, radius * .34f, .7f * line, ChartLine, 24);
            for (int i = 0; i < 12; i++)
            {
                float angle = i * Mathf.PI / 6;
                Vector2 point = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                float depth = (i % 3 == 0 ? 6 : 3) * line;
                Line(mesh, center + point * (radius - 2 * line), center + point * (radius - 2 * line - depth),
                    .8f * line, i % 3 == 0 ? Coast : ChartLine);
            }

            float scale = Scale(bounds, wilderness);
            Vector2 Mark(Vector3 world) => Project(world, wilderness, bounds);
            if (wilderness)
            {
                foreach (var crossing in LumenWildMap.Crossings)
                    Line(mesh, Mark(crossing.Start), Mark(crossing.End), crossing.Width * scale, Paths);
                foreach (var region in LumenWildMap.Regions)
                    Island(mesh, Mark(region.Center), region.Radius * scale, region.Color);
                Disc(mesh, Mark(AcademyWorld.WildWorldExit), 2f, Coast, 12);
            }
            else
            {
                for (int i = 0; i < AcademyWorld.SectionPositions.Length; i++)
                {
                    Vector3 section = AcademyWorld.SectionPositions[i];
                    AcademyMapGeometry.BridgeEndpoints(section, out var start, out var end);
                    Line(mesh, Mark(start), Mark(end), AcademyMapGeometry.BridgeWidth * scale, Paths);
                    Island(mesh, Mark(section), AcademyMapGeometry.SectionRadius * scale, AcademyWorld.SectionAccent(i));
                }
                Island(mesh, Mark(Vector3.zero), AcademyMapGeometry.CommonsRadius * scale, new Color(.46f, .66f, .49f));
                for (int i = 0; i < AcademyWorld.ExpeditionCenters.Length; i++)
                    Island(mesh, Mark(AcademyWorld.ExpeditionCenters[i]), AcademyMapGeometry.ExpeditionRadius * scale, AcademyWorld.ExpeditionAccent(i));
                Island(mesh, Mark(AcademyWorld.CompanionIsleCenter), AcademyWorld.CompanionIsleRadius * scale, AcademyWorld.CompanionIsleAccent);
                Disc(mesh, center, 3f, Coast, 12);
            }

            Vector2 northMark = center + Vector2.up * (radius - 10 * line);
            var nw = northMark + new Vector2(-1.7f, 2.6f) * line;
            var se = northMark + new Vector2(1.7f, -2.6f) * line;
            Line(mesh, nw, nw + Vector2.down * 5.2f * line, .85f * line, Coast);
            Line(mesh, nw, se, .85f * line, Coast);
            Line(mesh, se, se + Vector2.up * 5.2f * line, .85f * line, Coast);
        }

        private static void Island(VertexHelper mesh, Vector2 center, float radius, Color vegetation)
        {
            Disc(mesh, center, radius * 1.08f, Shelves, 20, Color.Lerp(Shelves, Sea, .45f));
            Disc(mesh, center, radius, Coast, 20);
            Disc(mesh, center, radius * .87f, Color.Lerp(vegetation, Color.white, .12f), 20, Color.Lerp(vegetation, Sea, .18f));
        }
    }
}
