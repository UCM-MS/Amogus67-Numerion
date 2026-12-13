using System;
using System.Linq;
using Lumen.Core;
using Lumen.World;
using UnityEngine;
using UnityEngine.UI;

namespace Lumen.Runtime
{
    public sealed partial class LumenHud
    {
        private string shownRaceLobby = "";
        private float raceLobbyRefreshAt;
        private int raceSetupPage;

        private static readonly Color RacePaper = new Color32(255, 245, 222, 255);
        private static readonly Color RaceGold = new Color32(231, 197, 117, 255);
        private static readonly Color RaceAqua = new Color32(134, 228, 210, 255);
        private static readonly Color RaceFog = new Color32(189, 212, 210, 255);
        private static readonly Color RaceWarning = new Color32(255, 172, 143, 255);
        private static readonly Color RaceShade = new Color32(17, 40, 47, 234);
        private static readonly Color RaceLine = new Color32(84, 127, 129, 210);
        private static readonly Color[] RaceItemColors =
        {
            RaceFog, RaceGold, RaceAqua, new Color32(139, 202, 255, 255), RaceWarning,
            new Color32(215, 175, 255, 255), new Color32(255, 182, 203, 255),
            new Color32(176, 231, 150, 255), new Color32(139, 202, 255, 255)
        };
        private static readonly Vector2 RaceTopLeft = new Vector2(0, 1);
        private static readonly Vector2 RaceTopRight = Vector2.one;
        private static readonly Vector2 RaceTopCenter = new Vector2(.5f, 1);
        private RectTransform raceHud, raceScorePlate, raceSpeedPlate, raceItemPlate, raceCuePlate, raceNoticePlate;
        private Text raceTrackText, racePlaceText, racePlaceLabel, raceLapText, raceTimeText, raceGateText, raceSpeedText, raceSpeedUnits;
        private Text raceItemText, raceItemUseText, raceNoticeText, raceCueText, raceCueCaption;
        private RaceItemMark raceItemMark;
        private RaceTrackPreview raceLiveMap;
        private RectTransform raceMapDriver;
        private Image[] raceGateMarks, raceSpeedMarks;
        private CanvasGroup raceCueFade, raceItemFade;
        private RectTransform raceItemArt;
        private GameObject[] raceHiddenHud;
        private bool[] raceHudWasVisible;
        private Vector2 raceHudLastSize;
        private int racingTrack = -1, raceCue = -1, raceItemShown = -1, previousRaceLap = 1, raceKph = -1;
        private bool raceHudTouch;
        private float raceCueAt, raceItemAt, raceLapAt, raceHudScale;

        private void BuildRaceHud()
        {
            raceHud = new GameObject("Race HUD", typeof(RectTransform)).GetComponent<RectTransform>();
            raceHud.SetParent(hudRoot, false);
            Stretch(raceHud, Vector2.zero, Vector2.one);
            raceHiddenHud = new[] { hudBrand.gameObject, hudStats.gameObject, hudQuest.gameObject, hudControls.gameObject,
                hudQuickbar.gameObject, hudChat.gameObject, targetCard, toastCard, tutorialCard, navigationHud.gameObject };
            raceHudWasVisible = new bool[raceHiddenHud.Length];

            raceScorePlate = RacePlate("Progress and standing", raceHud);
            raceTrackText = RaceText(raceScorePlate, "Circuit", 12, RaceGold);
            racePlaceText = RaceText(raceScorePlate, "Position", 36, RacePaper);
            racePlaceLabel = RaceText(raceScorePlate, "Standing label", 12, RaceFog);
            raceLapText = RaceText(raceScorePlate, "Lap", 15, RaceAqua);
            raceTimeText = RaceText(raceScorePlate, "Elapsed time", 17, RacePaper);
            raceGateText = RaceText(raceScorePlate, "Gate", 12, RaceFog);
            raceGateMarks = RaceMeter(raceScorePlate, "Checkpoint meter", 9);

            raceSpeedPlate = RacePlate("Speedometer", raceHud);
            raceSpeedText = RaceText(raceSpeedPlate, "Speed", 34, RacePaper);
            raceSpeedUnits = RaceText(raceSpeedPlate, "Unit", 12, RaceFog);
            raceSpeedUnits.text = "km/h";
            raceSpeedMarks = RaceMeter(raceSpeedPlate, "Speed meter", 10);

            var mapNode = new GameObject("Circuit minimap", typeof(RectTransform), typeof(RaceTrackPreview));
            mapNode.transform.SetParent(raceHud, false);
            raceLiveMap = mapNode.GetComponent<RaceTrackPreview>();
            raceLiveMap.raycastTarget = false;
            var driver = new GameObject("Your kart", typeof(RectTransform), typeof(RaceMapDriver));
            driver.transform.SetParent(mapNode.transform, false);
            driver.GetComponent<RaceMapDriver>().raycastTarget = false;
            raceMapDriver = (RectTransform)driver.transform;

            raceItemPlate = RacePlate("Race item", raceHud);
            raceItemFade = raceItemPlate.gameObject.AddComponent<CanvasGroup>();
            raceItemArt = ImageNode("Item emblem", raceItemPlate, RaceLine).rectTransform;
            raceItemArt.GetComponent<Image>().raycastTarget = false;
            var art = new GameObject("Item glyph", typeof(RectTransform), typeof(RaceItemMark));
            art.transform.SetParent(raceItemArt, false);
            Stretch((RectTransform)art.transform, new Vector2(.18f, .18f), new Vector2(.82f, .82f));
            raceItemMark = art.GetComponent<RaceItemMark>();
            raceItemMark.raycastTarget = false;
            raceItemText = RaceText(raceItemPlate, "Item name", 16, RacePaper);
            raceItemUseText = RaceText(raceItemPlate, "Item action", 12, RaceFog);

            raceCuePlate = RacePlate("Race start and lap signal", raceHud);
            raceCueFade = raceCuePlate.gameObject.AddComponent<CanvasGroup>();
            raceCueText = RaceText(raceCuePlate, "Signal", 50, RaceGold);
            raceCueCaption = RaceText(raceCuePlate, "Signal caption", 12, RaceFog);
            raceCuePlate.gameObject.SetActive(false);

            raceNoticePlate = RacePlate("Driving condition", raceHud);
            raceNoticeText = RaceText(raceNoticePlate, "Driving condition caption", 14, RacePaper);
            raceHud.gameObject.SetActive(false);
        }

