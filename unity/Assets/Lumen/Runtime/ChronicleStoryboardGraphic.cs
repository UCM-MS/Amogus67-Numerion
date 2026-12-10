using UnityEngine;
using UnityEngine.UI;

namespace Lumen.Runtime
{
    public enum ChronicleSetting { Fracture, Court, Dome, Threshold, Weir, Mirror, Signal }

    /// <summary>A small illustrated stage. Each shot holds its composition while the player reads.</summary>
    public sealed class ChronicleStoryboardGraphic : MaskableGraphic
    {
        private static readonly Color CourtGold = new Color32(247, 196, 113, 255);
        private static readonly Color CourtMint = new Color32(137, 238, 196, 255);
        private static readonly Color GatePink = new Color32(255, 149, 184, 255);
        private static readonly Color GateViolet = new Color32(162, 135, 215, 255);
        private static readonly Color WeirTurquoise = new Color32(82, 229, 197, 255);
        private static readonly Color WeirBronze = new Color32(207, 156, 100, 255);
        private static readonly Color MirrorAmethyst = new Color32(171, 152, 243, 255);
        private static readonly Color MirrorIvory = new Color32(232, 191, 163, 255);
        private static readonly Color SignalGreen = new Color32(200, 233, 112, 255);
        private static readonly Color SignalEmber = new Color32(237, 157, 84, 255);
        private static readonly Color Moon = new Color32(245, 226, 186, 255);
        private static readonly Color Silhouette = new Color32(11, 20, 32, 255);
        private const float pi = Mathf.PI;
        private const float tau = 2 * Mathf.PI;
        private const float Width = 760;
        private const float Height = 360;

        private ChronicleSetting setting;
        private int shot;
        private bool still;
        private float origin;
        private float animation;
        private int drawnFrame;
        private float pan, travel;

        private VertexHelper mesh;
        private Rect bounds;
        private float scale, left, bottom, right, top;
        private LayoutElement viewportArt;
        private RectTransform contents, clip;
        private Vector2 lastClipSize;
        private bool fitPending;

        internal void FitToViewport(LayoutElement art, RectTransform contents, RectTransform clip)
        {
            viewportArt = art;
            this.contents = contents;
            this.clip = clip;
            fitPending = true;
        }

        internal void Show(ChronicleSetting setting, int shot, bool reducedMotion)
        {
            this.setting = setting;
            this.shot = Mathf.Clamp(shot, 0, 3);
            still = reducedMotion || !Application.isPlaying;
            origin = Time.unscaledTime;
            drawnFrame = -1;
            animation = still ? 3.0f : 0;
            fitPending = true;
            SetVerticesDirty();
        }

        private void Update()
        {
            if (clip && viewportArt && contents && (fitPending || lastClipSize != clip.rect.size))
            {
                lastClipSize = clip.rect.size;
                fitPending = false;
                float contentWithoutArt = LayoutUtility.GetPreferredHeight(contents) - viewportArt.preferredHeight;
                float artHeight = Mathf.Clamp(lastClipSize.y - contentWithoutArt - 4, 84, 338);
                if (Mathf.Abs(viewportArt.preferredHeight - artHeight) > 1) viewportArt.preferredHeight = artHeight;
            }
            if (still) return;
            float elapsed = Mathf.Max(0, Time.unscaledTime - origin);
            int frame = Mathf.FloorToInt(elapsed * 30);
            if (drawnFrame == frame) return;
            drawnFrame = frame;
            animation = frame / 30f;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper output)
        {
            output.Clear();
            bounds = GetPixelAdjustedRect();
            if (bounds.width < 2 || bounds.height < 2) return;
            scale = Mathf.Max(bounds.height / Height, bounds.width / (Width + 280));
            left = (Width - bounds.width / scale) * .5f;
            right = Width - left;
            bottom = (Height - bounds.height / scale) * .5f;
            top = Height - bottom;
            mesh = output;
            travel = Mathf.SmoothStep(0, 1, animation / 2.4f);
            pan = Mathf.Lerp(shot == 0 ? -16 : 20, shot == 0 ? 9 : -9, travel);

            switch (setting)
            {
                case ChronicleSetting.Court: PaintCourt(); break;
                case ChronicleSetting.Dome: PaintDome(); break;
                case ChronicleSetting.Weir: PaintWeir(); break;
                case ChronicleSetting.Mirror: PaintMirror(); break;
                case ChronicleSetting.Signal: PaintSignal(); break;
                default: PaintGate(setting == ChronicleSetting.Threshold); break;
            }
            FinishFrame();
            mesh = null;
        }

