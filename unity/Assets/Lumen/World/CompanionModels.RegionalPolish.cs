using System;
using System.Collections.Generic;
using UnityEngine;

namespace Lumen.World
{
    public static partial class CompanionModels
    {
        private static readonly Dictionary<string, Mesh> regionalMeshes = new Dictionary<string, Mesh>();

        private static void AddRegionalPolish(Transform visual, CompanionModelMotion motion, int style, Color accent)
        {
            switch (style)
            {
                case 2: PolishVolt(visual); break;
                case 3: PolishAstra(visual); break;
                case 5: PolishPercenta(visual); break;
                case 6: PolishRovnik(visual, motion); break;
                case 7: PolishGeora(visual); break;
                case 8: PolishPrizma(visual); break;
                case 9: PolishDatax(visual); break;
                case 10: PolishRatio(visual, motion, accent); break;
            }
        }

        private static void PolishVolt(Transform rig)
        {
            var housing = RegionalMesh("beveled instrument housing", MakeInstrumentHousing);
            ReplaceRegionalMesh(rig.Find("Robot torso"), housing);
            ReplaceRegionalMesh(rig.Find("Robot head"), housing);
            foreach (Transform part in rig)
                if (part.name == "Robot track foot") ReplaceRegionalMesh(part, housing);

            var antenna = rig.Find("Robot antenna spring pivot");
            if (!antenna) return;
            var forks = RegionalMesh("Volt's split antenna yoke", () =>
            {
                var draft = new CampusMeshDraft();
                for (int side = -1; side <= 1; side += 2)
                {
                    Vector3 lower = new Vector3(side * .022f, .065f, 0);
                    Vector3 elbow = new Vector3(side * .106f, .133f, .008f);
                    Vector3 tips = new Vector3(side * .103f, .224f, .008f);
                    RegionalBar(draft, lower, elbow, .024f, Vector3.forward);
                    RegionalBar(draft, elbow, tips, .024f, Vector3.forward);
                }
                return draft.ToMesh("Volt's split antenna yoke");
            });
            AttachRegionalMesh("Volt antenna guard", antenna, forks, new Color(.75f, .46f, .25f), .50f);
        }

        private static void PolishAstra(Transform rig)
        {
            for (int side = -1; side <= 1; side += 2)
            {
                var wing = RegionalSidePart(rig, "Owl wing pivot", side);
                var bend = wing ? wing.Find("Owl outer feather bend") : null;
                if (!bend) continue;
                int handedness = side;
                var pinions = RegionalMesh("Astra pinions " + side, () => MakeAstraPinions(handedness));
                var part = bend.Find("Owl wing primary silhouette");
                if (!part) continue;
                ReplaceRegionalMesh(part, pinions);
                part.localPosition = Vector3.zero;
                part.localScale = Vector3.one;
            }
        }

        private static Mesh MakeAstraPinions(int side)
        {
            var draft = new CampusMeshDraft();
            for (int index = 0; index < 3; index++)
            {
                Vector3 root = new Vector3(side * (.012f + index * .037f), .055f + index * .025f, .122f - index * .078f);
                Vector3 tip = new Vector3(side * (.041f + index * .064f), -.176f + index * .019f, .076f - index * .098f);
                Vector3 length = tip - root;
                Vector3 shaft = root + length * .43f;
                Vector3 width = new Vector3(side * .032f, .009f, .004f);
                AddRegionalFacet(draft, shaft + Vector3.forward * .019f, shaft - Vector3.forward * .012f,
                    root, root + length * .18f + width * .82f, shaft + width, tip,
                    shaft - width * .75f, root + length * .18f - width * .56f);
            }
            return draft.ToMesh("Astra articulated ivory pinions");
        }