        private RectTransform RacePlate(string name, Transform parent)
        {
            var image = ImageNode(name, parent, RaceShade);
            image.raycastTarget = false;
            var rail = ImageNode("Edge", image.transform, RaceLine);
            rail.raycastTarget = false;
            Stretch(rail.rectTransform, Vector2.up, Vector2.one);
            rail.rectTransform.offsetMin = new Vector2(6, -1);
            rail.rectTransform.offsetMax = new Vector2(-6, 0);
            return image.rectTransform;
        }

        private Text RaceText(Transform parent, string name, int size, Color color)
        {
            var label = Label(parent, "", size, color);
            label.name = name;
            label.fontSize = size;
            label.raycastTarget = false;
            label.alignment = TextAnchor.MiddleLeft;
            label.verticalOverflow = VerticalWrapMode.Truncate;
            label.horizontalOverflow = HorizontalWrapMode.Overflow;
            return label;
        }

        private Image[] RaceMeter(Transform parent, string name, int count)
        {
            var rail = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rail.SetParent(parent, false);
            var segments = new Image[count];
            for (int index = 0; index < count; index++)
            {
                var piece = ImageNode("Segment " + (index + 1), rail, RaceLine);
                piece.raycastTarget = false;
                Stretch(piece.rectTransform, new Vector2(index / (float)count, 0), new Vector2((index + 1f) / count, 1));
                piece.rectTransform.offsetMax = new Vector2(-2, 0);
                segments[index] = piece;
            }
            return segments;
        }

        private void LayoutRaceHud()
        {
            Vector2 size = hudRoot.rect.size * interfaceScale;
            bool touch = TouchInterface;
            if ((size - raceHudLastSize).sqrMagnitude < .25f && raceHudTouch == touch && Mathf.Approximately(raceHudScale, interfaceScale)) return;
            raceHudLastSize = size;
            raceHudTouch = touch;
            raceHudScale = interfaceScale;

            bool narrow = size.x < 600;
            float unit = 1 / Mathf.Max(.5f, interfaceScale);
            void Place(RectTransform node, Vector2 at, Vector2 position, Vector2 extent)
                => Anchor(node, at, at, position * unit, extent * unit);
            void Caption(Text label, float x, float y, float width, float height, int pixels, bool centered = false)
            {
                Place(label.rectTransform, RaceTopLeft, new Vector2(x, -y), new Vector2(width, height));
                label.fontSize = Mathf.RoundToInt(pixels * unit);
                label.alignment = centered ? TextAnchor.MiddleCenter : TextAnchor.MiddleLeft;
            }
            void ScaleMeter(Image[] marks, float x, float y, float width, float height)
                => Place((RectTransform)marks[0].transform.parent, RaceTopLeft, new Vector2(x, -y), new Vector2(width, height));

            float pauseWidth = hudMenu.rect.width * interfaceScale;
            float scoreWidth = narrow ? Mathf.Min(size.x - Mathf.Max(pauseWidth, 79) - 33, 218) : 254;
            Place(raceScorePlate, RaceTopLeft, new Vector2(12, -12), new Vector2(scoreWidth, 94));
            Caption(raceTrackText, 12, 5, scoreWidth - 24, 17, 12);
            Caption(racePlaceText, 12, 20, 72, 42, 33);
            Caption(racePlaceLabel, 13, 59, 71, 16, 12);
            Caption(raceLapText, 84, 23, 86, 20, 16);
            Caption(raceTimeText, 84, 43, 95, 20, 17);
            Caption(raceGateText, 84, 62, scoreWidth - 91, 14, 12);
            ScaleMeter(raceGateMarks, 12, 81, scoreWidth - 24, 3);

            bool thumbLayout = touch || size.x < 800;
            float speedWidth = thumbLayout ? 79 : 123;
            float belowPause = Mathf.Max(64, (hudMenu.rect.height - hudMenu.anchoredPosition.y) * interfaceScale + 6);
            Vector2 lowerRight = new Vector2(1, 0);
            float mapHeight = thumbLayout ? 62 : 98;
            Place(raceLiveMap.rectTransform, RaceTopRight, new Vector2(-12, -belowPause),
                new Vector2(thumbLayout ? speedWidth : 138, mapHeight));
            raceMapDriver.sizeDelta = Vector2.one * (thumbLayout ? 14 : 17) * unit;
            Place(raceSpeedPlate, thumbLayout ? RaceTopRight : lowerRight,
                new Vector2(-12, thumbLayout ? -(belowPause + mapHeight) : 18), new Vector2(speedWidth, thumbLayout ? 25 : 72));
            Caption(raceSpeedText, thumbLayout ? 2 : 8, 1, thumbLayout ? 38 : speedWidth - 16, thumbLayout ? 19 : 41, thumbLayout ? 16 : 30, true);
            Caption(raceSpeedUnits, thumbLayout ? 36 : 8, thumbLayout ? 3 : 41, thumbLayout ? 35 : speedWidth - 16, 16, 12, true);
            ScaleMeter(raceSpeedMarks, thumbLayout ? 6 : 10, thumbLayout ? 21 : 59, speedWidth - (thumbLayout ? 12 : 20), 3);

            // Thumb controls occupy the bottom corners. The item card lives below race progress on touch.
            float itemWidth = narrow ? Mathf.Min(scoreWidth, 205) : 231;
            Place(raceItemPlate, thumbLayout ? RaceTopLeft : Vector2.zero, new Vector2(12, thumbLayout ? -113 : 18), new Vector2(itemWidth, 56));
            Place(raceItemArt, RaceTopLeft, new Vector2(8, -9), new Vector2(38, 38));
            Caption(raceItemText, 53, 7, itemWidth - 62, 21, 16);
            Caption(raceItemUseText, 53, 28, itemWidth - 62, 18, 12);

            float cueWidth = narrow ? 184 : 228;
            Place(raceCuePlate, RaceTopCenter, new Vector2(0, thumbLayout ? -206 : -22), new Vector2(cueWidth, 87));
            Caption(raceCueText, 8, 3, cueWidth - 16, 55, raceCue > 0 ? 45 : 32, true);
            Caption(raceCueCaption, 8, 57, cueWidth - 16, 19, 12, true);

            float noticeWidth = Mathf.Min(234, size.x - 24);
            Place(raceNoticePlate, RaceTopCenter, new Vector2(0, thumbLayout ? -174 : -114), new Vector2(noticeWidth, 28));
            Caption(raceNoticeText, 8, 2, noticeWidth - 16, 23, 14, true);
        }

