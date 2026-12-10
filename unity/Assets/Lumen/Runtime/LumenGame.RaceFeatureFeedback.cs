using Lumen.World;
using UnityEngine;

namespace Lumen.Runtime
{
    public sealed partial class LumenGame
    {
        private void PresentRaceFeatureCue(RaceTrackFeedback cue)
        {
            var actor = offline.transform;
            raceStage?.PresentTrackContact(cue, actor.position, actor.forward, RaceReducedMotion);
            PlayRaceCue(RaceFeatureAudioCue(cue));
        }

        private void PresentNearbyRaceFeatureCue(RaceTrackFeedback cue, Transform racer)
        {
            if (!racer || !offline) return;
            var point = racer.position;
            float distanceSquared = (point - offline.transform.position).sqrMagnitude;
            if (distanceSquared > 38f * 38f) return;
            raceStage?.PresentTrackContact(cue, point, racer.forward, RaceReducedMotion);
            raceAudio?.PlayNearby(RaceFeatureAudioCue(cue), Save.Options.EffectsVolume, distanceSquared);
        }

        private static KartRaceCue RaceFeatureAudioCue(RaceTrackFeedback cue) => cue switch
        {
            RaceTrackFeedback.Launch => KartRaceCue.RampLaunch,
            RaceTrackFeedback.BoostLaunch => KartRaceCue.RampBoost,
            RaceTrackFeedback.Landing => KartRaceCue.RampLand,
            _ => KartRaceCue.TrackObstacle
        };
    }
}
