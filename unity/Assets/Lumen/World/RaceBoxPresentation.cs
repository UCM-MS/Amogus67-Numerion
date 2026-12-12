using UnityEngine;
using UnityEngine.Rendering;

namespace Lumen.World
{
    internal sealed class RaceBoxPresentation : MonoBehaviour
    {
        private const float BoxHeight = .96f;
        private const float ReappearTime = .28f;
        private const float ShatterTime = .44f;
        private static Mesh coreMesh, trimMesh, footprintMesh, shatterMesh;
        private static Material coreMaterial, trimMaterial, footprintMaterial;
        private Transform box, footprint, shatter;
        private float phase, reappearAge, shatterAge;
        private bool available, reducedMotion;

        internal static RaceBoxPresentation Create(Transform parent, CloudRaceCourse.Mark mark, int index)
        {
            var root = new GameObject("Item box " + (index + 1)).transform;
            root.SetParent(parent, false);
            root.SetPositionAndRotation(mark.Position, Quaternion.LookRotation(mark.Forward));
            PrepareAssets();

            var visual = root.gameObject.AddComponent<RaceBoxPresentation>();
            visual.phase = index * 1.17f;
            visual.box = new GameObject("Floating item crystal").transform;
            visual.box.SetParent(root, false);
            AddMesh(visual.box, "Faceted teal shell", coreMesh, coreMaterial);
            AddMesh(visual.box, "Brass corner fittings and question sigils", trimMesh, trimMaterial);
            visual.footprint = AddMesh(root, "Pickup footprint", footprintMesh, footprintMaterial);
            visual.footprint.localPosition = Vector3.up * .092f;
            visual.shatter = AddMesh(root, "Crystal fragments", shatterMesh, trimMaterial);
            visual.shatter.gameObject.SetActive(false);
            visual.SetAvailable(true);
            return visual;
        }

        internal void SetAvailable(bool value, bool? reduced = null)
        {
            bool motionChanged = reduced.HasValue && reducedMotion != reduced.Value;
            if (motionChanged) reducedMotion = reduced.Value;
            if (available == value)
            {
                if (motionChanged)
                {
                    if (available && reducedMotion) DrawBox(0);
                    RefreshUpdates();
                }
                return;
            }
            available = value;
            box.gameObject.SetActive(value);
            footprint.gameObject.SetActive(value);
            if (value)
            {
                shatter.gameObject.SetActive(false);
                reappearAge = Application.isPlaying && !reducedMotion ? 0 : ReappearTime;
                DrawBox(Time.time);
            }
            RefreshUpdates();
        }

        internal void Collect(bool reduced)
        {
            if (!available) return;
            SetAvailable(false, reduced);
            if (!Application.isPlaying) return;
            shatterAge = 0;
            shatter.gameObject.SetActive(true);
            footprint.gameObject.SetActive(!reduced);
            DrawShatter();
            RefreshUpdates();
        }

        private void LateUpdate()
        {
            float dt = Time.deltaTime;
            if (available)
            {
                reappearAge += dt;
                DrawBox(Time.time);
            }
            else if (shatter.gameObject.activeSelf)
            {
                shatterAge += dt;
                if (shatterAge < ShatterTime) DrawShatter();
                else
                {
                    shatter.gameObject.SetActive(false);
                    footprint.gameObject.SetActive(false);
                    RefreshUpdates();
                }
            }
        }

        private void RefreshUpdates()
        {
            bool animate = available && !reducedMotion || shatter.gameObject.activeSelf;
            if (enabled != animate) enabled = animate;
        }

