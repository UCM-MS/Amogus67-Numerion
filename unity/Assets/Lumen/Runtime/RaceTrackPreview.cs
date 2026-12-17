using Lumen.World;
using UnityEngine;
using UnityEngine.UI;

namespace Lumen.Runtime
{
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class RaceTrackPreview : MaskableGraphic
    {
        private static readonly Color Background = new Color32(16, 27, 34, 255);
        private static readonly Color Grid = new Color32(32, 47, 55, 255);
        private static readonly Color RoadEdge = new Color32(13, 19, 25, 255);
        private static readonly Color Road = new Color32(113, 157, 170, 255);
        private static readonly Color Arrow = new Color32(194, 222, 222, 255);
        private static readonly Color StartSquare = new Color32(237, 241, 238, 255);
        private static readonly Color Shortcut = new Color32(243, 197, 110, 255);
        private static readonly Color ItemBorder = new Color32(255, 203, 102, 255);
        private static readonly Color ItemFill = new Color32(177, 138, 255, 255);
        private static readonly Color JumpMarker = new Color32(117, 250, 213, 255);
        private static readonly Color HazardMarker = new Color32(255, 147, 94, 255);
        private RaceTrack track;
        private Vector2 lower, upper;
        private bool driving;
        private int nextGate = -1;

        public static RectTransform Create(Transform parent, RaceTrack track, float height)
        {
            var node = new GameObject("Map of the race and item boxes", typeof(RectTransform), typeof(LayoutElement), typeof(RaceTrackPreview));
            node.transform.SetParent(parent, false);
            var layout = node.GetComponent<LayoutElement>();
            layout.minHeight = layout.preferredHeight = height;
            node.GetComponent<RaceTrackPreview>().Configure(track);
            return (RectTransform)node.transform;
        }

        public void Configure(RaceTrack course, bool drivingMap = false)
        {
            track = course;
            driving = drivingMap;
            nextGate = -1;
            raycastTarget = false;
            if (course != null && course.Line.Length > 0)
            {
                lower = upper = Flat(course.Line[0].Position);
                foreach (var mark in course.Line)
                {
                    Vector2 point = Flat(mark.Position);
                    lower = Vector2.Min(lower, point);
                    upper = Vector2.Max(upper, point);
                }
                foreach (var route in course.Shortcuts)
                foreach (var mark in route.Line)
                {
                    Vector2 point = Flat(mark.Position);
                    lower = Vector2.Min(lower, point);
                    upper = Vector2.Max(upper, point);
                }
            }
            SetVerticesDirty();
        }

        public void SetNextGate(int gate)
        {
            if (!driving || nextGate == gate) return;
            nextGate = gate;
            SetVerticesDirty();
        }

        private float ProjectionScale(Rect rect)
        {
            var range = upper - lower;
            float inset = driving ? Mathf.Min(8, rect.height * .14f) : Mathf.Min(15, rect.height * .14f);
            return Mathf.Min((rect.width - 2 * inset) / Mathf.Max(1, range.x),
                (rect.height - 2 * inset) / Mathf.Max(1, range.y));
        }

        public Vector2 MapPoint(Vector3 point)
        {
            Rect rect = rectTransform.rect;
            return rect.center + (Flat(point) - (upper + lower) * .5f) * ProjectionScale(rect);
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            Rect rect = rectTransform.rect;
            if (track == null || rect.width < 32 || rect.height < 32) return;
            Box(mesh, rect.min, rect.max, Background);
            if (!driving)
            {
                for (float x = rect.xMin + 14; x < rect.xMax - 8; x += 20)
                    Line(mesh, new Vector2(x, rect.yMin), new Vector2(x, rect.yMax), .7f, Grid);
                for (float y = rect.yMin + 14; y < rect.yMax - 8; y += 20)
                    Line(mesh, new Vector2(rect.xMin, y), new Vector2(rect.xMax, y), .7f, Grid);
            }

            Vector2 centre = (upper + lower) * .5f;
            float scale = ProjectionScale(rect);
            Vector2 Project(Vector3 point) => rect.center + (Flat(point) - centre) * scale;

            for (int pass = driving ? 1 : 0; pass < 2; pass++)
            for (int i = 0; i < track.Line.Length; i++)
                Line(mesh, Project(track.Line[i].Position), Project(track.Line[(i + 1) % track.Line.Length].Position),
                    driving ? 2.5f : pass == 0 ? 8.5f : 4.5f, pass == 0 ? RoadEdge : Road);

            foreach (var route in track.Shortcuts)
            for (int i = 2; i + 2 < route.Line.Count; i += 3)
                Line(mesh, Project(route.Line[i].Position), Project(route.Line[i + 2].Position),
                    driving && nextGate == route.NextGate ? 2.3f : 1.7f, Shortcut);

            if (driving)
            {
                if (nextGate >= 0 && nextGate < track.Gates.Length)
                {
                    Vector2 gate = Project(track.Gates[nextGate].Position);
                    Diamond(mesh, gate, 5.4f, RoadEdge);
                    Diamond(mesh, gate, 4.2f, Shortcut);
                    Diamond(mesh, gate, 2.0f, Background);
                }
                return;
            }

            for (int i = 0; i < 3; i++)
            {
                var mark = track.SampleDistance(track.Length * (.13f + .29f * i));
                Vector2 at = Project(mark.Position), forward = Flat(mark.Forward).normalized;
                Vector2 side = new Vector2(-forward.y, forward.x);
                Line(mesh, at - forward * 3 + side * 3, at + forward * 2, 1.5f, Arrow);
                Line(mesh, at - forward * 3 - side * 3, at + forward * 2, 1.5f, Arrow);
            }

            Vector2 start = Project(track.Gates[0].Position);
            Box(mesh, start - Vector2.one * 6, start + Vector2.one * 6, RoadEdge);
            for (int y = 0; y < 3; y++)
            for (int x = 0; x < 3; x++)
            {
                Vector2 cell = start + new Vector2(x * 3 - 4.5f, y * 3 - 4.5f);
                Box(mesh, cell, cell + Vector2.one * 3, (x + y) % 2 == 0 ? StartSquare : RoadEdge);
            }

            foreach (var item in track.Items)
            {
                Vector2 at = Project(item.Position);
                Diamond(mesh, at, 8, ItemBorder);
                Diamond(mesh, at, 6.4f, ItemFill);
                Line(mesh, at + new Vector2(-1.6f, 2.2f), at + new Vector2(1.4f, 2.2f), 1.3f, RoadEdge);
                Line(mesh, at + new Vector2(1.4f, 2.2f), at + new Vector2(1.4f, .6f), 1.3f, RoadEdge);
                Line(mesh, at + new Vector2(1.4f, .6f), at + new Vector2(0, -.6f), 1.3f, RoadEdge);
                Box(mesh, at + new Vector2(-.65f, -3f), at + new Vector2(.65f, -1.7f), RoadEdge);
            }

            foreach (var ramp in track.Ramps)
            {
                Vector2 at = Project(ramp.Mark.Position);
                Vector2 facing = Flat(ramp.Mark.Forward).normalized;
                Vector2 side = new Vector2(-facing.y, facing.x);
                Diamond(mesh, at, 8, RoadEdge);
                Vector2 tip = at + facing * 4;
                Line(mesh, at - facing * 3 + side * 3, tip, 1.7f, JumpMarker);
                Line(mesh, at - facing * 3 - side * 3, tip, 1.7f, JumpMarker);
                if (ramp.Boost) Line(mesh, at - facing * 2, tip, 1.4f, JumpMarker);
            }

            foreach (var obstacle in track.Obstacles)
            {
                Vector2 at = Project(obstacle.Mark.Position);
                Diamond(mesh, at, 8, RoadEdge);
                Line(mesh, at + new Vector2(-3,-3), at + new Vector2(3,3), 1.8f, HazardMarker);
                Line(mesh, at + new Vector2(-3,3), at + new Vector2(3,-3), 1.8f, HazardMarker);
            }
        }

        private static Vector2 Flat(Vector3 point) => new Vector2(point.x, point.z);

        private static void Line(VertexHelper mesh, Vector2 start, Vector2 end, float width, Color color)
        {
            Vector2 delta = end - start;
            if (delta.sqrMagnitude < .0001f) return;
            Vector2 normal = new Vector2(-delta.y, delta.x).normalized * (width * .5f);
            Quad(mesh, start - normal, start + normal, end + normal, end - normal, color);
        }

        private static void Box(VertexHelper mesh, Vector2 min, Vector2 max, Color color) =>
            Quad(mesh, min, new Vector2(min.x, max.y), max, new Vector2(max.x, min.y), color);

        private static void Diamond(VertexHelper mesh, Vector2 at, float radius, Color color) =>
            Quad(mesh, at + Vector2.down * radius, at + Vector2.left * radius, at + Vector2.up * radius,
                at + Vector2.right * radius, color);

        private static void Quad(VertexHelper mesh, Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color color)
        {
            int index = mesh.currentVertCount;
            mesh.AddVert(a, color, Vector2.zero);
            mesh.AddVert(b, color, Vector2.zero);
            mesh.AddVert(c, color, Vector2.zero);
            mesh.AddVert(d, color, Vector2.zero);
            mesh.AddTriangle(index, index + 1, index + 2);
            mesh.AddTriangle(index, index + 2, index + 3);
        }
    }

    [RequireComponent(typeof(CanvasRenderer))]
    internal sealed class RaceMapDriver : MaskableGraphic
    {
        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            float radius = Mathf.Min(rectTransform.rect.width, rectTransform.rect.height) * .5f;
            Chevron(radius, new Color32(11, 29, 33, 255));
            Chevron(radius * .68f, new Color32(146, 255, 238, 255));
            void Chevron(float size, Color32 tint)
            {
                int index = mesh.currentVertCount;
                mesh.AddVert(new Vector2(0, size), tint, Vector2.zero);
                mesh.AddVert(new Vector2(size * .74f, -size * .85f), tint, Vector2.zero);
                mesh.AddVert(new Vector2(0, -size * .48f), tint, Vector2.zero);
                mesh.AddVert(new Vector2(-size * .74f, -size * .85f), tint, Vector2.zero);
                mesh.AddTriangle(index, index + 1, index + 2);
                mesh.AddTriangle(index, index + 2, index + 3);
            }
        }
    }
}
