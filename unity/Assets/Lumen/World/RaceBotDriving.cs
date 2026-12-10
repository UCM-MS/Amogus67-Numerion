using UnityEngine;

namespace Lumen.World
{
    internal static class RaceBotDriving
    {
        private const float MergeDistance = 3.8f;

        internal readonly struct TrackContact
        {
            internal readonly float Lift, SlowSeconds;
            internal readonly bool Launched, Boosted, Landed;

            internal TrackContact(float lift, float slowSeconds, bool launched, bool boosted, bool landed)
            {
                Lift = lift;
                SlowSeconds = slowSeconds;
                Launched = launched;
                Boosted = boosted;
                Landed = landed;
            }
        }

        private static bool TakesShortcut(RaceTrack track, RaceShortcut route, int slot, int lap)
        {
            if (lap < 0 || lap >= track.LapCount) return false;
            float value = route.SavedDistance - (1.60f - route.HalfWidth) * 12f;
            int variety = track.Index + route.NextGate + lap;
            return slot switch
            {
                0 => value > 10f && variety % 3 == 0,
                1 => value > 2f && variety % 2 == 0,
                _ => value > -1.5f && variety % 3 != 1
            };
        }

        internal static CloudRaceCourse.Mark Sample(RaceTrack track, int slot, float distance, out float mainLaneWeight)
        {
            int lap = Mathf.FloorToInt(distance / track.Length);
            float progress = distance - lap * track.Length;
            mainLaneWeight = 1;
            for (int index = 0; index < track.Shortcuts.Count; index++)
            {
                RaceShortcut route = track.Shortcuts[index];
                if (TakesShortcut(track, route, slot, lap))
                {
                    if (progress >= route.EntryDistance && progress <= route.ExitDistance)
                    {
                        mainLaneWeight = 0;
                        return route.SampleDistance(Mathf.InverseLerp(route.EntryDistance, route.ExitDistance, progress) * route.Length);
                    }
                    float gap = Mathf.Min(Mathf.Abs(progress - route.EntryDistance), Mathf.Abs(progress - route.ExitDistance));
                    mainLaneWeight = Mathf.Min(mainLaneWeight, Mathf.SmoothStep(0, 1, gap / MergeDistance));
                }

                if (progress > track.Length - MergeDistance && TakesShortcut(track, route, slot, lap + 1))
                {
                    float gap = track.Length - progress + route.EntryDistance;
                    mainLaneWeight = Mathf.Min(mainLaneWeight, Mathf.SmoothStep(0, 1, gap / MergeDistance));
                }
            }
            return track.SampleDistance(distance);
        }

        internal static Vector3 Position(CloudRaceCourse.Mark mark, float lane, float mainLaneWeight)
            => mark.Position + mark.Right * (lane * mainLaneWeight);

        internal static float Advance(RaceTrack track, int slot, float progress, float travel)
        {
            while (travel > 0)
            {
                int lap = Mathf.FloorToInt(progress / track.Length);
                float lapOrigin = lap * track.Length;
                float lapProgress = progress - lapOrigin;
                for (int index = 0; index < track.Shortcuts.Count; index++)
                {
                    RaceShortcut route = track.Shortcuts[index];
                    if (lapProgress >= route.ExitDistance || !TakesShortcut(track, route, slot, lap)) continue;
                    float before = Mathf.Max(0, route.EntryDistance - lapProgress);
                    if (travel <= before) return progress + travel;
                    travel -= before;
                    lapProgress += before;

                    float ratio = route.Length / (route.ExitDistance - route.EntryDistance);
                    float onBranch = (route.ExitDistance - lapProgress) * ratio;
                    if (travel <= onBranch) return lapOrigin + lapProgress + travel / ratio;
                    travel -= onBranch;
                    lapProgress = route.ExitDistance;
                    progress = lapOrigin + lapProgress;
                }
                // The final lap and the small coast after the finish both use the main line.
                if (lap >= track.LapCount - 1 || travel <= track.Length - lapProgress) return progress + travel;
                travel -= track.Length - lapProgress;
                progress = (lap + 1) * track.Length;
            }
            return progress;
        }

        internal static int BranchIndex(RaceTrack track, int slot, float distance)
        {
            int lap = Mathf.FloorToInt(distance / track.Length);
            float progress = distance - lap * track.Length;
            for (int index = 0; index < track.Shortcuts.Count; index++)
            {
                RaceShortcut route = track.Shortcuts[index];
                if (progress >= route.EntryDistance && progress <= route.ExitDistance && TakesShortcut(track, route, slot, lap))
                    return index;
            }
            return -1;
        }

