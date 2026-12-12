using System.Collections.Generic;
using Lumen.Core;
using UnityEngine;

namespace Lumen.World
{
    public static partial class AcademyWorld
    {
        private sealed partial class Builder
        {
            private enum WildPlantForm { Fern, Reed, Heather }

            private readonly struct WildPlantBed
            {
                public readonly Vector2 Center;
                public readonly Vector2 Spread;
                public readonly float Height;
                public readonly int Count;

                public WildPlantBed(float x, float z, float width, float depth, float height, int count)
                {
                    Center = new Vector2(x, z);
                    Spread = new Vector2(width, depth);
                    Height = height;
                    Count = count;
                }
            }

            private sealed class WildSceneryClearance
            {
                private readonly List<(Vector2 from, Vector2 to, float width)> trails = new();
                private readonly List<(Vector2 center, float radius)> circles = new();
                private readonly float radius;

                public WildSceneryClearance(Transform island, float radius)
                {
                    this.radius = radius;
                    for (int i = 0; i < WildWorldRules.Encounters.Count; i++)
                        KeepCircle(island.InverseTransformPoint(WildEncounterPosition(i)), 2f);
                    for (int i = 0; i < WildSurveyCount; i++)
                        KeepCircle(island.InverseTransformPoint(WildSurveyPosition(i)), 1.20f);
                    foreach (var field in WildFieldSites)
                    {
                        if ((field.Center - island.position).sqrMagnitude > .1f) continue;
                        KeepCircle(island.InverseTransformPoint(field.Position), 1.25f);
                        KeepTrail(field.Route, .62f);
                    }
                }

                public void KeepTrail(IReadOnlyList<Vector2> points, float halfWidth)
                {
                    for (int i = 1; i < points.Count; i++)
                        trails.Add((points[i - 1], points[i], halfWidth));
                }

                public void KeepCircle(Vector3 center, float radius) =>
                    circles.Add((new Vector2(center.x, center.z), radius));

                public bool Fits(Vector2 point, float spread)
                {
                    float edge = radius - spread - .11f;
                    if (point.sqrMagnitude > edge * edge) return false;
                    foreach (var circle in circles)
                    {
                        float clearance = circle.radius + spread;
                        if ((point - circle.center).sqrMagnitude < clearance * clearance) return false;
                    }
                    foreach (var trail in trails)
                    {
                        var delta = trail.to - trail.from;
                        float step = Mathf.Clamp01(Vector2.Dot(point - trail.from, delta) / delta.sqrMagnitude);
                        float clearance = trail.width + spread;
                        if ((point - (trail.from + delta * step)).sqrMagnitude < clearance * clearance) return false;
                    }
                    return true;
                }
            }

            private static void WildGroveScenery(Transform grove, WildSceneryClearance clearance)
            {
                clearance.KeepCircle(new Vector3(-7.9f, 0, 2.15f), 2.17f);
                clearance.KeepCircle(new Vector3(6.65f, 0, 3.9f), 1.86f);
                clearance.KeepCircle(new Vector3(-3.7f, 0, -8.1f), 1.47f);
                clearance.KeepCircle(new Vector3(3.10f, 0, -5.7f), .82f);
                clearance.KeepCircle(new Vector3(1.46f, 0, -2.82f), .67f);
                clearance.KeepCircle(new Vector3(1.8f, 0, 9.8f), .64f);
                clearance.KeepTrail(new[] { new Vector2(-8.6f, -.45f), new Vector2(-12.6f, 0) }, 1.32f);
                var scenery = MathGroup("Habitat scenery / Fern meadows", grove, Vector3.zero);
                BuildWildPlantBeds(scenery, clearance, 11, new Color(.27f, .59f, .31f),
                    new Color(.61f, .79f, .31f), new Color(.99f, .54f, .43f), WildPlantForm.Fern,
                    new WildPlantBed(-2.75f, -6.1f, 1.41f, 1.74f, .67f, 67),
                    new WildPlantBed(3.9f, -7.48f, 2.26f, 1.72f, .83f, 87),
                    new WildPlantBed(-2.80f, -3.55f, 1.68f, 1.52f, .62f, 72),
                    new WildPlantBed(2.72f, -2.22f, 1.06f, 1.52f, .53f, 49),
                    new WildPlantBed(-3.02f, 3.23f, 2.36f, 1.82f, .68f, 80),
                    new WildPlantBed(-3.70f, 6.62f, 1.85f, 1.34f, .77f, 68),
                    new WildPlantBed(3.29f, 7.72f, 1.82f, 1.72f, .83f, 71),
                    new WildPlantBed(6.58f, -5.32f, 2.31f, 1.10f, .48f, 58));
                BuildWildShoreFaces(scenery, WildWorldRadius, new Color(.31f, .39f, .29f),
                    new Color(.57f, .61f, .36f), 11, -.77f, .96f, 1.76f, 2.65f);
            }

