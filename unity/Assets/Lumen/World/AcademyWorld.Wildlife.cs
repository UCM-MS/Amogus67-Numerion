using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.Rendering;

namespace Lumen.World
{
    public static partial class AcademyWorld
    {
        private sealed partial class Builder
        {
            private void AcademyWildlife()
            {
                if (!headless) CampusWildlife.Attach(root, includeDistricts: true);
            }
        }
    }

    /// <summary>Small original wildlife meshes, a flower meadow and pet play markings. No physics or lights.</summary>
    public sealed partial class CampusWildlife : MonoBehaviour
    {
        public const string RootName="Numerion / meadow life";
        public const int MaximumRenderers=8;
        private readonly List<Mesh> owned=new List<Mesh>(8);
        public const double FlightCycleSeconds = 120;
        private const float Tau = Mathf.PI * 2;
        private WildlifeMesh birds, butterflies, highlights;
        private MeshRenderer birdRenderer, butterflyRenderer, highlightRenderer;
        private Camera view;
        private double clock;
        private float nextCamera;
        private int birdCount;
        private bool visible = true;
        public float Phase => (float)clock;
        public int BirdCount=>birdCount;
        public int ButterflyCount=>6;
        public Mesh BirdMesh => birds?.Mesh;
        public Mesh ButterflyMesh => butterflies?.Mesh;

