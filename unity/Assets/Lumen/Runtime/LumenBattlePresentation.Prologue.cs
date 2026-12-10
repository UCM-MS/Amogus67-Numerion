using Lumen.World;
using UnityEngine;

namespace Lumen.Runtime
{
    public sealed partial class LumenBattlePresentation
    {
        private static readonly Vector3 GateCenter = new Vector3(0, .77f, -2.27f);
        private Transform prologueArch, prologueShutterLeft, prologueShutterRight, prologueFracture, prologuePassage, prologueRunes;
        private float prologueAge;

        private void BuildPrologueGate()
        {
            var basalt = new CampusMeshDraft();
            var brass = new CampusMeshDraft();
            var seal = new CampusMeshDraft();
            var fracture = new CampusMeshDraft();
            var passage = new CampusMeshDraft();
            var runes = new CampusMeshDraft();
            for (int side = -1; side <= 1; side += 2)
            {
                basalt.Box(GateCenter + new Vector3(side * 1.05f, -.68f, -.02f), new Vector3(.39f, .29f, .44f));
                basalt.Box(GateCenter + new Vector3(side * 1.09f, -.06f, -.04f), new Vector3(.23f, 1.16f, .38f));
                basalt.Rock(GateCenter + new Vector3(side * 1.09f, .62f, -.04f), new Vector3(.26f, .39f, .35f), 0);
                brass.Box(GateCenter + new Vector3(side * 1.09f, -.21f, .159f), new Vector3(.06f, .54f, .024f));
                brass.Box(GateCenter + new Vector3(side * 1.06f, -.54f, .195f), new Vector3(.25f, .08f, .025f));
            }
            const int segments = 40;
            for (int i = 0; i < segments; i++)
            {
                float from = i * Mathf.PI * 2 / segments;
                float to = (i + 1) * Mathf.PI * 2 / segments;
                Vector3 first = new Vector3(Mathf.Cos(from), Mathf.Sin(from), 0);
                Vector3 next = new Vector3(Mathf.Cos(to), Mathf.Sin(to), 0);
                if (i != 6 && i != 17 && i != 29)
                {
                    Vector3 raised = GateCenter + Vector3.forward * .04f;
                    basalt.Quad(raised + first * .78f, raised + first * .97f, raised + next * .97f, raised + next * .78f);
                    Vector3 trim = GateCenter + Vector3.forward * .082f;
                    brass.Quad(trim + first * .8f, trim + first * .83f, trim + next * .83f, trim + next * .8f);
                }
                if (i % 4 == 0)
                    seal.Rock(GateCenter + first * 1.04f + Vector3.forward * .12f, new Vector3(.043f,.09f,.038f), from);

                var band = new Vector3(0, 0, -.05f);
                passage.Triangle(band, band + first * .73f, band + next * .73f);
                var glyph = new Vector3(0, 0, .023f);
                if (i % 2 == 0)
                    runes.Quad(glyph + first * .66f, glyph + first * .705f, glyph + next * .705f, glyph + next * .66f);
            }

            // The seam stays in front of the closed shutters. When it opens, the jade passage sits behind them.
            Vector3 seam = new Vector3(0, 0, .07f);
            fracture.Triangle(seam + new Vector3(.055f,.65f), seam + new Vector3(-.19f,.08f), seam + new Vector3(.09f,.17f));
            fracture.Triangle(seam + new Vector3(-.19f,.08f), seam + new Vector3(.055f,-.65f), seam + new Vector3(.09f,.17f));
            prologueArch = MeshObject("Split observatory arch", basalt, LumenMaterials.Get("threshold-basalt", new Color(.31f, .28f, .39f), .18f, .37f));
            MeshObject("Carved brass threshold", brass, LumenMaterials.Get("threshold-brass", new Color(.8f, .52f, .34f), .33f, .48f));
            MeshObject("Threshold inlaid crystals", seal, LumenMaterials.Get("threshold-embers", new Color(.91f, .46f, .34f), .15f, .46f, .62f));
            prologueFracture = MeshObject("Cracked seal", fracture, LumenMaterials.Get("threshold-fracture", new Color(.98f, .42f, .19f), .14f, .48f, .98f));
            prologuePassage = MeshObject("Jade passage", passage, LumenMaterials.Get("threshold-jade", new Color(.16f, .75f, .69f), .18f, .53f, .70f));
            prologueRunes = MeshObject("Turning gate runes", runes, LumenMaterials.Get("threshold-runes", new Color(.85f, .99f, .76f), .12f, .41f, .9f));
            Material slate = LumenMaterials.Get("threshold-shutter", new Color(.24f, .17f, .31f), .25f, .33f);
            prologueShutterLeft = BuildGateShutter(-1, slate);
            prologueShutterRight = BuildGateShutter(1, slate);
            UpdatePrologueGate(0);
        }

        private Transform BuildGateShutter(int side, Material slate)
        {
            var stones = new CampusMeshDraft();
            for (int section = 0; section < 6; section++)
            {
                float start = (side == 1 ? -1 : 1) * Mathf.PI / 2 + section * Mathf.PI / 6;
                float end = start + Mathf.PI / 6;
                Vector3 a = new Vector3(Mathf.Cos(start), Mathf.Sin(start), 0) * .745f;
                Vector3 b = new Vector3(Mathf.Cos(end), Mathf.Sin(end), 0) * .745f;
                stones.Triangle(Vector3.zero, a, b);
            }
            return MeshObject(side > 0 ? "Right seal shutter" : "Left seal shutter", stones, slate);
        }

        private void AnimatePrologueGate(float dt, bool still)
        {
            if (!prologueArch) return;
            if (!still) prologueAge += Mathf.Min(dt, .05f);
            float open = 0;
            if (tracker.ResolvedRounds >= 2)
                open = still || tracker.ResolvedRounds > 2 ? 1 : Mathf.SmoothStep(0, 1, (effectClock - .32f) / .48f);
            UpdatePrologueGate(open);
        }

        private void UpdatePrologueGate(float open)
        {
            prologueFracture.localPosition = GateCenter;
            prologueFracture.localScale = new Vector3(Mathf.Max(.04f, 1 - open), 1, 1);
            prologueFracture.gameObject.SetActive(open < .94f);
            prologueShutterLeft.localPosition = GateCenter + Vector3.left * (.35f * open);
            prologueShutterRight.localPosition = GateCenter + Vector3.right * (.35f * open);
            prologuePassage.localPosition = GateCenter;
            prologuePassage.localScale = new Vector3(Mathf.Max(.04f, open), 1, 1);
            prologuePassage.gameObject.SetActive(open > .015f);
            prologueRunes.localPosition = GateCenter;
            prologueRunes.localRotation = Quaternion.Euler(0,0, Mathf.Repeat(prologueAge * (reducedMotion ? 0 : 12), 360));
            prologueRunes.gameObject.SetActive(open > .45f);
        }

        private void ResetPrologueGate()
        {
            prologueAge = 0;
            prologueArch = prologueShutterLeft = prologueShutterRight = prologueFracture = prologuePassage = prologueRunes = null;
        }
    }
}
