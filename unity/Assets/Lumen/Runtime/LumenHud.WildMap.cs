using System.Collections.Generic;
using Lumen.Core;
using Lumen.World;
using UnityEngine;
using UnityEngine.UI;

namespace Lumen.Runtime
{
    public sealed partial class LumenHud
    {
        private LayoutElement wildMapHeight;

        private Vector3? WildMapWaypoint()
        {
            if (game.WildExpeditionDestination is Vector3 expedition) return expedition;
            int habitat = LumenGame.EncounterIndex(game.CurrentWildTrailStage?.Encounter);
            return habitat >= 0 ? AcademyWorld.WildEncounterPosition(habitat) : (Vector3?)null;
        }

        private void ShowWildWorldMap()
        {
            Open("Mapa Divočiny", "");
            FeaturePanel = "WILD-MAP";
            WildAtlasEntry? atlasPin = WildAtlasPin;
            WildFieldSite fieldPin = WildFieldPin;
            Vector3? pinPosition = fieldPin?.Position ?? atlasPin?.Position;
            var stage = game.CurrentWildTrailStage;
            Vector3 player = game.PlayerPosition;
            var briefing = CompactCard(body, Mint);
            CompactLabel(briefing, "Tvoja poloha · " + LumenWildMap.Locate(player), 15, Muted);
            if (fieldPin != null)
            {
                CompactLabel(briefing, fieldPin.Title, 20, Ink);
                CompactLabel(briefing, fieldPin.Region, 15, Muted);
            }
            else if (game.WildExpeditionDestination.HasValue)
            {
                CompactLabel(briefing, game.WildExpeditionObjective, 20, Ink);
                CompactLabel(briefing, game.WildExpeditionRegion, 15, Muted);
            }
            else if (stage != null)
            {
                CompactLabel(briefing, stage.Title + " · " + stage.Encounter.Habitat, 20, Ink);
                CompactLabel(briefing, stage.Encounter.Clue, 16, Muted);
            }

            var chart = new GameObject("Atlas Divočiny", typeof(RectTransform), typeof(LayoutElement), typeof(LumenWildMap));
            chart.transform.SetParent(body, false);
            wildMapHeight = chart.GetComponent<LayoutElement>();
            var atlas = chart.GetComponent<LumenWildMap>();
            int fieldNotes = 0;
            var sites = AcademyWorld.WildFieldSites;
            for (int i = 0; i < sites.Count; i++)
                if (game.HasWildFieldNote(sites[i])) fieldNotes |= 1 << i;
            atlas.Initialize(player, game.PlayerYaw, WildMapWaypoint(), game.SharedWildWorldActive ? game.WildSurveyMask : -1,
                fieldNotes, pinPosition);
            foreach (var region in LumenWildMap.Regions)
            {
                Text caption = CompactLabel(chart.transform, region.ChartLabel, 14, Chalk);
                // The chart is a dark drawing surface inside a light dialog.
                caption.color = Chalk;
                caption.font = ChooseFont(region.ChartLabel, strongFont);
                caption.alignment = TextAnchor.MiddleCenter;
                caption.horizontalOverflow = HorizontalWrapMode.Overflow;
                caption.verticalOverflow = VerticalWrapMode.Overflow;
                caption.resizeTextForBestFit = false;
                caption.raycastTarget = false;
                var outline = caption.gameObject.AddComponent<Outline>();
                outline.effectColor = new Color32(13, 38, 42, 210);
                outline.effectDistance = new Vector2(.5f, -.5f);
                atlas.PlaceLabel(caption.rectTransform, region.LabelPoint);
            }
            CompactLabel(body, "Biela šípka · ty     Zlatý kosoštvorec · úloha", 15, MapInk);
            CompactLabel(body, "Malý bod · biotop     Kruh · zápis     Brána · návrat", 14, MapMuted);
            if (game.SharedWildWorldActive)
                CompactLabel(body, "Značky so stredom · tímové signály", 14, MapMuted);
            if (pinPosition.HasValue)
            {
                var pinRow = CSSRow(body, MinimumTargetSize, true);
                string pinLabel = fieldPin != null ? "Sledovaný zápis" : $"Nálezisko · {atlasPin.Value.Species.Name}";
                CompactLabel(pinRow, "Tyrkysová značka · " + pinLabel, 15, MapInk);
                CompactButton(pinRow, "Zrušiť značku", () =>
                {
                    ClearWildWaypoint();
                    ShowWildWorldMap();
                }, Lavender, 15);
            }
            var actions = CSSRow(body, MinimumTargetSize);
            CompactButton(actions, "Atlas spoločníkov", ShowWildAtlasFromMap, Lavender, 16);
            CompactButton(actions, "Denník Divočiny", ShowWildWorld, Lavender, 16);
            CompactButton(actions, "Pokračovať v prieskume", CloseModal, Lime, 17);
            ApplyViewportLayout(true);
            RefreshWildMap();
        }

