using UnityEngine;
using UnityEngine.UI;

namespace Lumen.Runtime
{
    /// <summary>Small, texture-free icons for the adventure HUD.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    internal sealed class LumenAdventureGlyph : LumenMapGraphic
    {
        internal enum Kind { Coin, Chronicle, Shop, Companions, Gestures, Profile, Study, Equipment }

        private Kind kind;

        internal void SetKind(Kind value)
        {
            raycastTarget = false;
            if (kind == value) return;
            kind = value;
            SetVerticesDirty();
        }

        protected override void Awake()
        {
            base.Awake();
            raycastTarget = false;
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            Rect rect = rectTransform.rect;
            float unit = Mathf.Min(rect.width, rect.height) / 24f;
            if (unit <= 0) return;
            Vector2 center = rect.center;
            Color ink = color;
            Color accent = Color.Lerp(ink, Color.white, .25f);
            accent.a = ink.a;

            Vector2 Point(float x, float y) => center + new Vector2(x, y) * unit;
            void Stroke(float x1, float y1, float x2, float y2, float width = 1.55f) =>
                Line(mesh, Point(x1, y1), Point(x2, y2), width * unit, ink);
            void Dot(float x, float y, float radius) => Disc(mesh, Point(x, y), radius * unit, ink, 12);
            void Outline(float x, float y, float radius, float width = 1.45f) =>
                Ring(mesh, Point(x, y), radius * unit, width * unit, ink, 20);
            void Arc(float x, float y, float rx, float ry, float start, float end, float width)
            {
                const int segments = 10;
                Vector2 AtAngle(float angle) => Point(x + rx * Mathf.Cos(angle), y + ry * Mathf.Sin(angle));
                Vector2 from = AtAngle(start * Mathf.Deg2Rad);
                for (int i = 1; i <= segments; i++)
                {
                    Vector2 to = AtAngle(Mathf.Lerp(start, end, (float)i / segments) * Mathf.Deg2Rad);
                    Line(mesh, from, to, width * unit, ink);
                    from = to;
                }
            }

            switch (kind)
            {
                case Kind.Coin:
                    Outline(0, 0, 9.9f, 2.15f);
                    Outline(0, 0, 6.45f, .95f);
                    Polygon(mesh, accent, Point(0, 4.25f), Point(-3, 0), Point(0, -4.25f), Point(3, 0));
                    break;
                case Kind.Chronicle:
                    Stroke(-9, -6.6f, -9, 7.5f, 1.85f);
                    Stroke(9, -6.6f, 9, 7.5f, 1.85f);
                    Stroke(-9, 7.5f, -4.8f, 7.5f);
                    Stroke(9, 7.5f, 4.8f, 7.5f);
                    Stroke(-5, 7.5f, 0, 4.9f);
                    Stroke(5, 7.5f, 0, 4.9f);
                    Stroke(-9, -6.6f, -4, -6.6f);
                    Stroke(9, -6.6f, 4, -6.6f);
                    Stroke(-4.1f, -6.6f, 0, -9);
                    Stroke(4.1f, -6.6f, 0, -9);
                    Stroke(0, -8.7f, 0, 5.2f, 1.3f);
                    Stroke(-6.4f, 1.6f, -3.1f, .5f, 1.25f);
                    Stroke(-6.4f, -1.6f, -3.1f, -2.7f, 1.25f);
                    Polygon(mesh, accent, Point(5.15f, 3.3f), Point(2.7f, .1f), Point(5.15f, -3.1f), Point(7.6f, .1f));
                    break;
                case Kind.Shop:
                    Arc(0, 5, 4.15f, 4.6f, 0, 180, 1.7f);
                    Stroke(-8, 4.5f, 8, 4.5f, 1.85f);
                    Stroke(-8, 4.5f, -9.25f, -7.5f, 1.85f);
                    Stroke(8, 4.5f, 9.25f, -7.5f, 1.85f);
                    Stroke(-9.25f, -7.5f, -7.6f, -9.25f, 1.85f);
                    Stroke(9.25f, -7.5f, 7.6f, -9.25f, 1.85f);
                    Stroke(-7.6f, -9.25f, 7.6f, -9.25f, 1.85f);
                    Polygon(mesh, accent, Point(0, 1.25f), Point(-2.75f, -2.45f), Point(0, -6.2f), Point(2.75f, -2.45f));
                    break;
                case Kind.Companions:
                    Dot(-7.1f, 2.05f, 2.35f);
                    Dot(-2.65f, 6.6f, 2.65f);
                    Dot(2.65f, 6.6f, 2.65f);
                    Dot(7.1f, 2.05f, 2.35f);
                    Polygon(mesh, ink, Point(0, 1), Point(-3.9f, -.9f), Point(-6.05f, -4), Point(-5.9f, -7.1f),
                        Point(-4, -8.35f), Point(0, -7.95f), Point(4, -8.35f), Point(5.9f, -7.1f), Point(6.05f, -4),
                        Point(3.9f, -.9f));
                    break;
                case Kind.Gestures:
                    Outline(0, 0, 9.25f, 1.85f);
                    Dot(-3.25f, 2.55f, 1.05f);
                    Dot(3.25f, 2.55f, 1.05f);
                    Arc(0, -.7f, 4.3f, 3.55f, 201, 339, 1.7f);
                    break;
                case Kind.Profile:
                    Outline(0, 4.6f, 4.25f, 1.6f);
                    Arc(0, -8.2f, 8.15f, 6.5f, 0, 180, 1.65f);
                    Stroke(-8.1f, -8.2f, 8.1f, -8.2f, 1.65f);
                    break;
                case Kind.Study:
                    Stroke(-8, -7.5f, -8, 8, 1.8f);
                    Stroke(-8, 8, 7.5f, 8, 1.8f);
                    Stroke(7.5f, 8, 7.5f, -7.5f, 1.8f);
                    Stroke(-8, -7.5f, 7.5f, -7.5f, 1.8f);
                    Stroke(-4.8f, 8, -4.8f, -7.5f, 1.15f);
                    Stroke(-2, 3.65f, 4.75f, 3.65f, 1.25f);
                    Stroke(-2, .25f, 4.75f, .25f, 1.25f);
                    Stroke(-2, -3.15f, 2.65f, -3.15f, 1.25f);
                    break;
                case Kind.Equipment:
                    Stroke(0, 9, -7.6f, 1.75f, 1.75f);
                    Stroke(0, 9, 7.6f, 1.75f, 1.75f);
                    Stroke(-7.6f, 1.75f, 0, -8.25f, 1.75f);
                    Stroke(7.6f, 1.75f, 0, -8.25f, 1.75f);
                    Stroke(-7.6f, 1.75f, 7.6f, 1.75f, 1.35f);
                    Stroke(0, 9, -2.5f, 1.75f, 1.15f);
                    Stroke(0, 9, 2.5f, 1.75f, 1.15f);
                    Stroke(-2.5f, 1.75f, 0, -8.25f, 1.15f);
                    Stroke(2.5f, 1.75f, 0, -8.25f, 1.15f);
                    break;
            }
        }
    }
}