        private void PaintGate(bool open)
        {
            var top = new Color32(26, 21, 55, 255);
            var bottom = new Color32(125, 57, 80, 255);
            Backdrop(top, bottom, GateViolet);
            Vector2 hub = new Vector2(395 + pan, 192);
            Halo(hub, 144, open ? CourtMint : GatePink);
            Terraces(98, new Color32(45, 36, 65, 255), open ? CourtMint : GatePink);
            SlatePillars(91, new Color32(53, 42, 75, 255), GateViolet);

            float aperture = open ? Mathf.Lerp(.42f, 1, travel) : .05f;
            Disc(hub, 83, new Color32(30, 29, 55, 255));
            Diamond(hub + new Vector2(0, 2), new Vector2(50 * aperture, 76),
                Tint(open ? CourtMint : GatePink, .66f));
            Ring(hub, 88, 120, new Color32(63, 48, 87, 255));
            Ring(hub, 92, 95, open ? CourtMint : GatePink, 28, animation * .036f, .68f);
            Ring(hub, 111, 116, GateViolet, 12, .11f, .78f);
            for (int i = 0; i < 8; i++)
                Diamond(hub + Polar(114, i * tau / 8), new Vector2(5, 9), i % 2 == 0 ? Moon : GatePink);
            if (open)
            {
                Ring(hub, 66, 68, Tint(CourtMint, .79f), 18, -animation * .15f, .7f);
                PrismCompanion(hub + new Vector2(140, -23 + Bob(.1f)), 1.04f, CourtMint, MirrorAmethyst);
                Ribbon(hub + new Vector2(52, -49), hub + new Vector2(108, -27), hub + new Vector2(142, -11), CourtMint);
            }
            else
            {
                Vector2 fracture = hub + new Vector2(-7, 87);
                for (int i = 0; i < 6; i++)
                {
                    Vector2 next = hub + new Vector2(i % 2 == 0 ? 17 - i : -12 + i, 56 - 28 * i);
                    Line(fracture, next, i is 2 or 3 ? 7 : 3, GatePink);
                    fracture = next;
                }
                PrismCompanion(hub + new Vector2(154, -44 + Bob(.82f)), 1.16f, GatePink, GateViolet);
            }
            Scout(new Vector2(179 + pan * .36f, 73), 1.03f, open ? CourtMint : GateViolet);
            Fox(new Vector2(252 + pan * .48f, 74), 1.1f, CourtGold);
            Particles(27, open ? CourtMint : GatePink, 106, 331);
        }

        private void PaintCourt()
        {
            Backdrop(new Color32(31, 75, 99, 255), new Color32(207, 132, 93, 255), CourtGold);
            Vector2 sun = new Vector2(555 - pan * 1.12f, 263);
            Halo(sun, 115, CourtGold);
            Disc(sun, 46, Moon);
            Ridges(148, new Color32(41, 84, 103, 255), 1.3f);
            Terraces(119, new Color32(38, 68, 80, 255), CourtMint);
            Vector2 hub = new Vector2(369 + pan, 191);
            Palace(hub, 1.1f, new Color32(35, 55, 73, 255), CourtGold, CourtMint);
            Palace(hub + new Vector2(-171, -45), .66f, new Color32(47, 65, 78, 255), CourtGold, CourtMint);
            Palace(hub + new Vector2(166, -43), .62f, new Color32(47, 65, 78, 255), CourtGold, CourtMint);
            Compass(hub + new Vector2(-2, -52), 31, CourtGold);
            for (int i = 0; i < 4; i++)
            {
                int side = i % 2 == 0 ? -1 : 1;
                float x = hub.x + (39 + i * 15) * side;
                Line(new Vector2(x, 95), new Vector2(hub.x + side * 14, 130 + 2 * i), 3, Tint(CourtMint, .68f));
            }
            Scout(new Vector2(257 + pan * .35f, 68), .94f, CourtGold);
            Fox(new Vector2(292 + pan * .45f, 62), .88f, CourtGold);
            Sparkle(hub + new Vector2(52, -43 + Bob(.35f) * .75f), 12, CourtMint);
            Particles(22, CourtGold, 120, 326);
        }