        private void DrawBox(float time)
        {
            float bob = reducedMotion ? 0 : Mathf.Sin(time * 3.1f + phase);
            float t = reducedMotion ? 1 : Mathf.Clamp01(reappearAge / ReappearTime);
            float scale = Mathf.SmoothStep(.40f, 1, t) + .11f * Mathf.Sin(t * Mathf.PI);
            box.localPosition = Vector3.up * (BoxHeight + bob * .12f - (1 - t) * .26f);
            box.localRotation = Quaternion.Euler(8 + (1 - t) * 11f, 25f + phase * 14f + (reducedMotion ? 0 : time * 82f), bob * 8f);
            box.localScale = new Vector3(scale, scale * (.82f + t * .18f), scale);
            float footprintSize = .75f + t * .25f + bob * .09f;
            footprint.localScale = new Vector3(footprintSize, 1, footprintSize);
            footprint.localRotation = Quaternion.Euler(0, reducedMotion ? 0 : time * -42f + phase * 30f, 0);
        }

        private void DrawShatter()
        {
            float t = Mathf.Clamp01(shatterAge / ShatterTime);
            float travel = reducedMotion ? .48f : Mathf.Sin(t * Mathf.PI * .5f);
            float settle = reducedMotion ? .8f : 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.52f, 1, t));
            shatter.localPosition = Vector3.up * (reducedMotion ? BoxHeight : BoxHeight + Mathf.Sin(t * Mathf.PI) * .27f - t * t * .25f);
            shatter.localRotation = Quaternion.Euler(reducedMotion ? 0 : t * 18f, reducedMotion ? 0 : t * 109f, 0);
            shatter.localScale = new Vector3(.54f + travel * .83f, .55f + travel * .31f, .54f + travel * .83f) * settle;
            float ring = Mathf.Lerp(.75f, 1.6f, travel) * settle;
            footprint.localScale = new Vector3(ring, 1, ring);
        }

        private static void PrepareAssets()
        {
            if (coreMesh) return;
            coreMesh = BuildCore();
            trimMesh = BuildTrim();
            footprintMesh = BuildFootprint();
            shatterMesh = BuildShatter();
            coreMaterial = LumenMaterials.Get("race box teal ceramic shell", new Color(.13f, .64f, .72f), .32f, .65f, .48f);
            trimMaterial = LumenMaterials.Get("race box pale gold", new Color(1f, .89f, .63f), .19f, .54f, 1.28f);
            footprintMaterial = LumenMaterials.Get("race box footprint", new Color(.40f, .92f, 1f), .06f, .51f, .95f);
        }

        private static Mesh BuildCore()
        {
            var draft = new CampusMeshDraft();
            for (int side = 0; side < 4; side++)
            {
                Quaternion rotation = Quaternion.Euler(0, side * 90, 0);
                Vector3 lower = rotation * new Vector3(-.39f, -.24f, .39f);
                Vector3 upper = rotation * new Vector3(-.39f, .24f, .39f);
                Vector3 lowerRight = rotation * new Vector3(.39f, -.24f, .39f);
                Vector3 upperRight = rotation * new Vector3(.39f, .24f, .39f);
                Vector3 top = rotation * new Vector3(-.23f, .40f, .23f);
                Vector3 topRight = rotation * new Vector3(.23f, .40f, .23f);
                Vector3 bottom = new Vector3(top.x, -.40f, top.z);
                Vector3 bottomRight = new Vector3(topRight.x, -.40f, topRight.z);
                draft.Quad(lower, lowerRight, upperRight, upper);
                draft.Quad(upper, upperRight, topRight, top);
                draft.Quad(bottom, bottomRight, lowerRight, lower);
                draft.Triangle(top, topRight, Vector3.up * .40f);
                draft.Triangle(bottomRight, bottom, Vector3.down * .40f);
            }
            return draft.ToMesh("Item box bevelled ceramic shell");
        }

        private static Mesh BuildTrim()
        {
            var draft = new CampusMeshDraft();
            Vector2[] question =
            {
                new Vector2(-.12f, .083f), new Vector2(-.102f, .148f), new Vector2(-.047f, .182f),
                new Vector2(.043f, .182f), new Vector2(.098f, .145f), new Vector2(.108f, .084f),
                new Vector2(.078f, .037f), new Vector2(.015f, .001f), new Vector2(0, -.054f)
            };
            for (int side = 0; side < 4; side++)
            {
                Quaternion rotation = Quaternion.Euler(0, side * 90, 0);
                for (int segment = 1; segment < question.Length; segment++)
                {
                    Vector2 a = question[segment - 1], b = question[segment];
                    Vector2 along = (b - a).normalized;
                    var normal = new Vector2(-along.y, along.x) * .023f;
                    a -= along * .010f;
                    b += along * .010f;
                    draft.Quad(TrimPoint(rotation, a - normal), TrimPoint(rotation, b - normal),
                        TrimPoint(rotation, b + normal), TrimPoint(rotation, a + normal), true);
                }
                draft.Quad(TrimPoint(rotation, new Vector2(-.032f, -.139f)), TrimPoint(rotation, new Vector2(0, -.171f)),
                    TrimPoint(rotation, new Vector2(.032f, -.139f)), TrimPoint(rotation, new Vector2(0, -.107f)), true);
                for (int height = -1; height <= 1; height += 2)
                {
                    float y = height * .217f;
                    draft.Quad(TrimPoint(rotation, new Vector2(-.365f, y - .013f)), TrimPoint(rotation, new Vector2(.365f, y - .013f)),
                        TrimPoint(rotation, new Vector2(.365f, y + .013f)), TrimPoint(rotation, new Vector2(-.365f, y + .013f)), true);
                    float tip = height * .143f;
                    draft.Triangle(TrimPoint(rotation, new Vector2(-.365f, y)), TrimPoint(rotation, new Vector2(-.267f, y)),
                        TrimPoint(rotation, new Vector2(-.365f, tip)), true);
                    draft.Triangle(TrimPoint(rotation, new Vector2(.365f, y)), TrimPoint(rotation, new Vector2(.267f, y)),
                        TrimPoint(rotation, new Vector2(.365f, tip)), true);
                }
            }
            draft.Rock(Vector3.up * .409f, new Vector3(.235f, .11f, .235f), 0);
            draft.Rock(Vector3.down * .405f, new Vector3(.16f, .08f, .16f), 0);
            return draft.ToMesh("Item box brass caps and four raised question sigils");
        }

        private static Vector3 TrimPoint(Quaternion rotation, Vector2 point) =>
            rotation * new Vector3(-point.x, point.y, .397f);

        private static Mesh BuildFootprint()
        {
            var draft = new CampusMeshDraft();
            for (int i = 0; i < 24; i++)
            {
                if (i % 6 == 5) continue;
                float a = i * Mathf.PI / 12f, b = (i + 1) * Mathf.PI / 12f;
                var from = new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a));
                var to = new Vector3(Mathf.Sin(b), 0, Mathf.Cos(b));
                draft.Quad(from * .53f, from * .65f, to * .65f, to * .53f);
                if (i % 6 == 0)
                {
                    var side = Vector3.Cross(Vector3.up, from) * .072f;
                    draft.Triangle(from * .42f, from * .53f - side, from * .53f + side, true);
                }
            }
            return draft.ToMesh("Item box segmented pickup footprint");
        }

        private static Mesh BuildShatter()
        {
            var draft = new CampusMeshDraft();
            for (int i = 0; i < 12; i++)
            {
                float angle = i * Mathf.PI / 6f;
                var radial = new Vector3(Mathf.Sin(angle), 0, Mathf.Cos(angle));
                var sideways = Vector3.Cross(Vector3.up, radial);
                var center = radial * (.65f + .09f * (i % 3)) + Vector3.up * ((i % 4 - 1) * .19f);
                draft.Rock(center, new Vector3(.075f, .18f, .07f), angle);
                var tail = center - radial * (.22f + i % 3 * .04f);
                draft.Triangle(center + sideways * .05f, center - sideways * .05f, tail, true);
            }
            return draft.ToMesh("Item box shatter fragments and sparks");
        }

        private static Transform AddMesh(Transform parent, string name, Mesh mesh, Material material)
        {
            var node = new GameObject(name);
            node.transform.SetParent(parent, false);
            node.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = node.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return node.transform;
        }
    }
}
