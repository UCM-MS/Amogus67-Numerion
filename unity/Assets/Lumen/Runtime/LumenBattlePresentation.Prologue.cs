using Lumen.World;
using UnityEngine;

namespace Lumen.Runtime
{
    public sealed partial class LumenBattlePresentation
    {
        private static readonly Vector3 GateCenter = new Vector3(0, .87f, -2.48f);
        private Transform prologueArch, prologueShutterLeft, prologueShutterRight, prologueFracture, prologuePassage, prologueRunes;
        private Transform prologueFarRunes, prologueFragments, prologueWarning;
        private MeshRenderer[] prologueHiddenActor;
        private float prologueAge, prologueShotProgress;
        private int prologueShot;
        private bool prologueGatePositioned;

        private void BuildPrologueGate()
        {
            var basalt = new CampusMeshDraft();
            var brass = new CampusMeshDraft();
            var seal = new CampusMeshDraft();
            var foundation = new CampusMeshDraft();
            var paving = new CampusMeshDraft();
            var fracture = new CampusMeshDraft();
            var passage = new CampusMeshDraft();
            var runes = new CampusMeshDraft();
            var farRunes = new CampusMeshDraft();
            var fragments = new CampusMeshDraft();
            for (int side = -1; side <= 1; side += 2)
            {
                basalt.Box(GateCenter + new Vector3(side * 1.19f, -.76f, -.04f), new Vector3(.63f, .27f, .66f));
                basalt.Box(GateCenter + new Vector3(side * 1.19f, -.18f, -.07f), new Vector3(.46f, 1.28f, .53f));
                basalt.Box(GateCenter + new Vector3(side * 1.19f, .46f, -.05f), new Vector3(.61f, .15f, .63f));
                basalt.Rock(GateCenter + new Vector3(side * 1.22f, .65f, -.08f), new Vector3(.25f, .36f, .27f), .40f);
                brass.Box(GateCenter + new Vector3(side * 1.19f, -.16f, .211f), new Vector3(.095f, .64f, .024f));
                brass.Box(GateCenter + new Vector3(side * 1.19f, -.56f, .24f), new Vector3(.41f, .084f, .025f));
                seal.Rock(GateCenter + new Vector3(side * 1.23f, .03f, .253f), new Vector3(.099f, .18f, .058f), .32f);

                for (int tile = 0; tile < 6; tile++)
                {
                    float z = -2.16f + tile * .50f;
                    foundation.Box(new Vector3(side * .38f, -.024f + (5 - tile) * .014f, z), new Vector3(.742f, .058f, .474f));
                    paving.Box(new Vector3(side * .715f, .011f + (5 - tile) * .014f, z), new Vector3(.023f, .012f, .43f));
                }
                for (int panel = 0; panel < 3; panel++)
                {
                    Vector3 pillar = new Vector3(side * (1.67f + panel * .19f), -.04f, -2.42f - panel * .23f);
                    foundation.Box(pillar + Vector3.up * .20f, new Vector3(.25f, .42f, .28f));
                    brass.Box(pillar + Vector3.up * .424f, new Vector3(.29f, .038f, .32f));
                    seal.Rock(pillar + Vector3.up * .455f, new Vector3(.045f, .12f, .042f), .4f);
                }
            }
            const int segments = 48;
            for (int i = 0; i < segments; i++)
            {
                float from = i * Mathf.PI * 2 / segments;
                float to = (i + 1) * Mathf.PI * 2 / segments;
                Vector3 first = GateRadial(from), next = GateRadial(to);
                if (i != 7 && i != 20 && i != 34)
                {
                    Vector3 front = GateCenter + Vector3.forward * .105f;
                    Vector3 back = GateCenter - Vector3.forward * .265f;
                    GateSlice(basalt, front, first, next, .844f, 1.062f);
                    basalt.Quad(front + first * .844f, front + next * .844f, back + next * .844f, back + first * .844f);
                    basalt.Quad(front + next * 1.062f, front + first * 1.062f, back + first * 1.062f, back + next * 1.062f);
                    Vector3 trim = front + Vector3.forward * .022f;
                    GateSlice(brass, trim, first, next, .861f, .885f);
                    GateSlice(brass, trim - Vector3.forward * .010f, first, next, 1.014f, 1.036f);
                }
                if (i % 4 == 0 && first.y > -.59f)
                    seal.Rock(GateCenter + first * 1.07f + Vector3.forward * .18f, new Vector3(.049f, .10f, .046f), from);

                var band = new Vector3(0, 0, -.21f);
                passage.Triangle(band, band + first * .835f, band + next * .835f);
                if (i % 3 != 2) GateSlice(runes, new Vector3(0, 0, -.134f), first, next, .684f, .720f);
                if (i % 4 == 0) GateSlice(farRunes, new Vector3(0, 0, -.150f), first, next, .358f, .482f);
                if (i % 6 == 0)
                {
                    Vector3 chip = first * (1.15f + .1f * Mathf.Sin(from * 3)) + Vector3.forward * .23f;
                    fragments.Rock(chip, new Vector3(.026f, .072f, .036f), from);
                }
            }

            Vector3 seam = new Vector3(0, 0, .093f);
            GateSpark(fracture, seam + new Vector3(.25f, .77f), seam + new Vector3(.07f, .38f), .028f);
            GateSpark(fracture, seam + new Vector3(.07f, .38f), seam + new Vector3(.21f, .16f), .046f);
            GateSpark(fracture, seam + new Vector3(.21f, .16f), seam + new Vector3(-.13f, -.13f), .061f);
            GateSpark(fracture, seam + new Vector3(-.13f, -.13f), seam + new Vector3(.075f, -.54f), .039f);
            GateSpark(fracture, seam + new Vector3(.075f, -.54f), seam + new Vector3(-.04f, -.79f), .018f);
            GateSpark(fracture, seam + new Vector3(-.13f, -.13f), seam + new Vector3(-.50f, -.29f), .019f);
            GateSpark(fracture, seam + new Vector3(.21f, .16f), seam + new Vector3(.48f, .31f), .017f);
            prologueArch = MeshObject("Split observatory arch", basalt, LumenMaterials.Get("threshold-basalt", new Color(.22f, .24f, .34f), .19f, .45f));
            MeshObject("Carved brass threshold", brass, LumenMaterials.Get("threshold-brass", new Color(.81f, .54f, .30f), .34f, .48f, .13f));
            MeshObject("Threshold inlaid crystals", seal, LumenMaterials.Get("threshold-embers", new Color(.83f, .42f, .34f), .15f, .46f, .54f));
            MeshObject("Observatory approach stones", foundation, LumenMaterials.Get("threshold-paving", new Color(.27f, .30f, .42f), .1f, .39f));
            MeshObject("Observatory wayfinding inlay", paving, LumenMaterials.Get("threshold-path", new Color(.30f, .82f, .75f), .09f, .48f, .55f));
            prologueFracture = MeshObject("Cracked seal", fracture, LumenMaterials.Get("threshold-fracture", new Color(1f, .48f, .23f), .14f, .48f, .87f));
            prologuePassage = MeshObject("Jade passage", passage, LumenMaterials.Get("threshold-jade", new Color(.10f, .58f, .56f), .08f, .53f, .68f));
            prologueRunes = MeshObject("Turning gate runes", runes, LumenMaterials.Get("threshold-runes", new Color(.73f, .99f, .82f), .10f, .41f, .82f));
            prologueFarRunes = MeshObject("Deep portal runes", farRunes, LumenMaterials.Get("threshold-inner-runes", new Color(.26f, .90f, .76f), .1f, .36f, .95f));
            prologueFragments = MeshObject("Suspended seal fragments", fragments, LumenMaterials.Get("threshold-fragments", new Color(.79f, .46f, .29f), .18f, .3f, .52f));
            Material slate = LumenMaterials.Get("threshold-shutter", new Color(.20f, .23f, .35f), .19f, .35f);
            prologueShutterLeft = BuildGateShutter(-1, slate);
            prologueShutterRight = BuildGateShutter(1, slate);
            BuildPrologueSky();
            BuildPrologueGuardian();
            BuildPrologueWarning();
            UpdatePrologueGate(0);
        }