        private void PaintDome()
        {
            Backdrop(new Color32(15, 28, 62, 255), new Color32(69, 81, 114, 255), GateViolet);
            Terraces(106, new Color32(35, 43, 70, 255), GateViolet);
            Vector2 center = new Vector2(382 + pan, 172);
            Halo(center, 135, GateViolet);
            for (int i = 0; i < 4; i++)
                Ring(center - new Vector2(3, 24), 130 + 17 * i, 132 + 17 * i,
                    Tint(i % 2 == 0 ? GateViolet : CourtGold, .57f - i * .08f), 24, i * .04f, .65f);
            SlatePillars(91, new Color32(33, 43, 78, 255), GateViolet);
            Ring(center, 79, 82, GateViolet, 9, -animation * .22f, .67f);
            Construct(center + new Vector2(52, -18 + Bob(.2f)), 1.45f, false, GateViolet, CourtGold);
            Scout(new Vector2(201 + pan * .37f, 69), 1.04f, GateViolet);
            Particles(28, CourtGold, 125, 321);
        }

        private void PaintWeir()
        {
            var dark = new Color32(16, 46, 58, 255);
            Backdrop(dark, new Color32(34, 93, 101, 255), WeirTurquoise);
            Vector2 bay = new Vector2(400 + pan, 179);
            Halo(bay, 128, WeirTurquoise);
            Ridges(108, new Color32(20, 54, 69, 255), 2.3f);
            SlatePillars(93, new Color32(22, 60, 70, 255), WeirBronze);
            Ring(bay + new Vector2(-22, -7), 86, 100, new Color32(32, 67, 75, 255));
            Ring(bay + new Vector2(-22, -7), 89, 92, WeirBronze, 4, pi / 4, .83f);
            Ring(bay + new Vector2(-22, -7), 74, 81, WeirTurquoise, 4, -animation * .08f, .71f);
            for (int i = 0; i < 4; i++)
            {
                float y = 105 + i * 37;
                Vector2 notch = new Vector2(555 + pan, y);
                Line(notch, notch + new Vector2(i == 3 ? 63 : 39, 0), i == 3 ? 5 : 3,
                    i < (shot == 0 ? 1 : 3) ? WeirTurquoise : Tint(WeirBronze, .72f));
                Diamond(notch, new Vector2(4, 6), WeirBronze);
            }
            WaveBands(43, new Color32(16, 53, 69, 255), WeirTurquoise, true);
            Axolotl(bay + new Vector2(14, -34 + Bob(.3f)), 1.29f, WeirTurquoise, GatePink);
            Scout(new Vector2(219 + pan * .45f, 58), .91f, WeirBronze);
            Particles(23, WeirTurquoise, 71, 310);
        }

        private void PaintMirror()
        {
            var dark = new Color32(32, 24, 46, 255);
            Backdrop(dark, new Color32(82, 53, 105, 255), MirrorAmethyst);
            Terraces(108, new Color32(47, 34, 64, 255), MirrorIvory);
            Vector2 lens = new Vector2(392 + pan, 192);
            Halo(lens, 151, MirrorAmethyst);
            for (int side = -1; side <= 1; side += 2)
            {
                Vector2 pivot = lens + new Vector2(side * 118, 7);
                SlateMirror(pivot, 1.04f, side, MirrorAmethyst);
                SlateMirror(pivot + new Vector2(side * 82, -29), .66f, side, MirrorIvory);
            }
            Disc(lens, 71, dark);
            Ring(lens, 68, 84, new Color32(79, 57, 109, 255));
            Ring(lens, 78, 82, MirrorIvory, 6, pi / 6, .86f);
            Lattice(lens + new Vector2(0, 24), 59, shot == 0 ? .12f : travel * .52f, MirrorAmethyst);
            ShellCompanion(lens + new Vector2(28, -44 + Bob(.16f) * .6f), 1.18f, MirrorAmethyst, MirrorIvory);
            Scout(new Vector2(181 + pan * .49f, 67), .9f, MirrorIvory);
            Particles(24, MirrorAmethyst, 97, 323);
        }