        private static void PolishPercenta(Transform rig)
        {
            for (int side = -1; side <= 1; side += 2)
            {
                var joint = RegionalSidePart(rig, "Dragon wing pivot", side);
                var wing = joint ? joint.Find("Dragon wing membrane") : null;
                if (!wing) continue;
                int handedness = side;
                var membrane = RegionalMesh("Percenta membrane " + side, () => MakePercentaWing(handedness, false));
                var ribs = RegionalMesh("Percenta wing ribs " + side, () => MakePercentaWing(handedness, true));
                ReplaceRegionalMesh(wing, membrane);
                ReplaceRegionalMesh(wing.Find("Companion crafted wing inlay"), ribs);
            }
        }

        private static Mesh MakePercentaWing(int side, bool ribsOnly)
        {
            var draft = new CampusMeshDraft();
            Vector3 root = new Vector3(-side * .49f, -.26f, 0);
            Vector3 wrist = new Vector3(-side * .16f, .35f, .04f);
            Vector3 outer = new Vector3(side * .46f, .36f, -.03f);
            Vector3 firstScallop = new Vector3(side * .28f, .13f, -.04f);
            Vector3 middle = new Vector3(side * .47f, -.22f, -.07f);
            Vector3 secondScallop = new Vector3(side * .10f, -.10f, .018f);
            Vector3 inner = new Vector3(side * .15f, -.47f, -.04f);
            Vector3 center = new Vector3(-side * .04f, -.03f, .24f);

            if (ribsOnly)
            {
                Vector3 crest = center + Vector3.forward * .048f;
                foreach (var endpoint in new[] { wrist, outer, middle, inner })
                    RegionalBar(draft, crest, endpoint + Vector3.forward * .034f, .018f, Vector3.forward);
            }
            else
            {
                AddRegionalFacet(draft, center, new Vector3(-side * .03f, -.035f, -.18f),
                    root, wrist, outer, firstScallop, middle, secondScallop, inner);
            }
            return draft.ToMesh(ribsOnly ? "Percenta sculpted wing struts" : "Percenta scalloped wing membrane");
        }

        private static void PolishRovnik(Transform rig, CompanionModelMotion motion)
        {
            var housing = RegionalMesh("beveled instrument housing", MakeInstrumentHousing);
            ReplaceRegionalMesh(rig.Find("Guardian broad body"), housing);
            for (int side = -1; side <= 1; side += 2)
            {
                var shoulder = RegionalSidePart(rig, "Guardian shoulder armour", side);
                if (!shoulder) continue;
                int handedness = side;
                var shoulderPlate = RegionalMesh("Rovnik's fluted barding " + side, () => MakeRovnikBarding(handedness));
                ReplaceRegionalMesh(shoulder, shoulderPlate);
                var scale = shoulder.localScale;
                shoulder.localScale = new Vector3(scale.x * 1.45f, scale.y, scale.z);
            }

            var balance = rig.Find("Guardian balanced scales");
            if (!balance) return;
            for (int side = -1; side <= 1; side += 2)
            {
                var pan = RegionalSidePart(balance, "Scale pan", side);
                var suspension = RegionalSidePart(balance, "Scale suspension", side);
                if (!pan || !suspension) continue;
                var hook = Pivot("Rovnik pendulum scale hook", balance, side * .22f, .27f, 0);
                pan.SetParent(hook, true);
                suspension.SetParent(hook, true);
                motion.Sway(hook, Vector3.forward, 5, 1.9f, .7f * side);
            }
        }

        private static Mesh MakeRovnikBarding(int side)
        {
            var draft = new CampusMeshDraft();
            AddRegionalFacet(draft, new Vector3(side * .46f, .12f, -.08f), new Vector3(-side * .21f, .05f, .025f),
                new Vector3(0, .54f, -.19f), new Vector3(side * .02f, .30f, .40f), new Vector3(0, -.06f, .51f),
                new Vector3(0, -.46f, .14f), new Vector3(0, -.55f, -.25f), new Vector3(0, .04f, -.5f));
            return draft.ToMesh("Rovnik's fluted barding");
        }

