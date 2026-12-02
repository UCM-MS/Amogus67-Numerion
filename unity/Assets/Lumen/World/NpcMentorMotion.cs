using System.Collections.Generic;
using UnityEngine;

namespace Lumen.World
{
    /// <summary>Local presentation for mentors: bounded authored walks, greetings and readable role gestures.</summary>
    public sealed class NpcMentorMotion : MonoBehaviour
    {
        private static readonly List<NpcMentorMotion> Active = new List<NpcMentorMotion>(3);
        private static readonly Vector3[][] Routes = {
            new[] { new Vector3(.45f,0,.70f), new Vector3(-.80f,0,.55f), new Vector3(-.90f,0,-.50f), Vector3.zero },
            new[] { new Vector3(-.20f,0,.80f), new Vector3(.80f,0,.35f), new Vector3(.75f,0,-.65f), Vector3.zero },
            new[] { new Vector3(-.65f,0,.65f), new Vector3(.55f,0,.70f), new Vector3(.85f,0,-.25f), Vector3.zero }
        };
        public const float MaximumPatrolRadius = 1.2f;
        public const float WalkSpeed = .68f;
        public string NpcId { get; private set; }
        public Vector3 HomePosition { get; private set; }
        public bool Walking { get; private set; }
        public bool Engaged { get; private set; }
        public int Greetings { get; private set; }
        public AvatarGesture CurrentGesture { get; private set; }
        public bool IsTalking => talking;
        public bool AmbientSpeaking => ambientSpeaking;
        public Transform BoundPlayer => player;
        private AvatarVisual avatar;
        private Transform player;
        private CapsuleCollider body;
        private readonly RaycastHit[] contacts = new RaycastHit[12];
        private int role, waypoint;
        private float wait, clock, greetingTime, greetingCooldown, homeYaw, blockedSeconds, ambientGreeting;
        private bool talking, initialized, wasNearby, ambientSpeaking;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetRegistry() => Active.Clear();
        private void OnEnable() { if (!Active.Contains(this)) Active.Add(this); }
        private void OnDisable() { Active.Remove(this); player = null; ambientSpeaking = false; }
        private void OnDestroy() { Active.Remove(this); player = null; ambientSpeaking = false; }

        public void Initialize(AvatarVisual visual, string id = "npc-mira")
        {
            // Explicit initialization also supports editor/build probes before play-mode callbacks run.
            if (!Active.Contains(this)) Active.Add(this);
            avatar = visual; NpcId = id ?? "npc-mira";
            role = NpcId == "npc-tobi" ? 1 : NpcId == "npc-ema" ? 2 : 0;
            HomePosition = transform.position; homeYaw = transform.eulerAngles.y;
            body = GetComponent<CapsuleCollider>();
            wait = 1.2f + role * 2.1f; clock = role * .7f; waypoint = 0;
            greetingTime = greetingCooldown = blockedSeconds = 0; Greetings = 0;
            talking = wasNearby = Walking = Engaged = ambientSpeaking = false; ambientGreeting = 0;
            CurrentGesture = AvatarGesture.None; initialized = true;
            if (avatar) avatar.ConfigureMentor(role);
        }

        /// <summary>Call once after creating/replacing the local actor. No scene search is performed each frame.</summary>
        public static void BindAll(Transform localPlayer)
        {
            for (int i = Active.Count - 1; i >= 0; i--)
            {
                if (!Active[i]) { Active.RemoveAt(i); continue; }
                Active[i].player = localPlayer;
            }
        }

        public static void CopyActive(List<NpcMentorMotion> destination)
        {
            if (destination == null) return;
            destination.Clear();
            for (int i = Active.Count - 1; i >= 0; i--)
            {
                var mentor = Active[i];
                if (!mentor) { Active.RemoveAt(i); continue; }
                if (mentor.initialized && mentor.gameObject.activeInHierarchy) destination.Add(mentor);
            }
        }

        /// <summary>Cosmetic speech is local to this client; it never changes multiplayer state.</summary>
        public void SetAmbientSpeech(bool active, bool greet = false)
        {
            if (active && !ambientSpeaking) ambientGreeting = greet ? 1.15f : 0;
            ambientSpeaking = active && !talking;
            if (!ambientSpeaking) ambientGreeting = 0;
        }

        /// <summary>An empty id releases all conversations, including when a panel is replaced.</summary>
        public static void SetTalking(string id, bool active)
        {
            for (int i = Active.Count - 1; i >= 0; i--)
            {
                var mentor = Active[i];
                if (!mentor) { Active.RemoveAt(i); continue; }
                if (string.IsNullOrEmpty(id) || mentor.NpcId == id)
                { mentor.talking = active; if (active) mentor.SetAmbientSpeech(false); }
            }
        }

        public static Vector3 PatrolOffset(int roleIndex, int stop)
        { return Routes[Mathf.Clamp(roleIndex, 0, 2)][((stop % 4) + 4) % 4]; }

        private void Update()
        { Advance(Time.deltaTime, player ? player.position : Vector3.zero, player); }

