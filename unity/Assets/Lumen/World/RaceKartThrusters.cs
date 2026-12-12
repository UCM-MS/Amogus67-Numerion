using UnityEngine;
using UnityEngine.Rendering;

namespace Lumen.World
{
    /// <summary>Purely visual kart hardware and short-lived, world-space wake.</summary>
    public sealed class RaceKartThrusters : MonoBehaviour
    {
        private const int PuffTextureSize = 48;
        private static Material puffMaterial, trailMaterial;

        private readonly Transform[] wheels = new Transform[8];
        private readonly Quaternion[] wheelRest = new Quaternion[8];
        private readonly TrailRenderer[] turboTrails = new TrailRenderer[2];
        private Transform wake;
        private ParticleSystem puffs, sparks;
        private Color jetTint = new Color(.55f, .81f, .91f);
        private Vector3 previousPosition;
        private float wheelTurn, steeringAngle, emitDelay, sparkDelay, flame;
        private int wheelCount, sequence;
        private bool hasPreviousPosition;

        public static void Tick(Transform kart, Transform wake, float boost, float speed, bool drift, bool reduced,
            float steering = 0, bool airborne = false, float driftCharge = 0)
        {
            if (!kart || !kart.gameObject.activeInHierarchy) return;
            if (!kart.TryGetComponent(out RaceKartThrusters hardware))
            {
                hardware = kart.gameObject.AddComponent<RaceKartThrusters>();
                hardware.Configure(wake ? wake : kart.Find("Turbo wake"));
            }
            hardware.UpdateHardware(boost, speed, drift, reduced, steering, airborne, driftCharge);
        }

        private void Configure(Transform turboWake)
        {
            wake = turboWake;
            var cube = transform.Find("Kart rear light")?.GetComponent<MeshFilter>()?.sharedMesh;
            var markerMaterial = LumenMaterials.Get("kart rim marker", new Color(.09f, .15f, .18f), .35f, .46f);
            foreach (Transform child in transform)
            {
                bool rim = child.name == "Kart wheel hub";
                if (!rim && child.name != "Kart rubber tyre") continue;
                if (wheelCount == wheels.Length) break;
                wheels[wheelCount] = child;
                wheelRest[wheelCount++] = child.localRotation;
                if (!rim || !cube) continue;
                var marker = MakeMesh("Rolling rim index", child, cube, markerMaterial);
                marker.localPosition = new Vector3(.26f, child.localPosition.x < 0 ? 1.04f : -1.04f, 0);
                marker.localScale = new Vector3(.33f, .13f, .09f);
            }
            if (!wake || wake.childCount == 0) return;

            var jetMaterial = wake.GetChild(0).GetComponent<Renderer>()?.sharedMaterial;
            if (jetMaterial)
                jetTint = jetMaterial.GetColor(jetMaterial.HasProperty("_BaseColor") ? "_BaseColor" : "_Color");

            var hub = transform.Find("Kart wheel hub")?.GetComponent<MeshFilter>()?.sharedMesh;
            if (!hub) return;
            var alloy = LumenMaterials.Get("kart exhaust alloy", new Color(.25f, .33f, .36f), .54f, .64f);
            for (int side = -1; side <= 1; side += 2)
            {
                var nozzle = MakeMesh("Exhaust ferrule", transform, hub, alloy);
                nozzle.localPosition = wake.localPosition + new Vector3(side * .22f, 0, -.07f);
                nozzle.localRotation = Quaternion.Euler(90, 0, 0);
                nozzle.localScale = new Vector3(.22f, .105f, .22f);

                var mouth = MakeMesh("Burnished exhaust inset", nozzle, hub, markerMaterial);
                mouth.localPosition = new Vector3(0,-.82f,0);
                mouth.localScale = new Vector3(.66f,.22f,.66f);
                turboTrails[(side + 1) / 2] = MakeTurboTrail(side);
            }
        }