        private bool RefreshRaceHud()
        {
            if (!raceHud) return false;
            if (raceHud.gameObject.activeSelf != game.RaceActive)
            {
                raceHud.gameObject.SetActive(game.RaceActive);
                for (int i = 0; i < raceHiddenHud.Length; i++)
                {
                    GameObject node = raceHiddenHud[i];
                    if (game.RaceActive) raceHudWasVisible[i] = node.activeSelf;
                    else node.SetActive(raceHudWasVisible[i]);
                }
                racingTrack = raceItemShown = raceCue = -1;
                raceKph = -1;
                raceCuePlate.gameObject.SetActive(false);
                previousRaceLap = 1;
            }
            if (!game.RaceActive) return false;

            foreach (var node in raceHiddenHud)
                if (node.activeSelf) node.SetActive(false);
            Put(hudMenuCaption, "PAUZA");
            LayoutRaceHud();
            RaceTrack track = game.SelectedTrack;
            if (track.Index != racingTrack)
            {
                racingTrack = track.Index;
                Put(raceTrackText, track.Name.ToUpperInvariant());
                raceLiveMap.Configure(track, true);
            }
            raceLiveMap.SetNextGate(game.RaceNextGate);
            var (place, riders) = game.RaceHudStanding();
            bool timeTrial = riders < 1;
            Put(racePlaceText, timeTrial ? "SÓLO" : place + "/" + riders);
            Put(racePlaceLabel, timeTrial ? "NA ČAS" : "MIESTO");
            racePlaceText.fontSize = Mathf.RoundToInt((timeTrial ? 25 : 33) / interfaceScale);
            racePlaceText.color = timeTrial ? RaceFog : place == 1 ? RaceGold : RacePaper;
            Put(raceLapText, $"KOLO {game.RaceLapNumber}/{track.LapCount}");
            Put(raceTimeText, LumenGame.RaceTime(game.RaceLapClock));
            int gates = track.Gates.Length - 1;
            int passed = game.RaceStartSeconds > 0 || game.RaceNextGate == 1 ? 0
                : game.RaceNextGate == 0 ? gates : game.RaceNextGate - 1;
            Put(raceGateText, game.TrialSplit ?? (game.RaceNextGate == 0 ? "Cieľová brána" : $"Brány {passed}/{gates}"));
            for (int i = 0; i < raceGateMarks.Length; i++)
            {
                var mark = raceGateMarks[i];
                bool available = i < gates;
                if (mark.gameObject.activeSelf != available) mark.gameObject.SetActive(available);
                if (!available) continue;
                Stretch(mark.rectTransform, new Vector2(i / (float)gates, 0), new Vector2((i + 1f) / gates, 1));
                mark.rectTransform.offsetMax = new Vector2(-2, 0);
                mark.color = i < passed ? RaceAqua : i == passed ? RaceGold : RaceLine;
            }

            string action = game.RaceHudDriving switch
            {
                RaceDrivingState.Turbo => game.RaceDriftBoost ? "Turbo zo zákruty" : "Turbo",
                RaceDrivingState.Drift => game.RaceDriftPercent switch
                {
                    >= 100 => "Drift · nabité",
                    > 0 => $"Drift · {game.RaceDriftPercent} %",
                    _ => "Drift"
                },
                RaceDrivingState.Slow => game.RaceObstacleHit ? "Náraz · spomalenie" : "Spomalenie",
                RaceDrivingState.OffRoad => "Späť na vozovku",
                _ => ""
            };
            if (game.RaceKartAirborne && action.Length == 0) action = "Vo vzduchu";
            if (game.RaceHudShieldCharges > 0)
                action = (action.Length > 0 ? action + "  ·  " : "") + game.RaceShieldHud;
            if (action.Length == 0) action = game.Toast;
            bool showNotice = !string.IsNullOrEmpty(action) && game.RaceHudDriving != RaceDrivingState.Rescue;
            raceNoticePlate.gameObject.SetActive(showNotice);
            Put(raceNoticeText, action);
            raceNoticeText.color = game.RaceHudDriving is RaceDrivingState.Slow or RaceDrivingState.OffRoad ? RaceWarning
                : game.RaceDriftPercent >= 100 ? RaceGold : RaceAqua;

            int item = game.RaceHudItem;
            if (raceItemShown != item)
            {
                raceItemShown = item;
                raceItemAt = Time.unscaledTime;
                raceItemMark.Configure(item, RaceItemColors[Mathf.Clamp(item, 0, RaceItemColors.Length - 1)]);
            }
            var itemColor = RaceItemColors[Mathf.Clamp(item, 0, RaceItemColors.Length - 1)];
            raceItemArt.GetComponent<Image>().color = new Color(itemColor.r, itemColor.g, itemColor.b, item > 0 ? .22f : .14f);
            string hint = game.RacePickupHint;
            bool showItem = item > 0 || !string.IsNullOrEmpty(hint);
            raceItemPlate.gameObject.SetActive(showItem);
            Put(raceItemText, item > 0 ? game.RaceItemName : "Box s predmetom");
            raceItemText.color = item > 0 ? itemColor : RacePaper;
            Put(raceItemUseText, item > 0 ? TouchInterface ? game.RaceHasCompanion ? "Ťukni na Pet" : "Ťukni na Použiť"
                : "Použiť · E / X / □" : hint);
            return true;
        }

