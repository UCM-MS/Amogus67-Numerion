using UnityEngine;
using UnityEngine.Rendering;

namespace Lumen.World
{
    public enum RaceTrackFeedback { Launch, BoostLaunch, Landing, Obstacle }

    internal sealed class RaceTrackEffects : MonoBehaviour
    {
        internal readonly struct Hazard
        {
            public readonly RaceObstacle Obstacle;
            public readonly Transform Marker, Rotor;

            public Hazard(RaceObstacle obstacle, Transform marker, Transform rotor)
            {
                Obstacle = obstacle;
                Marker = marker;
                Rotor = rotor;
            }
        }

        private sealed class ContactBurst
        {
            public Transform Root, Ring, Flecks;
            public Renderer RingRenderer, FlecksRenderer;
            public float Start, Duration;
            public RaceTrackFeedback Cue;
            public bool Reduced;
        }

        private const int PoolSize = 8;
        private static Mesh contactRing, contactFlecks;
        private readonly ContactBurst[] bursts = new ContactBurst[PoolSize];
        private Hazard[] hazards;
        private Material copper, turquoise, enamel, dust;

        public void Configure(Hazard[] movingHazards, Material warm, Material charged, Material white, Material trackDust)
        {
            hazards = movingHazards;
            copper = warm;
            turquoise = charged;
            enamel = white;
            dust = trackDust;
            EnsureMeshes();
        }

        public void Present(float raceTime, bool reducedMotion)
        {
            if (!float.IsFinite(raceTime)) return;
            bool calm = reducedMotion || WorldAnimation.Frozen;
            foreach (var hazard in hazards)
            {
                hazard.Marker.position = hazard.Obstacle.PositionAt(raceTime);
                if (hazard.Rotor) hazard.Rotor.localRotation = calm ? Quaternion.identity
                    : Quaternion.AngleAxis(Mathf.Repeat(raceTime * 285f, 360f), Vector3.forward);
            }
            float now = Time.unscaledTime;
            foreach (var burst in bursts)
                if (burst != null && burst.Root.gameObject.activeSelf)
                    DrawBurst(burst, now, calm);
        }

        public void Contact(RaceTrackFeedback cue, Vector3 point, Vector3 heading, bool reducedMotion)
        {
            int index = 0;
            float oldest = float.PositiveInfinity;
            for (int i = 0; i < bursts.Length; i++)
            {
                var candidate = bursts[i];
                if (candidate == null || !candidate.Root.gameObject.activeSelf)
                {
                    index = i;
                    break;
                }
                if (candidate.Start < oldest)
                {
                    oldest = candidate.Start;
                    index = i;
                }
            }
            var burst = bursts[index] ??= CreateBurst(index);
            var reachedHeading = Vector3.ProjectOnPlane(heading, Vector3.up);
            if (reachedHeading.sqrMagnitude < .01f) reachedHeading = Vector3.forward;
            burst.Root.SetPositionAndRotation(point + Vector3.up * .16f, Quaternion.LookRotation(reachedHeading));
            burst.Reduced = reducedMotion || WorldAnimation.Frozen;
            burst.Cue = cue;
            burst.Start = Time.unscaledTime;
            burst.Duration = burst.Reduced ? .22f : cue == RaceTrackFeedback.BoostLaunch ? .42f : .31f;
            burst.RingRenderer.sharedMaterial = cue switch
            {
                RaceTrackFeedback.Landing => dust,
                RaceTrackFeedback.BoostLaunch => turquoise,
                _ => copper
            };
            burst.FlecksRenderer.sharedMaterial = cue is RaceTrackFeedback.Landing or RaceTrackFeedback.Launch ? enamel
                : cue == RaceTrackFeedback.BoostLaunch ? turquoise : copper;
            burst.Root.gameObject.SetActive(true);
            DrawBurst(burst, burst.Start, burst.Reduced);
        }

        private static void DrawBurst(ContactBurst burst, float now, bool calm)
        {
            float t = (now - burst.Start) / burst.Duration;
            if (t >= 1f)
            {
                burst.Root.gameObject.SetActive(false);
                return;
            }

            if (calm || burst.Reduced)
            {
                burst.Ring.localScale = Vector3.one * .74f;
                burst.Ring.localPosition = Vector3.zero;
                burst.Ring.localRotation = Quaternion.identity;
                burst.Flecks.gameObject.SetActive(false);
                return;
            }

            float expand = Mathf.SmoothStep(0, 1, t);
            float fade = 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.42f, 1, t));
            bool landing = burst.Cue == RaceTrackFeedback.Landing;
            bool boost = burst.Cue == RaceTrackFeedback.BoostLaunch;
            burst.Ring.localScale = new Vector3(.46f + expand * (landing ? 1.28f : .96f), 1,
                .40f + expand * (boost ? 1.70f : 1.02f));
            burst.Ring.localRotation = Quaternion.Euler(0, 17 * expand, 0);
            burst.Flecks.gameObject.SetActive(fade > .015f);
            burst.Flecks.localPosition = Vector3.up * (landing ? .08f : .32f) * expand;
            burst.Flecks.localScale = new Vector3(.54f + 1.35f * expand, (.5f + expand * .7f) * fade,
                .52f + expand * (boost ? 1.9f : 1.05f));
            burst.Ring.localPosition = burst.Cue == RaceTrackFeedback.Obstacle ? Vector3.up * .12f * fade
                : Vector3.down * (1 - fade) * .17f;
        }

        private ContactBurst CreateBurst(int index)
        {
            var root = new GameObject("Circuit contact / " + index).transform;
            root.SetParent(transform, false);
            var ring = BuildMesh(root, "Expanding slip ring", contactRing);
            var flecks = BuildMesh(root, "Corner sparks and gravel", contactFlecks);
            return new ContactBurst
            {
                Root = root, Ring = ring.transform, Flecks = flecks.transform,
                RingRenderer = ring, FlecksRenderer = flecks
            };
        }

        private static MeshRenderer BuildMesh(Transform parent, string label, Mesh mesh)
        {
            var model = new GameObject(label);
            model.transform.SetParent(parent, false);
            model.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = model.AddComponent<MeshRenderer>();
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return renderer;
        }

        private static void EnsureMeshes()
        {
            if (contactRing && contactFlecks) return;
            var ring = new CampusMeshDraft();
            var flecks = new CampusMeshDraft();
            Vector3 Polar(float angle, float radius, float y) =>
                new Vector3(Mathf.Cos(angle) * radius, y, Mathf.Sin(angle) * radius);
            for (int i = 0; i < 20; i++)
            {
                float a = i * Mathf.PI / 10, b = a + .19f;
                ring.Quad(Polar(a, 1, 0), Polar(a, .88f, 0), Polar(b, .88f, 0), Polar(b, 1, 0), true);
                if (i % 2 != 0) continue;
                Vector3 start = Polar(a, .76f, .015f), tip = Polar(a, .96f, .35f + .08f * (i % 3));
                flecks.Triangle(start, Polar(a + .063f, .82f, .06f), tip, true);
                flecks.Triangle(start, Polar(a - .05f, .90f, .06f), tip, true);
            }
            contactRing = ring.ToMesh("circuit contact ring");
            contactFlecks = flecks.ToMesh("circuit contact sparks");
        }

        private void OnDisable()
        {
            foreach (var burst in bursts)
                if (burst != null && burst.Root) burst.Root.gameObject.SetActive(false);
        }
    }
}