        private void RefreshWildMap()
        {
            if (!wildMapHeight || !ModalOpen) return;
            float viewportHeight = UiViewportSize.y;
            bool portrait = viewportHeight > UiViewportSize.x;
            float height = Mathf.Clamp(viewportHeight * (portrait ? .45f : .62f), 205f, 455f) / interfaceScale;
            if (Mathf.Abs(wildMapHeight.preferredHeight - height) < .5f) return;
            wildMapHeight.preferredHeight = height;
            LayoutRebuilder.MarkLayoutForRebuild(body);
        }
    }

    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class LumenWildMap : LumenMapGraphic
    {
        internal readonly struct Region
        {
            public readonly string Title, ChartLabel;
            public readonly Vector3 Center, LabelPoint;
            public readonly float Radius;
            public readonly Color Color;

            public Region(string title, string chartLabel, Vector3 center, float radius, Color color, Vector2 labelOffset)
            {
                Title = title;
                ChartLabel = chartLabel;
                Center = center;
                Radius = radius;
                Color = color;
                LabelPoint = center + new Vector3(labelOffset.x, 0f, labelOffset.y);
            }
        }

        internal static readonly Region[] Regions =
        {
            new Region("Vstupný háj", "Vstupný\nháj", AcademyWorld.WildWorldCenter,
                AcademyWorld.WildWorldRadius, new Color32(101, 158, 116, 255), new Vector2(-1f, 5.2f)),
            new Region("Medené terasy", "Medené\nterasy", AcademyWorld.WildAnnexCenter,
                AcademyWorld.WildAnnexRadius, new Color32(182, 135, 78, 255), new Vector2(.4f, -6f)),
            new Region("Severné pobrežie", "Severné\npobrežie", AcademyWorld.WildNorthCenter,
                AcademyWorld.WildNorthRadius, new Color32(77, 155, 163, 255), new Vector2(.4f, 9.6f)),
            new Region("Hmlistý les", "Hmlistý les", AcademyWorld.WildForestCenter,
                AcademyWorld.WildForestRadius, new Color32(69, 155, 128, 255), new Vector2(0f, -8.4f)),
            new Region("Krištáľová kotlina", "Krištáľová\nkotlina", AcademyWorld.WildBasinCenter,
                AcademyWorld.WildBasinRadius, new Color32(123, 137, 194, 255), new Vector2(0f, 9f))
        };

        internal static readonly (Vector3 Start, Vector3 End, float Width)[] Crossings = BuildCrossings();

        private static readonly Rect WorldPlot = PlotBounds();
        internal static Vector2 OverviewCenter => WorldPlot.center;
        internal static readonly float OverviewRadius = Circumradius();

        private static readonly Color NightWater = new Color32(21, 54, 61, 255);
        private static readonly Color TideInk = new Color32(101, 169, 164, 46);
        private static readonly Color Shore = new Color32(222, 208, 157, 255);
        private static readonly Color Footpath = new Color32(234, 200, 137, 255);
        private static readonly Color QuestGold = new Color32(255, 210, 108, 255);
        private static readonly Color AtlasTeal = new Color32(154, 255, 226, 255);
        private readonly List<(RectTransform Caption, Vector3 Position)> captions = new List<(RectTransform, Vector3)>(Regions.Length);
        private Vector3 player;
        private float heading;
        private Vector3? waypoint, trackingPin;
        private int surveyMask, fieldMask;

        internal static string Locate(Vector3 world)
        {
            foreach (var region in Regions)
                if ((Flat(world) - Flat(region.Center)).sqrMagnitude <= region.Radius * region.Radius) return region.Title;
            return "Mosty medzi biotopmi";
        }

        internal void Initialize(Vector3 position, float yaw, Vector3? destination, int survey, int fieldNotes, Vector3? pin = null)
        {
            player = position;
            heading = yaw;
            waypoint = destination;
            trackingPin = pin;
            surveyMask = survey;
            fieldMask = fieldNotes;
            raycastTarget = false;
            SetVerticesDirty();
        }

        internal void PlaceLabel(RectTransform caption, Vector3 position)
        {
            captions.Add((caption, position));
            LayoutLabels();
        }

        protected override void OnRectTransformDimensionsChange()
        {
            base.OnRectTransformDimensionsChange();
            LayoutLabels();
        }

        private void LayoutLabels()
        {
            if (captions == null) return;
            Rect size = rectTransform.rect;
            if (size.width < 1 || size.height < 1) return;
            float scale = ChartScale(size);
            foreach (var caption in captions)
            {
                RectTransform label = caption.Caption;
                label.anchorMin = label.anchorMax = label.pivot = Vector2.one * .5f;
                label.sizeDelta = new Vector2(96, 34);
                label.anchoredPosition = (Flat(caption.Position) - WorldPlot.center) * scale;
            }
        }

        private static (Vector3 Start, Vector3 End, float Width)[] BuildCrossings()
        {
            var west = AcademyWorld.WildBridgeCenter;
            var north = AcademyWorld.WildNorthBridgeCenter;
            float northSpan = AcademyWorld.WildNorthBridgeLength * .5f;
            var frontiers = AcademyWorld.WildFrontierCrossings;
            var routes = new (Vector3 Start, Vector3 End, float Width)[frontiers.Length + 2];
            routes[0] = (west + Vector3.left * 2.5f, west + Vector3.right * 2.5f, 3.6f);
            routes[1] = (north + Vector3.back * northSpan, north + Vector3.forward * northSpan, 4.3f);
            frontiers.CopyTo(routes, 2);
            return routes;
        }

        private static Rect PlotBounds()
        {
            Vector2 lower = new Vector2(float.PositiveInfinity, float.PositiveInfinity);
            Vector2 upper = new Vector2(float.NegativeInfinity, float.NegativeInfinity);
            foreach (var region in Regions)
            {
                Vector2 center = Flat(region.Center), margin = Vector2.one * region.Radius;
                lower = Vector2.Min(lower, center - margin);
                upper = Vector2.Max(upper, center + margin);
            }
            return Rect.MinMaxRect(lower.x, lower.y, upper.x, upper.y);
        }

        private static float Circumradius()
        {
            float radius = 0f;
            foreach (var region in Regions)
                radius = Mathf.Max(radius, Vector2.Distance(Flat(region.Center), WorldPlot.center) + region.Radius);
            return radius;
        }

        private static Vector2 Flat(Vector3 point) => new Vector2(point.x, point.z);
        private static float ChartScale(Rect rect) => Mathf.Max(0f,
            Mathf.Min((rect.width - 32f) / WorldPlot.width, (rect.height - 34f) / WorldPlot.height));

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            Rect rect = rectTransform.rect;
            float scale = ChartScale(rect);
            if (scale <= .25f) return;
            Vector2 PointOnChart(Vector3 world) => rect.center + (Flat(world) - WorldPlot.center) * scale;
            Polygon(mesh, NightWater, rect.min, new Vector2(rect.xMax, rect.yMin), rect.max, new Vector2(rect.xMin, rect.yMax));
            DrawChartGrid(mesh, rect);
            foreach (var region in Regions)
                Ring(mesh, PointOnChart(region.Center), region.Radius * scale + 4f, 1f, TideInk, 32);
            foreach (var crossing in Crossings)
            {
                Vector2 start = PointOnChart(crossing.Start), end = PointOnChart(crossing.End);
                Line(mesh, start, end, crossing.Width * scale, new Color32(146, 112, 82, 255));
                Line(mesh, start, end, crossing.Width * scale * .60f, Footpath);
                Dashes(mesh, start, end, 1.1f, NightWater, 3.2f);
            }
            foreach (var region in Regions)
                DrawIsland(mesh, PointOnChart(region.Center), region.Radius * scale, region.Color);
            DrawLocalTrails(mesh, PointOnChart);

            Vector2 gate = PointOnChart(AcademyWorld.WildWorldExit);
            Line(mesh, gate + new Vector2(-3.8f, -3.5f), gate + new Vector2(-3.8f, 3.5f), 1.8f, Shore);
            Line(mesh, gate + new Vector2(-3.8f, 3.5f), gate + new Vector2(3.8f, 3.5f), 1.8f, Shore);
            Line(mesh, gate + new Vector2(3.8f, 3.5f), gate + new Vector2(3.8f, -3.5f), 1.8f, Shore);
            for (int i = 0; i < WildWorldRules.Encounters.Count; i++)
            {
                Vector2 point = PointOnChart(AcademyWorld.WildEncounterPosition(i));
                Disc(mesh, point, 3.8f, NightWater, 10);
                Disc(mesh, point, 1.85f, Shore, 10);
            }
            if (surveyMask >= 0)
                for (int i = 0; i < AcademyWorld.WildSurveyCount; i++)
                {
                    Vector2 point = PointOnChart(AcademyWorld.WildSurveyPosition(i));
                    Diamond(mesh, point, 5.5f, (surveyMask & 1 << i) != 0 ? new Color32(108, 248, 213, 255) : Shore);
                    Disc(mesh, point, 2f, NightWater, 8);
                }
            if (waypoint is Vector3 destination)
            {
                Vector2 goal = PointOnChart(destination);
                Diamond(mesh, goal, 10f, NightWater);
                Diamond(mesh, goal, 7.4f, QuestGold);
                Diamond(mesh, goal, 2.2f, NightWater);
            }
            if (trackingPin is Vector3 marker)
            {
                Vector2 marked = PointOnChart(marker);
                Ring(mesh, marked, 13f, 4f, NightWater, 18);
                Ring(mesh, marked, 13f, 2f, AtlasTeal, 18);
            }
            DrawPlayer(mesh, PointOnChart(player));
            DrawCompass(mesh, new Vector2(rect.xMin + 20f, rect.yMax - 20f));
        }