        private void RefreshRaceHudMotion()
        {
            if (!raceHud || !raceHud.gameObject.activeInHierarchy || !game.RaceActive || ModalOpen) return;
            if (racingTrack == game.SelectedTrack.Index)
            {
                Vector2 at = raceLiveMap.MapPoint(game.PlayerPosition);
                Rect bounds = raceLiveMap.rectTransform.rect;
                float inset = raceMapDriver.rect.width * .5f;
                raceMapDriver.localPosition = new Vector3(Mathf.Clamp(at.x, bounds.xMin + inset, bounds.xMax - inset),
                    Mathf.Clamp(at.y, bounds.yMin + inset, bounds.yMax - inset), 0);
                raceMapDriver.localRotation = Quaternion.Euler(0, 0, -game.PlayerYaw);
            }
            float now = Time.unscaledTime;
            bool reduceMotion = game.Save.Options.ReduceMotion;
            if (raceKph != game.RaceHudSpeed)
            {
                raceKph = game.RaceHudSpeed;
                Put(raceSpeedText, raceKph.ToString());
            }
            int active = Mathf.CeilToInt(game.RaceSpeedRatio * raceSpeedMarks.Length);
            for (int i = 0; i < raceSpeedMarks.Length; i++)
                raceSpeedMarks[i].color = i >= active ? RaceLine : i >= 8 ? RaceGold : RaceAqua;
            if (raceItemShown > 0)
            {
                float pulse = reduceMotion ? 0 : Mathf.Clamp01(1 - (now - raceItemAt) / .28f);
                raceItemArt.localScale = Vector3.one * (1 + pulse * pulse * .12f);
                raceItemFade.alpha = 1;
            }
            else
            {
                raceItemArt.localScale = Vector3.one;
                raceItemFade.alpha = .78f;
            }

            int lap = game.RaceLapNumber;
            if (lap != previousRaceLap)
            {
                previousRaceLap = lap;
                raceLapAt = now;
            }
            int cue = game.RaceHudDriving == RaceDrivingState.Rescue ? -2
                : game.RaceStartSeconds > 0 ? Mathf.CeilToInt(game.RaceStartSeconds)
                : game.RaceLapClock < .75f ? 0
                : lap > 1 && now - raceLapAt < 1.5f ? -3 : -1;
            if (cue != raceCue)
            {
                raceCue = cue;
                raceCueAt = now;
                raceCuePlate.gameObject.SetActive(cue != -1);
                Put(raceCueText, cue > 0 ? cue.ToString() : cue == 0 ? "ŠTART" : cue == -2 ? "NÁVRAT" : "KOLO " + lap);
                Put(raceCueCaption, cue > 0 ? game.TrialPursuit ? "Prvé kolo určí tvoje tempo" : "Priprav sa"
                    : cue == 0 ? "Preteky sa začali" : cue == -2 ? "Dron ťa vezie k bráne"
                    : game.TrialPursuit ? "Predbehni ducha prvého kola" : lap == game.SelectedTrack.LapCount ? "Záverečné kolo" : "Pokračuj");
                raceCueText.color = cue == -2 ? RaceWarning : cue == 0 || cue == -3 ? RaceAqua : RaceGold;
                raceCueText.fontSize = Mathf.RoundToInt((cue > 0 ? 45 : 32) / interfaceScale);
            }
            if (cue == -1) return;
            float pulseCue = reduceMotion ? 0 : Mathf.Clamp01(1 - (now - raceCueAt) / .23f);
            raceCuePlate.localScale = Vector3.one * (1 + pulseCue * pulseCue * .13f);
            raceCueFade.alpha = reduceMotion || cue > 0 || cue == -2 ? 1
                : Mathf.Clamp01((cue == 0 ? .75f - game.RaceLapClock : 1.5f - (now - raceLapAt)) * 8);
        }

