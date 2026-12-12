using UnityEngine;

namespace Lumen.World
{
    /// <summary>Local presentation for a fixed encounter site. The station still owns interaction and progression.</summary>
    internal sealed class WildCompanionHabitat
    {
        private enum Disposition { Curious, Shy, Watchful }
        private enum Activity { Roam, ObserveHabitat, NoticeExplorer }

        private readonly struct Profile
        {
            public readonly Disposition Disposition;
            public readonly CompanionPose Idle;
            public readonly Vector2 Reach;
            public readonly float BiasZ, Speed, Pause;
            public readonly string Observation;

            public Profile(Disposition disposition, CompanionPose idle, Vector2 reach,
                float biasZ, float speed, float pause, string observation)
            {
                Disposition = disposition; Idle = idle; Reach = reach;
                BiasZ = biasZ; Speed = speed; Pause = pause; Observation = observation;
            }
        }

        private const float RevealRange = 22f;
        private const float LabelRange = 4.75f;
        private const float NoticeRange = 3.6f;
        private const float NoticeDuration = 1.65f;
        private readonly Transform site, model, young, spark;
        private readonly CompanionModelMotion motion, youngMotion;
        private readonly TextMesh label;
        private readonly GameObject footprint;
        private readonly Profile profile;
        private readonly bool rare;
        private readonly float phase, labelHeight;
        private Vector3 destination;
        private Activity activity;
        private float elapsed, pauseLeft, speed, reactionTime, sparkTime;
        private float retreatUntil;
        private int waypoint;
        private bool noticed, visible;

        public WildCompanionHabitat(Transform site, Transform model, Transform young, TextMesh label,
            GameObject footprint, Transform spark, string species, int index, bool rare)
        {
            this.site = site; this.model = model; this.young = young; this.label = label;
            this.footprint = footprint; this.spark = spark; this.rare = rare;
            labelHeight = label.transform.localPosition.y;
            profile = ForSpecies(species);
            phase = index == 0 ? -.43f : (index * 2.4f) % (Mathf.PI * 2f);
            motion = model.GetComponent<CompanionModelMotion>();
            motion.ExternalDriver = true;
            model.localPosition = Roost(phase);
            destination = model.localPosition;
            activity = Activity.ObserveHabitat;
            pauseLeft = .85f + index * .21f;
            if (young)
            {
                youngMotion = young.GetComponent<CompanionModelMotion>();
                youngMotion.ExternalDriver = true;
                young.localPosition = Roost(phase + Mathf.PI);
            }
            SetActive(label.gameObject, false);
            SetActive(footprint, false);
            SetActive(spark.gameObject, false);
        }

        internal Transform CaptureTarget => model;

        internal void PlayCapturedRetreat()
        {
            retreatUntil = Time.unscaledTime + 7f;
            SetActive(model.gameObject, false);
            SetActive(spark.gameObject, false);
        }

        public static string ObservationFor(string species) => ForSpecies(species).Observation;

