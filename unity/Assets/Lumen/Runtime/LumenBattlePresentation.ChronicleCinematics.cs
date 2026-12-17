using Lumen.World;
using UnityEngine;
using UnityEngine.UI;

namespace Lumen.Runtime
{
    public sealed partial class LumenBattlePresentation
    {
        private bool chronicleCutaway;
        private int chronicleShotIndex;
        private float chronicleShotAge;

        /// <summary>Direct the same world geometry and actor rigs used by the playable chapter.</summary>
        internal void ShowChronicleShot(RawImage view, ChronicleSetting setting, int shot, bool reduceMotion)
        {
            if (!view) { ReleaseStage(); return; }
            int chapter = setting switch
            {
                ChronicleSetting.Court => 0,
                ChronicleSetting.Dome => 1,
                ChronicleSetting.Weir => TideChapter,
                ChronicleSetting.Mirror => MirrorChapter,
                ChronicleSetting.Signal => SignalChapter,
                _ => 2
            };
            if (stage && (!chronicleCutaway || chronicleChapter != chapter)) ReleaseStage();
            chronicleCutaway = true;
            chronicleChapter = chapter;
            chronicleShotIndex = shot;
            chronicleShotAge = 0;
            reducedMotion = reduceMotion;
            viewerSide = 0;
            fieldBiome = WildBattleBiome.None;
            surface = view;
            surface.raycastTarget = false;
            EnsureStage();
            EnsureActor(0, "ember");
            EnsureActor(1, chapter switch
            {
                0 => "zlomko",
                1 => "rovnik",
                TideChapter => "kvapka",
                MirrorChapter => "geora",
                SignalChapter => "datax",
                _ => "prizma",
            });
            AdvanceChronicleShot(0);
        }

        private void AdvanceChronicleShot(float deltaTime)
        {
            if (!stage || !surface || !surface.gameObject.activeInHierarchy) return;
            bool still = reducedMotion || WorldAnimation.Frozen;
            if (!still) chronicleShotAge += Mathf.Min(deltaTime, .05f);
            AnimateChronicleCourt(deltaTime, still);
            AnimateChronicleBossScene(deltaTime, still);
            UpdateTarget();
            surface.enabled = target && target.IsCreated();

            bool close = chronicleShotIndex != 0;
            float ease = still ? 1 : Mathf.SmoothStep(0, 1, chronicleShotAge / 1.28f);
            float direction = close ? 1 : -1;
            var eye = new Vector3(direction * Mathf.Lerp(1.18f, .46f, ease),
                Mathf.Lerp(close ? 1.79f : 2.66f, close ? 1.64f : 2.21f, ease), 6.75f);
            var center = new Vector3(close ? -.70f : .01f, close ? .91f : .79f, 0);
            arenaCamera.transform.SetLocalPositionAndRotation(eye, Quaternion.LookRotation(center - eye, Vector3.up));
            arenaCamera.orthographicSize = frameSize * Mathf.Lerp(close ? .97f : 1.13f, close ? .87f : 1.02f, ease);

            float gesture = still || !close ? 0
                : Mathf.Sin(Mathf.PI * Mathf.InverseLerp(.22f, 1.26f, chronicleShotAge));
            for (int side = 0; side < 2; side++)
            {
                var actor = actors[side];
                bool enemy = side == 1;
                actor.Root.SetLocalPositionAndRotation(
                    new Vector3(enemy ? -1.54f : 1.45f, actor.RestHeight, enemy ? -.11f : .20f),
                    Quaternion.Euler(0, enemy ? 34 : -53, 0));
                if (actor.ChronicleRig != null)
                    actor.ChronicleRig.Pose(chronicleShotAge, gesture * .73f, 0, gesture * .38f, false, still);
                else if (still) actor.Motion.ResetPose();
                else actor.Motion.ApplyPose(deltaTime, enemy && close ? CompanionPose.Curious : CompanionPose.Look, .83f);
            }
        }

        private void ShapeChronicleBattleShot(ref Vector3 position, ref float size)
        {
            if (chronicleChapter < 2 || reducedMotion || WorldAnimation.Frozen) return;
            float entrance = 1 - Mathf.SmoothStep(0, 1, chronicleClock / 1.12f);
            position.y += .19f * entrance;
            position.x -= .19f * entrance;
            size *= 1 + .10f * entrance;
            if ((tracker.Cue(1 - viewerSide) & BattleVisualCue.Switch) == 0) return;
            float rise = Mathf.InverseLerp(BattleVisualTiming.Release, BattleVisualTiming.Recovery, effectClock);
            float reveal = Mathf.Sin(Mathf.PI * rise);
            position.x -= .30f * reveal;
            position.y -= .095f * reveal;
            size *= 1 - .045f * reveal;
        }
    }
}