        private static void PolishGeora(Transform rig)
        {
            var scute = RegionalMesh("terraced shell scute", MakeTerracedScute);
            ReplaceRegionalMesh(rig.Find("Turtle centre shell plate"), scute);
            foreach (Transform part in rig)
            {
                if (part.name == "Turtle geometric plate" || part.name == "Turtle distinct shell scute")
                {
                    ReplaceRegionalMesh(part, scute);
                    Vector3 angles = part.localEulerAngles;
                    part.localRotation = Quaternion.Euler(angles.x, Vector2.SignedAngle(Vector2.up,
                        new Vector2(part.localPosition.x, part.localPosition.z + .065f)), angles.z);
                }
            }
        }

        private static Mesh MakeTerracedScute()
        {
            var draft = new CampusMeshDraft();
            const int corners = 6;
            var bottom = new Vector3[corners];
            var shoulder = new Vector3[corners];
            var mantle = new Vector3[corners];
            for (int i = 0; i < corners; i++)
            {
                float angle = i * Mathf.PI * 2f / corners;
                Vector3 radial = new Vector3(Mathf.Sin(angle), 0, Mathf.Cos(angle));
                bottom[i] = radial * .36f - Vector3.up * .51f;
                shoulder[i] = radial * .49f - Vector3.up * .10f;
                mantle[i] = radial * .35f + new Vector3(.045f, .29f, -.048f);
            }
            var apex = new Vector3(.09f, .55f, -.075f);
            for (int i = 0; i < corners; i++)
            {
                int next = (i + 1) % corners;
                draft.Quad(bottom[i], bottom[next], shoulder[next], shoulder[i]);
                draft.Quad(shoulder[i], shoulder[next], mantle[next], mantle[i]);
                draft.Triangle(mantle[i], mantle[next], apex);
                draft.Triangle(bottom[next], bottom[i], Vector3.down * .51f);
            }
            return draft.ToMesh("Geora's terraced shell scute");
        }

        private static void PolishPrizma(Transform rig)
        {
            for (int side = -1; side <= 1; side += 2)
            {
                var joint = RegionalSidePart(rig, "Manta wing pivot", side);
                var wing = joint ? joint.Find("Manta swept wing") : null;
                if (!wing) continue;
                int handedness = side;
                var fin = RegionalMesh("Prizma fin " + side, () => MakePrizmaFin(handedness, false));
                var refraction = RegionalMesh("Prizma optical ribs " + side, () => MakePrizmaFin(handedness, true));
                ReplaceRegionalMesh(wing, fin);
                var inlay = wing.Find("Companion crafted wing inlay");
                if (!inlay) continue;
                ReplaceRegionalMesh(inlay, refraction);
                inlay.GetComponent<MeshRenderer>().sharedMaterial = LumenMaterials.Get(
                    "Prizma's frosted optical channels", new Color(.41f, .88f, .96f), .12f, .58f);
            }
        }

        private static Mesh MakePrizmaFin(int side, bool refractionOnly)
        {
            var draft = new CampusMeshDraft();
            Vector3 root = new Vector3(-side * .51f, 0, .40f);
            Vector3 leading = new Vector3(-side * .09f, .06f, .36f);
            Vector3 crest = new Vector3(side * .07f, .45f, -.011f);
            Vector3 wingtip = new Vector3(side * .57f, -.04f, -.26f);
            Vector3 trailingEdge = new Vector3(side * .03f, .06f, -.47f);
            Vector3 notch = new Vector3(-side * .20f, .02f, -.24f);
            Vector3 rearRoot = new Vector3(-side * .43f, -.02f, -.35f);
            if (refractionOnly)
            {
                Vector3 ridge = crest + Vector3.up * .045f;
                RegionalBar(draft, leading + Vector3.up * .035f, ridge, .017f, Vector3.up);
                RegionalBar(draft, ridge, wingtip + Vector3.up * .035f, .017f, Vector3.up);
                RegionalBar(draft, ridge, trailingEdge + Vector3.up * .035f, .016f, Vector3.up);
            }
            else
            {
                AddRegionalFacet(draft, crest, new Vector3(side * .055f, -.27f, -.025f),
                    root, leading, wingtip, trailingEdge, notch, rearRoot);
            }
            return draft.ToMesh(refractionOnly ? "Prizma's frosted optical channels" : "Prizma's swept prism fin");
        }

