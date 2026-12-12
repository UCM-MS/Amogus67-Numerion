using UnityEngine;

namespace Lumen.World
{
    public static partial class AcademyWorld
    {
        private sealed partial class Builder
        {
            private static readonly Vector3 TreeTrunkCenter = new Vector3(0, 1.1f, 0);
            private static readonly Vector3 TreeTrunkScale = new Vector3(.55f, 1.1f, .55f);
            private static readonly Vector3 CrownHinge = new Vector3(.06f, 2.45f, 0);
            private static readonly Color[] TreeFoliage =
            {
                new Color(.18f, .58f, .40f), new Color(.39f, .64f, .24f), new Color(.78f, .43f, .19f)
            };
            private static readonly Color[] TreeTips =
            {
                new Color(.36f, .73f, .51f), new Color(.67f, .77f, .32f), new Color(.95f, .67f, .25f)
            };
            private static readonly Mesh[,] treeCanopies = new Mesh[3, 2];
            private static Mesh treeTrunk;

            private void BuildTreeArt(Transform group, GameObject trunkObject, int style, Vector3 position)
            {
                trunkObject.GetComponent<MeshFilter>().sharedMesh = CraftedTreeTrunk();

                var hinge = new GameObject("Crown / wind hinge").transform;
                hinge.SetParent(group, false);
                hinge.localPosition = CrownHinge;
                hinge.localRotation = Quaternion.Euler(0, Mathf.Sin(position.x * .36f + position.z * .19f) * 12, 0);

                var crown = Shape("Faceted canopy", PrimitiveType.Sphere, hinge, new Vector3(0, 3.17f, 0) - CrownHinge,
                    new Vector3(3.2f, 3.5f, 3.1f), TreeFoliage[style], false);
                crown.GetComponent<MeshFilter>().sharedMesh = CraftedCanopy(style, false);
                ExplorerCameraOccluder.Attach(crown);

                var tips = Shape("Canopy highlight", PrimitiveType.Sphere, hinge, new Vector3(.73f, 3.06f, .29f) - CrownHinge,
                    new Vector3(2.1f, 2.4f, 2.2f), TreeTips[style], false);
                tips.GetComponent<MeshFilter>().sharedMesh = CraftedCanopy(style, true);
                tips.transform.localRotation = Quaternion.Euler(0, style * 29 + 18, -8);
                ExplorerCameraOccluder.Attach(tips);
            }

            private static Mesh CraftedCanopy(int style, bool tips)
            {
                int layer = tips ? 1 : 0;
                Mesh cached = treeCanopies[style, layer];
                if (cached) return cached;

                var draft = new CampusMeshDraft();
                float phase = style * 1.7f;
                if (tips)
                {
                    AddCanopyLobe(draft, new Vector3(.015f, .035f, -.04f), new Vector3(.29f, .32f, .28f), phase, 4, 9);
                    AddCanopyLobe(draft, new Vector3(.20f, .13f, .05f), new Vector3(.21f, .20f, .21f), phase + 1, 4, 8);
                    AddCanopyLobe(draft, new Vector3(.04f, .10f, .235f), new Vector3(.205f, .205f, .155f), phase + 2, 4, 8);
                    for (int i = 0; i < 12; i++)
                    {
                        float angle = i * 2.39996f + phase;
                        var radial = new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle));
                        var origin = radial * (.235f + i % 2 * .018f) + new Vector3(.04f, .14f + i % 4 * .027f, .04f);
                        draft.Leaf(origin, radial * .115f + Vector3.up * .075f, .035f);
                    }
                }
                else
                {
                    // Overlap separate masses so the gaps and shadows read as real branches from the ground.
                    float shape = (style - 1) * .03f;
                    AddCanopyLobe(draft, new Vector3(.02f, -.045f, .005f), new Vector3(.35f, .35f, .355f), phase, 5, 11);
                    AddCanopyLobe(draft, new Vector3(.035f, .17f + shape, -.025f), new Vector3(.245f - shape, .265f + shape, .25f), phase + 1, 4, 9);
                    AddCanopyLobe(draft, new Vector3(-.23f, -.105f, .085f), new Vector3(.21f, .185f, .21f), phase + 2, 4, 8);
                    AddCanopyLobe(draft, new Vector3(.075f, -.115f, -.25f), new Vector3(.205f, .205f, .205f), phase + 3, 4, 8);
                    AddCanopyLobe(draft, new Vector3(.045f, -.14f, .26f), new Vector3(.20f, .185f, .175f), phase + 4, 4, 8);
                }

                // Both crown meshes together use fewer triangles than the two old smooth crowns.
                return treeCanopies[style, layer] = draft.ToMesh(tips ? "sunlit leaf clusters" : "layered tree crown");
            }

