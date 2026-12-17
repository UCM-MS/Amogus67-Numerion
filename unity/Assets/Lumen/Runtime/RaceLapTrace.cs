using System.Collections.Generic;
using UnityEngine;

namespace Lumen.Runtime
{
    public sealed class RaceLapTrace
    {
        private const int Capacity = 2048;
        private struct Sample
        {
            public float Time;
            public Pose Pose;
            public bool Cut;
        }

        private readonly List<Sample> samples = new List<Sample>(256);
        private float interval;
        public int Count => samples.Count;

        public void Reset()
        {
            samples.Clear();
            interval = .08f;
        }

        public void Record(float time, Pose pose, bool cut = false, bool force = false)
        {
            int count = samples.Count;
            if (count > 0)
            {
                Sample last = samples[count - 1];
                if (time < last.Time) return;
                if (time == last.Time)
                {
                    if (force || cut)
                        samples[count - 1] = new Sample { Time = time, Pose = pose, Cut = last.Cut || cut };
                    return;
                }
                if (!force && !cut && time - last.Time < interval) return;
            }
            if (count == Capacity)
            {
                // Long stops and unusually slow laps must still keep their start and finish.
                // A rescue stays a cut even if its original sample is compacted.
                int kept = 1;
                for (int i = 2; i < count; i += 2)
                {
                    Sample sample = samples[i];
                    sample.Cut |= samples[i - 1].Cut;
                    samples[kept++] = sample;
                }
                Sample tail = samples[count - 1];
                samples[kept++] = tail;
                samples.RemoveRange(kept, count - kept);
                interval *= 2;
            }
            samples.Add(new Sample { Time = time, Pose = pose, Cut = cut });
        }

        public bool TryPose(float time, out Pose pose)
        {
            pose = default;
            if (samples.Count < 2 || time < samples[0].Time || time > samples[samples.Count - 1].Time)
                return false;
            int low = 0, high = samples.Count - 1;
            while (high - low > 1)
            {
                int mid = (high + low) / 2;
                if (samples[mid].Time <= time) low = mid;
                else high = mid;
            }
            Sample a = samples[low], b = samples[high];
            if (time == a.Time) { pose = a.Pose; return true; }
            if (time == b.Time) { pose = b.Pose; return true; }
            if (b.Cut) return false;
            float t = Mathf.InverseLerp(a.Time, b.Time, time);
            pose = new Pose(Vector3.Lerp(a.Pose.position, b.Pose.position, t),
                Quaternion.Slerp(a.Pose.rotation, b.Pose.rotation, t));
            return true;
        }
    }
}
