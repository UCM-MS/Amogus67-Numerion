using Lumen.Core;
using Lumen.World;
using UnityEngine;

namespace Lumen.Runtime
{
    public sealed partial class LumenBattlePresentation
    {
        private const int TideChapter = 3;
        private const int MirrorChapter = 4;
        private const int SignalChapter = 5;
        private sealed class ChronicleBossScene
        {
            public Transform[] Charge, Sockets;
            public Transform Axis, Reflection, Wave, Signal;
            public float AxisAngle;
            public AcademyStoryRoundCue Current, Resolved;
        }

        private ChronicleBossScene chronicleBossScene;

        private bool HasChronicleBossScenery => chronicleChapter >= TideChapter && chronicleChapter <= SignalChapter;

        private Color ChronicleBossSky() => chronicleChapter switch
        {
            TideChapter => new Color(.085f, .24f, .30f),
            MirrorChapter => new Color(.13f, .095f, .21f),
            _ => new Color(.10f, .155f, .18f),
        };

        private Color ChronicleBossAccent() => chronicleChapter switch
        {
            TideChapter => new Color(.29f, .94f, .78f),
            MirrorChapter => new Color(.69f, .53f, .98f),
            _ => new Color(.80f, .95f, .32f),
        };

        private void BuildChronicleBossCourt()
        {
            chronicleBossScene = new ChronicleBossScene();
            chronicleClock = 0;
            var stone = new CampusMeshDraft();
            var ink = new CampusMeshDraft();
            var brass = new CampusMeshDraft();
            var crystal = new CampusMeshDraft();
            var backdrop = new CampusMeshDraft();
            string key = "chronicle-boss-" + chronicleChapter;
            Color floor = chronicleChapter switch
            {
                TideChapter => new Color(.28f, .47f, .49f),
                MirrorChapter => new Color(.38f, .29f, .49f),
                _ => new Color(.32f, .38f, .32f),
            };
            Color muted = chronicleChapter == MirrorChapter
                ? new Color(.21f, .19f, .31f) : Color.Lerp(ChronicleBossSky(), Color.black, .17f);
            Color metal = chronicleChapter == TideChapter
                ? new Color(.83f, .57f, .35f) : chronicleChapter == MirrorChapter
                    ? new Color(.87f, .69f, .58f) : new Color(.84f, .48f, .23f);
            Color accent = ChronicleBossAccent();

            stone.Box(new Vector3(0, -.16f, 1.45f), new Vector3(23, .29f, 7.2f));
            ink.Box(new Vector3(0, -.065f, -1.76f), new Vector3(22, .14f, .29f));
            brass.Box(new Vector3(0, .012f, -1.64f), new Vector3(22, .008f, .044f));
            Horizon(backdrop, -6.86f, .09f, chronicleChapter * 2.13f);
            BuildChronicleBossDais(ink, brass, crystal);
            switch (chronicleChapter)
            {
                case TideChapter: BuildTideBossBackdrop(stone, ink, brass, crystal, backdrop); break;
                case MirrorChapter: BuildMirrorBossBackdrop(stone, ink, brass, crystal, backdrop); break;
                case SignalChapter: BuildSignalBossBackdrop(stone, ink, brass, crystal, backdrop); break;
            }

            MeshObject("Boss arena / stone deck", stone, LumenMaterials.Get(key + "-stone", floor, .09f, .31f));
            MeshObject("Boss arena / inlaid slate", ink, LumenMaterials.Get(key + "-ink", muted, .08f, .45f));
            MeshObject("Boss arena / chased brass", brass, LumenMaterials.Get(key + "-brass", metal, .22f, .43f, .19f));
            MeshObject("Boss arena / sketched crystals", crystal, LumenMaterials.Get(key + "-crystal", accent * .74f, .11f, .43f, .32f));
            MeshObject("Boss arena / distance", backdrop, LumenMaterials.Get(key + "-distance", Color.Lerp(ChronicleBossSky(), floor, .30f), 0, .17f, .41f));

            var magic = LumenMaterials.Get(key + "-spell", accent, .10f, .39f, .74f);
            var sleeping = LumenMaterials.Get(key + "-charge-dark", Color.Lerp(muted, accent, .20f), .14f, .42f);
            switch (chronicleChapter)
            {
                case TideChapter: BuildTideBossEffects(magic, sleeping); break;
                case MirrorChapter: BuildMirrorBossEffects(magic); break;
                case SignalChapter: BuildSignalBossEffects(key, magic); break;
            }
        }