        internal static float PlanLane(RaceTrack track, int slot, float distance, float seconds, float speed,
            float preferred, out float speedScale)
        {
            float lane = preferred;
            speedScale = 1;
            float nearestRamp = 10f;
            for (int index = 0; index < track.Ramps.Count; index++)
            {
                RaceRamp ramp = track.Ramps[index];
                float gap = FeatureGap(track, distance, ramp.Distance);
                if (gap < -1f || gap >= nearestRamp || ramp.ShortcutIndex != BranchIndex(track, slot, distance + gap)) continue;
                // Both assertive riders aim for the boost ramp. Nela favors familiar lanes on alternate laps.
                int lap = Mathf.FloorToInt((distance + gap) / track.Length);
                if (slot == 0 && (track.Index + lap) % 2 != 0) continue;
                var centre = Sample(track, slot, distance + gap, out _);
                lane = Vector3.Dot(ramp.Mark.Position - centre.Position, centre.Right);
                nearestRamp = gap;
            }

            float nearestObstacle = 12f;
            for (int index = 0; index < track.Obstacles.Count; index++)
            {
                RaceObstacle obstacle = track.Obstacles[index];
                float gap = FeatureGap(track, distance, obstacle.Distance);
                if (gap < -1.3f || gap >= nearestObstacle || BranchIndex(track, slot, distance + gap) >= 0) continue;
                var centre = track.SampleDistance(obstacle.Distance);
                float arrival = seconds + Mathf.Max(0, gap) / Mathf.Max(speed, 5f);
                float obstacleLane = Vector3.Dot(obstacle.PositionAt(arrival) - centre.Position, centre.Right);
                float safeDistance = obstacle.HalfWidth + .72f;
                if (Mathf.Abs(lane - obstacleLane) >= safeDistance) continue;
                float edge = track.RoadHalfWidth - .68f;
                float left = obstacleLane - safeDistance;
                float right = obstacleLane + safeDistance;
                if (left < -edge && right > edge)
                {
                    lane = obstacleLane > 0 ? -edge : edge;
                    speedScale = .65f;
                }
                else if (left >= -edge && (right > edge || Mathf.Abs(left - preferred) <= Mathf.Abs(right - preferred)))
                    lane = left;
                else
                    lane = right;
                nearestObstacle = gap;
            }
            return lane;
        }

        internal static float FeatureGap(RaceTrack track, float distance, float featureDistance)
        {
            float along = Mathf.Repeat(distance, track.Length);
            float gap = featureDistance - along;
            if (gap < -track.Length * .5f) gap += track.Length;
            else if (gap > track.Length * .5f) gap -= track.Length;
            return gap;
        }

        internal static TrackContact UseFeatures(RaceTrack track, int slot, float distance, float seconds, float speed,
            Vector3 before, Vector3 after, float dt, ref RaceJumpMotion jump, ref int hitObstacle)
        {
            bool launched = false, boost = false;
            bool landed = jump.Advance(dt);
            float lift = jump.Height;
            float slowSeconds = 0;
            int route = BranchIndex(track, slot, distance);
            if (!jump.Airborne && !landed)
                for (int index = 0; index < track.Ramps.Count; index++)
                {
                    RaceRamp ramp = track.Ramps[index];
                    float gap = FeatureGap(track, distance, ramp.Distance);
                    if (ramp.ShortcutIndex != route || gap < -2f || gap > ramp.Length + 1f) continue;
                    lift = Mathf.Max(lift, ramp.DeckLiftAt(after));
                    if (speed < RaceTrackFeatures.MinLaunchSpeed || !ramp.CrossedForward(before, after)) continue;
                    jump.Begin(ramp.LaunchSpeed, ramp.DeckHeight);
                    launched = true;
                    boost = ramp.Boost;
                    lift = jump.Height;
                    break;
                }

            if (route < 0)
            {
                after.y += lift;
                for (int index = 0; index < track.Obstacles.Count; index++)
                {
                    RaceObstacle obstacle = track.Obstacles[index];
                    float gap = Mathf.Abs(FeatureGap(track, distance, obstacle.Distance));
                    if (index == hitObstacle && gap > obstacle.HalfLength + 2f) hitObstacle = -1;
                    if (index == hitObstacle || gap > obstacle.HalfLength + 1f || !obstacle.Crossed(before, after, seconds)) continue;
                    hitObstacle = index;
                    slowSeconds = obstacle.SlowSeconds;
                    break;
                }
            }
            return new TrackContact(lift, slowSeconds, launched, boost, landed);
        }
    }
}
