using Lumen.World;
using UnityEngine;
using UnityEngine.Rendering;

namespace Lumen.Runtime
{
    // The pickup and utility cues share one reusable accent per kart.
    public sealed class RaceKartItemAccent : MonoBehaviour
    {
        internal enum Kind { Pickup, Grip, Turbo, Theft, Spring }

        private static Mesh orbitMesh;
        private static readonly Mesh[] accentMeshes = new Mesh[5];
        private static readonly Material[] accentMaterials = new Material[5];
        private static readonly Color[] accentColors =
        {
            new Color(1f, .86f, .38f), new Color(.52f, 1f, .56f),
            new Color(1f, .44f, .17f), new Color(.83f, .46f, 1f), new Color(.48f, .92f, 1f)
        };

        private Transform arrows, orbit;
        private MeshRenderer arrowsRenderer, orbitRenderer;
        private MeshFilter arrowsFilter;
        private Kind kind;
        private bool reduced;
        private float elapsed, duration;

        internal static void Show(Transform kart, Kind type, bool reducedMotion)
        {
            if (!Application.isPlaying || !kart || !kart.gameObject.activeInHierarchy) return;
            if (!kart.TryGetComponent<RaceKartItemAccent>(out var accent))
                accent = kart.gameObject.AddComponent<RaceKartItemAccent>();
            accent.Begin(type, reducedMotion);
        }

        private void Awake()
        {
            if (!orbitMesh) orbitMesh = BuildOrbit();
            arrowsRenderer = AddLayer("Kart item silhouette", null);
            arrowsFilter = arrowsRenderer.GetComponent<MeshFilter>();
            orbitRenderer = AddLayer("Kart item traces", orbitMesh);
            arrows = arrowsRenderer.transform;
            orbit = orbitRenderer.transform;
        }

        private void Begin(Kind type, bool reducedMotion)
        {
            kind = type;
            reduced = reducedMotion;
            elapsed = 0;
            duration = type switch
            {
                Kind.Grip => .88f,
                Kind.Spring => .70f,
                Kind.Turbo => .49f,
                _ => .64f
            };
            int index = (int)type;
            if (!accentMeshes[index]) accentMeshes[index] = BuildSilhouette(type);
            arrowsFilter.sharedMesh = accentMeshes[index];
            if (!accentMaterials[index])
                accentMaterials[index] = LumenMaterials.Get("kart item accent " + type, accentColors[index], .12f, .57f, 1.35f);
            arrowsRenderer.sharedMaterial = orbitRenderer.sharedMaterial = accentMaterials[index];
            arrows.gameObject.SetActive(true);
            orbit.gameObject.SetActive(!reduced);
            enabled = true;
            Draw();
        }

        private void Update()
        {
            elapsed += Time.unscaledDeltaTime;
            if (elapsed >= duration) { enabled = false; return; }
            Draw();
        }

        private void OnDisable()
        {
            if (arrows) arrows.gameObject.SetActive(false);
            if (orbit) orbit.gameObject.SetActive(false);
        }