        /// <summary>Shared deterministic step used by the real component and headless regression probes.</summary>
        public void Advance(float seconds, Vector3 playerPosition, bool hasPlayer)
        {
            if (!initialized || WorldAnimation.Frozen || !float.IsFinite(seconds) || seconds <= 0) return;
            float dt = Mathf.Min(seconds, .1f);
            clock += dt; greetingCooldown = Mathf.Max(0, greetingCooldown - dt);
            greetingTime = Mathf.Max(0, greetingTime - dt);
            ambientGreeting = Mathf.Max(0, ambientGreeting - dt);
            bool finitePlayer = float.IsFinite(playerPosition.x) && float.IsFinite(playerPosition.y) && float.IsFinite(playerPosition.z);
            Vector3 towardPlayer = hasPlayer && finitePlayer ? playerPosition - transform.position : Vector3.one * 1000;
            float height = Mathf.Abs(towardPlayer.y); towardPlayer.y = 0;
            float distance = towardPlayer.magnitude;
            bool nearby = hasPlayer && finitePlayer && height < 2.5f && distance < (wasNearby ? 4.4f : 3.8f);
            if (nearby && !wasNearby && greetingCooldown <= 0)
            { greetingTime = 1.7f; greetingCooldown = 14; Greetings++; }
            wasNearby = nearby; Engaged = nearby || talking || ambientSpeaking; Walking = false;
            if (Engaged)
            {
                if (hasPlayer && finitePlayer && height < 2.5f && towardPlayer.sqrMagnitude > .04f)
                    TurnToward(towardPlayer, dt, 150);
                CurrentGesture = greetingTime > 0 || ambientGreeting > 0 ? AvatarGesture.Wave
                    : talking ? AvatarGesture.Explain : ambientSpeaking ? (role == 1 ? AvatarGesture.Read : role == 2 ? AvatarGesture.Encourage : AvatarGesture.Point) : RoleGesture();
            }
            else if (wait > 0)
            {
                wait = Mathf.Max(0, wait - dt);
                float yaw = homeYaw + Mathf.Sin(clock * .30f) * 12;
                transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.Euler(0, yaw, 0), 65 * dt);
                CurrentGesture = RoleGesture();
            }
            else
            {
                Vector3 destination = HomePosition + PatrolOffset(role, waypoint);
                Vector3 step = destination - transform.position; step.y = 0;
                if (step.sqrMagnitude < .012f)
                {
                    waypoint = (waypoint + 1) % 4; wait = 3.2f + (waypoint + role) % 3;
                    blockedSeconds = 0; CurrentGesture = RoleGesture();
                }
                else
                {
                    TurnToward(step, dt, 130);
                    bool facingRoute = Vector3.Angle(transform.forward, step) <= 25;
                    Vector3 movement = facingRoute ? Vector3.ClampMagnitude(step, WalkSpeed * dt) : Vector3.zero;
                    float safeDistance = FreeDistance(movement);
                    Walking = safeDistance > .0001f;
                    if (Walking)
                    {
                        transform.position += movement.normalized * safeDistance;
                        blockedSeconds = 0;
                    }
                    else if (facingRoute)
                    {
                        blockedSeconds += dt;
                        if (blockedSeconds > 1.4f) { waypoint = (waypoint + 1) % 4; wait = 1.5f; blockedSeconds = 0; }
                    }
                    else blockedSeconds = 0;
                    CurrentGesture = Walking || !facingRoute ? AvatarGesture.None : RoleGesture();
                }
            }
            // Ground height is constant on these three authored commons routes. Never wander over an edge.
            Vector3 at = transform.position;
            Vector3 offset = at - HomePosition; offset.y = 0;
            if (offset.sqrMagnitude > MaximumPatrolRadius * MaximumPatrolRadius)
            { at = HomePosition + offset.normalized * MaximumPatrolRadius; transform.position = at; }
            if (avatar) avatar.TickMentor(dt, Walking, CurrentGesture, clock, talking || ambientSpeaking);
        }

        private AvatarGesture RoleGesture()
        {
            if (role == 1) return AvatarGesture.Read;
            if (role == 2) return Mathf.FloorToInt(clock / 5) % 3 == 0 ? AvatarGesture.Think : AvatarGesture.Encourage;
            return Mathf.FloorToInt(clock / 5) % 3 == 0 ? AvatarGesture.Point : AvatarGesture.None;
        }

        private void TurnToward(Vector3 direction, float dt, float speed)
        { transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(direction), speed * dt); }

        private float FreeDistance(Vector3 movement)
        {
            float distance = movement.magnitude;
            if (distance < .00001f) return 0;
            Vector3 at = transform.position;
            int count = Physics.CapsuleCastNonAlloc(at + Vector3.up * .40f, at + Vector3.up * 1.52f, .28f,
                movement.normalized, contacts, distance + .035f, ~0, QueryTriggerInteraction.Ignore);
            // A saturated query fails closed instead of walking through a crowded spot.
            if (count == contacts.Length) return 0;
            float result = distance;
            for (int i = 0; i < count; i++)
            {
                var hit = contacts[i];
                if (!hit.collider || hit.collider == body || hit.collider.transform.IsChildOf(transform)) continue;
                result = Mathf.Min(result, Mathf.Max(0, hit.distance - .035f));
            }
            return result;
        }
    }
}
