using System;
using System.Collections.Generic;
using Lumen.World;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Lumen.Runtime
{
    public sealed partial class LumenHud
    {
        private RectTransform mapWindow, mapFrame, mapKey, mapCompactKey;
        private LumenMapTerrain mapTerrain;
        private LumenMapMarker mapMarker;
        private readonly List<Text> mapPlaceLabels = new List<Text>();
        private readonly List<RectTransform> mapPlaceFrames = new List<RectTransform>();
        private readonly List<Vector3> mapPlacePositions = new List<Vector3>();
        private Text mapPosition, mapWaypoint, mapCompactPosition, mapCompactWaypoint;
        private Button mapClear, mapCompactClear;
        private Vector3? mapDestination;
        private string mapDestinationName;
        private Vector2 mapLastSize;
        private readonly Text[] mapCategoryCaptions = new Text[3];
        private static readonly string[] MapNarrowCategoryNames = { "Učivo", "Cesty", "Hub" };
        private static readonly string[] MapWideCategoryNames = { "Učenie", "Výpravy", "Zázemie" };
        private static readonly string[] MapExpeditionLabels = { "I  Príliv\nzlomkov", "II  Geometrické\nruiny", "III  Observatórium\nrovníc" };
        private static readonly string[] MapExpeditionShortLabels = { "I", "II", "III" };
        private static readonly Color MapPaper = new Color(.97f, .941f, .865f);
        private static readonly Color MapInk = new Color(.13f, .23f, .27f);
        private static readonly Color MapMuted = new Color(.32f, .39f, .37f);
        private static readonly Color MapGold = new Color(.69f, .50f, .26f);
        private int mapCategoryMode = -1;

        public void ToggleMap()
        {
            if (ModalOpen && (FeaturePanel == "MAP" || FeaturePanel == "MAP-PLACES" || FeaturePanel == "MAP-LEGEND" || FeaturePanel == "WILD-MAP")) CloseModal();
            else if (!ModalOpen) ShowMap();
        }

        public void ShowMap()
        {
            if (!game.Save.HasCreatedProfile) { ShowProfile(true); return; }
            if (game.WildWorldActive) { ShowWildWorldMap(); return; }
            if (game.Save.Tutorial.Active && !game.Save.Tutorial.OpenedMap)
            { game.Save.Tutorial.OpenedMap = true; ProfileStore.Save(game.Save); }
            Open("Mapa akadémie", ""); FeaturePanel = "MAP";
            mapLastSize = Vector2.zero;
            mapPlaceLabels.Clear(); mapPlacePositions.Clear(); mapPlaceFrames.Clear();
            mapWindow = new GameObject("Spatial map", typeof(RectTransform), typeof(LayoutElement)).GetComponent<RectTransform>();
            mapWindow.SetParent(body, false);
            mapWindow.GetComponent<LayoutElement>().minHeight = 260;
            mapWindow.GetComponent<LayoutElement>().preferredHeight = Mathf.Max(300, UiViewportSize.y / interfaceScale - 156);
            mapFrame = ImageNode("North-up map", mapWindow, new Color(.115f, .29f, .33f)).rectTransform;
            var terrainObject = new GameObject("Islands bridges and stations", typeof(RectTransform), typeof(LumenMapTerrain));
            terrainObject.transform.SetParent(mapFrame, false);
            mapTerrain = terrainObject.GetComponent<LumenMapTerrain>(); Stretch(mapTerrain.rectTransform, Vector2.zero, Vector2.one);
            mapTerrain.Initialize(game.World);
            AddMapPlace("NÁMESTIE", new Vector3(0, 0, -7));
            for (int i = 0; i < AcademyWorld.SectionPositions.Length; i++)
                AddMapPlace(AcademyWorld.SchoolSubjectNames[i], AcademyWorld.SectionPositions[i] + new Vector3(0, 0, -6));
            for (int i = 0; i < AcademyWorld.ExpeditionCenters.Length; i++)
                AddMapPlace(MapExpeditionLabels[i], AcademyWorld.ExpeditionCenters[i] + new Vector3(0, 0, 1));
            AddMapPlace("Ostrov\nspoločníkov", AcademyWorld.CompanionIsleCenter + Vector3.forward * 5);
            AddMapPlace("40 m", new Vector3(61, 0, -82));
            var markerObject = new GameObject("Your position and waypoint", typeof(RectTransform), typeof(LumenMapMarker));
            markerObject.transform.SetParent(mapFrame, false);
            mapMarker = markerObject.GetComponent<LumenMapMarker>(); Stretch(mapMarker.rectTransform, Vector2.zero, Vector2.one);
            mapMarker.Initialize(game.World);
            mapMarker.Selected = SelectMapDestination;

            mapKey = CompactCard(mapWindow, MapPaper); mapKey.name = "Map route";
            var desktopLayout = mapKey.GetComponent<VerticalLayoutGroup>();
            desktopLayout.padding = new RectOffset(15, 15, 16, 16);
            desktopLayout.spacing = 7;
            var routeHeading = CompactLabel(mapKey, "Navigácia", 25, MapInk);
            routeHeading.font = ChooseFont(routeHeading.text, Resources.Load<Font>("Fonts/CormorantSC-SemiBold") ?? headingFont);
            Rule(mapKey, MapGold);
            CompactLabel(mapKey, "POLOHA", 12, MapMuted);
            mapPosition = CompactLabel(mapKey, "Námestie", 18, MapInk);
            Rule(mapKey, new Color(MapGold.r, MapGold.g, MapGold.b, .32f));
            CompactLabel(mapKey, "CIEĽ", 12, MapMuted);
            mapWaypoint = CompactLabel(mapKey, "Klikni na mapu alebo vyber cieľ.", 15, MapInk);
            CompactButton(mapKey, "Vybrať cieľ", () => ShowMapPlaces(0), Lime, 16);
            var keyActions = CSSRow(mapKey, MinimumTargetSize, true);
            mapClear = CompactButton(keyActions, "Zrušiť", ClearMapDestination, Lavender, 15);
            CompactButton(keyActions, "Legenda", ShowMapLegend, Lavender, 15);
            if (!TouchInterface) CompactLabel(mapKey, "M · zatvoriť mapu", 13, MapMuted);

            mapCompactKey = CompactCard(mapWindow, MapPaper); mapCompactKey.name = "Compact map route";
            mapCompactPosition = CompactLabel(mapCompactKey, "", 13, MapMuted);
            mapCompactWaypoint = CompactLabel(mapCompactKey, "Klepni na mapu alebo vyber cieľ.", 15, MapInk);
            var footer = CSSRow(mapCompactKey, MinimumTargetSize, true);
            CompactButton(footer, "Ciele", () => ShowMapPlaces(0), Lime, 15);
            mapCompactClear = CompactButton(footer, "Zrušiť", ClearMapDestination, Lavender, 15);
            CompactButton(footer, "Legenda", ShowMapLegend, Lavender, 15);
            Canvas.ForceUpdateCanvases();
            LayoutRebuilder.ForceRebuildLayoutImmediate(modalPanel);
            RefreshMap();
        }

        private void AddMapPlace(string title, Vector3 position)
        {
            bool scale = title == "40 m";
            var plaque = ImageNode("Map nameplate", mapFrame, scale ? Color.clear : new Color(.98f, .95f, .87f, .94f));
            plaque.raycastTarget = false;
            if (!scale)
            {
                var shadow = plaque.gameObject.AddComponent<Shadow>();
                shadow.effectColor = new Color(.045f, .14f, .17f, .58f);
                shadow.effectDistance = new Vector2(0, -2);
            }
            Color textColor = scale ? MapPaper : MapInk;
            var text = CompactLabel(plaque.transform, title, 13, textColor); text.raycastTarget = false;
            Stretch(text.rectTransform, Vector2.zero, Vector2.one);
            text.rectTransform.offsetMin = new Vector2(4, 0);
            text.rectTransform.offsetMax = new Vector2(-4, 0);
            text.gameObject.name = "Map label " + title.Replace('\n', ' ');
            text.alignment = TextAnchor.MiddleCenter; text.lineSpacing = 1;
            text.horizontalOverflow = HorizontalWrapMode.Overflow; text.verticalOverflow = VerticalWrapMode.Overflow;
            mapPlaceLabels.Add(text); mapPlacePositions.Add(position); mapPlaceFrames.Add(plaque.rectTransform);
        }

        private void ShowMapPlaces(int category)
        {
            Open("Vyber cieľ", "MAPA AKADÉMIE"); FeaturePanel = "MAP-PLACES";
            SetModalScrollContext("category/" + category);
            var tabs = CSSRow(body, MinimumTargetSize, true);
            tabs.name = "Map categories";
            mapCategoryMode = -1;
            for (int i = 0; i < mapCategoryCaptions.Length; i++)
            {
                int selected = i;
                var tab=CompactButton(tabs,"",()=>ShowMapPlaces(selected),i==category?Selected:Lavender,15);
                mapCategoryCaptions[i]=ButtonText(tab);
            }
            RefreshMapPlaceCategories();
            foreach (var place in AcademyMapPlaces.ForCategory(game.World, category))
            {
                var selected = place;
                var card = CompactCard(body, Cream);
                int distance = Mathf.RoundToInt(AcademyNavigation.Distance(game.PlayerPosition, place.Position));
                var destination = CompactButton(card, place.Title + " · " + distance + " m", () => {
                    SetAcademyWaypoint(selected.Position, selected.Title);
                    ShowMap();
                }, Lavender, 16);
                destination.name = "Map destination " + selected.Id;
                CompactLabel(card, place.Description, 14, Muted);
            }
            CompactButton(body, "Späť na mapu", ShowMap, Lavender, 16);
        }

        private void ShowMapLegend()
        {
            Open("Legenda mapy", "MAPA AKADÉMIE"); FeaturePanel = "MAP-LEGEND";
            var navigation = CompactCard(body, Cream);
            CompactLabel(navigation, "Trasa", 20, Ink);
            CompactLabel(navigation, "Biela šípka ukazuje tvoju polohu. Zlatý kosoštvorec označuje cieľ. Zlatá čiara vedie cez mosty, modrá prerušovaná cez portál.", 16, Ink);
            var landmarks = CompactCard(body, Cream);
            CompactLabel(landmarks, "Miesta", 20, Ink);
            CompactLabel(landmarks, "Kruh · cvičenie alebo test\nŠtvorec · učebnica\nZlatý kosoštvorec · skúška alebo aréna\nČervený kosoštvorec · obchod\nDvojitý kruh · portál\nMalé bloky · nebeská dráha", 16, Ink);
            CompactLabel(landmarks, "1 Matematika · 2 Chémia · 3 Fyzika\n4 Biológia · 5 Geografia · 6 Dejepis\nI Príliv · II Ruiny · III Observatórium", 15, Muted);
            CompactButton(body, "Späť na mapu", ShowMap, Lime, 16);
        }

        private void RefreshMapPlaceCategories()
        {
            if (FeaturePanel != "MAP-PLACES" || !ModalOpen) return;
            bool narrow = UiViewportSize.x < 480;
            int mode = narrow ? 1 : 0;
            if (mode == mapCategoryMode) return;
            bool resized = mapCategoryMode >= 0;
            float scrollOffset = body.anchoredPosition.y;
            string[] names = narrow ? MapNarrowCategoryNames : MapWideCategoryNames;
            for (int i = 0; i < mapCategoryCaptions.Length; i++)
            {
                var caption = mapCategoryCaptions[i]; if (!caption) continue;
                caption.text = names[i]; caption.font = ChooseFont(names[i], font);
                caption.alignment = narrow ? TextAnchor.MiddleCenter : TextAnchor.MiddleLeft;
                float inset = narrow ? 6 : 12;
                caption.rectTransform.offsetMin = new Vector2(inset, 6);
                caption.rectTransform.offsetMax = new Vector2(-inset, -6);
            }
            mapCategoryMode = mode;
            if (mapCategoryCaptions[0])
                LayoutRebuilder.MarkLayoutForRebuild((RectTransform)mapCategoryCaptions[0].transform.parent.parent);
            if (resized && body.GetComponentInParent<LumenScrollRect>() is LumenScrollRect scroll)
            {
                Canvas.ForceUpdateCanvases();
                LayoutRebuilder.ForceRebuildLayoutImmediate(modalPanel);
                LayoutRebuilder.ForceRebuildLayoutImmediate(body);
                float hidden = Mathf.Max(0, body.rect.height - scroll.viewport.rect.height);
                scroll.StopMovement();
                scroll.verticalNormalizedPosition = hidden > .001f ? 1 - Mathf.Clamp01(scrollOffset / hidden) : 1;
            }
        }

        public void RefreshMap()
        {
            if (FeaturePanel == "WILD-MAP") { RefreshWildMap(); return; }
            // Update only the three captions during rotation/resizing: retain this page, focus and scroll.
            RefreshMapPlaceCategories();
            if (FeaturePanel != "MAP" || !ModalOpen || !mapWindow || !mapTerrain || !mapMarker || game == null) return;
            var scroll = body.GetComponentInParent<ScrollRect>();
            float available = scroll && scroll.viewport.rect.height > 10 ? scroll.viewport.rect.height - 4 : UiViewportSize.y / interfaceScale - 156;
            float width = Mathf.Max(200, mapWindow.rect.width);
            // Very short windows scroll the complete map/key instead of overlapping them.
            float height = Mathf.Max(width >= 780 ? 352 : 365, available);
            var sizing = mapWindow.GetComponent<LayoutElement>();
            if (Mathf.Abs(sizing.preferredHeight - height) > .5f) { sizing.preferredHeight = height; LayoutRebuilder.MarkLayoutForRebuild(body); }
            var size = new Vector2(width, height);
            if ((size - mapLastSize).sqrMagnitude > .5f)
            {
                mapLastSize = size;
                bool wide = width >= 780;
                mapKey.gameObject.SetActive(wide); mapCompactKey.gameObject.SetActive(!wide);
                if (wide)
                {
                    MapRect(mapFrame, 0, 0, width - 244, height);
                    MapRect(mapKey, width - 236, 0, 236, height);
                }
                else
                {
                    float keyHeight = Mathf.Max(120, MinimumTargetSize + 78);
                    MapRect(mapFrame, 0, 0, width, Mathf.Max(170, height - keyHeight - 6));
                    MapRect(mapCompactKey, 0, height - keyHeight, width, keyHeight);
                }
                LayoutRebuilder.ForceRebuildLayoutImmediate(mapWindow);
                Rect frame = mapTerrain.rectTransform.rect;
                Rect plot = AcademyMapGeometry.SquarePlot(frame, 18);
                bool numbered = plot.width < 360;
                for (int i = 0; i < mapPlaceLabels.Count; i++)
                {
                    var text = mapPlaceLabels[i];
                    bool section = i >= 1 && i <= 6, expedition = i >= 7 && i <= 9;
                    text.fontSize = plot.width < 360 ? 12 : 13;
                    if (i == 0) text.text = numbered ? "HUB" : "NÁMESTIE";
                    if (section) text.text = numbered ? i.ToString() : AcademyWorld.SchoolSubjectNames[i - 1];
                    if (expedition) text.text = numbered ? MapExpeditionShortLabels[i - 7] : MapExpeditionLabels[i - 7];
                    if (i == 10) text.text = numbered ? "Spoločníci" : "Ostrov\nspoločníkov";
                    float labelWidth = numbered && (section || expedition) ? 28 : section ? Mathf.Max(48, plot.width * .19f) : expedition ? Mathf.Max(58, plot.width * .25f) : numbered ? 62 : 100;
                    labelWidth = Mathf.Max(labelWidth, Mathf.Ceil(text.preferredWidth) + 10);
                    float labelHeight = Mathf.Max(text.text.IndexOf('\n') >= 0 ? 35 : 21, Mathf.Ceil(text.preferredHeight) + 2);
                    Vector2 plaquePosition = AcademyMapGeometry.Project(mapPlacePositions[i], plot);
                    if (i == 10)
                    {
                        // The western expedition and companion island are close, especially on phone-size plots.
                        var westernExpedition = mapPlaceFrames[7];
                        float combinedHalfWidth = (labelWidth + westernExpedition.sizeDelta.x) * .5f;
                        if (Mathf.Abs(plaquePosition.x - westernExpedition.anchoredPosition.x) < combinedHalfWidth + 4f)
                            plaquePosition.y = Mathf.Max(plaquePosition.y,
                                westernExpedition.anchoredPosition.y + (labelHeight + westernExpedition.sizeDelta.y) * .5f + 5f);
                    }
                    plaquePosition.x = Mathf.Clamp(plaquePosition.x, frame.xMin + labelWidth * .5f + 3, frame.xMax - labelWidth * .5f - 3);
                    plaquePosition.y = Mathf.Clamp(plaquePosition.y, frame.yMin + labelHeight * .5f + 3, frame.yMax - labelHeight * .5f - 3);
                    Anchor(mapPlaceFrames[i], new Vector2(.5f, .5f), new Vector2(.5f, .5f), plaquePosition, new Vector2(labelWidth, labelHeight));
                }
                mapTerrain.SetVerticesDirty(); mapMarker.SetVerticesDirty();
            }
            Vector3 player = game.PlayerPosition;
            Vector3 cameraForward = game.ViewCamera ? game.ViewCamera.transform.forward : Vector3.forward;
            mapMarker.SetState(player, game.PlayerYaw, Mathf.Atan2(cameraForward.x, cameraForward.z) * Mathf.Rad2Deg, mapDestination);
            string area = MapAreaName(player);
            Put(mapPosition, area);
            Put(mapCompactPosition, "Si tu · " + area);
            string destinationLabel = mapDestinationName ?? "Orientačný bod";
            if (destinationLabel.Length > 42) destinationLabel = destinationLabel.Substring(0, 39) + "…";
            string waypoint = mapDestination.HasValue
                ? destinationLabel + " · " + Mathf.RoundToInt(AcademyNavigation.Distance(player, mapDestination.Value)) + " m vzdušnou čiarou"
                : TouchInterface ? "Klepni na mapu alebo vyber cieľ." : "Klikni na mapu alebo vyber cieľ.";
            Put(mapWaypoint, waypoint); Put(mapCompactWaypoint, waypoint);
            mapClear.interactable = mapCompactClear.interactable = mapDestination.HasValue;
        }

        private static void MapRect(RectTransform rect, float left, float top, float width, float height)
        {
            rect.anchorMin = rect.anchorMax = new Vector2(0, 1); rect.pivot = new Vector2(0, 1);
            rect.anchoredPosition = new Vector2(left, -top); rect.sizeDelta = new Vector2(width, height);
        }

        private void SelectMapDestination(Vector3 world)
        {
            string name = "Orientačný bod";
            float closest = 5f;
            Vector3 requested = world;
            if (game.World != null)
                foreach (var station in game.World.Stations)
                {
                    if (!station) continue;
                    Vector3 p = station.transform.position; float d = Vector2.Distance(new Vector2(requested.x, requested.z), new Vector2(p.x, p.z));
                    if (d < closest) { closest = d; world = new Vector3(p.x, 0, p.z); name = station.Prompt; }
                }
            SetAcademyWaypoint(world, name);
            RefreshMap();
        }

        private void SetAcademyWaypoint(Vector3 position, string name)
        {
            mapDestination = AcademyNavigation.ClampToFloor(position);
            mapDestinationName = name;
        }

        private bool TrySetAcademyStationWaypoint(string stationId)
        {
            if (game.WildWorldActive) return false;
            var station = AcademyMapPlaces.FindStation(game.World, stationId);
            if (!station) return false;
            SetAcademyWaypoint(station.transform.position, station.Prompt);
            return true;
        }

        private void GuideToAcademyStation(string stationId)
        {
            if (!TrySetAcademyStationWaypoint(stationId)) return;
            CloseModal();
            RefreshNavigation();
        }

        private void ClearMapDestination() { mapDestination = null; mapDestinationName = null; RefreshMap(); RefreshNavigation(); }

        private static string MapAreaName(Vector3 position)
        {
            Vector2 flat = new Vector2(position.x, position.z);
            if (AcademyNavigation.Area(position) == AcademyNavigation.CompanionIsleArea) return AcademyWorld.CompanionIsleName;
            for (int i = 0; i < AcademyWorld.ExpeditionCenters.Length; i++)
            {
                var p = AcademyWorld.ExpeditionCenters[i];
                if (Vector2.Distance(flat, new Vector2(p.x, p.z)) < 13) return AcademyWorld.ExpeditionNames[i];
            }
            for (int i = 0; i < AcademyWorld.SectionPositions.Length; i++)
            {
                var p = AcademyWorld.SectionPositions[i];
                if (Vector2.Distance(flat, new Vector2(p.x, p.z)) < 17) return AcademyWorld.SchoolDistrictNames[i];
            }
            return flat.magnitude <= 20 ? "Námestie akadémie" : "Mosty a nebeská dráha";
        }
    }

    /// <summary>Small flat UI meshes, shared by the static chart and its live marker.</summary>
    public abstract class LumenMapGraphic : MaskableGraphic
    {
        protected Rect Plot => AcademyMapGeometry.SquarePlot(rectTransform.rect, 18);
        protected Vector2 Point(Vector3 world) => AcademyMapGeometry.Project(world, Plot);
        protected float Units(float metres) => Plot.width * metres / (AcademyMapGeometry.Extent * 2);

        protected static void Polygon(VertexHelper mesh, Color color, params Vector2[] points)
        {
            if (points.Length < 3) return;
            int first = mesh.currentVertCount;
            for (int i = 0; i < points.Length; i++) mesh.AddVert(points[i], color, Vector2.zero);
            for (int i = 1; i < points.Length - 1; i++) mesh.AddTriangle(first, first + i, first + i + 1);
        }

        protected static void Line(VertexHelper mesh, Vector2 from, Vector2 to, float width, Color color)
        {
            Vector2 normal = new Vector2(-(to - from).y, (to - from).x).normalized * width * .5f;
            Polygon(mesh, color, from - normal, from + normal, to + normal, to - normal);
        }

        protected static void Disc(VertexHelper mesh, Vector2 center, float radius, Color color, int sides = 32, Color? rim = null)
        {
            int first = mesh.currentVertCount; mesh.AddVert(center, color, Vector2.zero);
            Color edge = rim ?? color;
            for (int i = 0; i <= sides; i++) { float a = i * Mathf.PI * 2 / sides; mesh.AddVert(center + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * radius, edge, Vector2.zero); }
            for (int i = 0; i < sides; i++) mesh.AddTriangle(first, first + i + 1, first + i + 2);
        }

        protected static void Ring(VertexHelper mesh, Vector2 center, float radius, float width, Color color, int sides = 24)
        {
            for (int i = 0; i < sides; i++)
            {
                float a = i * Mathf.PI * 2 / sides, b = (i + 1) * Mathf.PI * 2 / sides;
                Vector2 p = new Vector2(Mathf.Cos(a), Mathf.Sin(a)), q = new Vector2(Mathf.Cos(b), Mathf.Sin(b));
                Polygon(mesh, color, center + p * radius, center + p * (radius - width), center + q * (radius - width), center + q * radius);
            }
        }

        protected static void Dashes(VertexHelper mesh, Vector2 from, Vector2 to, float width, Color color, float dash = 6)
        {
            float length = Vector2.Distance(from, to);
            if (length < .01f) return;
            Vector2 direction = (to - from) / length;
            for (float step = 0; step < length; step += dash * 1.65f)
                Line(mesh, from + direction * step, from + direction * Mathf.Min(length, step + dash), width, color);
        }
    }

    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class LumenMapTerrain : LumenMapGraphic
    {
        private static readonly Color Coast = new Color(.94f, .83f, .61f);
        private static readonly Color CompassGold = new Color(.90f, .74f, .47f);
        private static readonly Color MapFoam = new Color(.76f, .90f, .83f);
        private WorldLayout world;
        public void Initialize(WorldLayout layout) { world = layout; raycastTarget = false; SetVerticesDirty(); }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            Rect plot = Plot;
            if (plot.width < 1) return;
            var deep = new Color(.10f, .29f, .35f);
            var shallow = new Color(.26f, .55f, .55f);
            var horizon = new Color(.36f, .62f, .60f);
            mesh.AddVert(plot.min, shallow, Vector2.zero);
            mesh.AddVert(new Vector2(plot.xMin, plot.yMax), deep, Vector2.zero);
            mesh.AddVert(plot.max, deep, Vector2.zero);
            mesh.AddVert(new Vector2(plot.xMax, plot.yMin), horizon, Vector2.zero);
            mesh.AddTriangle(0, 1, 2);
            mesh.AddTriangle(0, 2, 3);
            var minorGrid = new Color(.80f, .92f, .83f, .12f);
            for (int i = -80; i <= 80; i += 20)
            {
                Line(mesh, Point(new Vector3(i, 0, -88)), Point(new Vector3(i, 0, 88)), .6f, minorGrid);
                Line(mesh, Point(new Vector3(-88, 0, i)), Point(new Vector3(88, 0, i)), .6f, minorGrid);
            }
            ChartBorder(mesh, plot, 0, new Color(.88f, .76f, .53f, .76f));
            ChartBorder(mesh, plot, 4, new Color(.86f, .76f, .59f, .29f));
            DrawCompassRose(mesh, new Vector2(plot.xMin + 21, plot.yMax - 29));
            foreach (Vector3 section in AcademyWorld.SectionPositions)
            {
                AcademyMapGeometry.BridgeEndpoints(section, out var start, out var end);
                Vector2 a = Point(start), b = Point(end);
                Vector2 shadow = new Vector2(1.5f, -2);
                Line(mesh, a + shadow, b + shadow, Units(AcademyMapGeometry.BridgeWidth) + 2, new Color(.055f, .17f, .21f, .72f));
                Line(mesh, a, b, Units(AcademyMapGeometry.BridgeWidth), new Color(.79f, .68f, .49f));
                Line(mesh, a, b, .7f, new Color(.99f, .89f, .66f, .80f));
            }
            MapIsland(mesh, Vector3.zero, AcademyMapGeometry.CommonsRadius, new Color(.47f, .69f, .48f));
            for (int i = 0; i < AcademyWorld.SectionPositions.Length; i++)
                MapIsland(mesh, AcademyWorld.SectionPositions[i], AcademyMapGeometry.SectionRadius, AcademyWorld.SectionAccent(i));
            for (int i = 0; i < AcademyWorld.ExpeditionCenters.Length; i++)
                MapIsland(mesh, AcademyWorld.ExpeditionCenters[i], AcademyMapGeometry.ExpeditionRadius, AcademyWorld.ExpeditionAccent(i));
            MapIsland(mesh, AcademyWorld.CompanionIsleCenter, AcademyWorld.CompanionIsleRadius, AcademyWorld.CompanionIsleAccent);
            Vector2 commons = Point(Vector3.zero);
            Disc(mesh, commons, Units(10), new Color(.86f, .77f, .56f, .80f), 24);
            Ring(mesh, commons, Units(12), .9f, CompassGold);
            for (int i = 0; i < AcademyWorld.SectionPositions.Length; i++)
            {
                Vector3 section = AcademyWorld.SectionPositions[i];
                Color accent = AcademyWorld.SectionAccent(i);
                Vector3 direction = section.normalized;
                Line(mesh, Point(direction * 12), Point(direction * 19), Units(4.9f), new Color(.57f, .57f, .47f, .75f));
                Disc(mesh, Point(section), Units(9.5f), Color.Lerp(accent, new Color(.55f, .55f, .48f), .65f));
                Ring(mesh, Point(section), Units(9.5f), .7f, Color.Lerp(accent, new Color(.85f, .82f, .68f), .55f));
                Vector2 p = Point(section + Vector3.back * 1.4f), size = new Vector2(Units(5.45f), Units(4.3f));
                Polygon(mesh, Color.Lerp(accent, deep, .46f), p + new Vector2(-size.x, -size.y), p + new Vector2(-size.x, size.y), p + size, p + new Vector2(size.x, -size.y));
                DrawSubjectCrest(mesh, i, Point(section + Vector3.forward), Color.Lerp(accent, MapFoam, .73f));
            }
            if (world != null)
            {
                foreach (Vector3 platform in world.ParkourPlatforms)
                {
                    Vector2 p = Point(platform); float x = Mathf.Max(1, Units(1.1f)), y = Mathf.Max(1, Units(1.25f));
                    Polygon(mesh, new Color(.75f, .69f, .48f), p + new Vector2(-x, -y), p + new Vector2(-x, y), p + new Vector2(x, y), p + new Vector2(x, -y));
                }
                foreach (var station in world.Stations) if (station) Station(mesh, station);
            }
            // Arrival points are separate from return portals and use a small, open amber square.
            for (int i = 0; i < AcademyWorld.ExpeditionCenters.Length; i++)
                Ring(mesh, Point(AcademyWorld.ExpeditionAnchors[i]), 3.7f, 1, new Color(.91f, .67f, .30f), 4);
            Vector2 scaleStart = Point(new Vector3(41, 0, -76)), scaleEnd = Point(new Vector3(81, 0, -76));
            Line(mesh, scaleStart, scaleEnd, 1.5f, MapFoam);
            Line(mesh, scaleStart + Vector2.down * 3, scaleStart + Vector2.up * 3, 1.5f, MapFoam);
            Line(mesh, scaleEnd + Vector2.down * 3, scaleEnd + Vector2.up * 3, 1.5f, MapFoam);
        }

        private static void ChartBorder(VertexHelper mesh, Rect rect, float inset, Color color)
        {
            Vector2 bottomLeft = rect.min + Vector2.one * inset, topRight = rect.max - Vector2.one * inset;
            Vector2 topLeft = new Vector2(bottomLeft.x, topRight.y), bottomRight = new Vector2(topRight.x, bottomLeft.y);
            Line(mesh, bottomLeft, topLeft, .85f, color);
            Line(mesh, topLeft, topRight, .85f, color);
            Line(mesh, topRight, bottomRight, .85f, color);
            Line(mesh, bottomRight, bottomLeft, .85f, color);
        }

        private static void DrawCompassRose(VertexHelper mesh, Vector2 center)
        {
            Disc(mesh, center, 15, new Color(.08f, .25f, .29f, .96f), 20);
            Ring(mesh, center, 14.5f, .9f, CompassGold);
            Line(mesh, center + Vector2.left * 10, center + Vector2.right * 10, .95f, CompassGold);
            Polygon(mesh, MapFoam, center + Vector2.up * 11, center + Vector2.right * 3, center + Vector2.down, center + Vector2.left * 3);
            Polygon(mesh, CompassGold, center + Vector2.down * 9, center + Vector2.left * 2.5f, center, center + Vector2.right * 2.5f);
            Vector2 top = center + Vector2.up * 22;
            Vector2 bottom = top + Vector2.down * 5;
            Line(mesh, bottom + Vector2.left * 2, top + Vector2.left * 2, 1.1f, MapFoam);
            Line(mesh, top + Vector2.left * 2, bottom + Vector2.right * 2, 1.1f, MapFoam);
            Line(mesh, bottom + Vector2.right * 2, top + Vector2.right * 2, 1.1f, MapFoam);
        }

        private static void DrawSubjectCrest(VertexHelper mesh, int subject, Vector2 point, Color color)
        {
            const float width = 1.15f;
            void Stroke(float x1, float y1, float x2, float y2) =>
                Line(mesh, point + new Vector2(x1, y1), point + new Vector2(x2, y2), width, color);

            switch (subject)
            {
                case 0:
                    Ring(mesh, point, 3.4f, width, color, 14);
                    Stroke(0, 0, 0, 3); Stroke(0, 0, 3, 0);
                    break;
                case 1:
                    Stroke(-4, 2, 4, 2); Stroke(-4, -2, 4, -2);
                    Disc(mesh, point + new Vector2(-1, 2), 1.4f, color, 8);
                    Disc(mesh, point + new Vector2(2, -2), 1.4f, color, 8);
                    break;
                case 2:
                    Stroke(-4, 1.4f, 4, 1.4f); Stroke(-4, -1.4f, 4, -1.4f);
                    Stroke(0, 3.5f, 0, 1.4f);
                    break;
                case 3:
                    Stroke(-4, -3, 0, 3.6f); Stroke(0, 3.6f, 4, -3); Stroke(-4, -3, 4, -3);
                    break;
                case 4:
                    Stroke(-3, -3, -3, .4f); Stroke(0, -3, 0, 3.3f); Stroke(3, -3, 3, 1.5f);
                    break;
                case 5:
                    Stroke(-3.5f, -3, 0, 3.5f); Stroke(0, 3.5f, 3.5f, -3); Stroke(-2.3f, -1, 2.3f, -1);
                    Disc(mesh, point + Vector2.up * 3.3f, 1.2f, color, 8);
                    break;
            }
        }

        private void MapIsland(VertexHelper mesh, Vector3 position, float radius, Color accent)
        {
            Vector2 center = Point(position);
            float size = Units(radius);
            Color nearestWater = new Color(.61f, .84f, .73f, .33f);
            Disc(mesh, center, size + 7, nearestWater, rim: new Color(nearestWater.r, nearestWater.g, nearestWater.b, 0));
            Disc(mesh, center + new Vector2(2.6f, -3), size + 1.3f, new Color(.075f, .22f, .24f, .84f));
            Ring(mesh, center, size + 3.5f, .7f, new Color(.67f, .91f, .82f, .46f));
            Disc(mesh, center, size + 1.5f, Coast);
            Disc(mesh, center, size, Color.Lerp(accent, Coast, .26f),
                rim: Color.Lerp(accent, new Color(.24f, .46f, .40f), .38f));
            Ring(mesh, center, Units(radius - 2), .65f, new Color(.94f, .90f, .68f, .62f));
            Ring(mesh, center, Units(radius - 4.3f), .55f, new Color(.89f, .91f, .72f, .40f));
        }

        private void Station(VertexHelper mesh, InteractiveStation station)
        {
            Vector2 p = Point(station.transform.position);
            var chalk = new Color(.88f, .91f, .85f);
            if (station.Id == AcademyWorld.WildGateStationId)
            {
                Ring(mesh, p, 4.4f, 1.25f, AcademyWorld.WildGateAccent);
                Ring(mesh, p, 2.2f, 1f, chalk);
            }
            else if (station.Mode == "expedition" && !station.Id.Contains("lesson") && !station.Id.Contains("test")
                || station.Id == AcademyWorld.CompanionIslePortalId || station.Id == AcademyWorld.CompanionIsleReturnId)
            { Ring(mesh, p, 4.2f, 1.2f, new Color(.96f, .72f, .35f)); Ring(mesh, p, 2.1f, .8f, new Color(.96f, .72f, .35f)); }
            else if (station.Id == AcademyWorld.EmoteShopStationId)
            {
                Polygon(mesh, CompassGold, p + Vector2.up * 5, p + Vector2.right * 5, p + Vector2.down * 5, p + Vector2.left * 5);
                Polygon(mesh, new Color(.66f, .22f, .28f), p + Vector2.up * 3.4f, p + Vector2.right * 3.4f,
                    p + Vector2.down * 3.4f, p + Vector2.left * 3.4f);
            }
            else if (station.Mode == "study" || station.Id.Contains("lesson"))
            { Polygon(mesh, chalk, p + new Vector2(-3, -3), p + new Vector2(-3, 3), p + new Vector2(3, 3), p + new Vector2(3, -3)); Line(mesh, p + Vector2.down * 2, p + Vector2.up * 2, 1, new Color(.13f, .20f, .21f)); }
            else if (station.Mode == "challenge" || station.Mode == "arena")
            { Polygon(mesh, new Color(.93f, .73f, .42f), p + Vector2.up * 4, p + Vector2.right * 4, p + Vector2.down * 4, p + Vector2.left * 4); }
            else if (station.Mode == "target-range")
            { Ring(mesh, p, 4.2f, 1.15f, new Color(.48f, .87f, .97f)); Disc(mesh, p, 1.5f, chalk, 8); }
            else { Disc(mesh, p, 2.6f, chalk, 10); }
        }
    }

    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class LumenMapMarker : LumenMapGraphic, IPointerClickHandler
    {
        public Action<Vector3> Selected;
        private Vector3 player;
        private float yaw, viewYaw;
        private Vector3? destination;
        private WorldLayout world;
        private readonly List<AcademyMapRoute.Leg> route = new List<AcademyMapRoute.Leg>(AcademyMapRoute.MaximumLegs);
        public int RouteLegCount => route.Count;
        public int PortalLegCount { get { int count = 0; foreach (var leg in route) if (leg.Portal) count++; return count; } }
        public void Initialize(WorldLayout layout) { world = layout; SetVerticesDirty(); }

        public void SetState(Vector3 position, float heading, float cameraHeading, Vector3? waypoint)
        {
            if ((player - position).sqrMagnitude < .0001f && Mathf.Abs(Mathf.DeltaAngle(yaw, heading)) < .1f &&
                Mathf.Abs(Mathf.DeltaAngle(viewYaw, cameraHeading)) < .1f && destination == waypoint) return;
            player = position; yaw = heading; viewYaw = cameraHeading; destination = waypoint;
            if (waypoint.HasValue) AcademyMapRoute.Build(world, position, waypoint.Value, route); else route.Clear();
            SetVerticesDirty();
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (eventData.button != PointerEventData.InputButton.Left) return;
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(rectTransform, eventData.position, eventData.pressEventCamera, out var local) &&
                AcademyMapGeometry.TryUnproject(local, Plot, out var world)) Selected?.Invoke(world);
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear(); if (Plot.width < 1) return;
            var routeGold = new Color(1, .83f, .47f);
            var routePortal = new Color(.63f, .92f, 1);
            var shadow = new Color(.055f, .17f, .20f, .94f);
            foreach (var leg in route)
            {
                Vector2 from = Point(leg.From), to = Point(leg.To);
                if (leg.Portal)
                {
                    Dashes(mesh, from, to, 4, shadow, 5);
                    Dashes(mesh, from, to, 2, routePortal, 5);
                }
                else
                {
                    Line(mesh, from, to, 4.3f, shadow);
                    Line(mesh, from, to, 2.2f, routeGold);
                }
            }
            Vector2 p = Point(player);
            float cameraAngle = viewYaw * Mathf.Deg2Rad;
            Vector2 cameraDirection = new Vector2(Mathf.Sin(cameraAngle), Mathf.Cos(cameraAngle));
            Vector2 viewEnd = p + cameraDirection * 25;
            Rect bounds = rectTransform.rect;
            viewEnd.x = Mathf.Clamp(viewEnd.x, bounds.xMin + 4, bounds.xMax - 4);
            viewEnd.y = Mathf.Clamp(viewEnd.y, bounds.yMin + 4, bounds.yMax - 4);
            Line(mesh, p, viewEnd, 1.3f, new Color(.92f, .99f, 1, .59f));
            if (destination.HasValue)
            {
                Vector2 target = Point(destination.Value);
                Disc(mesh, target, 11, shadow, 16);
                Ring(mesh, target, 10.5f, 1.1f, routeGold, 20);
                Polygon(mesh, routeGold, target + Vector2.up * 6, target + Vector2.right * 5,
                    target + Vector2.down * 6, target + Vector2.left * 5);
            }
            float angle = yaw * Mathf.Deg2Rad;
            Vector2 forward = new Vector2(Mathf.Sin(angle), Mathf.Cos(angle)), right = new Vector2(forward.y, -forward.x);
            Disc(mesh, p, 10, shadow, 16);
            Ring(mesh, p, 10, 1.2f, routePortal, 20);
            Polygon(mesh, Color.white, p + forward * 8, p - forward * 5 - right * 5, p - forward * 2, p - forward * 5 + right * 5);
        }
    }
}
