using Lumen.World;
using UnityEngine;

namespace Lumen.Runtime
{
    public sealed partial class AcademyAudio
    {
        private readonly struct RegionBed
        {
            public readonly string Resource;
            public readonly string ScorePath;
            public readonly Vector3 Center;
            public readonly float Radius;
            public readonly float Gain;
            public readonly bool Wilderness;

            public RegionBed(string resource, Vector3 center, float radius, bool wilderness = false, float gain = .68f, string score = null)
            {
                Resource = resource;
                ScorePath = score == null ? null : "Audio/numerion-region-" + score;
                Center = center;
                Radius = radius;
                Gain = gain;
                Wilderness = wilderness;
            }
        }

        private const float ExpeditionFadeRadius = AcademyMapGeometry.ExpeditionRadius + 5;
        private static readonly RegionBed[] RegionBeds = {
            new RegionBed("island-fractions", AcademyWorld.SectionPositions[0], IslandFadeRadius, score: "math"),
            new RegionBed("world-laboratory", AcademyWorld.SectionPositions[1], IslandFadeRadius, score: "chemistry"),
            new RegionBed("world-machines", AcademyWorld.SectionPositions[2], IslandFadeRadius, score: "physics"),
            new RegionBed("world-greenhouse", AcademyWorld.SectionPositions[3], IslandFadeRadius, score: "biology"),
            new RegionBed("world-cartography", AcademyWorld.SectionPositions[4], IslandFadeRadius, score: "geography"),
            new RegionBed("world-archive", AcademyWorld.SectionPositions[5], IslandFadeRadius, score: "history"),
            new RegionBed("expedition-tide", AcademyWorld.ExpeditionCenters[0], ExpeditionFadeRadius, score: "tidal"),
            new RegionBed("expedition-ruins", AcademyWorld.ExpeditionCenters[1], ExpeditionFadeRadius, score: "ruins"),
            new RegionBed("expedition-observatory", AcademyWorld.ExpeditionCenters[2], ExpeditionFadeRadius, score: "observatory"),
            new RegionBed("world-companions", AcademyWorld.CompanionIsleCenter, AcademyWorld.CompanionIsleRadius + 5, score: "companions"),
            new RegionBed("world-wild-grove", AcademyWorld.WildWorldCenter, AcademyWorld.WildWorldRadius + 5, true),
            new RegionBed("world-wild-terraces", AcademyWorld.WildAnnexCenter, AcademyWorld.WildAnnexRadius + 6, true, score: "terraces"),
            new RegionBed("world-wild-ridge", AcademyWorld.WildNorthCenter, AcademyWorld.WildNorthRadius + 5, true, score: "ridge"),
            new RegionBed("world-wild-mist-forest", AcademyWorld.WildForestCenter, AcademyWorld.WildForestRadius + 5, true, score: "forest"),
            new RegionBed("world-wild-crystal-basin", AcademyWorld.WildBasinCenter, AcademyWorld.WildBasinRadius + 5, true, score: "basin"),
            new RegionBed("ambience-campus-harbor", Vector3.zero, 22, gain: .48f)
        };

        private readonly struct AmbientDetail
        {
            public readonly string Resource;
            public readonly Vector3 Position;
            public readonly float Radius;
            public readonly float Gain;
            public readonly float RepeatPause;
            public readonly bool Wilderness;
            public readonly bool HasAlternate;

            public AmbientDetail(string resource, Vector3 position, float radius, float gain, bool wilderness = false, float repeatPause = 5.2f, bool hasAlternate = false)
            {
                Resource = resource;
                Position = position;
                Radius = radius;
                Gain = gain;
                RepeatPause = repeatPause;
                Wilderness = wilderness;
                HasAlternate = hasAlternate;
            }
        }