        public void Advance(Vector3 explorer, float deltaTime)
        {
            Vector3 localExplorer = site.InverseTransformPoint(explorer);
            bool onGroundLevel = Mathf.Abs(localExplorer.y) < 2.5f;
            localExplorer.y = 0f;
            float siteDistanceSq = localExplorer.sqrMagnitude;
            bool revealed = !rare || model.parent.gameObject.activeSelf;
            float visibilityRange = visible ? RevealRange + 3f : RevealRange;
            bool retreating = Time.unscaledTime < retreatUntil;
            visible = revealed && !retreating && siteDistanceSq < visibilityRange * visibilityRange;
            SetActive(model.gameObject, visible);
            if (young) SetActive(young.gameObject, revealed && siteDistanceSq < visibilityRange * visibilityRange);

            bool nearSite = onGroundLevel && siteDistanceSq < LabelRange * LabelRange;
            SetActive(footprint, nearSite);
            SetActive(label.gameObject, nearSite);
            if (nearSite)
                label.transform.localPosition = (revealed ? model.localPosition : Vector3.zero) + Vector3.up * labelHeight;
            if (!visible || WorldAnimation.Frozen || deltaTime <= 0f)
            {
                SetActive(spark.gameObject, false);
                if (!visible)
                {
                    noticed = false;
                    sparkTime = 0f;
                    if (activity == Activity.NoticeExplorer) StartPause();
                }
                return;
            }

            float dt = Mathf.Min(deltaTime, .1f);
            elapsed += dt;
            Vector3 fromPet = localExplorer - model.localPosition;
            if (noticed && (!onGroundLevel || siteDistanceSq > LabelRange * LabelRange + 8f)) noticed = false;
            if (!noticed && onGroundLevel && nearSite && fromPet.sqrMagnitude < NoticeRange * NoticeRange)
                Notice(fromPet);

            if (activity == Activity.ObserveHabitat)
            {
                pauseLeft -= dt;
                if (pauseLeft <= 0f)
                {
                    destination = Roost(phase + ++waypoint * 1.51f);
                    activity = Activity.Roam;
                }
            }
            if (activity == Activity.NoticeExplorer)
            {
                reactionTime += dt;
                if (reactionTime >= NoticeDuration) StartPause();
            }

            bool reacts = activity == Activity.NoticeExplorer;
            bool walk = activity == Activity.Roam || reacts && reactionTime > .24f && profile.Disposition != Disposition.Watchful;
            float walkSpeed = profile.Speed * (reacts && profile.Disposition == Disposition.Shy ? 1.5f : 1f);
            speed = Mathf.MoveTowards(speed, walk ? walkSpeed : 0f, dt * 5f);
            Vector3 start = model.localPosition;
            if (walk)
                model.localPosition = Vector3.MoveTowards(start, destination, speed * dt);
            Vector3 step = model.localPosition - start;
            if (activity == Activity.Roam && (destination - model.localPosition).sqrMagnitude < .002f)
                StartPause();

            Vector3 focus = reacts ? fromPet : young ? young.localPosition - model.localPosition : Vector3.zero;
            CompanionPose pose = step.sqrMagnitude > .000001f ? CompanionPose.Walk : reacts ? ReactionPose() : profile.Idle;
            Pose(model, motion, pose, step, focus, dt);
            if (young) AdvanceYoung(localExplorer, reacts, dt);

            sparkTime = Mathf.Max(0f, sparkTime - dt);
            SetActive(spark.gameObject, sparkTime > 0f);
            if (sparkTime > 0f)
            {
                spark.localPosition = model.localPosition + Vector3.up * (1.40f + (.65f - sparkTime) * .27f);
                spark.localScale = Vector3.one * Mathf.Min(1f, sparkTime * 4f);
            }
        }

        private void Notice(Vector3 fromPet)
        {
            noticed = true;
            activity = Activity.NoticeExplorer;
            reactionTime = 0f;
            sparkTime = .65f;
            Vector3 direction = fromPet.normalized;
            float offset = profile.Disposition == Disposition.Shy ? -.85f
                : profile.Disposition == Disposition.Curious ? Mathf.Min(.60f, Mathf.Max(0f, fromPet.magnitude - 1.45f)) : 0f;
            destination = InHabitat(model.localPosition + direction * offset);
        }

        private void StartPause()
        {
            activity = Activity.ObserveHabitat;
            pauseLeft = profile.Pause + Mathf.Sin(phase + waypoint * .65f) * .37f;
        }

        private void AdvanceYoung(Vector3 observer, bool reacts, float dt)
        {
            Vector3 before = young.localPosition;
            Vector3 target = Roost(phase + Mathf.PI + elapsed * .42f);
            if (!reacts)
                young.localPosition = Vector3.MoveTowards(before, target, dt * .48f);
            Vector3 step = young.localPosition - before;
            Vector3 focus = reacts ? observer - young.localPosition : model.localPosition - young.localPosition;
            CompanionPose pose = reacts ? CompanionPose.Curious
                : Mathf.Sin(elapsed * .95f) > .18f ? CompanionPose.Play : CompanionPose.Walk;
            Pose(young, youngMotion, pose, step, focus, dt);
        }

        private static void Pose(Transform actor, CompanionModelMotion driver, CompanionPose pose,
            Vector3 step, Vector3 focus, float dt)
        {
            Vector3 facing = step.sqrMagnitude > .000001f ? step : focus;
            float oldYaw = actor.localEulerAngles.y;
            if (facing.sqrMagnitude > .001f)
            {
                var desired = Quaternion.LookRotation(facing);
                actor.localRotation = Quaternion.RotateTowards(actor.localRotation, desired, 190f * dt);
            }
            driver.SetAttention(actor.InverseTransformDirection(actor.parent.TransformDirection(
                focus.sqrMagnitude > .001f ? focus + Vector3.up * .22f : actor.localRotation * Vector3.forward)));
            driver.SetLocomotion(step.magnitude / dt, Mathf.DeltaAngle(oldYaw, actor.localEulerAngles.y) / dt);
            driver.ApplyPose(dt, pose);
        }

        private CompanionPose ReactionPose() => profile.Disposition switch
        {
            Disposition.Curious => reactionTime > .24f ? CompanionPose.Greet : CompanionPose.Curious,
            Disposition.Shy => reactionTime > .24f ? CompanionPose.Sit : CompanionPose.Look,
            _ => CompanionPose.Look
        };

