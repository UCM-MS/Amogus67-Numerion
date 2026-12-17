using Lumen.World;
using UnityEngine;
using UnityEngine.Rendering;

namespace Lumen.Runtime
{
    public sealed partial class LumenGame
    {
        private enum PulseContact { Surface, Shield, Break }
        private const float PulseSurfaceTolerance = .055f;
        private const float PulseContactLifetime = .24f;
        private readonly PulseContactView[] pulseContacts = new PulseContactView[8];
        private readonly Material[] pulseContactMaterials = new Material[3];
        private static Mesh pulseContactMesh;
        private static Mesh pulseSpawnHaloMesh;
        private int nextPulseContact;
        private Vector3 pulseDamageSource;
        private bool pulseDamageSourceKnown;

        private sealed class PulseContactView
        {
            internal MeshRenderer Renderer;
            internal float Started, Size;
        }

        private static MeshRenderer BuildPulseSpawnHalo(Transform actor)
        {
            if (!pulseSpawnHaloMesh)
            {
                // Broken bands leave the fighter's silhouette and the aiming line visible.
                var mesh = new CampusMeshDraft();
                for (int tier = 0; tier < 3; tier++)
                {
                    float height = tier == 0 ? .20f : tier == 1 ? 1.04f : 1.83f;
                    float radius = tier == 1 ? .74f : .54f;
                    for (int segment = 0; segment < 24; segment++)
                    {
                        if (segment % 6 >= 4) continue;
                        float start = (segment + tier) * Mathf.PI / 12;
                        float end = start + Mathf.PI / 12;
                        var a = new Vector3(Mathf.Cos(start) * radius, height, Mathf.Sin(start) * radius);
                        var b = new Vector3(Mathf.Cos(end) * radius, height, Mathf.Sin(end) * radius);
                        mesh.Quad(a, a + Vector3.up * .066f, b + Vector3.up * .066f, b, true);
                    }
                }
                pulseSpawnHaloMesh = mesh.ToMesh("Arcade spawn shield bands");
                pulseSpawnHaloMesh.hideFlags = HideFlags.DontSave;
            }
            var obj = new GameObject("Spawn shield", typeof(MeshFilter), typeof(MeshRenderer));
            obj.transform.SetParent(actor, false);
            obj.GetComponent<MeshFilter>().sharedMesh = pulseSpawnHaloMesh;
            var renderer = obj.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = LumenMaterials.Get("arena spawn shield", new Color(.57f, .89f, 1f), 0f, .30f, 1.05f);
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.enabled = false;
            return renderer;
        }

        private static void ShowPulseSpawnHalo(MeshRenderer renderer, float remaining, bool reducedMotion)
        {
            bool protectedNow = remaining > 0;
            if (renderer.enabled != protectedNow) renderer.enabled = protectedNow;
            if (!protectedNow) return;
            float release = reducedMotion ? 0f : 1f - Mathf.Clamp01(remaining / .34f);
            var halo = renderer.transform;
            halo.localScale = new Vector3(1 + .12f * release, 1 - .14f * release, 1 + .12f * release);
            halo.localRotation = reducedMotion ? Quaternion.identity : Quaternion.Euler(0, -remaining * 48f, 0);
        }

        private void BuildPulseContacts()
        {
            if (!pulseContactMesh)
            {
                var draft = new CampusMeshDraft();
                for (int streak = 0; streak < 6; streak++)
                {
                    float angle = streak * Mathf.PI / 3f;
                    var direction = new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle));
                    var side = new Vector3(-direction.z, 0, direction.x) * .033f;
                    draft.Quad(direction * .15f, direction * .29f + side,
                        direction * (streak % 3 == 0 ? .61f : .44f), direction * .23f - side, true);
                }
                draft.Quad(Vector3.forward * .10f, Vector3.right * .07f,
                    Vector3.back * .10f, Vector3.left * .07f, true);
                pulseContactMesh = draft.ToMesh("Pulse contact sparks");
                pulseContactMesh.hideFlags = HideFlags.DontSave;
            }

            pulseContactMaterials[(int)PulseContact.Surface] = LumenMaterials.Get("pulse contact Surface",
                new Color(.95f, .75f, .47f), 0, .25f, 2.1f);
            pulseContactMaterials[(int)PulseContact.Shield] = LumenMaterials.Get("pulse contact Shield",
                new Color(.44f, 1f, .87f), 0, .25f, 2.1f);
            pulseContactMaterials[(int)PulseContact.Break] = LumenMaterials.Get("pulse contact Break",
                new Color(1f, .66f, .24f), 0, .25f, 2.1f);