        private static void PolishDatax(Transform rig)
        {
            for (int side = -1; side <= 1; side += 2)
            {
                var hinge = RegionalSidePart(rig, "Beetle wing shield pivot", side);
                var shell = hinge ? hinge.Find("Beetle wing casing") : null;
                if (!shell) continue;
                int handedness = side;
                var elytron = RegionalMesh("Datax elytron " + side, () => MakeDataxElytron(handedness, false));
                var tracks = RegionalMesh("Datax tracks " + side, () => MakeDataxElytron(handedness, true));
                ReplaceRegionalMesh(shell, elytron);
                ReplaceRegionalMesh(shell.Find("Companion crafted wing inlay"), tracks);
            }
        }

        private static Mesh MakeDataxElytron(int side, bool tracksOnly)
        {
            var draft = new CampusMeshDraft();
            Vector3 top = new Vector3(side * .04f, .48f, .17f);
            Vector3 tip = new Vector3(-side * .16f, -.16f, -.57f);
            Vector3 outer = new Vector3(side * .53f, -.12f, -.14f);
            Vector3 shoulder = new Vector3(side * .42f, -.10f, .35f);
            Vector3 outerLine = new Vector3(side * .34f, -.17f, -.39f);
            if (tracksOnly)
            {
                Vector3 outside = Vector3.Lerp(top, outer, .40f) + Vector3.up * .026f;
                Vector3 rear = Vector3.Lerp(top, tip, .72f) + Vector3.up * .026f;
                Vector3 front = Vector3.Lerp(top, shoulder, .35f) + Vector3.up * .026f;
                RegionalBar(draft, rear, outside, .017f, Vector3.up);
                RegionalBar(draft, outside, front, .017f, Vector3.up);
                Vector3 branch = Vector3.Lerp(top, outerLine, .67f) + Vector3.up * .034f;
                RegionalBar(draft, branch, outside, .012f, Vector3.up);
            }
            else
            {
                AddRegionalFacet(draft, top, new Vector3(-side * .04f, -.32f, .032f),
                    new Vector3(-side * .34f, -.04f, .43f), new Vector3(side * .15f, -.08f, .49f), shoulder,
                    outer, outerLine, tip, new Vector3(-side * .44f, -.13f, -.25f));
            }
            return draft.ToMesh(tracksOnly ? "Datax inset carapace traces" : "Datax tapered elytron");
        }

        private static void PolishRatio(Transform rig, CompanionModelMotion motion, Color accent)
        {
            var pack = rig.Find("Rabbit cartographer pack");
            ReplaceRegionalMesh(pack, RegionalMesh("beveled instrument housing", MakeInstrumentHousing));
            var rose = rig.Find("Rabbit map compass");
            var compass = RegionalMesh("Ratio's compass rose", () =>
            {
                var draft = new CampusMeshDraft();
                var points = new Vector3[8];
                for (int i = 0; i < points.Length; i++)
                {
                    float angle = i * Mathf.PI / 4f;
                    float radius = i % 2 == 0 ? .57f : .23f;
                    points[i] = new Vector3(Mathf.Sin(angle) * radius, Mathf.Cos(angle) * radius, 0);
                }
                AddRegionalFacet(draft, Vector3.back * .56f, Vector3.forward * .26f, points);
                return draft.ToMesh("Ratio's four-point compass rose");
            });
            ReplaceRegionalMesh(rose, compass);
            var flap = Pivot("Ratio folded map hinge", rig, 0, .206f, -.393f);
            var felt = RegionalMesh("Ratio's folded expedition folio", () =>
            {
                var draft = new CampusMeshDraft();
                AddRegionalFacet(draft, new Vector3(0, -.033f, -.049f), new Vector3(0, -.025f, .019f),
                    new Vector3(-.160f, .007f, -.009f), new Vector3(.160f, .007f, -.009f),
                    new Vector3(.150f, -.060f, -.019f), new Vector3(.081f, -.103f, -.030f),
                    new Vector3(-.081f, -.103f, -.030f), new Vector3(-.150f, -.060f, -.019f));
                return draft.ToMesh("Ratio's folded expedition folio");
            });
            AttachRegionalMesh("Ratio folded cloth map cover", flap, felt,
                Color.Lerp(new Color(.30f, .50f, .56f), accent, .20f), .02f);
            motion.Sway(flap, Vector3.right, 6, 2.3f, .4f);
        }