        public static CampusWildlife Attach(Transform parent, bool includeDistricts = false)
        {
            if(!parent)throw new ArgumentNullException(nameof(parent));
            var go=new GameObject(RootName);go.transform.SetParent(parent,false);
            var life=go.AddComponent<CampusWildlife>();
            life.Initialize();
            if (includeDistricts) life.InitializeDistrictFlights();
            return life;
        }
        private void Initialize()
        {
            var foliage=new CampusMeshDraft();var flowers=new CampusMeshDraft();var hearts=new CampusMeshDraft();
            var chalk=new CampusMeshDraft();var grit=new CampusMeshDraft();
            Vector3 garden=AcademyWorld.PetRestGardenPosition;
            for(int i=0;i<24;i++)
            {
                float a=i*2.39996f,r=2.5f+(i%4)*.23f;
                Vector3 at=garden+new Vector3(Mathf.Sin(a)*r,.055f,Mathf.Cos(a)*r);
                // Keep the station's front approach and its stepping path visually open.
                if(at.z>.5f&&at.z<3&&at.x<garden.x+1.2f)continue;
                float h=.24f+(i%3)*.10f;
                foliage.Stem(at,h,.014f);
                foliage.Leaf(at+Vector3.up*h*.45f,new Vector3(.23f,h*.3f,.06f),.07f);
                foliage.Leaf(at+Vector3.up*h*.55f,new Vector3(-.20f,h*.2f,-.08f),.065f);
                flowers.Flower(at+Vector3.up*h,.09f,a);hearts.Fan(at+Vector3.up*(h+.004f),.032f,1,i);
            }
            Vector3 play=new Vector3(11.3f,.125f,3.7f);
            for(int i=0;i<48;i++)
            {
                float a=i*Mathf.PI/24,b=(i+.66f)*Mathf.PI/24;
                chalk.Quad(play+new Vector3(Mathf.Sin(a)*1.65f,0,Mathf.Cos(a)*1.65f),play+new Vector3(Mathf.Sin(a)*1.70f,0,Mathf.Cos(a)*1.70f),
                    play+new Vector3(Mathf.Sin(b)*1.70f,0,Mathf.Cos(b)*1.70f),play+new Vector3(Mathf.Sin(b)*1.65f,0,Mathf.Cos(b)*1.65f),true);
            }
            for(int i=0;i<7;i++)
            {
                Vector3 at=new Vector3(8.2f+i*.72f,.127f,1.1f+Mathf.Sin(i*.8f)*.22f);
                chalk.Fan(at,.11f,.8f,i);
                for(int toe=0;toe<3;toe++)chalk.Fan(at+new Vector3((toe-1)*.085f,0,.14f),.035f,.9f,toe);
            }
            for(int i=0;i<22;i++)
            {
                float a=i*.72f;
                Vector3 at=garden+new Vector3(Mathf.Sin(a)*3.0f,.05f,Mathf.Cos(a)*3.0f);
                grit.Rock(at,new Vector3(.06f+(i%3)*.025f,.025f,.08f),a);
            }
            Render("Meadow / articulated leaves",foliage.ToMesh("pet meadow leaves"),new Color(.26f,.49f,.32f));
            Render("Meadow / late summer flowers",flowers.ToMesh("pet meadow petals"),new Color(.84f,.42f,.36f));
            Render("Meadow / flower centres",hearts.ToMesh("pet meadow centres"),new Color(.88f,.79f,.53f));
            Render("Pet play circle / chalk paw trail",chalk.ToMesh("play circle and paw prints"),new Color(.80f,.80f,.67f));
            Render("Meadow / small weathered stones",grit.ToMesh("pet meadow grit"),new Color(.48f,.49f,.43f));
            birdCount=Application.isMobilePlatform||Application.platform==RuntimePlatform.WebGLPlayer?3:5;
            birds = new WildlifeMesh("Courtyard swallows", birdCount * 32);
            butterflies = new WildlifeMesh("Garden butterflies", ButterflyCount * 28);
            highlights = new WildlifeMesh("Feather and wing details", birdCount * 8 + ButterflyCount * 4);
            birdRenderer = Render("Flying swallows", birds.Mesh, new Color(.15f,.25f,.32f));
            butterflyRenderer = Render("Meadow butterflies", butterflies.Mesh, new Color(.95f,.55f,.20f));
            highlightRenderer = Render("Wildlife wing and beak markings", highlights.Mesh, new Color(.98f,.84f,.56f));
            DrawPose();
        }
        private MeshRenderer Render(string name,Mesh mesh,Color color)
        {
            owned.Add(mesh);var node=new GameObject(name,typeof(MeshFilter),typeof(MeshRenderer));node.transform.SetParent(transform,false);
            node.GetComponent<MeshFilter>().sharedMesh=mesh;var renderer=node.GetComponent<MeshRenderer>();
            renderer.sharedMaterial=LumenMaterials.Get("wildlife-"+name,color,0,.38f);
            renderer.shadowCastingMode=ShadowCastingMode.Off;renderer.receiveShadows=false;
            renderer.lightProbeUsage=LightProbeUsage.Off;renderer.reflectionProbeUsage=ReflectionProbeUsage.Off;
            return renderer;
        }
        private void LateUpdate()
        {
            if(!view&&Time.unscaledTime>=nextCamera){view=Camera.main;nextCamera=Time.unscaledTime+1;}
            Advance(Time.deltaTime,view?view.transform.position:(Vector3?)null);
        }
        public void Advance(float dt,Vector3? cameraPosition=null)
        {
            if (!float.IsFinite(dt) || dt <= 0 || birds == null) return;
            bool moving = !WorldAnimation.Frozen;
            if (moving) clock = (clock + dt) % FlightCycleSeconds;
            AdvanceDistrictFlights(cameraPosition, moving);
            if (!moving) return;
            float range = visible ? 80 : 70;
            bool near = !cameraPosition.HasValue || (cameraPosition.Value - transform.position).sqrMagnitude < range * range;
            if (near != visible)
                birdRenderer.enabled = butterflyRenderer.enabled = highlightRenderer.enabled = visible = near;
            if (visible) DrawPose();
        }

        private void DrawPose()
        {
            // All frequencies are integral turns per cycle, including the local wing and bank motion.
            float time = (float)(clock / FlightCycleSeconds * Tau);
            birds.Begin();
            butterflies.Begin();
            highlights.Begin();
            DrawBirds(time);
            DrawButterflies(time);
            birds.Upload();
            butterflies.Upload();
            highlights.Upload();
        }