        private void UpdateHardware(float boost, float speed, bool drift, bool reduced, float steering, bool airborne, float driftCharge)
        {
            reduced |= WorldAnimation.Frozen;
            float dt = Mathf.Min(Time.unscaledDeltaTime, .05f);
            float velocity = Mathf.Abs(speed);
            bool boosting = boost > 0;
            if (hasPreviousPosition && (previousPosition - transform.position).sqrMagnitude > 64f) ClearWake();
            previousPosition = transform.position;
            hasPreviousPosition = true;

            if (wake)
            {
                float target = boosting ? Mathf.Lerp(.70f, 1f, Mathf.Clamp01(boost * 2.7f)) : 0;
                flame = reduced ? target : Mathf.Lerp(flame, target, 1 - Mathf.Exp(-dt * (boosting ? 24 : 13)));
                bool jetVisible = flame > .036f;
                if (wake.gameObject.activeSelf != jetVisible) wake.gameObject.SetActive(jetVisible);
                if (jetVisible)
                {
                    float ripple = reduced ? 0 : Mathf.Sin(Time.unscaledTime * 25) * .11f;
                    float width = .56f + flame * .48f;
                    wake.localScale = new Vector3(width, width, .21f + flame * (1.37f + ripple));
                }
            }

            if (!reduced) wheelTurn = Mathf.Repeat(wheelTurn - speed * dt * 226, 360);
            steeringAngle = Mathf.Lerp(steeringAngle, Mathf.Clamp(steering, -1, 1) * 22, 1 - Mathf.Exp(-14 * dt));
            Quaternion spin = Quaternion.AngleAxis(wheelTurn, Vector3.up);
            Quaternion steer = Quaternion.AngleAxis(steeringAngle, Vector3.up);
            for (int i = 0; i < wheelCount; i++)
            {
                Transform wheel = wheels[i];
                wheel.localRotation = (wheel.localPosition.z > 0 ? steer : Quaternion.identity) * wheelRest[i] * spin;
            }

            if (reduced)
            {
                ClearWake();
                return;
            }
            bool skidding = drift && !airborne && !boosting && velocity > 3.3f;
            SetTrails((boosting || airborne) && velocity > 4f);
            if (airborne && !boosting) return;
            if (!wake || dt <= 0 || (!boosting && !skidding && velocity < 5.2f)) return;

            emitDelay -= dt;
            if (emitDelay <= 0)
            {
                emitDelay = boosting ? .036f : skidding ? .048f : .16f;
                if (!puffs) puffs = MakePuffs(false);
                if (puffs)
                {
                    if (!puffs.isPlaying) puffs.Play(false);
                    float side = (++sequence & 1) == 0 ? 1 : -1;
                    EmitPuff(side, boost, skidding, velocity);
                    if (boosting || skidding) EmitPuff(-side, boost, skidding, velocity);
                }
            }

            sparkDelay -= dt;
            if (skidding && sparkDelay <= 0)
            {
                sparkDelay = driftCharge >= 1 ? .027f : .046f;
                if (!sparks) sparks = MakePuffs(true);
                if (sparks)
                {
                    if (!sparks.isPlaying) sparks.Play(false);
                    EmitDriftSpark((sequence & 1) == 0 ? 1 : -1, velocity, driftCharge);
                }
            }
        }

        private void EmitPuff(float side, float boost, bool skidding, float speed)
        {
            bool boosting = boost > 0;
            float spread = Mathf.Sin(sequence * 2.19f + side) * .095f;
            float speedRatio = Mathf.Clamp01(speed / 14f);
            Vector3 offset = skidding
                ? new Vector3(side * .52f, .105f, -.57f)
                : wake.localPosition + new Vector3(side * .22f, .015f, -.39f);
            var color = skidding ? new Color(.81f, .70f, .59f, .57f)
                : boosting ? Color.Lerp(new Color(.76f, .88f, .95f, .58f), jetTint, .31f)
                : new Color(.74f, .78f, .84f, .20f);
            if (boosting) color.a = .53f;
            puffs.Emit(new ParticleSystem.EmitParams
            {
                position = transform.TransformPoint(offset + Vector3.back * spread),
                velocity = transform.TransformDirection(new Vector3(side * (skidding ? 1.25f : .37f) + spread,
                    boosting ? .52f : skidding ? .68f : .35f, boosting ? -3.1f : -1.05f - speedRatio)),
                startLifetime = boosting ? .57f : skidding ? .69f : .38f,
                startSize = (boosting ? .45f : skidding ? .44f + speedRatio * .18f : .24f) + spread,
                rotation = sequence % 36 * 49f,
                startColor = color,
            }, 1);
        }

        private void EmitDriftSpark(float side, float speed, float charge)
        {
            float splay = .59f + Mathf.Abs(Mathf.Sin(sequence * .62f));
            sparks.Emit(new ParticleSystem.EmitParams
            {
                position = transform.TransformPoint(new Vector3(side * .53f,.095f,-.54f)),
                velocity = transform.TransformDirection(new Vector3(side * splay, .75f + splay * .58f, -2f - speed * .19f)),
                startLifetime = .17f,
                startSize = Mathf.Lerp(.065f, .104f, charge),
                startColor = Color.Lerp(new Color(1f, .72f + .09f * (sequence % 2), .31f, .93f),
                    new Color(.44f, .93f, 1f, .98f), charge),
            }, 1);
        }