        private static Mesh MakeInstrumentHousing()
        {
            var draft = new CampusMeshDraft();
            var contour = new[]
            {
                new Vector2(-.41f, .50f), new Vector2(.41f, .50f), new Vector2(.50f, .41f), new Vector2(.50f, -.41f),
                new Vector2(.41f, -.50f), new Vector2(-.41f, -.50f), new Vector2(-.50f, -.41f), new Vector2(-.50f, .41f)
            };
            for (int i = 0; i < contour.Length; i++)
            {
                int next = (i + 1) % contour.Length;
                Vector3 a = new Vector3(contour[i].x, .415f, contour[i].y);
                Vector3 b = new Vector3(contour[next].x, .415f, contour[next].y);
                Vector3 c = new Vector3(a.x * .86f, .5f, a.z * .86f);
                Vector3 d = new Vector3(b.x * .86f, .5f, b.z * .86f);
                Vector3 drop = Vector3.down * .83f;
                Vector3 fullDrop = Vector3.down;
                draft.Quad(a, a + drop, b + drop, b);
                draft.Quad(a, b, d, c);
                draft.Quad(a + drop, c + fullDrop, d + fullDrop, b + drop);
                draft.Triangle(c, d, Vector3.up * .5f);
                draft.Triangle(d + fullDrop, c + fullDrop, Vector3.down * .5f);
            }
            return draft.ToMesh("beveled companion instrument housing");
        }

        private static Mesh RegionalMesh(string key, Func<Mesh> create)
        {
            if (regionalMeshes.TryGetValue(key, out var mesh) && mesh) return mesh;
            mesh = create();
            regionalMeshes[key] = mesh;
            return mesh;
        }

        private static Transform RegionalSidePart(Transform parent, string name, int side)
        {
            foreach (Transform child in parent)
                if (child.name == name && Mathf.Sign(child.localPosition.x) == side) return child;
            return null;
        }

        private static void ReplaceRegionalMesh(Transform part, Mesh mesh)
        {
            if (part && part.TryGetComponent<MeshFilter>(out var filter)) filter.sharedMesh = mesh;
        }

        private static void AttachRegionalMesh(string name, Transform parent, Mesh mesh, Color color, float metallic)
        {
            var part = Pivot(name, parent, 0, 0, 0);
            part.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            part.gameObject.AddComponent<MeshRenderer>().sharedMaterial = LumenMaterials.Get(
                name + "-" + ColorUtility.ToHtmlStringRGB(color), color, metallic, .43f);
        }

        private static void AddRegionalFacet(CampusMeshDraft draft, Vector3 ridge, Vector3 inside, params Vector3[] outline)
        {
            Vector3 axis = ridge - inside;
            for (int i = 0; i < outline.Length; i++)
            {
                Vector3 first = outline[i];
                Vector3 next = outline[(i + 1) % outline.Length];
                if (Vector3.Dot(Vector3.Cross(first - ridge, next - ridge), axis) < 0)
                    (first, next) = (next, first);
                draft.Triangle(ridge, first, next);
                draft.Triangle(inside, next, first);
            }
        }

        private static void RegionalBar(CampusMeshDraft draft, Vector3 start, Vector3 end, float width, Vector3 normal)
        {
            Vector3 across = Vector3.Cross(end - start, normal).normalized * (width * .5f);
            draft.Quad(start - across, start + across, end + across, end - across, true);
        }
    }
}