        public void ShowRaceHub()
        {
            if (game.RaceActive) { ShowRacePause(); return; }
            Open("Nebeské preteky", "");
            FeaturePanel = "RACE";
            if (game.CanDriveRace)
            {
                var track = game.SelectedTrack;
                var kart = game.SelectedKart;
                SetModalScrollContext("race-setup/" + raceSetupPage);
                var tabs = CSSRow(body, MinimumTargetSize, true);
                string[] pages = { "Trať", "Motokára", "Ovládanie" };
                for (int page = 0; page < pages.Length; page++)
                {
                    int selected = page;
                    var tab = CompactButton(tabs, pages[page], () => OpenRaceSetupPage(selected),
                        raceSetupPage == page ? Selected : Lavender, 15);
                    tab.GetComponent<LumenButtonFocus>()?.MarkActive(raceSetupPage == page);
                    ButtonText(tab).alignment = TextAnchor.MiddleCenter;
                }
                if (raceSetupPage == 0)
                {
                    BuildRaceLicence(CompactCard(body, Cream), false);
                    BuildRaceCircuit(track);
                }
                if (raceSetupPage == 1) BuildRaceGarage(kart);
                if (raceSetupPage == 2)
                    BuildRaceControls();
                var launch = CSSRow(modalPanel, MinimumTargetSize, true);
                if (game.CanStartRace)
                {
                    CompactButton(launch, "Proti akadémii", game.StartRaceWithBots, Lime, 17);
                    CompactButton(launch, "Na čas", game.StartRace, Lavender, 16);
                }
                CompactButton(launch, "S priateľmi", ShowRaceOnline, game.SharedConnected ? Lime : Lavender, 16);
            }
            else
            {
                CompactLabel(body, "Preteky sú dostupné mimo VR a lokálneho LAN režimu.", 15, Muted);
                CompactButton(body, "Nebeská dráha · skoky", game.StartCourse, Lavender);
            }
            ApplyViewportLayout(true);
        }

        private void OpenRaceSetupPage(int page)
        {
            game.StopRacePreview();
            raceSetupPage = page;
            ShowRaceHub();
        }

        private void BuildRaceCircuit(RaceTrack track)
        {
            var circuit = CompactCard(body, Cream);
            var heading = CSSRow(circuit, MinimumTargetSize, true);
            CompactLabel(heading, track.Name, 27, Ink);
            var mementos = CompactButton(heading, "Pečate", ShowRaceMementos, Mint, 15);
            SetWidth(mementos.GetComponent<RectTransform>(), 82);
            mementos.GetComponent<LayoutElement>().flexibleWidth = 0;
            CompactLabel(circuit, $"{track.Length:0} m na kolo  ·  {track.LapCount} kolá", 15, Muted);
            RaceTrackPreview.Create(circuit, track, 148);
            CompactLabel(circuit, "Zlatá · skratky    Tyrkysové šípky · rampy    Oranžový kríž · prekážka", 14, Muted);
            CompactLabel(circuit, track.Obstacles.Count > 0 ? track.Obstacles[0].Name : track.Description, 16, Ink);
            var selector = CSSRow(circuit, MinimumTargetSize, true);
            CompactButton(selector, "‹  Predošlá", () => BrowseRaceTrack(-1), Lavender, 15);
            var index = CompactLabel(selector, $"{track.Index + 1}/{RaceTracks.Count}", 16, Ink);
            index.alignment = TextAnchor.MiddleCenter;
            SetWidth(index.rectTransform, 42);
            index.GetComponent<LayoutElement>().flexibleWidth = 0;
            CompactButton(selector, "Ďalšia  ›", () => BrowseRaceTrack(1), Lavender, 15);
        }

        private void BuildRaceGarage(KartSpec kart)
        {
            var garage = CompactCard(body, Cream);
            var swatches = CSSRow(garage, 6, true);
            foreach (Color finish in new[] { kart.Paint, kart.Trim })
            {
                var swatch = ImageNode("Kart paint", swatches, finish);
                swatch.raycastTarget = false;
                SetHeight(swatch.rectTransform, 6);
                swatch.GetComponent<LayoutElement>().flexibleWidth = 1;
            }
            CompactLabel(garage, kart.Name, 27, Ink);
            CompactLabel(garage, kart.Role + " · " + kart.Description, 16, Muted);
            var specs = CSSRow(garage, 54, true);
            KartMetric(specs, Mathf.RoundToInt(kart.TopSpeed * 3.6f) + " km/h", "Najvyššia rýchlosť");
            KartMetric(specs, Mathf.RoundToInt(kart.BoostSpeed * 3.6f) + " km/h", "S turbom");
            KartMetric(specs, $"{kart.BoostDuration:0.0} s", "Trvanie turba");
            CompactLabel(garage, LocalRaceCrew(), 16, Ink);
            if (game.RaceBest > 0)
                CompactLabel(garage, "Rekord motokáry na tejto trati · " + LumenGame.RaceTime(game.RaceBest), 15, Muted);
            var picker = CSSRow(garage, MinimumTargetSize, true);
            CompactButton(picker, "‹  Predošlá", () => BrowseRaceKart(-1), Lavender, 15);
            var index = CompactLabel(picker, $"{kart.Index + 1}/{KartCatalog.Count}", 16, Ink);
            index.alignment = TextAnchor.MiddleCenter;
            SetWidth(index.rectTransform, 42);
            index.GetComponent<LayoutElement>().flexibleWidth = 0;
            CompactButton(picker, "Ďalšia  ›", () => BrowseRaceKart(1), Lavender, 15);
            CompactButton(garage, "Vypočuť motor", game.PreviewRaceKart, Lavender, 16);
        }