        private void DrawBirds(float time)
        {
            for (int i = 0; i < birdCount; i++)
            {
                float orbitTurns = i == 1 ? -4 : 5 + i % 2;
                float orbit = time * orbitTurns + i * Tau / birdCount;
                float drift = time * 2 + i * 1.4f;
                float rise = time * 7 + i * 1.1f;
                float radius = 10.4f + i * .62f, depth = 8.7f + i * .27f;
                float drive = Mathf.SmoothStep(0, 1, (Mathf.Cos(time * (30 + i % 2 * 4) + i * 1.37f) + .35f) / .72f);
                float beat = time * (440 + i * 12) + i * 1.83f;
                float stroke = Mathf.Sin(beat);
                float shoulder = Mathf.Lerp(8 + Mathf.Sin(orbit * 2) * 5, 6 + stroke * 43 + Mathf.Sin(beat * 2) * 6, drive);
                float wrist = Mathf.Lerp(-5, Mathf.Sin(beat - .70f) * 25 - 7, drive);
                var centre = new Vector3(Mathf.Sin(orbit) * radius + Mathf.Sin(drift) * 1.3f,
                    5.1f + i * .19f + Mathf.Sin(rise) * .53f + Mathf.Sin(orbit * 2) * .18f + stroke * drive * .028f,
                    -2 + Mathf.Cos(orbit) * depth + Mathf.Cos(drift) * .8f);
                var heading = new Vector3(Mathf.Cos(orbit) * radius * orbitTurns + Mathf.Cos(drift) * 2.6f,
                    Mathf.Cos(rise) * 3.71f + Mathf.Cos(orbit * 2) * orbitTurns * .36f,
                    -Mathf.Sin(orbit) * depth * orbitTurns - Mathf.Sin(drift) * 1.6f);
                float bank = -Mathf.Sign(orbitTurns) * (15 + Mathf.Sin(orbit + drift) * 9) + drive * stroke * 2;
                var pose = new FlightPose(centre, Quaternion.LookRotation(heading) * Quaternion.Euler(0, 0, bank),
                    i % 3 == 1 ? 1.09f : .91f + i * .028f);

                DrawSwallow(birds, highlights, pose, bank, shoulder, wrist, drive, i % 3 == 1);
            }
        }

        private static void DrawSwallow(WildlifeMesh silhouette, WildlifeMesh marks, FlightPose pose,
            float bank, float shoulder, float wrist, float drive, bool broadWing)
        {
            var face = pose.At(0, .022f, .294f);
            var tail = pose.At(0, -.005f, -.29f);
            var top = pose.At(0, .124f, .025f);
            var bottom = pose.At(0, -.098f, -.035f);
            var left = pose.At(-.105f, -.005f, .025f);
            var right = pose.At(.105f, -.005f, .025f);
            silhouette.Body(face, tail, top, bottom, left, right);

            var beak = pose.At(0, .009f, .375f);
            var beakTop = pose.At(0, .049f, .281f);
            var beakBottom = pose.At(0, -.023f, .276f);
            var beakLeft = pose.At(-.048f, .004f, .275f);
            var beakRight = pose.At(.048f, .004f, .275f);
            marks.Tri(beak, beakTop, beakLeft);
            marks.Tri(beak, beakRight, beakTop);
            marks.Tri(beak, beakBottom, beakRight);
            marks.Tri(beak, beakLeft, beakBottom);

            for (int side = -1; side <= 1; side += 2)
            {
                silhouette.TwoSided(tail, pose.At(side * (.16f + drive * .025f), -.01f, -.51f), pose.At(0, -.012f, -.379f));
                marks.TwoSided(pose.At(side * .017f, -.011f, .287f), pose.At(side * .066f, -.027f, .139f),
                    pose.At(side * .017f, -.075f, .075f));
                DrawBirdWing(silhouette, pose, side, shoulder + side * bank * .10f, wrist, broadWing);
            }
        }

