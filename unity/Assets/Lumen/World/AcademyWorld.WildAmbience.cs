using UnityEngine;
using UnityEngine.Rendering;

namespace Lumen.World
{
    public static partial class AcademyWorld
    {
        private sealed partial class Builder
        {
            private static Mesh wildRipple, wildMistPlane, wildLanternMote;
            private static Material wildVeil;

            private void BuildWildAmbience(Transform grove)
            {
                if (headless) return;
                if (!wildRipple) CreateWildAmbienceMeshes();

                DressWildPool(grove, "Lily spring / wakes and reflected light",
                    WildWorldCenter + new Vector3(-7.9f, .089f, 2.15f), 1.69f,
                    new Color(.56f, .87f, .76f), new Color(.91f, .78f, .37f), 3, false);

                DressWildPool(grove, "Misty forest / low fog and golden fireflies",
                    WildForestCenter + new Vector3(-5f, .067f, 4f), 2.60f,
                    new Color(.52f, .83f, .75f), new Color(.99f, .83f, .43f), 10, true);

                DressWildPool(grove, "Crystal basin / glacial water and luminous crystals",
                    WildBasinCenter + new Vector3(5f, .067f, 5f), 2.92f,
                    new Color(.70f, .92f, .98f), new Color(.65f, .80f, 1f), 7, false);
            }

            private static void CreateWildAmbienceMeshes()
            {
                var wave = new CampusMeshDraft();
                const int segments = 48;
                for (int i = 0; i < segments; i++)
                {
                    // Interrupted arcs show small ripples rather than uniform rings on the pond.
                    if (i % 12 >= 8) continue;
                    float start = i * (Mathf.PI * 2f / segments);
                    float end = (i + 1) * (Mathf.PI * 2f / segments);
                    float inner = .973f - .013f * Mathf.Sin(i % 12 * Mathf.PI / 8f);
                    Vector3 a = new Vector3(Mathf.Sin(start), 0f, Mathf.Cos(start));
                    Vector3 b = new Vector3(Mathf.Sin(end), 0f, Mathf.Cos(end));
                    wave.Quad(a * inner, a, b, b * inner);
                }
                wildRipple = wave.ToMesh("separated wakes on wild water");

                var mote = new CampusMeshDraft();
                mote.Rock(Vector3.zero, new Vector3(.068f, .085f, .068f), .3f);
                wildLanternMote = mote.ToMesh("wild firefly point of light");
                wildMistPlane = new Mesh { name = "Numerion / soft forest mist veil" };
                wildMistPlane.vertices = new[]
                {
                    new Vector3(-1f, -1f, 0f), new Vector3(1f, -1f, 0f),
                    new Vector3(1f, 1f, 0f), new Vector3(-1f, 1f, 0f)
                };
                wildMistPlane.uv = new[] { Vector2.zero, Vector2.right, Vector2.one, Vector2.up };
                wildMistPlane.triangles = new[] { 0, 1, 2, 0, 2, 3 };
                wildMistPlane.RecalculateBounds();
                var shader = Resources.Load<Shader>("Textures/WildFieldMist");
                if (shader && shader.isSupported)
                    wildVeil = new Material(shader) { name = "Lumen / Wild field mist" };
            }

            private void DressWildPool(Transform grove, string name, Vector3 worldCenter, float radius,
                Color waterLight, Color moteLight, int moteCount, bool mist)
            {
                var feature = MathGroup(name, grove, grove.InverseTransformPoint(worldCenter));
                var featureMotion = feature.gameObject.AddComponent<WildPoolMotion>();
                Material rippleMaterial = LumenMaterials.Get(name + " / water highlights", waterLight, .07f, .82f, .20f);
                Material moteMaterial = LumenMaterials.Get(name + " / light particles", moteLight, 0f, .54f, .85f);
                var waves = new Transform[3];
                for (int i = 0; i < waves.Length; i++)
                {
                    waves[i] = AddIslandMotifMesh(feature, "Broken ripple", wildRipple, rippleMaterial,
                        Vector3.up * (.012f + i * .002f));
                    waves[i].GetComponent<MeshRenderer>().receiveShadows = false;
                }
                var motes = new Transform[moteCount];
                for (int i = 0; i < motes.Length; i++)
                    motes[i] = AddIslandMotifMesh(feature, "Drifting lantern mote", wildLanternMote, moteMaterial, Vector3.zero);

                var veils = mist && wildVeil ? new MeshRenderer[3] : System.Array.Empty<MeshRenderer>();
                for (int i = 0; i < veils.Length; i++)
                {
                    Transform veil = AddIslandMotifMesh(feature, "Forest mist / low drifting sheet", wildMistPlane, wildVeil,
                        new Vector3((i - 1) * 1.5f, .38f + i * .28f, (i - 1) * 1.25f));
                    veil.localScale = new Vector3(4.8f - i * .57f, .30f + i * .12f, 1f);
                    veils[i] = veil.GetComponent<MeshRenderer>();
                    veils[i].receiveShadows = false;
#if !UNITY_WEBGL
                    veils[i].rayTracingMode = UnityEngine.Experimental.Rendering.RayTracingMode.Off;
#endif
                }
                featureMotion.Configure(radius, waves, motes, veils);
            }
        }
    }