        private ParticleSystem MakePuffs(bool isSpark)
        {
            if (!puffMaterial) puffMaterial = MakePuffMaterial();
            if (!puffMaterial) return null;
            var holder = new GameObject(isSpark ? "Kart / bright drift sparks" : "Kart / smoke and dust");
            holder.SetActive(false);
            holder.transform.SetParent(transform, false);
            var system = holder.AddComponent<ParticleSystem>();
            var main = system.main;
            main.playOnAwake = false;
            main.loop = true;
            main.useUnscaledTime = true;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = isSpark ? 9 : 38;
            if (isSpark) main.gravityModifier = .72f;
            var emission = system.emission;
            emission.enabled = false;
            var shape = system.shape;
            shape.enabled = false;
            var size = system.sizeOverLifetime;
            size.enabled = true;
            size.size = isSpark
                ? new ParticleSystem.MinMaxCurve(1, AnimationCurve.EaseInOut(0, 1, 1, .42f))
                : new ParticleSystem.MinMaxCurve(1, AnimationCurve.EaseInOut(0, .62f, 1, 1.89f));
            var fade = system.colorOverLifetime;
            fade.enabled = true;
            var opacity = new Gradient();
            opacity.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
                new[] { new GradientAlphaKey(.42f, 0), new GradientAlphaKey(1, .18f), new GradientAlphaKey(0, 1) });
            fade.color = opacity;
            var renderer = holder.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = puffMaterial;
            renderer.renderMode = isSpark ? ParticleSystemRenderMode.Stretch : ParticleSystemRenderMode.Billboard;
            if (isSpark)
            {
                renderer.velocityScale = .15f;
                renderer.lengthScale = 1.12f;
            }
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.rayTracingMode = UnityEngine.Experimental.Rendering.RayTracingMode.Off;
            holder.SetActive(true);
            system.Play(false);
            return system;
        }

        private TrailRenderer MakeTurboTrail(int side)
        {
            if (!trailMaterial)
            {
                var shader = Shader.Find("Lumen/World Text");
                if (!shader) return null;
                trailMaterial = new Material(shader) { name = "Kart / turbo ribbon", mainTexture = Texture2D.whiteTexture };
            }
            var holder = new GameObject("Kart / sustained turbo ribbon").transform;
            holder.SetParent(transform, false);
            holder.localPosition = wake.localPosition + new Vector3(side * .22f,.03f,-.44f);
            var trail = holder.gameObject.AddComponent<TrailRenderer>();
            trail.sharedMaterial = trailMaterial;
            trail.time = .30f;
            trail.minVertexDistance = .12f;
            trail.numCapVertices = 1;
            trail.widthCurve = new AnimationCurve(new Keyframe(0,.15f), new Keyframe(.45f,.086f), new Keyframe(1,.012f));
            var gradient = new Gradient();
            gradient.SetKeys(new[] { new GradientColorKey(Color.Lerp(Color.white,jetTint,.48f), 0), new GradientColorKey(jetTint, .48f), new GradientColorKey(jetTint, 1) },
                new[] { new GradientAlphaKey(.84f, 0), new GradientAlphaKey(.53f, .37f), new GradientAlphaKey(0, 1) });
            trail.colorGradient = gradient;
            trail.emitting = false;
            trail.shadowCastingMode = ShadowCastingMode.Off;
            trail.receiveShadows = false;
            trail.rayTracingMode = UnityEngine.Experimental.Rendering.RayTracingMode.Off;
            return trail;
        }

        private void SetTrails(bool emit)
        {
            foreach (var trail in turboTrails)
                if (trail && trail.emitting != emit) trail.emitting = emit;
        }

        private void ClearWake()
        {
            foreach (var trail in turboTrails)
            {
                if (!trail) continue;
                trail.emitting = false;
                if (trail.positionCount > 0) trail.Clear();
            }
            if (puffs && puffs.particleCount > 0) puffs.Clear();
            if (sparks && sparks.particleCount > 0) sparks.Clear();
            emitDelay = sparkDelay = 0;
        }

        private static Material MakePuffMaterial()
        {
            // The existing PC and Web world-label shaders already composite vertex colour and a soft alpha texture.
            var shader = Shader.Find("Lumen/World Text");
            if (!shader) return null;
            var texture = new Texture2D(PuffTextureSize, PuffTextureSize, TextureFormat.RGBA32, false, true)
            {
                name = "Kart / procedural smoke opacity",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
            };
            var pixels = new Color32[PuffTextureSize * PuffTextureSize];
            for (int y = 0; y < PuffTextureSize; y++)
                for (int x = 0; x < PuffTextureSize; x++)
                {
                    float u = 2 * x / (PuffTextureSize - 1f) - 1;
                    float v = 2 * y / (PuffTextureSize - 1f) - 1;
                    float body = SoftLobe(u, v, .09f, -.06f, .83f);
                    float crest = SoftLobe(u, v, -.27f, .23f, .66f);
                    float rim = SoftLobe(u, v, .38f, .26f, .54f);
                    float alpha = 1 - (1 - body) * (1 - crest * .72f) * (1 - rim * .64f);
                    pixels[y * PuffTextureSize + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(alpha * 255));
                }
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return new Material(shader) { name = "Kart / dust and exhaust puffs", mainTexture = texture };
        }

        private static float SoftLobe(float x, float y, float centerX, float centerY, float radius)
        {
            x -= centerX;
            y -= centerY;
            float strength = Mathf.Clamp01(1 - (x * x + y * y) / (radius * radius));
            return strength * strength;
        }

        private static Transform MakeMesh(string label, Transform parent, Mesh mesh, Material material)
        {
            var child = new GameObject(label);
            child.transform.SetParent(parent, false);
            child.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = child.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            return child.transform;
        }

        private void OnDisable()
        {
            ClearWake();
            steeringAngle = wheelTurn = flame = 0;
            hasPreviousPosition = false;
        }
    }
}