        private Transform BuildGateShutter(int side, Material slate)
        {
            var stones = new CampusMeshDraft();
            for (int section = 0; section < 14; section++)
            {
                float start = (side == 1 ? -1 : 1) * Mathf.PI / 2 + section * Mathf.PI / 14;
                float end = start + Mathf.PI / 14;
                Vector3 a = GateRadial(start) * .835f, b = GateRadial(end) * .835f;
                stones.Triangle(new Vector3(-side * .006f, 0, .027f), a, b);
            }
            return MeshObject(side > 0 ? "Right seal shutter" : "Left seal shutter", stones, slate);
        }

        private void BuildPrologueWarning()
        {
            var warning = new CampusMeshDraft();
            PlanarBand(warning, Vector3.zero, .86f, .98f, .88f, 32, true);
            for (int i = 0; i < 8; i++)
            {
                float angle = i * Mathf.PI / 4;
                Vector3 inward = new Vector3(Mathf.Sin(angle), 0, Mathf.Cos(angle));
                Vector3 edge = new Vector3(inward.z, 0, -inward.x) * .055f;
                warning.Triangle(inward * .72f - edge, inward * .84f, inward * .72f + edge);
            }
            prologueWarning = MeshObject("Guardian strike warning", warning,
                LumenMaterials.Get("threshold-warning", new Color(1f, .54f, .26f), .08f, .44f, .66f));
            prologueWarning.gameObject.SetActive(false);
        }