        private void KartMetric(Transform row, string value, string title)
        {
            var metric = TextColumn(row);
            CompactLabel(metric, value, 18, Ink);
            CompactLabel(metric, title, 12, Muted);
        }

        private void BuildRaceControls()
        {
            RaceGuideLine("Jazda", RaceControls());
            RaceGuideLine("Minimapa", "Tyrkysová šípka ukazuje tvoju motokáru, zlatý kosoštvorec ďalšiu bránu. Bodkovaná vetva je skratka.");
            RaceGuideLine("Jazda na čas", "V prvom kole si vytvoríš vlastnú stopu. V druhom uvidíš svoju prvú jazdu ako tyrkysovú motokáru. Pri každej bráne zistíš svoj náskok alebo stratu.");
            RaceGuideLine("Predmety", RaceItemHelp());
            RaceGuideLine("Rampy", "Nabehni v smere šípky. Tyrkysová turbo rampa pridá zrýchlenie po dopade.");
            RaceGuideLine("Mimo cesty", "Tráva ťa spomalí. Vráť sa na asfalt a prejdi rozsvietenou bránou. Ak spadneš z ostrova, vyzdvihne ťa dron.");
            RaceGuideLine("Prekážky", "Pred prekážkou uvoľni smer a skoč. Pri pohyblivej prekážke môžeš obísť jej dráhu.");
            CompactButton(body, "Nebeská dráha · skoky", game.StartCourse, Lavender, 16);
        }

        private void RaceGuideLine(string title, string detail)
        {
            var row = CompactCard(body, Cream);
            CompactLabel(row, title, 18, Ink);
            CompactLabel(row, detail, 16, Muted);
        }

        private void BrowseRaceKart(int direction)
        {
            game.SelectRaceKart(direction);
            ShowRaceHub();
        }

        private void BrowseRaceTrack(int direction)
        {
            game.SelectRaceTrack(direction);
            ShowRaceHub();
        }

        public void ShowRaceOnline()
        {
            game.StopRacePreview();
            Open("Preteky s priateľmi", "");
            FeaturePanel = "RACE-ONLINE";
            var race = game.SharedConnected ? game.Online.Race : null;
            shownRaceLobby = RaceLobbySignature(race);
            if (!game.SharedConnected)
            {
                CompactLabel(body, "Vytvor miestnosť alebo zadaj kód od kamaráta. V miestnosti potom otvor Preteky.", 16, Ink);
                CompactButton(body, "Miestnosti a kód", ShowMultiplayer, Lime, 18);
            }
            else
            {
                CompactLabel(body, "Miestnosť " + game.Online.Room.code, 15, Brass);
                if (race == null || race.status == "cancelled")
                {
                    CompactLabel(body, game.SelectedTrack.Name + " · " + game.SelectedKart.Name, 20, Chalk);
                    CompactLabel(body, "Po vytvorení sa môžu kamaráti pridať. Na štart treba aspoň dvoch jazdcov.", 16, Muted);
                    CompactButton(body, "Vytvoriť preteky", game.CreateOnlineRace, Lime, 18);
                }
                else BuildOnlineRaceLobby(race);
            }
            CompactButton(body, "Výber trate a motokáry", ShowRaceHub, Lavender, 16);
            ApplyViewportLayout(true);
        }

        internal void RefreshRaceOnline()
        {
            if (Time.unscaledTime < raceLobbyRefreshAt) return;
            raceLobbyRefreshAt = Time.unscaledTime + .16f;
            var race = game.SharedConnected ? game.Online.Race : null;
            if (shownRaceLobby != RaceLobbySignature(race)) ShowRaceOnline();
        }

        private string RaceLobbySignature(OnlineRace race) => (game.SharedConnected ? game.Online.Room.code : "") + "|"
            + race?.id + "|" + race?.status + "|" + (race?.players == null ? "" : string.Join("|", race.players.Where(p => p != null)
                .Select(p => $"{p.id}:{p.name}:{p.kart}:{p.finishedAt}:{p.abandoned}:{game.FindRacePeer(p.id)?.pet}")));

