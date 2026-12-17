using Lumen.World;
using UnityEngine;

namespace Lumen.Runtime
{
    public sealed partial class LumenBattlePresentation
    {
        private const float GuardianHomeX = -1.8f;
        private static readonly Vector2[] GuardianTorsoContour =
        {
            new Vector2(-.24f, -.93f), new Vector2(.24f, -.93f), new Vector2(.72f, -.40f),
            new Vector2(.94f, .31f), new Vector2(.52f, .86f), new Vector2(-.52f, .86f),
            new Vector2(-.94f, .31f), new Vector2(-.72f, -.40f)
        };
        private static readonly Vector2[] GuardianMaskContour =
        {
            new Vector2(-.32f, -.86f), new Vector2(.32f, -.86f), new Vector2(.84f, -.31f),
            new Vector2(.96f, .46f), new Vector2(.66f, .91f), new Vector2(-.66f, .91f),
            new Vector2(-.96f, .46f), new Vector2(-.84f, -.31f)
        };

        private sealed class ThresholdGuardian
        {
            public Transform Root, Mask, Core, Ember, Orbit, Shadow, Wave, Glare;
            public readonly Transform[] Shoulders = new Transform[2];
            public readonly Transform[] Fists = new Transform[2];
            public float Time, OrbitAngle;
            public bool Positioned;
        }

        private ThresholdGuardian thresholdGuardian;

        private void BuildPrologueGuardian()
        {
            Material basalt = LumenMaterials.Get("threshold-guardian-basalt", new Color(.24f, .28f, .41f), .13f, .31f);
            Material slate = LumenMaterials.Get("threshold-guardian-slate", new Color(.105f, .14f, .25f), .26f, .46f);
            Material bronze = LumenMaterials.Get("threshold-guardian-bronze", new Color(.91f, .54f, .28f), .20f, .52f, .20f);
            Material jade = LumenMaterials.Get("threshold-guardian-jade", new Color(.34f, .83f, .93f), .06f, .50f, .86f);
            Material amber = LumenMaterials.Get("threshold-guardian-amber", new Color(1f, .51f, .24f), .04f, .57f, .98f);
            Material shadow = LumenMaterials.Get("threshold-guardian-shadow", new Color(.075f, .074f, .14f), 0, .21f);
            var guardian = thresholdGuardian = new ThresholdGuardian();
            guardian.Root = GuardianGroup("Strážca prahu / living construct", stage.transform);

            var body = new CampusMeshDraft();
            GuardianPrism(body, new Vector3(0, .87f, 0), new Vector3(.34f, .37f, .32f), GuardianTorsoContour);
            GuardianPrism(body, new Vector3(0, .48f, -.03f), new Vector3(.20f, .13f, .20f), GuardianTorsoContour);
            GuardianFacet(body, new Vector3(0, .275f, -.025f), .155f, .13f, .115f);
            GuardianMesh("Layered basalt cuirass and keel", body, basalt, guardian.Root);

            var sockets = new CampusMeshDraft();
            GuardianPrism(sockets, new Vector3(0, .89f, .155f), new Vector3(.245f, .258f, .10f), GuardianTorsoContour);
            GuardianFacet(sockets, new Vector3(0, .775f, .222f), .135f, .162f, .045f);
            GuardianMesh("Recessed midnight-blue sockets", sockets, slate, guardian.Root);

            var trim = new CampusMeshDraft();
            for (int side = -1; side <= 1; side += 2)
            {
                GuardianLine(trim, new Vector3(side * .267f, 1.02f, .173f), new Vector3(side * .211f, .83f, .206f), .019f);
                GuardianLine(trim, new Vector3(side * .211f, .83f, .206f), new Vector3(side * .090f, .69f, .214f), .016f);
                GuardianLine(trim, new Vector3(side * .103f, .452f, .072f), new Vector3(0, .402f, .09f), .011f);
            }
            GuardianMesh("Bronze chased chest and spine", trim, bronze, guardian.Root);
            Vector3 socketCenter = new Vector3(0, .91f, .28f);
            var coreBezel = new CampusMeshDraft();
            GuardianHalo(coreBezel, socketCenter - Vector3.forward * .018f, .120f, .151f, 8, .91f);
            GuardianMesh("Octagonal heart setting", coreBezel, bronze, guardian.Root);
            var heart = new CampusMeshDraft();
            GuardianFacet(heart, Vector3.zero, .094f, .129f, .071f);
            guardian.Core = GuardianMesh("Suspended compass heart", heart, jade, guardian.Root);
            guardian.Core.localPosition = socketCenter;
            var spark = new CampusMeshDraft();
            GuardianFacet(spark, Vector3.zero, .096f, .13f, .074f);
            guardian.Ember = GuardianMesh("Amber charged heart", spark, amber, guardian.Root);
            guardian.Ember.localPosition = socketCenter;

            guardian.Mask = GuardianGroup("Command mask", guardian.Root);
            guardian.Mask.localPosition = new Vector3(0, 1.335f, .061f);
            var mask = new CampusMeshDraft();
            GuardianPrism(mask, Vector3.zero, new Vector3(.206f, .158f, .172f), GuardianMaskContour);
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 p = new Vector3(side * .210f, .123f, -.025f);
                GuardianPrism(mask, p, new Vector3(.068f, .157f, .084f), GuardianTorsoContour);
                GuardianFacet(mask, p + Vector3.up * .108f, .043f, .069f, .039f);
            }
            GuardianMesh("Basalt mask with split crown", mask, basalt, guardian.Mask);
            var maskFace = new CampusMeshDraft();
            GuardianPrism(maskFace, new Vector3(0, -.012f, .085f), new Vector3(.147f, .106f, .035f), GuardianMaskContour);
            GuardianMesh("Recessed mask faceplate", maskFace, slate, guardian.Mask);
            var visor = new CampusMeshDraft();
            var forehead = new CampusMeshDraft();
            GuardianFacet(forehead, new Vector3(0, .051f, .113f), .033f, .042f, .019f);
            for (int side = -1; side <= 1; side += 2)
            {
                GuardianLine(visor, new Vector3(side * .022f, -.020f, .112f), new Vector3(side * .112f, .008f, .115f), .018f);
                GuardianLine(forehead, new Vector3(side * .035f, .045f, .111f), new Vector3(side * .121f, .056f, .105f), .012f);
            }
            GuardianMesh("Etched crown diadem", forehead, bronze, guardian.Mask);
            GuardianMesh("Thin slit eyes", visor, jade, guardian.Mask);