    /// <summary>Nearby environmental motion only. No catch, physics or network state depends on it.</summary>
    internal sealed class WildPoolMotion : MonoBehaviour
    {
        private static readonly int MistColor = Shader.PropertyToID("_Tint");
        private static readonly int MistClock = Shader.PropertyToID("_Drift");
        private MaterialPropertyBlock mistProperties;
        private Transform[] waves, motes;
        private MeshRenderer[] veils;
        private Camera view;
        private float radius, phase, nextViewCheck;
        private bool visible = true;

        internal void Configure(float poolRadius, Transform[] glints, Transform[] fireflies, MeshRenderer[] mist)
        {
            radius = poolRadius;
            waves = glints;
            motes = fireflies;
            veils = mist;
            if (veils.Length > 0) mistProperties = new MaterialPropertyBlock();
            Draw();
        }

        private void LateUpdate()
        {
            if (waves == null) return;
            if (!view && Time.unscaledTime >= nextViewCheck)
            {
                view = Camera.main;
                nextViewCheck = Time.unscaledTime + 1f;
            }

            Vector3 fromPool = view ? view.transform.position - transform.position : Vector3.forward;
            bool withinView = fromPool.sqrMagnitude <= 44f * 44f;
            if (visible != withinView)
            {
                visible = withinView;
                foreach (Transform wave in waves) wave.gameObject.SetActive(visible);
                foreach (Transform mote in motes) mote.gameObject.SetActive(visible);
                foreach (MeshRenderer veil in veils) veil.enabled = visible;
            }
            if (!visible) return;

            fromPool.y = 0f;
            if (veils.Length > 0 && fromPool.sqrMagnitude > .01f)
            {
                Quaternion heading = Quaternion.LookRotation(fromPool);
                foreach (MeshRenderer veil in veils) veil.transform.rotation = heading;
            }
            if (WorldAnimation.Frozen) return;
            phase += Time.deltaTime;
            Draw();
        }

        private void Draw()
        {
            for (int i = 0; i < waves.Length; i++)
            {
                float cycle = Mathf.Repeat(phase * .29f + i / (float)waves.Length, 1f);
                float spread = Mathf.SmoothStep(.12f, radius, cycle);
                waves[i].localScale = new Vector3(spread, 1f, spread);
                waves[i].localRotation = Quaternion.Euler(0f, i * 37f + phase * 6f, 0f);
            }

            for (int i = 0; i < motes.Length; i++)
            {
                float start = i * 2.39996f, angle = start + phase * (.16f + i % 3 * .049f);
                float distance = radius + .18f + (i % 3) * .47f;
                float shimmer = Mathf.Sin(phase * (2.2f + i % 4 * .23f) + start);
                motes[i].localPosition = new Vector3(Mathf.Sin(angle) * distance,
                    .71f + i % 4 * .31f + Mathf.Sin(phase * .92f + start) * .32f, Mathf.Cos(angle) * distance * .80f);
                motes[i].localScale = Vector3.one * (.75f + .22f * shimmer);
            }

            for (int i = 0; i < veils.Length; i++)
            {
                mistProperties.SetColor(MistColor, new Color(.73f, .89f, .82f, .21f - i * .026f));
                mistProperties.SetFloat(MistClock, phase * (.16f + i * .045f) + i * 2.85f);
                veils[i].SetPropertyBlock(mistProperties);
            }
        }
    }
}