        private static void DrawBirdWing(WildlifeMesh silhouette, FlightPose pose, int side, float shoulder, float wrist, bool broadWing)
        {
            var root = pose.At(side * .072f, .018f, .075f);
            Quaternion upper = pose.Rotation * Quaternion.AngleAxis(side * shoulder, Vector3.forward);
            Vector3 elbow = root + upper * new Vector3(side * .345f, .014f, -.105f) * pose.Scale;
            var inner = new FlightPose(root, upper, pose.Scale);
            var outer = new FlightPose(elbow, upper * Quaternion.AngleAxis(side * wrist, Vector3.forward), pose.Scale);
            var elbowLead = outer.At(0, 0, .095f);
            var elbowTrail = outer.At(0, 0, -.123f);
            silhouette.Quad(inner.At(0, 0, .060f), elbowLead, elbowTrail, inner.At(0, -.016f, -.202f));
            var tip = outer.At(side * (broadWing ? .51f : .45f), .014f, -.137f);
            var finger = outer.At(side * .327f, -.016f, broadWing ? -.249f : -.208f);
            var trailing = outer.At(side * .207f, -.012f, -.207f);
            silhouette.TwoSided(elbowLead, tip, finger);
            silhouette.TwoSided(elbowLead, finger, trailing);
            silhouette.TwoSided(elbowLead, trailing, elbowTrail);
        }

        private void DrawButterflies(float time)
        {
            for (int i = 0; i < ButterflyCount; i++)
            {
                float orbit = time * (10 + i % 3) + i * 1.73f;
                float weave = time * (15 + i % 2) + i * .8f;
                float rise = time * 17 + i * 1.11f;
                float radius = 1.27f + i * .18f;
                var centre = AcademyWorld.PetRestGardenPosition + new Vector3(Mathf.Sin(orbit) * radius + Mathf.Sin(weave) * .32f,
                    .83f + Mathf.Sin(rise) * .36f, Mathf.Cos(orbit) * 1.7f + Mathf.Sin(weave * 2) * .37f);
                float orbitSpeed = 10 + i % 3, weaveSpeed = 15 + i % 2;
                var direction = new Vector3(Mathf.Cos(orbit) * radius * orbitSpeed + Mathf.Cos(weave) * .32f * weaveSpeed,
                    Mathf.Cos(rise) * 2.6f, -Mathf.Sin(orbit) * 1.7f * orbitSpeed + Mathf.Cos(weave * 2) * .74f * weaveSpeed);
                float flutter = time * (610 + i * 29) + i * 2.7f;
                float fold = 33 + Mathf.Sin(flutter) * (32 + Mathf.Sin(weave) * 11) + Mathf.Sin(flutter * 2) * 6;
                var pose = new FlightPose(centre, Quaternion.LookRotation(direction) * Quaternion.Euler(0, 0, Mathf.Sin(weave) * 19),
                    .83f + i % 3 * .13f);
                butterflies.Body(pose.At(0, 0, .125f), pose.At(0, 0, -.128f), pose.At(0, .026f, .012f),
                    pose.At(0, -.021f, 0), pose.At(-.022f, 0, .023f), pose.At(.022f, 0, .023f));
                for (int side = -1; side <= 1; side += 2)
                {
                    var wing = new FlightPose(centre, pose.Rotation * Quaternion.AngleAxis(side * (fold + side * 3), Vector3.forward), pose.Scale);
                    var leading = wing.At(side * .022f, .008f, .079f);
                    var middle = wing.At(side * .026f, 0, -.018f);
                    var trailing = wing.At(side * .021f, .006f, -.108f);
                    var foreTip = wing.At(side * .247f, 0, .161f);
                    var split = wing.At(side * .222f, -.010f, -.011f);
                    var hindTip = wing.At(side * .166f, .006f, -.177f);
                    butterflies.Quad(leading, foreTip, split, middle);
                    butterflies.Quad(middle, split, hindTip, trailing);
                    highlights.TwoSided(wing.At(side * .087f, .006f, .045f), wing.At(side * .190f, .007f, .105f),
                        wing.At(side * .172f, .002f, .024f));
                    butterflies.TwoSided(pose.At(side * .007f, .009f, .090f), pose.At(side * .017f, .006f, .111f),
                        pose.At(side * .054f, .042f + Mathf.Sin(weave + side) * .008f, .182f));
                }
            }
        }