        private void BuildOnlineRaceLobby(OnlineRace race)
        {
            var track = RaceTracks.Get(race.track);
            var riders = (race.players ?? Array.Empty<OnlineRacePlayer>()).Where(p => p != null).ToArray();
            bool lobby = race.status == "lobby";
            bool finished = race.status == "finished";
            var self = game.FindLocalRacePlayer(race);
            CompactLabel(body, track.Name, 25, Chalk);
            CompactLabel(body, lobby ? $"{riders.Length}/8 jazdcov" : finished ? "Výsledky" : "Preteky prebiehajú", 16, Brass);
            if (self != null && !self.abandoned && self.finishedAt > 0) BuildRaceMementoCard(track.Index, true, race.id);
            int place = 0;
            foreach (var rider in riders.OrderBy(p => p.abandoned ? 2 : p.finishedAt > 0 ? 0 : 1).ThenBy(p => p.timeMs))
            {
                string detail = rider.abandoned ? "Odstúpil" : rider.finishedAt > 0
                    ? $"{++place}. miesto · {LumenGame.RaceTime(rider.timeMs / 1000f)}"
                    : lobby ? KartCatalog.Get(rider.kart).Name : finished ? "Nedokončil" : "Na trati";
                var peer = game.FindRacePeer(rider.id);
                string driver = rider.name + (rider.id == game.Online.IdentityId ? " (ty)" : "");
                string companion = CompanionRules.Find(peer?.pet)?.Name;
                string crew = peer == null ? driver : RaceCrew(driver, companion);
                CompactLabel(body, crew + " · " + detail, 16, Ink);
            }
            if (lobby)
            {
                CompactLabel(body, RaceItemHelp(), 15, Muted);
                if (self == null) CompactButton(body, "Pridať sa s " + game.SelectedKart.Name, game.JoinOnlineRace, Lime, 18);
                else if (race.hostId == game.Online.IdentityId && riders.Length >= 2)
                    CompactButton(body, "Spustiť preteky", game.StartOnlineRace, Lime, 18);
                else CompactLabel(body, race.hostId == game.Online.IdentityId ? "Čaká sa na ďalšieho jazdca." : "Počkaj, kým organizátor spustí štart.", 16, Muted);
                if (self != null && self.kart != game.SelectedKart.Index)
                    CompactButton(body, "Použiť " + game.SelectedKart.Name, game.JoinOnlineRace, Lavender, 16);
                if (self != null) CompactButton(body, "Odísť z pretekov", game.LeaveOnlineLobby, Lavender, 16);
            }
            else if (finished)
                CompactButton(body, "Nové preteky", game.CreateOnlineRace, Lime, 18);
        }

        private void ShowRacePause()
        {
            Open(game.SelectedTrack.Name, "PAUZA");
            FeaturePanel = "RACE-PAUSE";
            CompactButton(body, "Pokračovať v jazde", CloseModal, Lime, 18);
            CompactButton(body, "Vrátiť k bráne (+2 s)", game.ReturnRaceKart, Lavender);
            CompactButton(body, "Ukončiť jazdu", game.LeaveRace, Cream);
            if (game.RaceOnlineActive) CompactLabel(body, "Čas spoločných pretekov beží ďalej.", 15, Muted);
            ApplyViewportLayout(true);
        }

        public void ShowRaceResult(float seconds, float firstLap, bool personalBest, string podium = null)
        {
            Open("V cieli!", game.SelectedTrack.Name);
            FeaturePanel = "RACE-RESULT";
            var score = CompactCard(body, Mint);
            var badge = CompactLabel(score, podium ?? game.RaceMedalForTrack(seconds), 18, Ink);
            badge.alignment = TextAnchor.MiddleCenter;
            var finishTime = CompactLabel(score, LumenGame.RaceTime(seconds), 43, Ink);
            finishTime.alignment = TextAnchor.MiddleCenter;
            var crew = CompactLabel(score, LocalRaceCrew() + " · " + game.SelectedKart.Name, 15, Muted);
            crew.alignment = TextAnchor.MiddleCenter;
            var splits = CSSRow(score, 47, true);
            KartMetric(splits, LumenGame.RaceTime(firstLap), "1. kolo");
            KartMetric(splits, LumenGame.RaceTime(seconds - firstLap), "2. kolo");
            if (podium == null && firstLap > 0)
                CompactLabel(score, "Oproti prvému kolu · " + LumenGame.FormatTrialGap(seconds - 2 * firstLap), 16, Ink);
            CompactLabel(body, personalBest ? "Nový rekord tejto relácie" : "Rekord tejto relácie · " + LumenGame.RaceTime(game.RaceBest), 17, Purple);
            BuildRaceMementoCard(game.SelectedTrack.Index, true);
            if (podium != null)
            {
                var rivals = CompactCard(body, Cream);
                CompactLabel(rivals, "Súperi z akadémie", 17, Brass);
                foreach (int index in Enumerable.Range(0, LumenGame.RaceNpcCount)
                    .OrderBy(index => game.RaceNpcFinishTime(index) > 0 ? game.RaceNpcFinishTime(index) : float.PositiveInfinity))
                {
                    var npc = LumenGame.GetRaceNpc(index);
                    float finish = game.RaceNpcFinishTime(index);
                    CompactLabel(rivals, RaceCrew(npc.Name, npc.PetName) + " · "
                        + (finish > 0 ? LumenGame.RaceTime(finish) : "Ešte na trati"), 15, Ink);
                }
            }
            CompactButton(body, "Jazdiť znova", podium != null ? (Action)game.StartRaceWithBots : game.StartRace, Lime, 18);
            CompactButton(body, "Vybrať motokáru", ShowRaceHub, Lavender, 16);
            CompactButton(body, "Späť do akadémie", CloseModal, Lavender);
            ApplyViewportLayout(true);
        }