        private void Draw()
        {
            float progress = elapsed / duration;
            float spread = 1f - (1f - progress) * (1f - progress);
            float settle = 1f - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.52f, 1, progress));
            float size = reduced ? .90f : Mathf.Lerp(.59f, 1.28f, spread) * settle;
            if (kind == Kind.Theft && !reduced) size = Mathf.Lerp(1.36f, .47f, spread) * settle;
            bool low = kind == Kind.Grip || kind == Kind.Turbo;
            float rise = low ? .12f : .42f + (reduced ? 0 : spread * .72f);
            if (kind == Kind.Spring) rise = .22f + (reduced ? 0 : Mathf.Sin(progress * Mathf.PI) * .53f);
            float rear = kind == Kind.Turbo ? -.52f - (reduced ? 0 : spread * .38f) : 0;
            arrows.localPosition = new Vector3(0, rise, rear);
            float height = kind == Kind.Spring && !reduced ? Mathf.Lerp(.62f, 1.38f, spread) * settle : size;
            arrows.localScale = new Vector3(size, height, kind == Kind.Turbo ? size * 1.36f : size);
            orbit.localPosition = new Vector3(0, Mathf.Max(.08f, rise - .15f), rear);
            float orbitSize = size * (low ? .91f : 1.12f);
            orbit.localScale = new Vector3(orbitSize, 1, orbitSize * (kind == Kind.Turbo ? 1.6f : 1));
            if (reduced) { arrows.localRotation = Quaternion.identity; return; }
            float turn = low ? 0 : spread * (kind == Kind.Theft ? -108f : 58f);
            arrows.localRotation = Quaternion.Euler(0, turn, 0);
            orbit.localRotation = Quaternion.Euler(0, -turn - spread * 28f, 0);
        }

        private MeshRenderer AddLayer(string label, Mesh mesh)
        {
            var layer = new GameObject(label);
            layer.transform.SetParent(transform, false);
            layer.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = layer.AddComponent<MeshRenderer>();
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return renderer;
        }

        private static Mesh BuildSilhouette(Kind type)
        {
            var draft = new CampusMeshDraft();
            switch (type)
            {
                case Kind.Turbo:
                    for (int wing = 0; wing < 3; wing++)
                    {
                        float width = .70f - .10f * wing;
                        float z = -.26f - .49f * wing;
                        Vector3 nose = new Vector3(0, .11f, z + .34f);
                        for (int side = -1; side <= 1; side += 2)
                        {
                            Vector3 outer = new Vector3(side * width, 0, z - .30f);
                            draft.Triangle(nose, outer, outer + new Vector3(-side * .20f, .045f, -.055f), true);
                        }
                    }
                    break;
                case Kind.Grip:
                    for (int side = -1; side <= 1; side += 2)
                    for (int tread = 0; tread < 5; tread++)
                    {
                        float x = side * .85f;
                        float z = -.94f + tread * .43f;
                        draft.Quad(new Vector3(x - .12f, 0, z), new Vector3(x - .12f, 0, z + .22f),
                            new Vector3(x + .12f, 0, z + .16f), new Vector3(x + .12f, 0, z - .06f), true);
                    }
                    break;
                case Kind.Spring:
                    for (int turn = 0; turn < 24; turn++)
                    {
                        float a = turn * Mathf.PI / 6f, b = (turn + 1) * Mathf.PI / 6f;
                        AddAccentBand(draft, new Vector3(Mathf.Cos(a) * .86f, turn * .044f, Mathf.Sin(a) * .86f),
                            new Vector3(Mathf.Cos(b) * .86f, (turn + 1) * .044f, Mathf.Sin(b) * .86f), .047f);
                    }
                    break;
                case Kind.Theft:
                    for (int i = 0; i < 6; i++)
                    {
                        float angle = i * Mathf.PI / 3f;
                        var radial = new Vector3(Mathf.Sin(angle), 0, Mathf.Cos(angle));
                        var side = Vector3.Cross(Vector3.up, radial) * .13f;
                        var outer = radial * 1.32f + Vector3.up * .12f;
                        var inner = radial * .58f + Vector3.up * .02f;
                        var elbow = radial * .92f + side * .40f + Vector3.up * .09f;
                        AddAccentBand(draft, outer, elbow, .046f);
                        draft.Triangle(elbow - side, elbow + side, inner, true);
                    }
                    break;
                default:
                    for (int spark = 0; spark < 6; spark++)
                    {
                        float angle = spark * Mathf.PI / 3f;
                        var radial = new Vector3(Mathf.Sin(angle), 0, Mathf.Cos(angle));
                        var side = Vector3.Cross(Vector3.up, radial);
                        var center = radial * (.88f + .15f * (spark % 2)) + Vector3.up * (.22f + .12f * (spark % 3));
                        draft.Quad(center - side * .14f, center - Vector3.up * .22f,
                            center + side * .14f, center + Vector3.up * .22f, true);
                        draft.Quad(center - radial * .12f, center - Vector3.up * .13f,
                            center + radial * .12f, center + Vector3.up * .13f, true);
                    }
                    break;
            }
            return draft.ToMesh("Kart item " + type + " silhouette");
        }

        private static Mesh BuildOrbit()
        {
            var draft = new CampusMeshDraft();
            for (int i = 0; i < 8; i++)
            {
                float angle = (i + .5f) * Mathf.PI / 4f;
                Vector3 radial = new Vector3(Mathf.Sin(angle), 0, Mathf.Cos(angle));
                Vector3 tangent = Vector3.Cross(Vector3.up, radial);
                Vector3 point = radial * 1.13f;
                draft.Quad(point - tangent * .12f, point + radial * .14f, point + tangent * .12f,
                    point - radial * .066f, true);
            }
            return draft.ToMesh("Kart accent traces");
        }

        private static void AddAccentBand(CampusMeshDraft draft, Vector3 from, Vector3 to, float width)
        {
            Vector3 side = Vector3.Cross(Vector3.up, to - from).normalized * width;
            draft.Quad(from - side, to - side, to + side, from + side, true);
        }
    }
}