        private static readonly AmbientDetail[] AmbientDetails = {
            new AmbientDetail("ambience-library-pages", new Vector3(-10, 1.2f, -2), 7, .43f),
            new AmbientDetail("ambience-grove-crickets", AcademyWorld.PetRestGardenPosition + Vector3.up * .5f, 9, .76f),
            new AmbientDetail("ambience-workshop-tools", new Vector3(3, 1.1f, -9), 8, .56f),
            new AmbientDetail("ambience-tide-bell", AcademyWorld.ExpeditionCenters[0] + new Vector3(0, 2, 4), 13, .66f),
            new AmbientDetail("ambience-ruin-hinge", AcademyWorld.ExpeditionCenters[1] + new Vector3(0, 1.25f, 4), 12, .55f),
            new AmbientDetail("ambience-star-chimes", AcademyWorld.ExpeditionCenters[2] + new Vector3(0, 2.2f, -4), 13, .62f),
            new AmbientDetail("world-directory-chime", AcademyWorld.SchoolDirectoryPosition + Vector3.up * 1.7f, 5, .55f),
            new AmbientDetail("world-laboratory-glass", AcademyWorld.SchoolStationPosition(1) + Vector3.up * 1.1f, 8, .58f, hasAlternate: true),
            new AmbientDetail("world-machine-relay", AcademyWorld.SchoolStationPosition(2) + Vector3.up * 1.2f, 8, .58f, hasAlternate: true),
            new AmbientDetail("world-greenhouse-wings", AcademyWorld.SchoolStationPosition(3) + Vector3.up * 2, 8, .62f),
            new AmbientDetail("world-atlas-compass", AcademyWorld.SchoolStationPosition(4) + Vector3.up * 1.4f, 8, .56f),
            new AmbientDetail("world-archive-latch", AcademyWorld.SchoolStationPosition(5) + Vector3.up * 1.25f, 8, .55f, hasAlternate: true),
            new AmbientDetail("world-wild-water", AcademyWorld.WildWorldCenter + new Vector3(2.8f, .8f, 1.2f), 10, .62f, true),
            new AmbientDetail("world-wild-stone", AcademyWorld.WildAnnexCenter + new Vector3(-1.6f, 1, 1.8f), 10, .63f, true),
            new AmbientDetail("world-wild-crystal", AcademyWorld.WildNorthCenter + new Vector3(4.5f, 1.2f, .1f), 11, .66f, true),

            // Orrery, gallery and the two tide gardens distinguish the academy's walkable spaces.
            new AmbientDetail("ambience-campus-glass", new Vector3(0, 1.75f, -9.25f), 7.6f, .58f, repeatPause: 11),
            new AmbientDetail("ambience-campus-market", AcademyWorld.EmoteShopEntrance + Vector3.up * 1.25f, 8, .56f, repeatPause: 9),
            new AmbientDetail("ambience-campus-garden", LivingCampusArt.BedCenter(0, 0) + Vector3.up * .5f, 6.5f, .58f, repeatPause: 9),
            new AmbientDetail("ambience-campus-garden", LivingCampusArt.BedCenter(0, 5) + Vector3.up * .5f, 6.5f, .56f, repeatPause: 10),

            // The emission points stay near the shore where the new offshore structures can be heard.
            new AmbientDetail("ambience-expedition-sluice", AcademyWorld.ExpeditionCenters[0] + new Vector3(-.6f, 1.5f, 11.25f), 10, .57f, repeatPause: 12),
            new AmbientDetail("ambience-expedition-masonry", AcademyWorld.ExpeditionCenters[1] + new Vector3(0, 1.4f, 11.1f), 9.5f, .56f, repeatPause: 14),
            new AmbientDetail("ambience-expedition-orrery", AcademyWorld.ExpeditionCenters[2] + new Vector3(3.2f, 1.85f, -10.8f), 10, .56f, repeatPause: 13),

            new AmbientDetail("ambience-frontier-reeds", AcademyWorld.WildWorldCenter + new Vector3(-7.9f, .85f, 2.15f), 9, .62f, true, 12),
            new AmbientDetail("ambience-frontier-woodpecker", AcademyWorld.WildForestCenter + new Vector3(-5, 1.8f, 4), 11, .60f, true, 14),
            new AmbientDetail("ambience-frontier-crystal", AcademyWorld.WildBasinCenter + new Vector3(5, 1.1f, 5), 11, .67f, true, 11),
            new AmbientDetail("ambience-frontier-cliffs", AcademyWorld.WildNorthCenter + new Vector3(9.27f, 1.4f, 5.58f), 10, .57f, true, 14),
            new AmbientDetail("ambience-nursery-hatchlings", AcademyWorld.NurseryEntrance + new Vector3(0, .92f, -2.24f), 7, .61f, repeatPause: 15),
            new AmbientDetail("ambience-frontier-timber", AcademyWorld.WildBridgeCenter + Vector3.up * .15f, 6.5f, .70f, true, 14),
            new AmbientDetail("ambience-observatory-escapement", AcademyWorld.ExpeditionCenters[2] + new Vector3(6, 1.1f, -4), 7, .76f, repeatPause: 16)
        };