        private static void DrawChartGrid(VertexHelper mesh, Rect rect)
        {
            for (int i = 1; i < 8; i++)
            {
                float x = Mathf.Lerp(rect.xMin, rect.xMax, i / 8f), y = Mathf.Lerp(rect.yMin, rect.yMax, i / 8f);
                Line(mesh, new Vector2(x, rect.yMin + 7f), new Vector2(x, rect.yMax - 7f), .7f, TideInk);
                Line(mesh, new Vector2(rect.xMin + 7f, y), new Vector2(rect.xMax - 7f, y), .7f, TideInk);
            }
            Color trim = new Color32(199, 159, 97, 160);
            var a = rect.min + Vector2.one * 3f;
            var b = rect.max - Vector2.one * 3f;
            Line(mesh, a, new Vector2(b.x, a.y), 1f, trim);
            Line(mesh, new Vector2(b.x, a.y), b, 1f, trim);
            Line(mesh, b, new Vector2(a.x, b.y), 1f, trim);
            Line(mesh, new Vector2(a.x, b.y), a, 1f, trim);
        }

        private static void DrawIsland(VertexHelper mesh, Vector2 center, float radius, Color land)
        {
            Disc(mesh, center, radius, Shore, 36);
            Disc(mesh, center, radius * .94f, land, 36, Color.Lerp(land, NightWater, .24f));
            Color line = new Color32(224, 244, 201, 47);
            Ring(mesh, center + new Vector2(-.07f, .035f) * radius, radius * .77f, .75f, line, 28);
            Ring(mesh, center + new Vector2(-.12f, .08f) * radius, radius * .55f, .75f, line, 22);
        }