            for (int index = 0; index < pulseContacts.Length; index++)
            {
                var view = new GameObject("Pulse contact " + (index + 1), typeof(MeshFilter), typeof(MeshRenderer));
                view.transform.SetParent(pulseStage.Root.transform, false);
                view.GetComponent<MeshFilter>().sharedMesh = pulseContactMesh;
                var renderer = view.GetComponent<MeshRenderer>();
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = false;
                renderer.lightProbeUsage = LightProbeUsage.Off;
                renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
                renderer.enabled = false;
                pulseContacts[index] = new PulseContactView { Renderer = renderer };
            }
        }

        private void ClearPulseContacts()
        {
            nextPulseContact = 0;
            pulseDamageSourceKnown = false;
            foreach (var view in pulseContacts)
                if (view != null) view.Renderer.enabled = false;
        }

        private void PresentPulseContact(Vector3 point, Vector3 normal, PulseContact kind)
        {
            if (nextPulseContact >= pulseContacts.Length) nextPulseContact = 0;
            var view = pulseContacts[nextPulseContact++];
            if (view == null || !float.IsFinite(point.sqrMagnitude) || normal.sqrMagnitude < .99f) return;
            float size = kind switch
            {
                PulseContact.Break => 1.05f,
                PulseContact.Shield => .80f,
                _ => .46f
            };
            view.Renderer.sharedMaterial = pulseContactMaterials[(int)kind];
            var effect = view.Renderer.transform;
            effect.SetPositionAndRotation(point + normal * .024f,
                Quaternion.AngleAxis(nextPulseContact * 73f, normal) * Quaternion.FromToRotation(Vector3.up, normal));
            effect.localScale = Vector3.one * (size * .74f);
            view.Started = Time.unscaledTime;
            view.Size = size;
            view.Renderer.enabled = true;
        }

        private void TickPulseContacts(bool reducedMotion)
        {
            float time = Time.unscaledTime;
            foreach (var view in pulseContacts)
            {
                if (!view.Renderer.enabled) continue;
                float phase = (time - view.Started) / PulseContactLifetime;
                if (phase >= 1f) view.Renderer.enabled = false;
                else if (!reducedMotion)
                    view.Renderer.transform.localScale = Vector3.one * (view.Size *
                        (phase < .37f ? Mathf.Lerp(.74f, 1.18f, phase / .37f) : Mathf.Lerp(1.18f, .24f, (phase - .37f) / .63f)));
            }
        }

        private bool TracePulseContact(Vector3 start, ref Vector3 end, float tolerance = 0f)
        {
            Vector3 offset = end - start;
            float length = offset.magnitude;
            if (length < .001f || !float.IsFinite(length)) return false;
            var ray = new Ray(start, offset / length);
            if (!pulseStage.TryPulseSurface(ray, length + tolerance, out float distance, out Vector3 normal)) return false;
            end = ray.GetPoint(distance);
            PresentPulseContact(end, normal, PulseContact.Surface);
            return true;
        }

        private static Vector3 GetOnlineContactPoint(OnlineArenaPlayer player) =>
            new Vector3(player.impactX, player.impactY, player.impactZ);

        private static OnlineArenaPlayer GetConfirmedPulseSource(OnlineArenaMatch match, OnlineArenaPlayer target)
        {
            if (target.taggedAt <= 0 || match.players == null) return null;
            OnlineArenaPlayer source = null;
            var targetChest = new Vector3(target.x, target.y + 1.16f, target.z);
            foreach (var member in match.players)
            {
                if (member == null || member == target || member.abandoned ||
                    member.shotAt != target.taggedAt || member.hitAt != target.taggedAt ||
                    match.mode == 1 && member.team == target.team ||
                    !((GetOnlineContactPoint(member) - targetChest).sqrMagnitude < 1.5f * 1.5f)) continue;
                if (source != null) return null;
                source = member;
            }
            return source;
        }

        public bool TryPulseIncomingBearing(out float degrees)
        {
            degrees = 0;
            if (!PulseArenaActive || !pulseDamageSourceKnown || pulseTakenUntil <= pulseClock) return false;
            var offset = pulseDamageSource - pulsePlayer.Actor.position;
            float planarDistance = offset.x * offset.x + offset.z * offset.z;
            if (!float.IsFinite(planarDistance) || planarDistance < .04f) return false;
            float facing = ViewCamera ? ViewCamera.transform.eulerAngles.y : yaw;
            degrees = Mathf.DeltaAngle(facing, Mathf.Atan2(offset.x, offset.z) * Mathf.Rad2Deg);
            return true;
        }
    }
}
