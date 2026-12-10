using System;
using System.Collections;
using Lumen.World;
using UnityEngine;

namespace Lumen.Runtime
{
    [Serializable]
    public sealed class OnlineWildPose
    {
        public float x, y, z, yaw;
        public bool reset;

        internal Vector3 Position => new Vector3(x, y, z);

        public static bool IsValid(OnlineWildPose pose)
        {
            if (pose == null || !float.IsFinite(pose.x) || !float.IsFinite(pose.y)
                || !float.IsFinite(pose.z) || !float.IsFinite(pose.yaw) || pose.y < -12.2f || pose.y > 2.1f) return false;
            return AcademyWorld.IsInsideWildRegion(pose.x, pose.z);
        }
    }

    [Serializable]
    public sealed class OnlineWildSurvey
    {
        public int mask, contributors, revision;
        public bool complete;
    }

    [Serializable]
    public sealed class OnlineWildSurveyAnswer
    {
        public bool correct;
        public string explanation;
    }

    public sealed partial class OnlineAcademyClient
    {
        private Func<OnlineWildPose> wildPresence;
        private bool wildResetPending;
        internal bool WildResetPending => wildResetPending;

        internal void InitializeWildWorld(Func<OnlineWildPose> presenceProvider) => wildPresence = presenceProvider;
        internal void RequestWildReset() => wildResetPending = true;
        internal void ClearWildReset()
        {
            if (wildResetPending) ResetRealtime();
            wildResetPending = false;
        }

        internal bool MoveToWildZone(bool enter)
        {
            if (Room == null || Busy || relocating) return false;
            StartCoroutine(RelocateWildZone(enter));
            return true;
        }

        private IEnumerator RelocateWildZone(bool enter)
        {
            relocating = true;
            int requestGeneration = generation;
            string code = Room.code;
            while ((pulseInFlight || Busy) && generation == requestGeneration && Room?.code == code) yield return null;
            if (generation == requestGeneration && Room?.code == code)
                yield return Command(enter ? "wild/enter" : "wild/leave", new RequestBody { code = code });
            relocating = false;
        }

        private OnlineWildPose CaptureWildPulsePose()
        {
            var pose = wildPresence?.Invoke();
            if (pose != null) pose.reset = wildResetPending;
            return pose;
        }

        internal bool RequestWildSurvey(int station, Action<OnlineQuestion, string> onResult)
        {
            if (Room == null || Busy || relocating) return false;
            StartCoroutine(SendWildSurvey("wild/survey/start", new RequestBody { code = Room.code, surveyStation = station },
                (reply, error) => onResult(reply?.wildQuestion, error)));
            return true;
        }

        internal bool SubmitWildSurvey(int station, string questionId, int option, Action<OnlineWildSurveyAnswer, string> onResult)
        {
            if (Room == null || Busy || relocating) return false;
            StartCoroutine(SendWildSurvey("wild/survey/answer", new RequestBody {
                code = Room.code, surveyStation = station, questionId = questionId, optionIndex = option
            }, (reply, error) => onResult(reply?.wildAnswer, error)));
            return true;
        }

        private IEnumerator SendWildSurvey(string path, RequestBody body, Action<ResponseBody, string> onResult)
        {
            commandsInFlight++;
            int requestGeneration = generation;
            ResponseBody result = null;
            string error = "";
            yield return Send(path, body, reply => result = reply, (_, reason) => error = reason);
            commandsInFlight--;
            if (generation != requestGeneration || Room?.code != body.code) yield break;
            if (result?.room != null) AcceptRoom(result.room, result.clientRoundTripMs);
            onResult(result, error);
        }
    }
}