            private static void WildNorthScenery(Transform island, WildSceneryClearance clearance)
            {
                clearance.KeepCircle(new Vector3(-8.3f, 0, 3.6f), 2.69f);
                clearance.KeepCircle(new Vector3(7.65f, 0, .95f), 2.26f);
                clearance.KeepCircle(new Vector3(-1.65f, 0, -4.0f), .68f);
                var scenery = MathGroup("Habitat scenery / Amber marsh", island, Vector3.zero);
                BuildWildPlantBeds(scenery, clearance, 31, new Color(.29f, .49f, .42f),
                    new Color(.56f, .72f, .42f), new Color(.99f, .80f, .38f), WildPlantForm.Reed,
                    new WildPlantBed(-3.30f, -9.25f, 1.84f, 2.22f, .84f, 89),
                    new WildPlantBed(3.78f, -9.19f, 2.02f, 1.67f, .83f, 86),
                    new WildPlantBed(-6.34f, -4.12f, 2.46f, 2.33f, .98f, 95),
                    new WildPlantBed(-6.58f, .32f, 1.92f, 1.35f, .94f, 73),
                    new WildPlantBed(-10.75f, .82f, 1.63f, 1.68f, 1.08f, 70),
                    new WildPlantBed(-6.45f, 6.68f, 1.28f, 1.47f, .94f, 71),
                    new WildPlantBed(.4f, 4.0f, 2.06f, 2.33f, .72f, 97),
                    new WildPlantBed(2.68f, 9.43f, 2.04f, 1.27f, .94f, 66),
                    new WildPlantBed(8.37f, -4.82f, 1.74f, 1.31f, .74f, 63));
                BuildWildShoreFaces(scenery, WildNorthRadius, new Color(.47f, .42f, .32f),
                    new Color(.78f, .65f, .43f), 31, -2.40f, -.88f, .93f, 2.02f);
            }

            private static void WildAnnexScenery(Transform annex, WildSceneryClearance clearance)
            {
                clearance.KeepCircle(new Vector3(-1.75f, 0, 4.9f), 1.55f);
                clearance.KeepCircle(new Vector3(-1.05f, 0, -5.73f), 1.89f);
                clearance.KeepCircle(new Vector3(-6.85f, 0, .05f), 1.34f);
                clearance.KeepCircle(new Vector3(3.35f, 0, 1.36f), .65f);
                clearance.KeepCircle(new Vector3(-3.48f, 0, .33f), .65f);
                var scenery = MathGroup("Habitat scenery / Copper terraces", annex, Vector3.zero);
                BuildWildPlantBeds(scenery, clearance, 71, new Color(.47f, .49f, .29f),
                    new Color(.74f, .68f, .36f), new Color(.94f, .65f, .45f), WildPlantForm.Heather,
                    new WildPlantBed(5.45f, -2.66f, 1.81f, 1.12f, .66f, 73),
                    new WildPlantBed(5.31f, 2.74f, 1.48f, 1.17f, .69f, 69),
                    new WildPlantBed(2.65f, 3.68f, 1.48f, 1.43f, .73f, 75),
                    new WildPlantBed(2.43f, -4.72f, 1.64f, 1.75f, .81f, 80),
                    new WildPlantBed(-1.94f, 1.17f, 1.48f, .87f, .56f, 49),
                    new WildPlantBed(-4.26f, -6.28f, 1.13f, .88f, .58f, 47),
                    new WildPlantBed(-4.85f, 5.46f, 1.17f, .87f, .82f, 47));
                BuildWildShoreFaces(scenery, WildAnnexRadius, new Color(.48f, .36f, .27f),
                    new Color(.76f, .53f, .35f), 71, -2.35f, -.82f, .8f, 2.09f);
            }

            private static void BuildWildPlantBeds(Transform group, WildSceneryClearance clearance, int seed,
                Color leafColor, Color tipColor, Color flowerColor, WildPlantForm form, params WildPlantBed[] beds)
            {
                var leaves = new CampusMeshDraft();
                var highlights = new CampusMeshDraft();
                var flowers = new CampusMeshDraft();
                var gravel = new CampusMeshDraft();
                var random = new System.Random(seed);
                bool reed = form == WildPlantForm.Reed;
                float lean = form == WildPlantForm.Fern ? .39f : .22f;
                foreach (var bed in beds)
                {
                    float rotation = WildRandom(random, 0f, 6.28f);
                    for (int i = 0; i < bed.Count; i++)
                    {
                        float angle = rotation + i * 2.39996f;
                        float density = Mathf.Sqrt((i + .5f) / bed.Count) * WildRandom(random, .73f, 1.06f);
                        var sample = bed.Center + Vector2.Scale(new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)), bed.Spread) * density;
                        if (!clearance.Fits(sample, .48f)) continue;
                        var foot = new Vector3(sample.x, .015f, sample.y);
                        float height = bed.Height * WildRandom(random, .45f, 1f) * Mathf.Lerp(1, .66f, density);
                        float phase = WildRandom(random, 0, 6.28f);
                        for (int leaf = 0; leaf < 4; leaf++)
                        {
                            float yaw = phase + leaf * 2.11f;
                            Vector3 forward = new Vector3(Mathf.Sin(yaw), 0, Mathf.Cos(yaw));
                            float blade = height * WildRandom(random, .62f, 1.19f);
                            Vector3 tip = Vector3.up * blade + forward * blade * lean;
                            (leaf == 0 || (leaf == 3 && i % 3 == 0) ? highlights : leaves)
                                .Leaf(foot + forward * .022f, tip, blade * (reed ? .094f : .127f));
                        }
                        if (i % 5 == 0)
                            AddWildPlantFlower(leaves, flowers, foot, height, phase, form);
                        if (i % 11 == 0)
                            gravel.Rock(foot - Vector3.up * .012f,
                                new Vector3(WildRandom(random, .13f, .25f), .08f, WildRandom(random, .12f, .23f)), phase);
                    }
                }

