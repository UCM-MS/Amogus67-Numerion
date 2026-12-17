using System;
using Lumen.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Lumen.Runtime
{
    /// <summary>Draws the enamel-and-brass workshop chest and the actual artifact shape.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    internal sealed class ArtifactChestIllustration : MaskableGraphic
    {
        private static readonly Color Lacquer = new Color32(19, 64, 69, 255);
        private static readonly Color Enamel = new Color32(44, 107, 105, 255);
        private static readonly Color TopGlaze = new Color32(86, 158, 143, 255);
        private static readonly Color Shadow = new Color32(11, 29, 40, 255);
        private static readonly Color Brass = new Color32(213, 166, 91, 255);
        private static readonly Color Burnished = new Color32(239, 203, 136, 255);
        private static readonly Color MetalShadow = new Color32(123, 79, 50, 255);
        private static readonly Color Ivory = new Color32(245, 226, 173, 255);
        private const float RevealDuration = 2.7f;
        private const int LastSeal = 12;

        private ArtifactItem artifact;
        private Action revealComplete;
        private Action reelTick;
        private int lastSeal;
        private float startedAt, revealProgress;
        private Vector2 center;
        private float drawingScale;

        internal void BeginOpening(ArtifactItem item, bool reduceMotion, Action complete, Action tick = null)
        {
            artifact = item;
            revealComplete = complete;
            reelTick = tick;
            lastSeal = 0;
            revealProgress = 0;
            startedAt = Time.unscaledTime;
            if (reduceMotion || !Application.isPlaying) FinishOpening();
            else SetVerticesDirty();
        }

        internal void FinishOpening()
        {
            revealProgress = 1;
            SetVerticesDirty();
            Action completed = revealComplete;
            revealComplete = null;
            reelTick = null;
            completed?.Invoke();
        }

        private void Update()
        {
            if (revealComplete == null) return;
            revealProgress = Mathf.Clamp01((Time.unscaledTime - startedAt) / RevealDuration);
            int seal = Mathf.FloorToInt(ReelPosition(revealProgress) + .5f);
            if (seal != lastSeal)
            {
                lastSeal = seal;
                reelTick?.Invoke();
            }
            if (revealProgress >= 1) FinishOpening();
            else SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            Rect rect = GetPixelAdjustedRect();
            center = rect.center;
            drawingScale = Mathf.Min(rect.width / 480, rect.height / 230);
            if (drawingScale <= 0) return;

            mesh.AddVert(new Vector2(rect.xMin, rect.yMin), new Color32(20, 29, 53, 255), Vector2.zero);
            mesh.AddVert(new Vector2(rect.xMin, rect.yMax), new Color32(38, 60, 72, 255), Vector2.zero);
            mesh.AddVert(new Vector2(rect.xMax, rect.yMax), new Color32(23, 46, 70, 255), Vector2.zero);
            mesh.AddVert(new Vector2(rect.xMax, rect.yMin), new Color32(16, 32, 56, 255), Vector2.zero);
            mesh.AddTriangle(0, 1, 2);
            mesh.AddTriangle(0, 2, 3);

            PaintField(mesh);
            float lid = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.045f, .23f, revealProgress));
            float opening = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.74f, .97f, revealProgress));
            Color aura = artifact?.Rarity switch
            {
                2 => new Color32(133, 211, 245, 255),
                3 => new Color32(218, 165, 248, 255),
                4 => new Color32(250, 200, 112, 255),
                _ => new Color32(153, 222, 191, 255)
            };
            Vector2 stageCenter = center;
            float stageScale = drawingScale;
            float retreat = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.1f, .29f, revealProgress));
            center += Vector2.down * (44 * retreat * drawingScale);
            drawingScale *= Mathf.Lerp(1, .59f, retreat);
            PaintChest(mesh, lid, Color.Lerp(Brass, aura, opening));
            center = stageCenter;
            drawingScale = stageScale;
            float reel = Mathf.InverseLerp(.13f, .24f, revealProgress) * (1 - Mathf.InverseLerp(.75f, .84f, revealProgress));
            if (reel > 0) PaintSealReel(mesh, reel);
            if (opening > 0) PaintReward(mesh, aura, opening);
        }

        private static float ReelPosition(float progress)
        {
            float remaining = 1 - Mathf.InverseLerp(.18f, .74f, progress);
            return LastSeal * (1 - remaining * remaining);
        }

        private void PaintSealReel(VertexHelper mesh, float opacity)
        {
            const float pitch = 59;
            const float y = 29;
            float position = ReelPosition(revealProgress);
            int nearest = Mathf.RoundToInt(position);
            // The seal wheel shows the four slot emblems. Its final stop uses the saved reward.
            int winningSlot = (int)(artifact?.Slot ?? ArtifactSlot.Charm);
            for (int i = nearest - 3; i <= nearest + 3; i++)
            {
                float x = (i - position) * pitch;
                float alpha = opacity * Mathf.Clamp01((204 - Mathf.Abs(x)) / 45);
                if (alpha <= 0) continue;
                var origin = new Vector2(x, y);
                float focus = 1 - Mathf.Clamp01(Mathf.Abs(x) / pitch);
                Color edge = WithAlpha(Color.Lerp(TopGlaze, Burnished, focus), alpha);
                Diamond(mesh, origin, 26, 34, edge);
                Diamond(mesh, origin, 24, 31, WithAlpha(Shadow, alpha));
                Diamond(mesh, origin, 20, 26, WithAlpha(Lacquer, alpha));
                ArtifactSlot? slot = (ArtifactSlot)((i + 16 + winningSlot) % 4);
                if (i == LastSeal && artifact == null) slot = null;
                Vector2 previousCenter = center;
                float previousScale = drawingScale;
                center += origin * drawingScale;
                drawingScale *= .62f;
                PaintSymbol(mesh, slot, Vector2.zero, WithAlpha(Burnished, alpha), WithAlpha(Ivory, alpha), alpha);
                center = previousCenter;
                drawingScale = previousScale;
            }
            Triangle(mesh, new Vector2(-5, y + 43), new Vector2(5, y + 43), new Vector2(0, y + 35), WithAlpha(Ivory, opacity));
            Triangle(mesh, new Vector2(-5, y - 43), new Vector2(0, y - 35), new Vector2(5, y - 43), WithAlpha(Ivory, opacity));
        }

        private void PaintField(VertexHelper mesh)
        {
            Ellipse(mesh, new Vector2(0, -12), 205, 95, new Color32(39, 65, 83, 106));
            Ellipse(mesh, new Vector2(0, -12), 143, 78, new Color32(58, 86, 96, 96));
            Ellipse(mesh, new Vector2(8, -66), 140, 26, new Color32(10, 17, 35, 171));
            for (int i = 0; i < 7; i++)
            {
                float x = 126 + 16 * i;
                float y = 42 - i * 14;
                float size = i % 2 == 0 ? 3.5f : 2;
                Diamond(mesh, new Vector2(-x, y), size, size, new Color32(219, 179, 112, 126));
                Diamond(mesh, new Vector2(x, y + 8), size, size, new Color32(219, 179, 112, 126));
            }
            Quad(mesh, new Vector2(-196, -80), new Vector2(-108, -80), new Vector2(-108, -79), new Vector2(-196, -79), MetalShadow);
            Quad(mesh, new Vector2(108, -80), new Vector2(196, -80), new Vector2(196, -79), new Vector2(108, -79), MetalShadow);
        }

        private void PaintChest(VertexHelper mesh, float lift, Color aura)
        {
            float hingeHeight = 55 * lift;
            PaintLid(mesh, hingeHeight);

            Quad(mesh, new Vector2(-85, -13), new Vector2(61, -13), new Vector2(111, 16), new Vector2(-35, 16), Brass);
            Quad(mesh, new Vector2(-74, -9), new Vector2(59, -9), new Vector2(96, 12), new Vector2(-37, 12), Shadow);
            if (lift > 0)
                Quad(mesh, new Vector2(-53, -8), new Vector2(58, -8), new Vector2(86, 9), new Vector2(-25, 9), WithAlpha(aura, lift * .63f));

            Quad(mesh, new Vector2(61, -65), new Vector2(111, -39), new Vector2(111, 16), new Vector2(61, -13), MetalShadow);
            Quad(mesh, new Vector2(65, -59), new Vector2(106, -38), new Vector2(106, 9), new Vector2(65, -16), Lacquer);
            Quad(mesh, new Vector2(73, -49), new Vector2(99, -35), new Vector2(99, -3), new Vector2(73, -18), Enamel);
            Quad(mesh, new Vector2(64, -60), new Vector2(111, -36), new Vector2(111, -41), new Vector2(64, -66), Brass);

            Quad(mesh, new Vector2(-85, -65), new Vector2(61, -65), new Vector2(61, -13), new Vector2(-85, -13), MetalShadow);
            Quad(mesh, new Vector2(-80, -60), new Vector2(56, -60), new Vector2(56, -17), new Vector2(-80, -17), Enamel);
            Quad(mesh, new Vector2(-73, -55), new Vector2(49, -55), new Vector2(49, -22), new Vector2(-73, -22), Lacquer);
            Quad(mesh, new Vector2(-85, -65), new Vector2(61, -65), new Vector2(61, -60), new Vector2(-85, -60), Brass);
            Quad(mesh, new Vector2(-85, -17), new Vector2(61, -17), new Vector2(61, -13), new Vector2(-85, -13), Burnished);
            for (int i = 0; i < 2; i++)
            {
                float x = i == 0 ? -66 : 42;
                Quad(mesh, new Vector2(x - 4, -64), new Vector2(x + 4, -64), new Vector2(x + 4, -12), new Vector2(x - 4, -12), Brass);
                Diamond(mesh, new Vector2(x, -24), 2, 2, Ivory);
                Diamond(mesh, new Vector2(x, -54), 2, 2, MetalShadow);
                Diamond(mesh, new Vector2(i == 0 ? -43 : 19, -37), 6, 4, TopGlaze);
            }
            var clasp = new Vector2(-12, -27);
            Diamond(mesh, clasp, 18, 20, MetalShadow);
            Diamond(mesh, clasp + Vector2.up * 2, 15, 17, Burnished);
            Diamond(mesh, clasp + Vector2.up * 2, 11, 12, Lacquer);
            Diamond(mesh, clasp + Vector2.up * 4, 5, 6, Color.Lerp(Ivory, aura, lift));
        }

        private void PaintLid(VertexHelper mesh, float lift)
        {
            var offset = new Vector2(10 * lift / 55, lift);
            Quad(mesh, offset + new Vector2(-87, -10), offset + new Vector2(63, -10),
                offset + new Vector2(63, 20), offset + new Vector2(-87, 20), Brass);
            Quad(mesh, offset + new Vector2(-83, -5), offset + new Vector2(59, -5),
                offset + new Vector2(59, 15), offset + new Vector2(-83, 15), Enamel);
            Quad(mesh, offset + new Vector2(63, -10), offset + new Vector2(113, 17),
                offset + new Vector2(113, 42), offset + new Vector2(63, 20), MetalShadow);
            Quad(mesh, offset + new Vector2(69, -4), offset + new Vector2(108, 19),
                offset + new Vector2(108, 37), offset + new Vector2(69, 17), Lacquer);
            Quad(mesh, offset + new Vector2(-87, 20), offset + new Vector2(63, 20),
                offset + new Vector2(113, 42), offset + new Vector2(-37, 42), Burnished);
            Quad(mesh, offset + new Vector2(-75, 22), offset + new Vector2(58, 22),
                offset + new Vector2(101, 39), offset + new Vector2(-34, 39), TopGlaze);
            Quad(mesh, offset + new Vector2(-62, 21), offset + new Vector2(-54, 21),
                offset + new Vector2(-10, 41), offset + new Vector2(-18, 41), Brass);
            Quad(mesh, offset + new Vector2(37, 21), offset + new Vector2(45, 21),
                offset + new Vector2(89, 41), offset + new Vector2(81, 41), Brass);
            Diamond(mesh, offset + new Vector2(12, 31), 23, 8, Enamel);
            Diamond(mesh, offset + new Vector2(12, 31), 12, 5, Ivory);
        }

        private void PaintReward(VertexHelper mesh, Color aura, float opening)
        {
            var origin = new Vector2(0, Mathf.Lerp(29, 53, opening));
            float burst = Mathf.Sin(opening * Mathf.PI);
            for (int i = 0; i < 12; i++)
            {
                float angle = (i + .25f) * Mathf.PI / 6;
                var axis = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                var rim = new Vector2(-axis.y, axis.x) * (2 + 2 * burst);
                var root = origin + axis * (24 + 13 * opening);
                Triangle(mesh, root - rim, root + rim, root + axis * ((i % 2 == 0 ? 30 : 18) * burst),
                    WithAlpha(aura, .45f * burst));
            }
            for (int i = 0; i < 9; i++)
            {
                float angle = .54f + i * Mathf.PI * 2 / 9;
                var ray = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                var fleck = origin + new Vector2(ray.x * (54 + 24 * opening), ray.y * (16 + 10 * opening));
                Diamond(mesh, fleck, i % 2 == 0 ? 3 : 2, i % 3 == 0 ? 5 : 2, WithAlpha(Ivory, opening * .87f));
            }
            Ellipse(mesh, origin, 55, 32, WithAlpha(aura, opening * .14f));
            Ellipse(mesh, origin, 38, 25, WithAlpha(aura, opening * .22f));
            Color gem = WithAlpha(aura, opening);
            Color highlight = WithAlpha(Ivory, opening);
            PaintSymbol(mesh, artifact?.Slot, origin, gem, highlight, opening);
        }

        private void PaintSymbol(VertexHelper mesh, ArtifactSlot? slot, Vector2 origin, Color gem, Color highlight, float opening)
        {
            switch (slot)
            {
                case ArtifactSlot.Crown:
                    Quad(mesh, origin + new Vector2(-18, -11), origin + new Vector2(18, -11),
                        origin + new Vector2(15, 2), origin + new Vector2(-15, 2), gem);
                    Triangle(mesh, origin + new Vector2(-16, 0), origin + new Vector2(-3, 0), origin + new Vector2(-21, 15), gem);
                    Triangle(mesh, origin + new Vector2(-6, 0), origin + new Vector2(6, 0), origin + new Vector2(0, 19), highlight);
                    Triangle(mesh, origin + new Vector2(3, 0), origin + new Vector2(16, 0), origin + new Vector2(21, 15), gem);
                    break;
                case ArtifactSlot.Band:
                    Ellipse(mesh, origin, 21, 12, gem);
                    Ellipse(mesh, origin + Vector2.up * 2, 15, 6, WithAlpha(Shadow, opening));
                    Diamond(mesh, origin + Vector2.up * 10, 7, 6, highlight);
                    break;
                case ArtifactSlot.Core:
                    Diamond(mesh, origin, 20, 25, gem);
                    Triangle(mesh, origin + new Vector2(-20, 0), origin + new Vector2(0, 25), origin + new Vector2(0, -25), highlight);
                    break;
                case ArtifactSlot.Charm:
                    Diamond(mesh, origin, 20, 25, highlight);
                    Diamond(mesh, origin, 13, 17, gem);
                    Diamond(mesh, origin, 5, 8, highlight);
                    break;
                default:
                    Diamond(mesh, origin + new Vector2(-13, -6), 6, 8, gem);
                    Diamond(mesh, origin + new Vector2(3, 5), 8, 12, highlight);
                    Diamond(mesh, origin + new Vector2(15, -9), 5, 7, gem);
                    break;
            }
        }

        private void Ellipse(VertexHelper mesh, Vector2 origin, float width, float height, Color shade)
        {
            const int sides = 28;
            int index = mesh.currentVertCount;
            Vertex(mesh, origin, shade);
            for (int i = 0; i < sides; i++)
            {
                float angle = i * Mathf.PI * 2 / sides;
                Vertex(mesh, origin + new Vector2(width * Mathf.Cos(angle), height * Mathf.Sin(angle)), shade);
                mesh.AddTriangle(index, index + 1 + i, index + 1 + (i + 1) % sides);
            }
        }

        private void Diamond(VertexHelper mesh, Vector2 origin, float width, float height, Color shade) =>
            Quad(mesh, origin + Vector2.left * width, origin + Vector2.down * height, origin + Vector2.right * width, origin + Vector2.up * height, shade);

        private void Triangle(VertexHelper mesh, Vector2 first, Vector2 second, Vector2 third, Color shade)
        {
            int index = mesh.currentVertCount;
            Vertex(mesh, first, shade);
            Vertex(mesh, second, shade);
            Vertex(mesh, third, shade);
            mesh.AddTriangle(index, index + 1, index + 2);
        }

        private void Quad(VertexHelper mesh, Vector2 first, Vector2 second, Vector2 third, Vector2 fourth, Color shade)
        {
            int index = mesh.currentVertCount;
            Vertex(mesh, first, shade);
            Vertex(mesh, second, shade);
            Vertex(mesh, third, shade);
            Vertex(mesh, fourth, shade);
            mesh.AddTriangle(index, index + 1, index + 2);
            mesh.AddTriangle(index, index + 2, index + 3);
        }

        private void Vertex(VertexHelper mesh, Vector2 point, Color shade) => mesh.AddVert(center + point * drawingScale, shade, Vector2.zero);
        private static Color WithAlpha(Color shade, float alpha) => new Color(shade.r, shade.g, shade.b, alpha);
    }
}