        private string RaceControls() => TouchInterface
            ? "Páčka ovláda jazdu. Drift v priamke skočí. V zákrute podrž plyn a smer pre krátke turbo."
            : "W/S plyn a brzda · A/D smer · medzerník skok alebo drift · ovládač A/×. V drifte podrž plyn a smer pre krátke turbo.";

        private string RaceItemHelp() => "V bránach 1 a 2 prejdi cez jeden z troch boxov. Vezmeš len ten, ktorého sa dotkneš."
            + (TouchInterface ? " Použi Pet alebo Použiť." : " Aktivuj E alebo X/□.");

        private string RaceItemHudLine()
        {
            if (!game.HasRaceItem) return game.RaceShieldHud.Length > 0 ? game.RaceShieldHud : game.RacePickupHint;
            string action = TouchInterface ? game.RaceHasCompanion ? "Ťukni na Pet" : "Ťukni na Použiť" : "E / X / □";
            return game.RaceItemName + " · " + action;
        }

        private string LocalRaceCrew()
        {
            var pet = game.Save?.Companions?.Equipped;
            string companion = string.IsNullOrWhiteSpace(pet?.Nickname) ? CompanionRules.Find(pet?.SpeciesId)?.Name : pet.Nickname;
            return RaceCrew(game.Profile.DisplayName, companion);
        }

        private static string RaceCrew(string driver, string companion)
            => string.IsNullOrWhiteSpace(companion) ? driver + " · bez peta" : driver + " + " + companion;
    }

    [RequireComponent(typeof(CanvasRenderer))]
    internal sealed class RaceItemMark : MaskableGraphic
    {
        private int item;

        internal void Configure(int code, Color tint)
        {
            item = code;
            color = tint;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            Rect rect = rectTransform.rect;
            float scale = Mathf.Min(rect.width, rect.height) * .5f;
            Vector2 center = rect.center;
            Vector2 At(float x, float y) => center + new Vector2(x, y) * scale;

            void Segment(Vector2 from, Vector2 to)
            {
                Vector2 tangent = to - from;
                Vector2 normal = new Vector2(-tangent.y, tangent.x).normalized * scale * .072f;
                int start = mesh.currentVertCount;
                mesh.AddVert(from - normal, color, Vector2.zero);
                mesh.AddVert(from + normal, color, Vector2.zero);
                mesh.AddVert(to + normal, color, Vector2.zero);
                mesh.AddVert(to - normal, color, Vector2.zero);
                mesh.AddTriangle(start, start + 1, start + 2);
                mesh.AddTriangle(start, start + 2, start + 3);
            }

            void Path(params Vector2[] points)
            {
                for (int i = 1; i < points.Length; i++)
                    Segment(points[i - 1], points[i]);
            }

            void Ring(float radius, int sides)
            {
                Vector2 previous = At(radius, 0);
                for (int step = 1; step <= sides; step++)
                {
                    float angle = Mathf.PI * 2 * step / sides;
                    Vector2 point = At(Mathf.Cos(angle) * radius, Mathf.Sin(angle) * radius);
                    Segment(previous, point);
                    previous = point;
                }
            }

            switch (item)
            {
                case 1: // Turbo
                    Path(At(.13f,.92f),At(-.6f,-.05f),At(-.1f,-.05f),At(-.2f,-.92f),At(.61f,.18f),At(.13f,.18f),At(.13f,.92f));
                    break;
                case 2: // Grip
                    Path(At(-.89f,.33f),At(-.57f,.03f),At(-.25f,.33f),At(.06f,.03f),At(.37f,.33f),At(.85f,-.09f));
                    Path(At(-.89f,-.36f),At(-.57f,-.67f),At(-.25f,-.36f),At(.06f,-.67f),At(.37f,-.36f),At(.85f,-.78f));
                    break;
                case 3: // Shield
                case 8: // Double shield
                    Path(At(0,.85f),At(.71f,.54f),At(.61f,-.29f),At(0,-.85f),At(-.61f,-.29f),At(-.71f,.54f),At(0,.85f));
                    if (item == 8) Path(At(-.33f,.25f),At(0,.48f),At(.33f,.25f),At(0,-.35f),At(-.33f,.25f));
                    break;
                case 4: // Trap
                    Path(At(0,.78f),At(.87f,-.61f),At(-.87f,-.61f),At(0,.78f));
                    Segment(At(0,.3f),At(0,-.11f));
                    Segment(At(0,-.32f),At(0,-.43f));
                    break;
                case 5: // Pulse
                    Ring(.85f, 16);
                    Ring(.47f, 12);
                    Ring(.12f, 8);
                    break;
                case 6: // Magnet
                    Path(At(-.65f,.72f),At(-.65f,-.33f),At(-.4f,-.65f),At(.4f,-.65f),At(.65f,-.33f),At(.65f,.72f));
                    Segment(At(-.81f,.47f),At(-.44f,.47f));
                    Segment(At(.44f,.47f),At(.81f,.47f));
                    break;
                case 7: // Spring
                    Path(At(-.65f,-.68f),At(.44f,-.45f),At(-.52f,-.15f),At(.45f,.15f),At(-.47f,.43f),At(.5f,.72f));
                    break;
                default: // Mystery box
                    Path(At(0,.87f),At(.87f,0),At(0,-.87f),At(-.87f,0),At(0,.87f));
                    Path(At(-.23f,.31f),At(.23f,.31f),At(.23f,.10f),At(0,-.11f));
                    Segment(At(0,-.32f),At(0,-.45f));
                    break;
            }
        }
    }
}