        private readonly struct FlightPose
        {
            private readonly Vector3 origin;
            public readonly Quaternion Rotation;
            public readonly float Scale;

            public FlightPose(Vector3 origin, Quaternion rotation, float scale)
            {
                this.origin = origin;
                Rotation = rotation;
                Scale = scale;
            }

            public Vector3 At(float x, float y, float z) => origin + Rotation * new Vector3(x * Scale, y * Scale, z * Scale);
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct WildlifeVertex
        {
            public Vector3 Position, Normal;
            public WildlifeVertex(Vector3 position, Vector3 normal) { Position = position; Normal = normal; }
        }

        private sealed class WildlifeMesh
        {
            private const MeshUpdateFlags UploadFlags = MeshUpdateFlags.DontRecalculateBounds | MeshUpdateFlags.DontValidateIndices;
            private readonly WildlifeVertex[] vertices;
            private int cursor;
            public Mesh Mesh { get; }

            public WildlifeMesh(string name, int triangles, Bounds? bounds = null)
            {
                Mesh = new Mesh { name = "Numerion / " + name };
                Mesh.MarkDynamic();
                vertices = new WildlifeVertex[triangles * 3];
                Mesh.SetVertexBufferParams(vertices.Length, new VertexAttributeDescriptor(VertexAttribute.Position),
                    new VertexAttributeDescriptor(VertexAttribute.Normal));
                var indices = new int[vertices.Length];
                for (int i = 0; i < indices.Length; i++) indices[i] = i;
                Mesh.subMeshCount = 1;
                Mesh.SetIndices(indices, MeshTopology.Triangles, 0, false);
                Mesh.bounds = bounds ?? new Bounds(new Vector3(0, 4, 0), new Vector3(40, 12, 40));
            }

            public void Begin() => cursor = 0;

            public void Upload() => Mesh.SetVertexBufferData(vertices, 0, 0, cursor, 0, UploadFlags);

            public void Tri(Vector3 a, Vector3 b, Vector3 c) => Face(a, b, c, Vector3.Cross(b - a, c - a).normalized);

            public void TwoSided(Vector3 a, Vector3 b, Vector3 c)
            {
                Vector3 normal = Vector3.Cross(b - a, c - a).normalized;
                Face(a, b, c, normal);
                Face(a, c, b, -normal);
            }

            public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d)
            {
                TwoSided(a, b, c);
                TwoSided(a, c, d);
            }

            public void Body(Vector3 front, Vector3 back, Vector3 top, Vector3 bottom, Vector3 left, Vector3 right)
            {
                Tri(front, top, left); Tri(front, left, bottom);
                Tri(front, bottom, right); Tri(front, right, top);
                Tri(back, left, top); Tri(back, bottom, left);
                Tri(back, right, bottom); Tri(back, top, right);
            }

            private void Face(Vector3 a, Vector3 b, Vector3 c, Vector3 normal)
            {
                vertices[cursor++] = new WildlifeVertex(a, normal);
                vertices[cursor++] = new WildlifeVertex(b, normal);
                vertices[cursor++] = new WildlifeVertex(c, normal);
            }
        }

        private void OnDestroy()
        {
            foreach(var mesh in owned)if(mesh){if(Application.isPlaying)Destroy(mesh);else DestroyImmediate(mesh);}
            owned.Clear();
        }
    }
}