            for (int index = 0; index < 2; index++)
            {
                int side = index == 0 ? -1 : 1;
                guardian.Shoulders[index] = BuildGuardianShoulder(guardian.Root, side, basalt, bronze, jade);
                guardian.Fists[index] = BuildGuardianFist(guardian.Root, side, slate, bronze, jade);
            }

            var orbit = new CampusMeshDraft();
            GuardianHalo(orbit, Vector3.zero, .574f, .594f, 28, .70f, 1.08f);
            GuardianHalo(orbit, Vector3.zero + Vector3.forward * .012f, .635f, .647f, 16, .29f, 1.08f);
            guardian.Orbit = GuardianMesh("Misaligned astrolabe halo", orbit, bronze, guardian.Root);
            guardian.Orbit.localPosition = new Vector3(0, .96f, -.24f);

            var opportunity = new CampusMeshDraft();
            GuardianHalo(opportunity, Vector3.zero, .23f, .278f, 14, .62f);
            guardian.Glare = GuardianMesh("Spreading focus marks", opportunity, amber, guardian.Root);
            guardian.Glare.localPosition = socketCenter + Vector3.forward * .015f;
            guardian.Glare.gameObject.SetActive(false);

            var contact = new CampusMeshDraft();
            contact.Fan(Vector3.zero, .73f, .67f, 4);
            guardian.Shadow = GuardianMesh("Low soft-indigo contact oval", contact, shadow, stage.transform);
            guardian.Shadow.localPosition = new Vector3(GuardianHomeX, .018f, 0f);