        private void PaintSignal()
        {
            var night = new Color32(24, 33, 38, 255);
            Backdrop(night, new Color32(83, 102, 100, 255), SignalGreen);
            Ridges(141, new Color32(29, 58, 61, 255), 2.65f);
            Terraces(97, new Color32(29, 48, 46, 255), SignalGreen);
            Vector2 station = new Vector2(390 + pan, 196);
            Halo(station, 139, SignalGreen);
            Ring(station + new Vector2(0, 43), 73, 108, new Color32(32, 51, 49, 255), 8, 0, .78f);
            Line(station + new Vector2(0, -120), station + new Vector2(0, 93), 58, new Color32(42, 63, 59, 255));
            Line(station + new Vector2(0, -117), station + new Vector2(0, 89), 5, Tint(SignalGreen, .58f));
            Line(station + new Vector2(-117, 31), station + new Vector2(117, 31), 4, SignalEmber);
            for (int i = 0; i < 4; i++)
            {
                Vector2 lamp = station + new Vector2((i - 1.5f) * 65, 44);
                bool red = shot == 0 ? i == 0 : i != 3;
                Color lit = red ? GatePink : SignalGreen;
                float strength = .77f + .19f * Mathf.Sin(animation * 2.8f + i);
                Hexagon(lamp, 22, Silhouette);
                Hexagon(lamp, 17, Tint(lit, strength));
                if (red) Halo(lamp, 45, lit);
                Line(lamp + new Vector2(-13, -1), lamp + new Vector2(13, -1), 2, night);
                Line(lamp + new Vector2(0, -14), lamp + new Vector2(0, 15), 2, night);
            }
            Construct(station + new Vector2(39, -50 + Bob(.43f)), 1.45f, true, SignalGreen, SignalEmber);
            Scout(new Vector2(183 + pan * .46f, 66), .96f, SignalGreen);
            Particles(28, SignalGreen, 90, 323);
        }

        private void Backdrop(Color sky, Color horizon, Color spark)
        {
            Gradient(left, 137, right, Height, horizon, sky);
            Box(left, 0, right, 137.5f, horizon);
            for (int i = 0; i < 4; i++)
            {
                float x = 27 + Pseudo(i * 6 + 2) * 610 + pan * .25f;
                float y = 197 + i * 27;
                Line(new Vector2(x, y), new Vector2(x + 122 + 23 * i, y + 11), 1, Tint(spark, .26f));
            }
            for (int i = 0; i < 33; i++)
            {
                Vector2 p = new Vector2(23 + Pseudo(i * 3) * 720, 180 + Pseudo(i * 3 + 1) * 174);
                Diamond(p, new Vector2(1.25f, 1 + 1.9f * Pseudo(i + 64)), Tint(spark, .38f + .35f * Pseudo(i)));
            }
        }

        private void Terraces(float horizon, Color stone, Color seam)
        {
            Ridges(horizon, stone * .88f, 1.76f);
            Gradient(left, 0, right, horizon, stone * .54f, stone);
            for (int i = 0; i < 6; i++)
            {
                float y = 4 + i * i * 3.05f;
                Line(new Vector2(left, y), new Vector2(right, y), i == 5 ? 2 : 1, Tint(seam, .23f));
            }
            for (int i = 0; i <= 13; i++)
                Line(new Vector2(-230 + i * 94, 0), new Vector2(230 + 30 * i + pan, horizon), 1.45f, Tint(seam, .15f));
        }

        private void Ridges(float edge, Color stone, float phase)
        {
            for (int i = -3; i < 21; i++)
            {
                float x = -33 + 52 * i - pan * .22f;
                float peak = edge + 12 + Pseudo(i + Mathf.RoundToInt(phase * 100)) * 67;
                var shadow = i % 2 == 0 ? stone * .91f : stone;
                Quad(new Vector2(x, edge - 44), new Vector2(x + 22, peak), new Vector2(x + 48, peak - 15),
                    new Vector2(x + 69, edge - 46), shadow);
                Triangle(new Vector2(x + 22, peak), new Vector2(x + 47, peak - 15), new Vector2(x + 63, edge - 7), stone * 1.08f);
            }
        }