            private static void AddCanopyLobe(CampusMeshDraft draft, Vector3 center, Vector3 radii,
                float phase, int rings, int slices)
            {
                Vector3 Point(int ring, int slice)
                {
                    float latitude = ring * Mathf.PI / rings;
                    float azimuth = slice * Mathf.PI * 2 / slices;
                    float horizontal = Mathf.Sin(latitude);
                    var radial = new Vector3(horizontal * Mathf.Cos(azimuth), Mathf.Cos(latitude), horizontal * Mathf.Sin(azimuth));
                    float ripple = 1 + .11f * horizontal * Mathf.Cos(azimuth * 3 - latitude * 2 + phase);
                    return center + Vector3.Scale(radial, radii) * ripple;
                }

                for (int ring = 0; ring < rings; ring++)
                    for (int slice = 0; slice < slices; slice++)
                    {
                        Vector3 upper = Point(ring, slice), lower = Point(ring + 1, slice + 1);
                        if (ring > 0) draft.Triangle(upper, Point(ring, slice + 1), lower);
                        if (ring < rings - 1) draft.Triangle(upper, lower, Point(ring + 1, slice));
                    }
            }

            private static Mesh CraftedTreeTrunk()
            {
                if (treeTrunk) return treeTrunk;

                var draft = new CampusMeshDraft();
                var bend = new Vector3(-.08f, 1.18f, .055f);
                var fork = new Vector3(.07f, 2.19f, 0);
                AddTreeLimb(draft, Vector3.down * .025f, bend, .25f, .18f, 8);
                AddTreeLimb(draft, bend, fork, .18f, .126f, 8);
                AddTreeLimb(draft, fork, new Vector3(-.13f, 3.38f, -.04f), .126f, .052f, 8);
                AddTreeLimb(draft, new Vector3(-.01f, 1.72f, .03f), new Vector3(-.70f, 2.58f, .20f), .117f, .047f, 6);
                AddTreeLimb(draft, new Vector3(-.70f, 2.58f, .20f), new Vector3(-.94f, 3.11f, .30f), .047f, .019f, 6);
                AddTreeLimb(draft, fork, new Vector3(.81f, 2.91f, .36f), .10f, .042f, 6);
                AddTreeLimb(draft, new Vector3(.02f, 1.91f, .02f), new Vector3(.16f, 2.91f, -.74f), .10f, .039f, 6);
                AddTreeLimb(draft, new Vector3(-.025f, .43f, .02f), new Vector3(.32f, -.03f, .13f), .105f, .033f, 5);
                AddTreeLimb(draft, new Vector3(-.04f, .36f, .02f), new Vector3(-.36f, -.03f, -.11f), .096f, .032f, 5);
                AddTreeLimb(draft, new Vector3(-.02f, .31f, .04f), new Vector3(.03f, -.03f, .30f), .083f, .024f, 5);

                // The renderer shares the original trunk object with its unchanged collision envelope.
                treeTrunk = draft.ToMesh("rooted trunk and forked branches");
                Vector3[] vertices = treeTrunk.vertices;
                var uv = new Vector2[vertices.Length];
                for (int i = 0; i < vertices.Length; i++)
                {
                    Vector3 point = vertices[i];
                    uv[i] = new Vector2(point.x + point.z * .6f, point.y) * .8f;
                    point -= TreeTrunkCenter;
                    vertices[i] = new Vector3(point.x / TreeTrunkScale.x, point.y / TreeTrunkScale.y, point.z / TreeTrunkScale.z);
                }
                treeTrunk.vertices = vertices;
                treeTrunk.uv = uv;
                treeTrunk.RecalculateNormals();
                treeTrunk.RecalculateTangents();
                treeTrunk.RecalculateBounds();
                return treeTrunk;
            }

            private static void AddTreeLimb(CampusMeshDraft draft, Vector3 start, Vector3 end,
                float rootRadius, float tipRadius, int sides)
            {
                Vector3 direction = (end - start).normalized;
                Vector3 side = Vector3.Cross(direction, Vector3.forward).normalized;
                Vector3 forward = Vector3.Cross(side, direction);
                Vector3 Radial(int slice)
                {
                    float angle = slice * Mathf.PI * 2 / sides;
                    return side * Mathf.Cos(angle) + forward * Mathf.Sin(angle);
                }
                for (int i = 0; i < sides; i++)
                {
                    Vector3 a = Radial(i), b = Radial(i + 1);
                    draft.Quad(start + a * rootRadius, end + a * tipRadius, end + b * tipRadius, start + b * rootRadius);
                    draft.Triangle(end, end + b * tipRadius, end + a * tipRadius);
                }
            }
        }
    }
}