        private void DrawLocalTrails(VertexHelper mesh, System.Func<Vector3, Vector2> pointOnChart)
        {
            var sites = AcademyWorld.WildFieldSites;
            for (int siteIndex = 0; siteIndex < sites.Count; siteIndex++)
            {
                var site = sites[siteIndex];
                for (int node = 1; node < site.Route.Count; node++)
                    Dashes(mesh, pointOnChart(site.RoutePoint(node - 1)), pointOnChart(site.RoutePoint(node)), 1.5f, site.Accent, 4.5f);
                Vector2 position = pointOnChart(site.Position);
                Disc(mesh, position, 5f, NightWater, 12);
                Ring(mesh, position, 4f, 1.1f, site.Accent, 12);
                if ((fieldMask & 1 << siteIndex) != 0) Disc(mesh, position, 2.4f, Shore, 10);
            }
        }

        private static void Diamond(VertexHelper mesh, Vector2 center, float radius, Color accent) =>
            Polygon(mesh, accent, center + Vector2.up * radius, center + Vector2.right * radius,
                center + Vector2.down * radius, center + Vector2.left * radius);

        private void DrawPlayer(VertexHelper mesh, Vector2 center)
        {
            float angle = heading * Mathf.Deg2Rad;
            Vector2 up = new Vector2(Mathf.Sin(angle), Mathf.Cos(angle));
            Vector2 right = new Vector2(up.y, -up.x);
            Disc(mesh, center, 8.4f, NightWater, 14);
            Polygon(mesh, Color.white, center + up * 8f, center + right * 4.6f - up * 4.7f,
                center - up * 2.25f, center - right * 4.6f - up * 4.7f);
        }

        private static void DrawCompass(VertexHelper mesh, Vector2 center)
        {
            Disc(mesh, center, 12f, NightWater, 16);
            Ring(mesh, center, 11.4f, .8f, Shore, 16);
            Vector2 nw = center + new Vector2(-2.7f, 4.4f), se = center + new Vector2(2.7f, -4.4f);
            Line(mesh, nw, nw + Vector2.down * 8.8f, 1.35f, Shore);
            Line(mesh, nw, se, 1.35f, Shore);
            Line(mesh, se, se + Vector2.up * 8.8f, 1.35f, Shore);
        }
    }
}
