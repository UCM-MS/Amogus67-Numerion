using System.Collections.Generic;
using UnityEngine;

namespace Lumen.World
{
    /// <summary>Authored planting and seating around the existing campus, with open service and bridge approaches.</summary>
    public static class CampusPlacementPlan
    {
        public readonly struct TreePlot
        {
            public readonly Vector3 Position;
            public readonly float Scale;
            public readonly int Style;
            public float CrownRadius => 2.2f * Scale;
            public TreePlot(float x, float z, float scale, int style) : this(new Vector3(x, 0, z), scale, style) {}
            public TreePlot(Vector3 position, float scale, int style) { Position = position; Scale = scale; Style = style; }
        }
        public readonly struct BenchPlot
        {
            public readonly Vector3 Position;
            public readonly float Yaw;
            public BenchPlot(Vector3 position, float yaw) { Position = position; Yaw = yaw; }
        }

        public static readonly TreePlot[] Trees = CreateTrees();
        public static readonly BenchPlot[] CommonsBenches = {
            new BenchPlot(new Vector3(-14, 0, 9.6f), 90),
            new BenchPlot(new Vector3(-11.2f, 0, 13.8f), 135)
        };
        public static readonly Vector3[] SectionBenchOffsets = {new Vector3(-8.7f, 0, 7.8f), new Vector3(8.7f, 0, 7.8f)};

        // Real walking routes, including the formerly blocked spawn → arena approach.
        public static readonly Vector3[][] CommonsRoutes = {
            new[] { P(0,12), P(0,6), P(8,6), P(9,2.5f), P(9,1.25f) },
            new[] { P(0,12), P(-3,8), P(-4,3), P(-10,1.5f), P(-10,.25f) },
            new[] { P(0,12), P(-7,10), P(-7,9.25f) },
            new[] { P(0,12), P(5,8), P(5,1.5f), P(4,-5), P(3,-6.75f) },
            new[] { P(0,12), P(5,8), P(5,1.5f), P(7,-3), P(7,-4.75f) },
            new[] { P(0,12), P(6,7), P(16.6f,6.5f), P(17,0), P(14,0) }
        };

        private static TreePlot[] CreateTrees()
        {
            var result = new List<TreePlot> {
                new TreePlot(-17.2f, 1.5f, .85f, 0),
                new TreePlot(9.5f, 15.2f, .72f, 1),
                new TreePlot(9.2f, -14.8f, .92f, 2)
            };
            // Four deliberate corner groves, omitting the bridge-facing corner on diagonal islands.
            Vector3[] corners = {P(-11.2f,-8.4f),P(11.2f,-8.4f),P(-11.2f,8.4f),P(11.2f,8.4f)};
            for (int section = 0; section < AcademyWorld.SectionPositions.Length; section++)
            {
                Vector3 center = AcademyWorld.SectionPositions[section], inward = -center.normalized;
                foreach (Vector3 corner in corners)
                {
                    float along = Vector3.Dot(corner, inward);
                    float across = Mathf.Abs(Vector3.Cross(corner, inward).y);
                    if (along > 0 && across < 5.1f) continue;
                    result.Add(new TreePlot(center + corner, .84f + section % 2 * .04f, section % 3));
                }
            }
            return result.ToArray();
        }
        private static Vector3 P(float x, float z) => new Vector3(x, 0, z);
    }
}