        private void BuildChronicleBossDais(CampusMeshDraft ink, CampusMeshDraft brass, CampusMeshDraft crystal)
        {
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 center = new Vector3(side * 1.80f, .004f, .07f);
                if (chronicleChapter == MirrorChapter)
                {
                    var west = new Vector3(-1.37f, 0, 0);
                    var north = new Vector3(0, 0, .90f);
                    ink.Quad(center + west, center + north, center - west, center - north);
                    DrawDaisDiamond(brass, center + Vector3.up * .004f, 1.20f, .79f, .044f);
                    DrawDaisDiamond(crystal, center + Vector3.up * .008f, 1.03f, .68f, .024f);
                }
                else
                {
                    ink.Fan(center, 1.29f, .79f, chronicleChapter);
                    PlanarBand(brass, center + Vector3.up * .004f, 1.12f, 1.17f, .79f, 40);
                    PlanarBand(crystal, center + Vector3.up * .008f, .92f, .958f, .79f, 24, true);
                }
                for (int tick = 0; tick < 4; tick++)
                {
                    float radians = (.5f + tick) * Mathf.PI / 2;
                    Vector3 offset = new Vector3(Mathf.Cos(radians) * 1.27f, .007f, Mathf.Sin(radians) * .92f);
                    brass.Rock(center + offset, new Vector3(.045f, .021f, .053f), radians);
                }
            }
            int divisions = chronicleChapter == MirrorChapter ? 3 : 4;
            for (int division = 0; division < divisions; division++)
            {
                float x = (division - (divisions - 1) * .5f) * .175f;
                brass.Box(new Vector3(x, .014f, .09f), new Vector3(.027f, .009f, .34f - Mathf.Abs(x) * .40f));
            }
        }

        private static void DrawDaisDiamond(CampusMeshDraft draft, Vector3 center, float width, float depth, float inset)
        {
            for (int slot = 0; slot < 4; slot++)
            {
                float a = slot * Mathf.PI / 2, b = (slot + 1) * Mathf.PI / 2;
                Vector3 outerA = new Vector3(Mathf.Cos(a) * width, 0, Mathf.Sin(a) * depth);
                Vector3 outerB = new Vector3(Mathf.Cos(b) * width, 0, Mathf.Sin(b) * depth);
                float scale = 1 - inset;
                draft.Quad(center + outerA * scale, center + outerA, center + outerB, center + outerB * scale, true);
            }
        }

        private void BuildTideBossEffects(Material magic, Material sleeping)
        {
            var pool = chronicleBossScene;
            pool.Charge = new Transform[4];
            for (int i = 0; i < pool.Charge.Length; i++)
            {
                var sector = new CampusMeshDraft();
                for (int cut = 0; cut < 9; cut++)
                {
                    float a = (i + (cut + .4f) / 10f) * Mathf.PI / 2;
                    float b = (i + (cut + 1.4f) / 10f) * Mathf.PI / 2;
                    Vector3 first = new Vector3(Mathf.Sin(a), Mathf.Cos(a), 0);
                    Vector3 last = new Vector3(Mathf.Sin(b), Mathf.Cos(b), 0);
                    sector.Quad(first * .32f, first * .52f, last * .52f, last * .32f, true);
                }
                Transform frame = MeshObject("Tidal lock / sleeping quarter", sector, sleeping);
                frame.localPosition = new Vector3(0, .96f, -2.82f);
                pool.Charge[i] = MeshObject("Tidal lock / lit quarter", sector, magic);
                pool.Charge[i].localPosition = frame.localPosition + Vector3.forward * .028f;
            }

            var wave = new CampusMeshDraft();
            for (int i = 0; i < 14; i++)
            {
                float a = i / 14f, b = (i + 1) / 14f;
                Vector3 left = TideWavePoint(a), right = TideWavePoint(b);
                wave.Quad(left, right, right * .77f + Vector3.back * .13f, left * .77f + Vector3.back * .13f, true);
                if ((i & 1) == 0)
                    wave.Rock((left + right) * .53f + Vector3.up * .09f, new Vector3(.027f, .055f, .028f), a * 3.0f);
            }
            pool.Wave = MeshObject("Prílivník / rolling crest", wave, magic);
            pool.Wave.gameObject.SetActive(false);
        }