        private static Vector3 GateRadial(float angle) => new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0);

        private static void GateSlice(CampusMeshDraft draft, Vector3 center, Vector3 first, Vector3 next, float inner, float outer)
            => draft.Quad(center + first * inner, center + first * outer, center + next * outer, center + next * inner);

        private static void GateSpark(CampusMeshDraft draft, Vector3 from, Vector3 to, float width)
        {
            Vector3 edge = Vector3.Cross(Vector3.forward, to - from).normalized * width;
            draft.Quad(from + edge, from - edge, to - edge, to + edge, true);
        }

        private void AnimatePrologueGate(float dt, bool still)
        {
            if (!prologueArch) return;
            int enemy = 1 - viewerSide;
            MeshRenderer[] disguise = actors[enemy].Renderers;
            if (disguise != null && disguise != prologueHiddenActor)
            {
                foreach (MeshRenderer renderer in disguise)
                    if (renderer) renderer.forceRenderingOff = true;
                prologueHiddenActor = disguise;
            }
            if (prologueGatePositioned && WorldAnimation.Frozen && !reducedMotion) return;
            prologueGatePositioned = true;
            if (!still) prologueAge += Mathf.Min(dt, .05f);
            float open = 0;
            if (tracker.ResolvedRounds >= 2)
                open = still || tracker.ResolvedRounds > 2 ? 1 : Mathf.SmoothStep(0, 1, (effectClock - .32f) / .48f);
            UpdatePrologueGate(open);

            bool threat = (tracker.Cue(enemy) & BattleVisualCue.Strike) != 0;
            bool warning = !still && threat && effectClock < BattleVisualTiming.Impact;
            prologueWarning.gameObject.SetActive(warning);
            if (warning)
            {
                float build = Mathf.InverseLerp(0, BattleVisualTiming.Impact, effectClock);
                float scale = Mathf.Lerp(.63f, 1.07f, Mathf.SmoothStep(0, 1, build));
                prologueWarning.localPosition = new Vector3(1.8f, .032f, 0);
                prologueWarning.localScale = new Vector3(scale, 1, scale);
            }
            AnimatePrologueGuardian(dt, still);
            AnimatePrologueSky(dt, still);
        }