        private Vector3 Roost(float angle) => new Vector3(
            Mathf.Sin(angle) * profile.Reach.x, 0f, profile.BiasZ - Mathf.Cos(angle) * profile.Reach.y);

        private Vector3 InHabitat(Vector3 point)
        {
            var unit = new Vector2(point.x / profile.Reach.x, (point.z - profile.BiasZ) / profile.Reach.y);
            unit = Vector2.ClampMagnitude(unit, 1f);
            return new Vector3(unit.x * profile.Reach.x, 0f, unit.y * profile.Reach.y + profile.BiasZ);
        }

        private static void SetActive(GameObject obj, bool active)
        {
            if (obj.activeSelf != active) obj.SetActive(active);
        }

        private static Profile ForSpecies(string species) => species switch
        {
            "zlomko" => new Profile(Disposition.Curious, CompanionPose.Play, new Vector2(1.18f, .88f), -.08f, .69f, 3.1f,
                "Pri jazierku sa naháňa s mláďaťom. Keď prídeš bližšie, pozdraví ťa."),
            "geora" => new Profile(Disposition.Watchful, CompanionPose.Sniff, new Vector2(.96f, .85f), -.22f, .47f, 3.4f,
                "Drží sa nízko pri kryštáloch. Keď ťa zbadá, zastaví sa a sleduje ťa."),
            "ratio" => new Profile(Disposition.Shy, CompanionPose.Sniff, new Vector2(1.53f, 1.06f), -.14f, 1.08f, 2.3f,
                "Preskakuje po lúke za steblami. Na blízky pohyb zareaguje úskokom."),
            "rovnik" => new Profile(Disposition.Watchful, CompanionPose.Sit, new Vector2(1.08f, .78f), -.31f, .55f, 3.6f,
                "Medzi oblúkmi strieda obhliadku a oddych. Pri stretnutí drží svoje miesto."),
            "datax" => new Profile(Disposition.Shy, CompanionPose.Sniff, new Vector2(1.06f, .77f), .28f, .80f, 2.1f,
                "Prehľadáva zem pri kamenných stĺpcoch. Keď ťa zbadá, cúvne bokom."),
            "percenta" => new Profile(Disposition.Curious, CompanionPose.Stretch, new Vector2(.75f, 1.27f), .07f, .81f, 2.7f,
                "Vyhrieva sa pri trstine a na návštevu zvedavo odpovie vrtkým pozdravom."),
            "prizma" => new Profile(Disposition.Watchful, CompanionPose.Look, new Vector2(.94f, .92f), -.10f, .58f, 2.9f,
                "Pomaly krúži pri ústí jaskyne. Keď sa priblížiš, nakloní sa k tebe."),
            "bolt" => new Profile(Disposition.Curious, CompanionPose.Sniff, new Vector2(1.25f, .82f), -.21f, .67f, 2.4f,
                "Volt medzi mokrými kameňmi zachytáva slabé signály. Keď sa priblížiš, zdvihne anténu."),
            "astra" => new Profile(Disposition.Shy, CompanionPose.Look, new Vector2(1.42f, 1.06f), .14f, .93f, 2.5f,
                "Astra sleduje svetlo medzi kryštálmi. Keď ťa zbadá, odskočí na druhý koniec vyhliadky."),
            "machor" => new Profile(Disposition.Watchful, CompanionPose.Sniff, new Vector2(1.19f, .88f), -.14f, .62f, 2.8f,
                "Obchádza nízke machové kamene. Keď sa priblížiš, zdvihne parožie a ostane stáť."),
            "kvapka" => new Profile(Disposition.Curious, CompanionPose.Play, new Vector2(1.09f, .98f), .07f, .73f, 2.35f,
                "Pri hladine rozvlní vejáre žiabier a dopláva ti niekoľko krokov naproti."),
            "iskrovec" => new Profile(Disposition.Shy, CompanionPose.Stretch, new Vector2(1.31f, 1.08f), .04f, .99f, 2.2f,
                "Nabíja si platničky medzi jantárovými kameňmi. Rýchly pohyb ho vyplaší."),
            "krysolit" => new Profile(Disposition.Watchful, CompanionPose.Look, new Vector2(.88f, 1.30f), -.11f, .58f, 3.05f,
                "Pomaly prechádza pomedzi úlomky. Pri stretnutí nakloní hlavu a pozoruje ťa."),
            _ => new Profile(Disposition.Watchful, CompanionPose.Idle, Vector2.one, 0f, .55f, 3f, "")
        };
    }
}