        private AudioSource detailVoice;
        private AudioClip[] detailClips;
        private AudioClip[] detailAlternates;
        private bool[] playAlternate;
        private int detailCandidate = -1, detailActive = -1, detailPlayCount;
        private float detailCooldown, detailRemaining;

        private AudioClip discoveryGrove, discoveryTerraces, discoveryRidge;

        public void PlayWildDiscoveryCue(int stageIndex)
        {
            switch (stageIndex)
            {
                case 0: PlayActivityCue(ref discoveryGrove, "world-discovery-grove", .42f, 3); break;
                case 1: PlayActivityCue(ref discoveryTerraces, "world-discovery-terraces", .44f, 3); break;
                case 2: PlayActivityCue(ref discoveryRidge, "world-discovery-ridge", .49f, 4); break;
            }
        }

        private void InitializeAmbientDetails()
        {
            detailVoice = EnvironmentSource("Local sound details", null, Vector3.zero, true, 2.8f, 18);
            detailVoice.loop = false;
            detailVoice.priority = 170;
            detailClips = new AudioClip[AmbientDetails.Length];
            detailAlternates = new AudioClip[AmbientDetails.Length];
            playAlternate = new bool[AmbientDetails.Length];
            for (int i = 0; i < detailClips.Length; i++)
            {
                detailClips[i] = Resources.Load<AudioClip>("Audio/" + AmbientDetails[i].Resource);
                if (AmbientDetails[i].HasAlternate)
                {
                    detailAlternates[i] = Resources.Load<AudioClip>("Audio/" + AmbientDetails[i].Resource + "-alt");
                    playAlternate[i] = true;
                }
            }
        }

        private void TickAmbientDetails(Vector3 position, bool canStartCue, float step, bool inWilderness)
        {
            if (!detailVoice || !float.IsFinite(position.sqrMagnitude)) return;
            if (detailActive >= 0)
            {
                detailRemaining -= step;
                var active = AmbientDetails[detailActive];
                if (detailRemaining <= 0 || active.Wilderness != inWilderness
                    || (active.Position - position).sqrMagnitude > 20 * 20)
                    StopAmbientDetail();
            }

            int next = -1;
            float closest = float.PositiveInfinity;
            for (int i = 0; i < AmbientDetails.Length; i++)
            {
                var detail = AmbientDetails[i];
                if (detail.Wilderness != inWilderness) continue;
                float distance = (detail.Position - position).sqrMagnitude;
                if (!detailClips[i] || distance > detail.Radius * detail.Radius || distance >= closest) continue;
                next = i;
                closest = distance;
            }

            if (next != detailCandidate)
            {
                detailCandidate = next;
                detailCooldown = 1.25f;
            }
            if (next < 0 || !canStartCue || detailActive >= 0 || soundscapeGain <= 0 || AudioListener.volume <= 0) return;
            detailCooldown -= step;
            if (detailCooldown > 0) return;

            var cue = AmbientDetails[next];
            detailActive = next;
            detailVoice.transform.position = cue.Position;
            detailVoice.clip = playAlternate[next] && detailAlternates[next] ? detailAlternates[next] : detailClips[next];
            if (detailAlternates[next]) playAlternate[next] = !playAlternate[next];
            detailVoice.pitch = .96f + .025f * (detailPlayCount % 4);
            detailRemaining = detailVoice.clip.length / detailVoice.pitch;
            detailCooldown = cue.RepeatPause + 1.7f * (detailPlayCount % 3);
            detailPlayCount = (detailPlayCount + 1) % 12;
            detailVoice.volume = soundscapeGain * duck * raceAmbience * cue.Gain;
            if (Application.isPlaying) detailVoice.Play();
        }

        private void StopAmbientDetail()
        {
            detailVoice.Stop();
            detailVoice.clip = null;
            detailActive = -1;
            detailRemaining = 0;
        }
    }
}
