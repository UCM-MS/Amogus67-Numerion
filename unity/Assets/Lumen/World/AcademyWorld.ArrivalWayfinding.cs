using UnityEngine;

namespace Lumen.World
{
    public static partial class AcademyWorld
    {
        private sealed partial class Builder
        {
            private static Mesh wayfindingArrow;

            private void ArrivalPost(Transform parent, string name, Vector3 position, Vector3 forward,
                string destination, string direction, Color accent, float width)
            {
                var post = MathGroup(name, parent, position);
                post.localRotation = Quaternion.LookRotation(forward, Vector3.up);
                var masonry = new CampusMeshDraft();
                masonry.Box(Vector3.up * .10f, new Vector3(.43f, .20f, .43f));
                masonry.Box(Vector3.up * .96f, new Vector3(.12f, 1.74f, .16f));
                AddIslandMotifMesh(post, "Limestone footing and sign post", masonry.ToMesh("arrival post"),
                    LumenMaterials.GetSurface("stone", cream, 1.5f), Vector3.zero);
                RoutePlate(post, Vector3.up * 1.94f, destination, direction, accent, width);
            }

            private void RoutePlate(Transform parent, Vector3 position, string destination, string direction, Color accent,
                float width, bool doubleSided = false)
            {
                bool hasDirection = !string.IsNullOrEmpty(direction);
                float height = hasDirection ? .74f : .48f;
                var plate = MathGroup("Enamel wayfinding plate", parent, position);
                RoutePanel(plate, "Dark sign face", Vector3.zero, new Vector3(width, height, .075f), ink);
                RoutePanel(plate, "Colored sign rule", new Vector3(0, (height - .06f) * .5f, -.044f),
                    new Vector3(width - .12f, .037f, .018f), accent);
                RouteCaption(plate, destination, hasDirection ? .13f : 0, width, 4.35f, cream);
                if (hasDirection) RouteCaption(plate, direction, -.17f, width, 2.65f, cream);
                if (doubleSided)
                {
                    RoutePanel(plate, "Reverse colored sign rule", new Vector3(0, (height - .06f) * .5f, .044f),
                        new Vector3(width - .12f, .037f, .018f), accent);
                    RouteCaption(plate, destination, hasDirection ? .13f : 0, width, 4.35f, cream, true);
                    if (hasDirection) RouteCaption(plate, direction, -.17f, width, 2.65f, cream, true);
                }
            }

            private void RoutePanel(Transform plate, string name, Vector3 position, Vector3 scale, Color tint)
            {
                var renderer = Shape(name, PrimitiveType.Cube, plate, position, scale, tint, false).GetComponent<MeshRenderer>();
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                renderer.receiveShadows = false;
            }

            private static void RouteCaption(Transform plate, string text, float height, float width, float maxSize, Color color,
                bool reverse = false)
            {
                var label = WorldLabels.Create(plate, text, new Vector3(0, height, reverse ? .050f : -.050f), maxSize, color, false);
                if (!reverse) label.transform.localRotation = Quaternion.identity;
                float textWidth = label.GetComponent<MeshRenderer>().localBounds.size.x;
                if (textWidth > width - .24f) label.characterSize *= (width - .24f) / textWidth;
            }

            private static void ArrivalArrow(Transform parent, string name, Vector3 position, Vector3 forward, Color accent)
            {
                if (!wayfindingArrow)
                {
                    var draft = new CampusMeshDraft();
                    draft.Quad(new Vector3(-.34f, 0, -.30f), new Vector3(-.34f, 0, -.08f),
                        new Vector3(0, 0, .30f), Vector3.zero);
                    draft.Quad(Vector3.zero, new Vector3(0, 0, .30f),
                        new Vector3(.34f, 0, -.08f), new Vector3(.34f, 0, -.30f));
                    wayfindingArrow = draft.ToMesh("shared ceramic route arrow");
                }
                var material = LumenMaterials.Get("arrival-enamel-" + ColorUtility.ToHtmlStringRGB(accent), accent, .04f, .42f);
                var arrow = AddIslandMotifMesh(parent, name, wayfindingArrow, material, position);
                arrow.localRotation = Quaternion.LookRotation(forward, Vector3.up);
            }
        }
    }
}