        private void UpdatePrologueGate(float open)
        {
            prologueFracture.localPosition = GateCenter;
            prologueFracture.localScale = new Vector3(Mathf.Max(.04f, 1 - open), 1, 1);
            prologueFracture.gameObject.SetActive(open < .94f);
            Vector3 folded = Vector3.back * (.20f * open);
            prologueShutterLeft.localPosition = GateCenter + Vector3.left * (.66f * open) + folded;
            prologueShutterRight.localPosition = GateCenter + Vector3.right * (.66f * open) + folded;
            prologueShutterLeft.localRotation = Quaternion.Euler(0, 31f * open, 0);
            prologueShutterRight.localRotation = Quaternion.Euler(0, -31f * open, 0);
            prologuePassage.localPosition = GateCenter;
            prologuePassage.localScale = new Vector3(Mathf.Max(.04f, open), Mathf.Lerp(.88f, 1, open), 1);
            prologuePassage.gameObject.SetActive(open > .015f);
            prologueRunes.localPosition = GateCenter;
            prologueRunes.localRotation = Quaternion.Euler(0,0, Mathf.Repeat(prologueAge * (reducedMotion ? 0 : 12), 360));
            prologueRunes.gameObject.SetActive(open > .45f);
            prologueFarRunes.localPosition = GateCenter;
            prologueFarRunes.localRotation = Quaternion.Euler(0, 0, -Mathf.Repeat(prologueAge * (reducedMotion ? 0 : 21), 360));
            prologueFarRunes.localScale = Vector3.one * Mathf.Lerp(.73f, 1, open);
            prologueFarRunes.gameObject.SetActive(open > .32f);
            prologueFragments.localPosition = GateCenter + Vector3.up * (Mathf.Sin(prologueAge * 1.27f) * .039f + open * .104f);
            prologueFragments.localRotation = Quaternion.Euler(6f, 10f * open, Mathf.Sin(prologueAge * .93f) * 12f + open * 32f);
        }

        internal void SetPrologueCinematicFeed(int shot, float progress)
        {
            prologueShot = shot;
            prologueShotProgress = float.IsFinite(progress) ? Mathf.Clamp01(progress) : 0f;
        }

        private void ApplyPrologueCamera(ref Vector3 position, ref float size, ref Vector3 focusPoint)
        {
            if (!prologueArch) return;
            bool still = reducedMotion || WorldAnimation.Frozen;
            float time = Mathf.SmoothStep(0, 1, reducedMotion ? 1f : prologueShotProgress);
            if (prologueShot == 1)
            {
                position = Vector3.Lerp(new Vector3(2.05f, 2.56f, 8.8f), new Vector3(-1.96f, 1.62f, 6.5f), time);
                focusPoint = Vector3.Lerp(new Vector3(.05f, 1.07f, -1.10f), new Vector3(-1.36f, .96f, -.35f), time);
                size *= Mathf.Lerp(1.34f, .83f, time);
            }
            else if (prologueShot == 2)
            {
                position = Vector3.Lerp(new Vector3(-.61f, 2.42f, 7.78f), new Vector3(.20f, 1.60f, 4.1f), time);
                focusPoint = Vector3.Lerp(new Vector3(-.13f, .68f, -.31f), GateCenter, time);
                size *= Mathf.Lerp(1.12f, .79f, time);
            }
            else if (!still)
            {
                float reveal = 1 - Mathf.SmoothStep(0, 1, prologueAge / .84f);
                size *= 1 + .095f * reveal;
                position.y += .18f * reveal;
            }
        }

        private void ApplyPrologueActorPath(ref Vector3 position, ref float tilt, bool left, bool still)
        {
            if (!prologueArch || !left || prologueShot != 2) return;
            float escape = reducedMotion ? 1 : Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.13f, .87f, prologueShotProgress));
            position = Vector3.Lerp(position, new Vector3(0, position.y + .10f, GateCenter.z + .12f), escape);
            if (!still) position.y += Mathf.Sin(escape * Mathf.PI) * .39f;
            tilt = Mathf.Lerp(tilt, -22f, escape);
        }

        private void ResetPrologueGate()
        {
            ResetPrologueGuardian();
            ResetPrologueSky();
            prologueAge = 0;
            prologueShot = 0;
            prologueShotProgress = 0f;
            prologueGatePositioned = false;
            prologueHiddenActor = null;
            prologueArch = prologueShutterLeft = prologueShutterRight = prologueFracture = prologuePassage = prologueRunes = null;
            prologueFarRunes = prologueFragments = prologueWarning = null;
        }
    }
}