                string key = "wild-bed/" + seed;
                AddIslandMotifMesh(group, "Layered wild foliage", leaves.ToMesh("Four-blade clumps"),
                    LumenMaterials.Get(key + "/leaf", leafColor), Vector3.zero);
                AddIslandMotifMesh(group, "Sunlit tips", highlights.ToMesh("Sunlit leaf tips"),
                    LumenMaterials.Get(key + "/highlight", tipColor), Vector3.zero);
                AddIslandMotifMesh(group, reed ? "Amber seed heads" : "Wildflower clusters", flowers.ToMesh("Bloom geometry"),
                    LumenMaterials.Get(key + "/flowers", flowerColor, 0, .39f, .04f), Vector3.zero);
                AddIslandMotifMesh(group, "Ground pebbles", gravel.ToMesh("Pebbles under growth"),
                    LumenMaterials.GetSurface("stone", Color.Lerp(leafColor, new Color(.59f, .55f, .46f), .64f), 1.6f), Vector3.zero);
            }

            private static void AddWildPlantFlower(CampusMeshDraft leaves, CampusMeshDraft flowers, Vector3 foot,
                float height, float phase, WildPlantForm form)
            {
                float stalk = height * 1.41f;
                Vector3 crown = foot + Vector3.up * stalk;
                leaves.Stem(foot, stalk, .016f);
                if (form == WildPlantForm.Reed)
                {
                    flowers.Rock(crown - Vector3.up * .026f, new Vector3(.056f, .15f, .048f), phase);
                    return;
                }
                if (form == WildPlantForm.Fern)
                {
                    flowers.Flower(crown, .11f + height * .06f, phase);
                    flowers.Flower(crown + Vector3.up * .021f, .065f + height * .04f, phase + .83f);
                    return;
                }
                for (int cluster = 0; cluster < 3; cluster++)
                {
                    float angle = phase + cluster * 2.39f;
                    var spray = new Vector3(Mathf.Sin(angle) * .075f, -.065f * cluster, Mathf.Cos(angle) * .075f);
                    flowers.Flower(crown + spray, .058f, angle);
                }
            }

            private static void BuildWildShoreFaces(Transform group, float radius, Color stoneColor, Color shelfColor,
                int seed, params float[] headlands)
            {
                var cliffs = new CampusMeshDraft();
                var shelves = new CampusMeshDraft();
                var random = new System.Random(seed);
                foreach (float headland in headlands)
                {
                    Vector3 previousUpper = default, previousShelf = default, previousUnder = default;
                    for (int i = 0; i <= 12; i++)
                    {
                        float span = i / 12f;
                        float angle = headland + (span - .5f) * .61f;
                        var radial = new Vector3(Mathf.Sin(angle), 0, Mathf.Cos(angle));
                        float spur = Mathf.Sin(span * Mathf.PI);
                        var upper = radial * (radius - .21f + spur * WildRandom(random, -.17f, .17f)) + Vector3.down * .32f;
                        var shelf = radial * (radius - .06f + spur * WildRandom(random, .14f, .85f))
                            + Vector3.down * (.93f + spur * WildRandom(random, -.12f, .22f));
                        var under = radial * (radius - .50f + spur * WildRandom(random, .10f, .48f))
                            + Vector3.down * (1.33f + spur * WildRandom(random, .64f, 1.11f));
                        if (i > 0)
                        {
                            cliffs.Quad(previousUpper, upper, shelf, previousShelf, true);
                            cliffs.Quad(previousShelf, shelf, under, previousUnder, true);
                            var front = ((previousShelf + shelf) * .5f);
                            front.y = 0;
                            front = front.normalized * .025f;
                            shelves.Quad(previousShelf + front, shelf + front,
                                Vector3.Lerp(shelf, under, .21f) + front, Vector3.Lerp(previousShelf, previousUnder, .21f) + front, true);
                        }
                        previousUpper = upper;
                        previousShelf = shelf;
                        previousUnder = under;
                    }
                }
                AddIslandMotifMesh(group, "Eroded headlands", cliffs.ToMesh("Stepped island cliffs"),
                    LumenMaterials.Get("wild-shore-rock/" + seed, stoneColor), Vector3.zero);
                AddIslandMotifMesh(group, "Exposed ledges", shelves.ToMesh("Bands of exposed sediment"),
                    LumenMaterials.Get("wild-shore-shelf/" + seed, shelfColor), Vector3.zero);
            }

            private static float WildRandom(System.Random random, float min, float max) =>
                Mathf.Lerp(min, max, (float)random.NextDouble());
        }
    }
}