        private void SlatePillars(float floor, Color stone, Color metal)
        {
            for (int i = 0; i < 4; i++)
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    float x = Width / 2 + side * (205 + i * 58) + pan * .47f;
                    float h = 158 - i * 27;
                    Box(x - 13, floor, x + 13, floor + h, stone);
                    Box(x + 8, floor, x + 19, floor + h, stone * .76f);
                    Box(x - 19, floor + h - 2, x + 20, floor + h + 8, stone * 1.21f);
                    Box(x - 22, floor, x + 22, floor + 10, stone * 1.15f);
                    Line(new Vector2(x + 8, floor + 16), new Vector2(x + 8, floor + h - 6), 2, Tint(metal, .48f));
                    Diamond(new Vector2(x - 4, floor + h - 29), new Vector2(4, 8), Tint(metal, .8f));
                }
            }
        }

        private void Palace(Vector2 at, float scale, Color stone, Color roof, Color glass)
        {
            LocBox(at, scale, -57, -54, 57, 34, stone);
            LocBox(at, scale, -74, -57, 74, -50, stone * .70f);
            LocBox(at, scale, -72, 26, 72, 39, stone * 1.28f);
            LocBox(at, scale, -57, 40, 57, 44, roof * .84f);
            for (int i = 0; i < 7; i++)
            {
                float angle = i * pi / 7;
                float end = (i + 1) * pi / 7;
                Triangle(at + new Vector2(0, 44) * scale,
                    at + (new Vector2(0, 44) + new Vector2(Mathf.Cos(angle) * 58, Mathf.Sin(angle) * 39)) * scale,
                    at + (new Vector2(0, 44) + new Vector2(Mathf.Cos(end) * 58, Mathf.Sin(end) * 39)) * scale,
                    i is 0 or 6 ? roof * .65f : i is 2 or 4 ? roof * .91f : roof * .78f);
            }
            LocBox(at, scale, -6, 80, 6, 105, stone);
            Diamond(at + new Vector2(0, 107) * scale, new Vector2(8, 12) * scale, roof);
            for (int i = 0; i < 4; i++)
            {
                float x = -45 + 30 * i;
                LocBox(at, scale, x - 7, -35, x + 7, 20, glass * .66f);
                LocBox(at, scale, x - 2, -34, x + 2, 18, stone);
                LocBox(at, scale, x - 6, -12, x + 6, -9, stone);
            }
        }

        private void WaveBands(float baseY, Color dark, Color water, bool rising)
        {
            Gradient(left, 0, right, baseY + 55, dark * .75f, dark);
            for (int row = 0; row < 5; row++)
            {
                float offset = rising ? Mathf.Repeat(animation * 10 + row * 17, 87) : row * 15;
                for (int i = -3; i < 18; i++)
                {
                    float x = i * 52 - 13;
                    float y = baseY - 18 + offset + 4 * Mathf.Sin(i * .67f + animation + row);
                    float nextY = baseY - 18 + offset + 4 * Mathf.Sin((i + 1) * .67f + animation + row);
                    Line(new Vector2(x, y), new Vector2(x + 52, nextY), 2, Tint(water, .18f + .05f * row));
                }
            }
        }

        private void SlateMirror(Vector2 pivot, float size, int side, Color glass)
        {
            var top = pivot + new Vector2(11 * side, 87) * size;
            var bottom = pivot + new Vector2(-10 * side, -79) * size;
            var near = pivot + new Vector2(-31 * side, 7) * size;
            var far = pivot + new Vector2(35 * side, -14) * size;
            Quad(top, near, bottom, far, Tint(glass, .8f));
            var notch = pivot + new Vector2(7 * side, 43) * size;
            Triangle(top, near, notch, glass * .79f);
            Triangle(near, bottom, notch, glass * .60f);
            Triangle(bottom, far, notch, glass * .49f);
            Triangle(far, top, notch, glass * .91f);
            Line(top, bottom, 1.8f, Tint(Moon, .59f));
            Line(near, far, 1.3f, Tint(Moon, .38f));
        }

        private void Lattice(Vector2 center, float radius, float rotation, Color glass)
        {
            Ring(center, radius - 1, radius + 1, glass, 20, rotation, .76f);
            Vector2 a = center + Polar(radius * .74f, rotation + pi / 2);
            Vector2 b = center + Polar(radius * .74f, rotation + pi / 2 + tau / 3);
            Vector2 c = center + Polar(radius * .74f, rotation + pi / 2 + 2 * tau / 3);
            Triangle(a, b, c, Tint(glass, .31f));
            Line(a, b, 3, glass);
            Line(b, c, 3, glass);
            Line(c, a, 3, glass);
            for (int sign = -1; sign <= 1; sign += 2)
                Line(center + new Vector2(sign * 69, -17), center + new Vector2(sign * 44, 37), 2, Tint(MirrorIvory, .89f));
        }

        private void Compass(Vector2 at, float radius, Color light)
        {
            Ring(at, radius - 3, radius, light, 14, -.08f, .88f);
            Ring(at, radius - 11, radius - 9, Tint(light, .75f));
            const float fourDirections = pi / 2;
            for (int i = 0; i < 4; i++)
            {
                float angle = .28f + fourDirections * i + animation * .16f;
                Triangle(at + Polar(radius - 6, angle), at + Polar(7, angle + .85f), at + Polar(7, angle - .85f),
                    i % 2 == 0 ? light : CourtMint);
            }
        }

        private void Scout(Vector2 at, float size, Color trim)
        {
            // Harbour cloak and compass are enough to identify a guide at silhouette scale.
            Color shade = new Color32(20, 28, 44, 255);
            Quad(at + new Vector2(-5, 56) * size, at + new Vector2(-23, 2) * size,
                at + new Vector2(33, 4) * size, at + new Vector2(19, 47) * size, shade);
            Triangle(at + new Vector2(-2, 51) * size, at + new Vector2(14, 15) * size,
                at + new Vector2(32, 4) * size, shade * 1.35f);
            Disc(at + new Vector2(10, 60) * size, 12 * size, Silhouette, 10);
            Triangle(at + new Vector2(-6, 57) * size, at + new Vector2(-4, 70) * size,
                at + new Vector2(24, 57) * size, trim);
            Line(at + new Vector2(15, 47) * size, at + new Vector2(37, 30) * size, 8 * size, shade);
            Sparkle(at + new Vector2(42, 30) * size, 6 * size, trim);
            Line(at + new Vector2(-23, 3) * size, at + new Vector2(32, 5) * size, 1.8f, trim);
        }

        private void Fox(Vector2 at, float size, Color light)
        {
            Color russet = new Color32(175, 83, 56, 255);
            Quad(at + new Vector2(-23, 9) * size, at + new Vector2(0, 2) * size,
                at + new Vector2(15, 13) * size, at + new Vector2(-2, 24) * size, russet);
            Triangle(at + new Vector2(-18, 14) * size, at + new Vector2(-49, 19) * size,
                at + new Vector2(-38, 30 + Bob(.7f) * .55f) * size, light);
            Triangle(at + new Vector2(2, 16) * size, at + new Vector2(7, 43) * size,
                at + new Vector2(33, 20) * size, russet);
            Triangle(at + new Vector2(10, 34) * size, at + new Vector2(22, 44) * size,
                at + new Vector2(20, 25) * size, light);
            Diamond(at + new Vector2(22, 25) * size, new Vector2(3, 2.8f) * size, Moon);
        }

        private void PrismCompanion(Vector2 at, float size, Color light, Color mist)
        {
            Vector2 crest = at + new Vector2(4, 36) * size;
            Vector2 beak = at + new Vector2(-30, 2) * size;
            Vector2 tail = at + new Vector2(43, -3) * size;
            Triangle(crest, beak, tail, mist * .84f);
            Triangle(beak, at + new Vector2(-55, -3) * size, at + new Vector2(-9, -14) * size, light);
            Triangle(at + new Vector2(-69, 13) * size, at, at + new Vector2(-25, -16) * size, light * .76f);
            Triangle(at + new Vector2(41, 28) * size, at, tail, light * .92f);
            Diamond(beak + new Vector2(4, 6) * size, new Vector2(4, 3.5f) * size, Moon);
            Sparkle(crest + new Vector2(0, 9) * size, 7 * size, light);
        }

        private void Axolotl(Vector2 at, float size, Color skin, Color fin)
        {
            float wave = Bob(.65f) * .4f;
            Ribbon(at + new Vector2(18, -13) * size, at + new Vector2(62, -7) * size,
                at + new Vector2(98, 27 + wave) * size, skin);
            Disc(at + new Vector2(0, 2) * size, 34 * size, new Color32(34, 120, 126, 255));
            Disc(at + new Vector2(-10, 11) * size, 30 * size, skin * .90f);
            for (int i = 0; i < 4; i++)
            {
                float angle = .96f + .37f * i;
                Vector2 knot = at + Polar(30 * size, angle);
                Triangle(knot, at + Polar((48 + 6 * Mathf.Sin(i + animation)) * size, angle + .15f),
                    at + Polar(33 * size, angle + .32f), i % 2 == 0 ? fin : skin);
            }
            Disc(at + new Vector2(-27, 19) * size, 5 * size, Silhouette, 12);
            Diamond(at + new Vector2(-28, 20) * size, new Vector2(1.8f, 2.5f) * size, Moon);
            Sparkle(at + new Vector2(-12, 53) * size, 7 * size, WeirTurquoise);
        }

        private void ShellCompanion(Vector2 at, float size, Color shell, Color ivory)
        {
            Vector2 center = at + new Vector2(7, 10) * size;
            Disc(at + new Vector2(-31, -6) * size, 21 * size, shell * .67f);
            Disc(center, 40 * size, shell * .64f, 12);
            Ring(center, 26 * size, 32 * size, shell, 6, pi / 6, .79f);
            Lattice(center, 19 * size, pi * .24f, ivory);
            for (int i = 0; i < 3; i++)
                Diamond(at + new Vector2(-15 + i * 21, -21) * size, new Vector2(11, 8) * size, shell * .58f);
            Diamond(at + new Vector2(-44, -2) * size, new Vector2(3.1f, 3.5f) * size, ivory);
        }

        private void Construct(Vector2 at, float size, bool robot, Color light, Color trim)
        {
            Color chassis = new Color32(39, 58, 69, 255);
            Color plating = robot ? new Color32(89, 123, 101, 255) : new Color32(120, 149, 154, 255);
            LocBox(at, size, -30, -23, 30, 24, chassis);
            LocBox(at, size, -26, -16, 21, 23, plating);
            LocBox(at, size, -40, -24, -28, -4, chassis);
            LocBox(at, size, 27, -24, 40, -4, chassis);
            LocBox(at, size, -31, 25, 29, 50, plating);
            LocBox(at, size, -28, 29, 24, 43, chassis);
            LocBox(at, size, -19, 33, -9, 37, light);
            LocBox(at, size, 5, 33, 15, 37, light);
            if (robot)
            {
                Line(at + new Vector2(-4, 49) * size, at + new Vector2(9, 63) * size, 2.7f, trim);
                Disc(at + new Vector2(9, 63) * size, 5 * size, light);
                for (int i = 0; i < 4; i++)
                    LocBox(at, size, -19 + 12 * i, -5, -12 + 12 * i, 9, i < (shot == 0 ? 1 : 3) ? light : chassis);
            }
            else
            {
                Line(at + new Vector2(1, 50) * size, at + new Vector2(1, 74) * size, 3, trim);
                Line(at + new Vector2(-21, 68) * size, at + new Vector2(23, 68) * size, 3, trim);
                Diamond(at + new Vector2(-20, 58) * size, new Vector2(8, 4) * size, light);
                Diamond(at + new Vector2(22, 58) * size, new Vector2(8, 4) * size, light);
            }
        }

        private void Particles(int count, Color glint, float minY, float maxY)
        {
            for (int i = 0; i < count; i++)
            {
                Vector2 p = new Vector2(15 + Pseudo(21 * i) * 730 + Mathf.Sin(animation * .6f + i * 1.87f) * (2 + i % 6),
                    minY + Mathf.Repeat((maxY - minY) * Pseudo(i + 114) + animation * (6 + i % 5), maxY - minY));
                float life = .48f + .36f * Mathf.Sin(animation * 1.6f + i * .92f);
                float size = i % 7 == 0 ? 4.7f : 1.9f;
                Diamond(p, new Vector2(size * .75f, size), Tint(glint, life));
            }
        }

        private void FinishFrame()
        {
            Gradient(left, bottom, right, bottom + 44, Tint(Silhouette, .91f), Tint(Silhouette, 0));
            Box(left, top - 13, right, top, Silhouette);
            Box(left, bottom, right, bottom + 13, Silhouette);
            var gold = Tint(Moon, .55f);
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side < 0 ? left + 17 : right - 17;
                Line(new Vector2(x, bottom + 22), new Vector2(x - side * 21, bottom + 22), 1.8f, gold);
                Line(new Vector2(x, top - 22), new Vector2(x - side * 21, top - 22), 1.8f, gold);
                Line(new Vector2(x, bottom + 22), new Vector2(x, bottom + 34), 1.8f, gold);
                Line(new Vector2(x, top - 22), new Vector2(x, top - 34), 1.8f, gold);
            }
            if (!still && animation < .34f)
                Box(left, bottom, right, top, Tint(Silhouette, Mathf.SmoothStep(.74f, 0, animation / .34f)));
        }

        private void Halo(Vector2 center, float radius, Color light)
        {
            Disc(center, radius, Tint(light, .093f), 20);
            Disc(center, radius * .71f, Tint(light, .1f), 20);
            Disc(center, radius * .47f, Tint(light, .13f), 16);
        }

        private void Sparkle(Vector2 p, float size, Color light)
        {
            Diamond(p, new Vector2(size * .42f, size), light);
            Diamond(p, new Vector2(size, size * .34f), light);
        }

        private void Hexagon(Vector2 center, float radius, Color fill) => Disc(center, radius, fill, 6);

        private void Disc(Vector2 center, float radius, Color fill, int count = 26)
        {
            for (int i = 0; i < count; i++)
                Triangle(center, center + Polar(radius, i * tau / count), center + Polar(radius, (i + 1) * tau / count), fill);
        }

        private void Ring(Vector2 center, float inner, float outer, Color fill,
            int count = 32, float rotation = 0, float coverage = 1)
        {
            for (int i = 0; i < count; i++)
            {
                float a = rotation + i * tau / count;
                float b = rotation + (i + coverage) * tau / count;
                Quad(center + Polar(inner, a), center + Polar(outer, a),
                    center + Polar(outer, b), center + Polar(inner, b), fill);
            }
        }

        private void Ribbon(Vector2 start, Vector2 elbow, Vector2 end, Color color)
        {
            Vector2 previous = start;
            for (int i = 1; i <= 14; i++)
            {
                float t = i / 14f;
                Vector2 current = Vector2.Lerp(Vector2.Lerp(start, elbow, t), Vector2.Lerp(elbow, end, t), t);
                Line(previous, current, 3.5f + (1 - t) * 8f, Tint(color, .31f + .56f * t));
                previous = current;
            }
        }

        private void Line(Vector2 a, Vector2 b, float width, Color color)
        {
            Vector2 side = new Vector2(a.y - b.y, b.x - a.x).normalized * (width * .5f);
            Quad(a + side, b + side, b - side, a - side, color);
        }

        private void Diamond(Vector2 center, Vector2 size, Color fill)
        {
            Quad(center + new Vector2(0, size.y), center - new Vector2(size.x, 0),
                center - new Vector2(0, size.y), center + new Vector2(size.x, 0), fill);
        }

        private void LocBox(Vector2 center, float scale, float left, float low, float right, float high, Color fill) =>
            Box(center.x + left * scale, center.y + low * scale, center.x + right * scale, center.y + high * scale, fill);

        private void Box(float left, float low, float right, float high, Color fill) =>
            Gradient(left, low, right, high, fill, fill);

        private void Gradient(float left, float low, float right, float high, Color baseColor, Color top)
        {
            int first = mesh.currentVertCount;
            Vertex(new Vector2(left, low), baseColor);
            Vertex(new Vector2(right, low), baseColor);
            Vertex(new Vector2(right, high), top);
            Vertex(new Vector2(left, high), top);
            mesh.AddTriangle(first, first + 1, first + 2);
            mesh.AddTriangle(first, first + 2, first + 3);
        }

        private void Quad(Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color fill)
        {
            int first = mesh.currentVertCount;
            Vertex(a, fill);
            Vertex(b, fill);
            Vertex(c, fill);
            Vertex(d, fill);
            mesh.AddTriangle(first, first + 1, first + 2);
            mesh.AddTriangle(first, first + 2, first + 3);
        }

        private void Triangle(Vector2 a, Vector2 b, Vector2 c, Color fill)
        {
            int first = mesh.currentVertCount;
            Vertex(a, fill);
            Vertex(b, fill);
            Vertex(c, fill);
            mesh.AddTriangle(first, first + 1, first + 2);
        }

        private void Vertex(Vector2 p, Color fill)
        {
            var vertex = UIVertex.simpleVert;
            vertex.position = new Vector3(bounds.xMin + (p.x - left) * scale, bounds.yMin + (p.y - bottom) * scale);
            vertex.color = fill;
            mesh.AddVert(vertex);
        }

        private float Bob(float phase) => Mathf.Sin(animation * 1.9f + phase * tau) * 5;
        private static Vector2 Polar(float radius, float angle) => new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;
        private static float Pseudo(int value) => Mathf.Repeat(Mathf.Sin(value * 12.817f + 8.17f) * 4141.12f, 1);
        private static Color Tint(Color color, float alpha) { color.a = Mathf.Clamp01(alpha); return color; }
    }
}