            var wave = new CampusMeshDraft();
            GuardianHalo(wave, Vector3.zero, .312f, .355f, 16, .77f, .78f);
            GuardianHalo(wave, Vector3.back * .135f, .19f, .225f, 16, .77f, .78f);
            guardian.Wave = GuardianMesh("Released compass shockwave", wave, amber, stage.transform);
            guardian.Wave.gameObject.SetActive(false);
        }

        private Transform BuildGuardianShoulder(Transform body, int side, Material stone, Material trim, Material crystal)
        {
            var joint = GuardianGroup("Counterweighted shoulder " + side, body);
            var plates = new CampusMeshDraft();
            GuardianPrism(plates, new Vector3(side * .025f, .026f, 0), new Vector3(.17f, .18f, .25f), GuardianTorsoContour);
            GuardianPrism(plates, new Vector3(side * .093f, -.079f, -.033f), new Vector3(.082f, .13f, .113f), GuardianTorsoContour);
            GuardianMesh("Layered pauldron", plates, stone, joint);
            var etching = new CampusMeshDraft();
            GuardianLine(etching, new Vector3(-side * .08f, .041f, .130f), new Vector3(side * .006f, .121f, .129f), .015f);
            GuardianLine(etching, new Vector3(side * .006f, .121f, .129f), new Vector3(side * .112f, .061f, .130f), .015f);
            GuardianMesh("Shoulder calibration marks", etching, trim, joint);
            var pin = new CampusMeshDraft();
            GuardianFacet(pin, new Vector3(side * .025f, .016f, .121f), .052f, .066f, .038f);
            GuardianMesh("Suspended joint crystal", pin, crystal, joint);
            return joint;
        }

        private Transform BuildGuardianFist(Transform body, int side, Material stone, Material trim, Material crystal)
        {
            var joint = GuardianGroup("Floating gauntlet " + side, body);
            var shell = new CampusMeshDraft();
            GuardianPrism(shell, Vector3.zero, new Vector3(.139f, .186f, .21f), GuardianMaskContour);
            GuardianPrism(shell, new Vector3(side * .083f, -.085f, .035f), new Vector3(.067f, .09f, .12f), GuardianTorsoContour);
            GuardianMesh("Dark carved gauntlet", shell, stone, joint);
            var fingers = new CampusMeshDraft();
            for (int finger = -1; finger <= 1; finger++)
                GuardianPrism(fingers, new Vector3(finger * .071f, -.084f, .085f), new Vector3(.031f, .064f, .067f), GuardianMaskContour);
            GuardianLine(fingers, new Vector3(-.095f, .076f, .107f), new Vector3(.095f, .076f, .107f), .018f);
            GuardianMesh("Brass knuckles", fingers, trim, joint);
            var lens = new CampusMeshDraft();
            GuardianFacet(lens, new Vector3(0, .011f, .108f), .049f, .047f, .022f);
            GuardianMesh("Gauntlet crystal", lens, crystal, joint);
            return joint;
        }