        private static Vector3 TideWavePoint(float t)
        {
            float amplitude = Mathf.Sin(t * Mathf.PI);
            return new Vector3(-.08f + .49f * amplitude, .025f + .64f * amplitude, Mathf.Lerp(-.64f, .64f, t));
        }

        private void BuildMirrorBossEffects(Material magic)
        {
            var pool = chronicleBossScene;
            var axis = new CampusMeshDraft();
            axis.Box(Vector3.zero, new Vector3(.98f, .024f, .022f));
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 apex = Vector3.right * (.63f * side);
                Vector3 join = Vector3.right * (.465f * side);
                axis.Triangle(apex, join + Vector3.up * .072f, join - Vector3.up * .072f, true);
            }
            axis.Rock(Vector3.zero, new Vector3(.083f, .115f, .055f), .44f);
            pool.Axis = MeshObject("Cartographer / rotating axis", axis, magic);
            pool.Axis.localPosition = new Vector3(0, .63f, -2.61f);

            var shards = new CampusMeshDraft();
            for (int pair = 0; pair < 3; pair++)
            {
                float x = .10f + pair * .20f;
                float y = .19f + pair * .13f;
                Vector3 high = new Vector3(-x, y + .19f, -.09f + pair * .075f);
                Vector3 low = new Vector3(-x, y - .12f, .03f + pair * .075f);
                Vector3 wing = new Vector3(-x - .15f, y + .02f, .16f + pair * .075f);
                shards.Triangle(high, low, wing, true);
                shards.Triangle(new Vector3(x, high.y, high.z), wing + Vector3.right * (.30f + x * 2), new Vector3(x, low.y, low.z), true);
            }
            pool.Reflection = MeshObject("Cartographer / deflected mirror shards", shards, magic);
            pool.Reflection.gameObject.SetActive(false);
        }

        private void BuildSignalBossEffects(string key, Material magic)
        {
            var pool = chronicleBossScene;
            pool.Charge = new Transform[4];
            pool.Sockets = new Transform[4];
            Color[] light = {
                new Color(1f, .69f, .44f), new Color(.57f, .91f, .96f),
                new Color(.81f, .98f, .39f), new Color(.92f, .74f, .98f),
            };
            var danger = LumenMaterials.Get(key + "-alarm", new Color(1f, .18f, .22f), .12f, .48f, .93f);
            for (int i = 0; i < 4; i++)
            {
                bool outer = i == 0 || i == 3;
                float x = (i < 2 ? -1 : 1) * (outer ? 2.36f : 1.16f);
                Vector3 position = new Vector3(x, outer ? .97f : 1.10f, -2.34f);
                var bulb = new CampusMeshDraft();
                bulb.Rock(Vector3.zero, new Vector3(.115f, .145f, .081f), .45f);
                var quiet = LumenMaterials.Get(key + "-lens-" + i, light[i] * .61f, .16f, .48f, .22f);
                pool.Sockets[i] = MeshObject("Signal tower / quiet lens", bulb, quiet);
                pool.Charge[i] = MeshObject("Signal tower / lifted red lantern", bulb, danger);
                pool.Sockets[i].localPosition = position;
                pool.Charge[i].localPosition = position;
            }

            var signal = new CampusMeshDraft();
            for (int step = 0; step < 4; step++)
            {
                var center = new Vector3(step * .17f, .08f * step, 0);
                signal.Quad(center + new Vector3(-.12f, .06f, 0), center + new Vector3(.13f, .15f, 0),
                    center + new Vector3(.20f, -.065f, 0), center + new Vector3(-.06f, -.13f, 0), true);
                signal.Rock(center + new Vector3(.04f, 0, -.035f), new Vector3(.065f, .115f, .056f), .45f);
            }
            pool.Signal = MeshObject("Počtár ozvien / cascading signal", signal, magic);
            pool.Signal.gameObject.SetActive(false);
        }

        private void SetChronicleBossSnapshot(PetBattleState state)
        {
            if (chronicleBossScene == null) return;
            chronicleBossScene.Current = AcademyStoryRules.RoundCue(state);
            chronicleBossScene.Resolved = AcademyStoryRules.ResolvedCue(state);
        }

        private void AnimateChronicleBossScene(float deltaTime, bool still)
        {
            var pool = chronicleBossScene;
            if (pool == null || WorldAnimation.Frozen && !reducedMotion) return;
            if (!still) chronicleClock += Mathf.Min(deltaTime, .05f);
            bool playing = !still && effectClock < BattleVisualTiming.Recovery;
            var display = playing || pool.Current.Steps == 0 ? pool.Resolved : pool.Current;
            switch (chronicleChapter)
            {
                case TideChapter:
                    for (int i = 0; i < 4; i++)
                        SetBossEffectVisible(pool.Charge[i], i <= display.Step);
                    bool swell = playing && pool.Resolved.Burst;
                    AnimateBossTravel(pool.Wave, swell, still, 1.21f, -.26f);
                    break;
                case MirrorChapter:
                    float angle = display.Step == 0 ? 0 : display.Step == 1 ? 90 : 40;
                    pool.AxisAngle = still ? angle : Mathf.MoveTowardsAngle(pool.AxisAngle, angle, deltaTime * 245);
                    pool.Axis.localRotation = Quaternion.Euler(0, 0, pool.AxisAngle);
                    float pulse = still || !display.Threat ? 1 : 1f + .06f * Mathf.Sin(chronicleClock * 3.2f);
                    pool.Axis.localScale = new Vector3(pulse, pulse, 1);
                    AnimateBossTravel(pool.Reflection, playing && pool.Resolved.Deflected, still, .83f, .13f, true);
                    break;
                case SignalChapter:
                    int count = display.Step == 0 ? 1 : 3;
                    for (int i = 0; i < 4; i++)
                    {
                        bool powered = i < count;
                        SetBossEffectVisible(pool.Sockets[i], !powered);
                        SetBossEffectVisible(pool.Charge[i], powered);
                        float lift = still ? .036f : Mathf.Lerp(.018f, .086f, Mathf.Sin(chronicleClock * 2f + i * .75f) * .5f + .5f);
                        pool.Charge[i].localPosition = pool.Sockets[i].localPosition + Vector3.up * lift;
                    }
                    AnimateBossTravel(pool.Signal, playing && pool.Resolved.Burst, still, .95f, .28f);
                    break;
            }
        }

        private void AnimateBossTravel(Transform part, bool requested, bool still, float fullScale, float z, bool reflection = false)
        {
            // A reduced-motion view uses only the persistent mechanism diagram and outcome text.
            float start = reflection ? BattleVisualTiming.Impact : BattleVisualTiming.Release;
            bool active = requested && !still && effectClock >= start && effectClock < BattleVisualTiming.Recovery;
            SetBossEffectVisible(part, active);
            if (!active) return;

            float arrival = reflection ? BattleVisualTiming.Impact + .16f : BattleVisualTiming.Impact;
            float flight = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(start, arrival, effectClock));
            float x = reflection ? Mathf.Lerp(-1.30f, -.12f, flight) : Mathf.Lerp(-1.28f, 1.85f, flight);
            float y = reflection || chronicleChapter == SignalChapter ? .48f : .13f;
            part.localPosition = new Vector3(x, y + .17f * Mathf.Sin(flight * Mathf.PI), z);
            part.localRotation = Quaternion.Euler(0, 0, reflection ? -22 * flight : chronicleChapter == TideChapter ? -17 * flight : 15 * Mathf.Sin(flight * Mathf.PI));
            float dissolve = Mathf.InverseLerp(BattleVisualTiming.Recovery, BattleVisualTiming.Impact + .14f, effectClock);
            part.localScale = Vector3.one * Mathf.Max(.05f, Mathf.Lerp(.4f, fullScale, flight) * dissolve);
        }

        private static void SetBossEffectVisible(Transform part, bool visible)
        {
            if (part && part.gameObject.activeSelf != visible) part.gameObject.SetActive(visible);
        }

        private void AnimateChronicleBossActor(ref Vector3 position, ref float tilt, float swing)
        {
            var scenery = chronicleBossScene;
            if (scenery == null || effectClock >= BattleVisualTiming.Recovery) return;
            if (chronicleChapter == TideChapter && scenery.Resolved.Burst)
            {
                position.y += .25f * swing;
                tilt += 12 * swing;
            }
            else if (chronicleChapter == MirrorChapter && scenery.Resolved.Deflected)
            {
                float sweep = Mathf.Sin(Mathf.PI * Mathf.InverseLerp(BattleVisualTiming.Release, BattleVisualTiming.Recovery, effectClock));
                position.x -= .14f * sweep;
                tilt -= 13 * sweep;
            }
            else if (chronicleChapter == SignalChapter && scenery.Resolved.Burst)
            {
                position.x -= .28f * swing;
                position.y += .04f * swing;
                tilt -= 8 * swing;
            }
        }
    }
}
