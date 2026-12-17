using System;
using System.Globalization;
using Lumen.World;
using UnityEngine;
using UnityEngine.Rendering;

namespace Lumen.Runtime
{
    public sealed partial class LumenGame
    {
        private readonly RaceLapTrace trialTrace = new RaceLapTrace();
        private float[] trialGateTimes;
        private Transform trialGhost;
        private string trialSplit;
        private float trialSplitUntil;
        internal bool TrialPursuit { get; private set; }
        internal string TrialSplit => TrialPursuit && raceClock < trialSplitUntil ? trialSplit : null;

        private void BeginTrialPursuit(bool solo)
        {
            TrialPursuit = solo;
            trialSplit = null;
            trialSplitUntil = 0;
            trialTrace.Reset();
            if (!solo) return;
            if (trialGateTimes == null || trialGateTimes.Length != SelectedTrack.Gates.Length)
                trialGateTimes = new float[SelectedTrack.Gates.Length];
            else Array.Clear(trialGateTimes, 0, trialGateTimes.Length);
            RecordTrialPose(true);
        }

        private void RecordTrialPose(bool force = false, bool cut = false)
        {
            if (!TrialPursuit || raceLap != 1) return;
            var pose = new Pose(offline.transform.position, offline.transform.rotation * raceKart.localRotation);
            trialTrace.Record(raceClock, pose, cut, force);
        }

        private void TrialGateCrossed(int gate)
        {
            if (!TrialPursuit) return;
            if (raceLap == 1)
            {
                trialGateTimes[gate] = raceClock;
                if (gate == 0) RecordTrialPose(true);
                return;
            }
            if (gate == 0) return;
            trialSplit = FormatTrialGap(raceClock - raceFirstLap - trialGateTimes[gate]);
            trialSplitUntil = raceClock + 2.6f;
        }

        internal static string FormatTrialGap(float seconds)
        {
            int centiseconds = Mathf.RoundToInt(seconds * 100);
            if (centiseconds == 0) return "Rovnaký čas";
            string value = (Math.Abs(centiseconds) / 100m).ToString("0.00", CultureInfo.InvariantCulture).Replace('.', ',');
            return (centiseconds < 0 ? "Náskok " : "Strata ") + value + " s";
        }

        private void PresentTrialGhost()
        {
            if (!TrialPursuit || raceLap != 2) return;
            float blendTime = Mathf.Clamp(Time.time - Time.fixedTime, 0, Time.fixedDeltaTime);
            float lapTime = Mathf.Max(0, raceClock - raceFirstLap - Time.fixedDeltaTime + blendTime);
            bool visible = trialTrace.TryPose(lapTime, out var pose)
                && (pose.position - offline.transform.position).sqrMagnitude > 1.20f * 1.20f;
            if (!trialGhost && visible) trialGhost = CreateTrialGhost(world.Root.transform);
            if (!trialGhost) return;
            if (visible) trialGhost.SetPositionAndRotation(pose.position, pose.rotation);
            if (trialGhost.gameObject.activeSelf != visible) trialGhost.gameObject.SetActive(visible);
        }

        private void EndTrialPursuit()
        {
            TrialPursuit = false;
            if (trialGhost) trialGhost.gameObject.SetActive(false);
        }

        // An open wire body keeps the road and moving hazards visible through the echo.
        private static Transform CreateTrialGhost(Transform parent)
        {
            var mesh = new CampusMeshDraft();
            mesh.Box(new Vector3(0, .48f, -.65f), new Vector3(1.09f, .08f, .16f));
            mesh.Box(new Vector3(0, .29f, .77f), new Vector3(.51f, .08f, .13f));
            foreach (int side in new[] { -1, 1 })
            {
                Vector3 tail = new Vector3(side * .41f, .34f, -.65f);
                Vector3 shoulder = new Vector3(side * .42f, .34f, .24f);
                Vector3 nose = new Vector3(side * .20f, .28f, .84f);
                Vector3 width = Vector3.right * .06f;
                mesh.Quad(tail - width, shoulder - width, shoulder + width, tail + width, true);
                mesh.Quad(shoulder - width, nose - width, nose + width, shoulder + width, true);
                mesh.Quad(new Vector3(side * .19f, .34f, -.42f), new Vector3(side * .17f, .70f, -.42f),
                    new Vector3(side * .17f, .70f, -.32f), new Vector3(side * .19f, .34f, -.32f), true);
                for (int axle = -1; axle <= 1; axle += 2)
                {
                    Vector3 hub = new Vector3(side * .50f, .26f, axle * .54f);
                    Vector3 Rim(int step, float radius)
                    {
                        float angle = step * Mathf.PI / 6;
                        return hub + new Vector3(0, Mathf.Cos(angle), Mathf.Sin(angle)) * radius;
                    }
                    for (int spoke = 0; spoke < 12; spoke++)
                        mesh.Quad(Rim(spoke, .25f), Rim(spoke + 1, .25f), Rim(spoke + 1, .16f), Rim(spoke, .16f), true);
                }
            }
            mesh.Box(new Vector3(0, .70f, -.37f), new Vector3(.40f, .07f, .10f));
            var obj = new GameObject("First lap pace ghost", typeof(MeshFilter), typeof(MeshRenderer));
            obj.transform.SetParent(parent, false);
            obj.GetComponent<MeshFilter>().sharedMesh = mesh.ToMesh("time trial ghost frame");
            var renderer = obj.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = LumenMaterials.Get("time trial hologram", new Color(.32f, .96f, .91f), 0, .48f, .82f);
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return obj.transform;
        }
    }
}