        private void AnimatePrologueGuardian(float deltaTime, bool still)
        {
            var guardian = thresholdGuardian;
            if (guardian == null || guardian.Positioned && WorldAnimation.Frozen && !reducedMotion) return;
            if (!still) guardian.Time += Mathf.Min(deltaTime, .05f);
            int opponent = 1 - viewerSide;
            BattleVisualCue cue = tracker.Cue(opponent);
            float awake = still ? 1 : Mathf.SmoothStep(0, 1, guardian.Time / 1.14f);
            bool strike = !still && effectClock < BattleVisualTiming.Recovery && (cue & BattleVisualCue.Strike) != 0;
            bool guarding = (cue & BattleVisualCue.Guard) != 0 && (still || effectClock < BattleVisualTiming.Recovery);
            float retreat = strike && effectClock < BattleVisualTiming.Release
                ? Mathf.SmoothStep(0, 1, effectClock / BattleVisualTiming.Release) : 0;
            float drive = strike && effectClock >= BattleVisualTiming.Release ? effectClock < BattleVisualTiming.Impact
                ? Mathf.SmoothStep(0, 1, Mathf.InverseLerp(BattleVisualTiming.Release, BattleVisualTiming.Impact, effectClock))
                : 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(BattleVisualTiming.Impact, BattleVisualTiming.Recovery, effectClock)) : 0;
            float recoil = !still && (cue & BattleVisualCue.Hit) != 0 && effectClock >= BattleVisualTiming.Impact
                ? Mathf.Sin(Mathf.PI * Mathf.InverseLerp(BattleVisualTiming.Impact, .75f, effectClock)) : 0;
            float defeat = tracker.CurrentHP(opponent) <= 0 ? still ? 1 : Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.42f, .92f, effectClock)) : 0;
            float x = viewerSide == 0 ? GuardianHomeX : -GuardianHomeX;
            float forward = viewerSide == 0 ? 1 : -1;
            float levitation = still ? 0 : .037f * Mathf.Sin(guardian.Time * 2.6f);
            float hover = .02f - .29f * (1 - awake) + levitation + .18f * drive - .36f * defeat;
            guardian.Root.localPosition = new Vector3(x + forward * (.36f * drive - .16f * retreat - .18f * recoil), hover, 0);
            guardian.Root.localRotation = Quaternion.Euler(4 - 10 * drive, forward * (12f + 21 * drive), forward * (8 * retreat - 10 * drive + 14 * recoil + 12 * defeat));
            guardian.Mask.localRotation = Quaternion.Euler(22 * (1 - awake) - 8 * drive, forward * (12 * drive - 18 * recoil), 0);
            if (!still) guardian.OrbitAngle = Mathf.Repeat(guardian.OrbitAngle + (9 + 54 * retreat) * Mathf.Min(deltaTime, .05f), 360);
            guardian.Orbit.localRotation = Quaternion.Euler(0, 0, still ? 10 : guardian.OrbitAngle);
            guardian.Orbit.localScale = Vector3.one * (.76f + .24f * awake + .08f * drive);
            guardian.Shadow.localPosition = new Vector3(guardian.Root.localPosition.x, .018f, 0);
            guardian.Shadow.localScale = new Vector3(1 + .11f * drive, 1, .9f + .08f * drive);
            guardian.Positioned = true;

            for (int index = 0; index < 2; index++)
            {
                int side = index == 0 ? -1 : 1;
                float swing = drive * (side == forward ? 1 : .45f);
                float braced = guarding ? 1 : 0;
                float drift = still ? 0 : .055f * Mathf.Sin(guardian.Time * 2.4f + index * 1.5f);
                Transform shoulder = guardian.Shoulders[index];
                Transform fist = guardian.Fists[index];
                shoulder.localPosition = new Vector3(side * (.451f + .046f * awake + .13f * retreat - .098f * braced),
                    .995f + drift + .11f * swing - .11f * defeat, -.012f - .055f * swing);
                shoulder.localRotation = Quaternion.Euler(-13 * swing, -side * 15, side * (12 + 22 * retreat - 22 * swing));
                fist.localPosition = new Vector3(side * (.617f + .12f * retreat - .40f * braced) + forward * .29f * swing,
                    .530f - drift + .32f * braced + .31f * swing - .08f * defeat, .04f + .31f * braced);
                fist.localRotation = Quaternion.Euler(-15 * swing, side * (6 - 26 * swing), side * (15 + 40 * swing - 18 * braced));
            }

            bool heated = strike && effectClock < BattleVisualTiming.Impact;
            SetGuardianPartVisible(guardian.Core, !heated);
            SetGuardianPartVisible(guardian.Ember, heated);
            SetGuardianPartVisible(guardian.Glare, heated);
            if (heated)
            {
                guardian.Ember.localScale = Vector3.one * (1 + .26f * Mathf.Max(retreat, drive));
                guardian.Glare.localScale = Vector3.one * (.60f + retreat * .55f + drive * .28f);
                guardian.Glare.localRotation = Quaternion.Euler(0, 0, effectClock * 200);
            }
            else
                guardian.Core.localRotation = Quaternion.Euler(0, still ? 18 : Mathf.Repeat(guardian.Time * 45, 360), 0);

            bool released = strike && effectClock >= BattleVisualTiming.Release && effectClock < BattleVisualTiming.Impact + .09f;
            SetGuardianPartVisible(guardian.Wave, released);
            if (!released) return;
            float travel = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(BattleVisualTiming.Release, BattleVisualTiming.Impact, effectClock));
            float fade = 1 - Mathf.InverseLerp(BattleVisualTiming.Impact, BattleVisualTiming.Impact + .09f, effectClock);
            guardian.Wave.localPosition = new Vector3(Mathf.Lerp(x + forward * .35f, -x, travel), .74f - .16f * travel, .09f);
            guardian.Wave.localRotation = Quaternion.Euler(0, 65 * forward, guardian.Time * 38);
            guardian.Wave.localScale = Vector3.one * Mathf.Max(.03f, Mathf.Lerp(.55f, 1.2f, travel) * fade);
        }

        private void ResetPrologueGuardian() => thresholdGuardian = null;

        private Transform GuardianMesh(string name, CampusMeshDraft shape, Material material, Transform parent)
        {
            Transform node = MeshObject(name, shape, material);
            if (node.parent != parent) node.SetParent(parent, false);
            return node;
        }

        private static Transform GuardianGroup(string name, Transform parent)
        {
            var node = new GameObject(name) { layer = PreviewLayer }.transform;
            node.SetParent(parent, false);
            return node;
        }

        private static void SetGuardianPartVisible(Transform part, bool visible)
        {
            if (part.gameObject.activeSelf != visible) part.gameObject.SetActive(visible);
        }

        private static void GuardianPrism(CampusMeshDraft draft, Vector3 at, Vector3 extent, Vector2[] contour)
        {
            Vector3 front = at + Vector3.forward * (extent.z * .50f);
            Vector3 back = at - Vector3.forward * (extent.z * .50f);
            Vector3 shoulder = at + Vector3.forward * (extent.z * .17f);
            for (int i = 0; i < contour.Length; i++)
            {
                Vector2 first = contour[i];
                Vector2 second = contour[(i + 1) % contour.Length];
                Vector3 a = new Vector3(first.x * extent.x, first.y * extent.y, 0);
                Vector3 b = new Vector3(second.x * extent.x, second.y * extent.y, 0);
                draft.Triangle(front, front + a * .77f, front + b * .77f);
                draft.Quad(front + b * .77f, front + a * .77f, shoulder + a, shoulder + b);
                draft.Quad(shoulder + b, shoulder + a, back + a * .82f, back + b * .82f);
                draft.Triangle(back, back + b * .82f, back + a * .82f);
            }
        }

        private static void GuardianFacet(CampusMeshDraft draft, Vector3 center, float width, float height, float depth)
        {
            Vector3 left = center - Vector3.right * width;
            Vector3 right = center + Vector3.right * width;
            Vector3 top = center + Vector3.up * height;
            Vector3 bottom = center - Vector3.up * height;
            Vector3 front = center + Vector3.forward * depth;
            Vector3 back = center - Vector3.forward * depth;
            draft.Triangle(top, left, front); draft.Triangle(left, bottom, front);
            draft.Triangle(bottom, right, front); draft.Triangle(right, top, front);
            draft.Triangle(left, top, back); draft.Triangle(bottom, left, back);
            draft.Triangle(right, bottom, back); draft.Triangle(top, right, back);
        }

        private static void GuardianLine(CampusMeshDraft draft, Vector3 from, Vector3 to, float halfWidth)
        {
            Vector3 edge = Vector3.Cross(Vector3.forward, to - from).normalized * halfWidth;
            draft.Quad(from + edge, from - edge, to - edge, to + edge, true);
        }

        private static void GuardianHalo(CampusMeshDraft draft, Vector3 center, float inner, float outer, int count, float coverage, float height = 1)
        {
            for (int index = 0; index < count; index++)
            {
                float start = index * Mathf.PI * 2 / count;
                float end = (index + coverage) * Mathf.PI * 2 / count;
                var from = new Vector3(Mathf.Cos(start), Mathf.Sin(start) * height, 0);
                var to = new Vector3(Mathf.Cos(end), Mathf.Sin(end) * height, 0);
                draft.Quad(center + from * inner, center + from * outer, center + to * outer, center + to * inner);
            }
        }
    }
}
