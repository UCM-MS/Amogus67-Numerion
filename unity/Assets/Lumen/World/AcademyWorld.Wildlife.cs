using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Lumen.World
{
    public static partial class AcademyWorld
    {
        private sealed partial class Builder
        {
            private void AcademyWildlife() { if(!headless) CampusWildlife.Attach(root); }
        }
    }

    /// <summary>Small original wildlife meshes, a flower meadow and pet play markings. No physics or lights.</summary>
    public sealed class CampusWildlife : MonoBehaviour
    {
        public const string RootName="Numerion / meadow life";
        public const int MaximumRenderers=8;
        private readonly List<Mesh> owned=new List<Mesh>(8);
        private Mesh birds,butterflies;
        private MeshRenderer birdRenderer,butterflyRenderer;
        private Vector3[] birdVertices,birdNormals,butterflyVertices,butterflyNormals;
        private Camera view;
        private float clock,nextMesh,nextCamera;
        private int birdCount;
        public float Phase=>clock;
        public int BirdCount=>birdCount;
        public int ButterflyCount=>6;
        public Mesh BirdMesh=>birds;
        public Mesh ButterflyMesh=>butterflies;

        public static CampusWildlife Attach(Transform parent)
        {
            if(!parent)throw new ArgumentNullException(nameof(parent));
            var go=new GameObject(RootName);go.transform.SetParent(parent,false);
            var life=go.AddComponent<CampusWildlife>();life.Initialize();return life;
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
            Render("Meadow / articulated leaves",foliage.ToMesh("pet meadow leaves"),new Color(.27f,.40f,.29f));
            Render("Meadow / late summer flowers",flowers.ToMesh("pet meadow petals"),new Color(.72f,.55f,.36f));
            Render("Meadow / flower centres",hearts.ToMesh("pet meadow centres"),new Color(.88f,.79f,.53f));
            Render("Pet play circle / chalk paw trail",chalk.ToMesh("play circle and paw prints"),new Color(.80f,.80f,.67f));
            Render("Meadow / small weathered stones",grit.ToMesh("pet meadow grit"),new Color(.48f,.49f,.43f));
            birdCount=Application.isMobilePlatform||Application.platform==RuntimePlatform.WebGLPlayer?3:5;
            birds=MovingMesh("Courtyard swallows",birdCount*30,out birdVertices,out birdNormals);
            butterflies=MovingMesh("Garden butterflies",ButterflyCount*24,out butterflyVertices,out butterflyNormals);
            birdRenderer=Render("Flying swallows",birds,new Color(.20f,.27f,.27f));
            butterflyRenderer=Render("Meadow butterflies",butterflies,new Color(.85f,.69f,.40f));
            DrawBirds();DrawButterflies();
        }
        private Mesh MovingMesh(string name,int count,out Vector3[] vertices,out Vector3[] normals)
        {
            var mesh=new Mesh{name="Numerion / "+name};mesh.MarkDynamic();vertices=new Vector3[count];normals=new Vector3[count];
            int[] indices=new int[count];for(int i=0;i<count;i++)indices[i]=i;
            mesh.vertices=vertices;mesh.triangles=indices;mesh.bounds=new Bounds(new Vector3(0,4,0),new Vector3(40,12,40));return mesh;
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
        private void Update()
        {
            if(!view&&Time.unscaledTime>=nextCamera){view=Camera.main;nextCamera=Time.unscaledTime+1;}
            Advance(Time.deltaTime,view?view.transform.position:(Vector3?)null);
        }
        public void Advance(float dt,Vector3? cameraPosition=null)
        {
            if(WorldAnimation.Frozen||!float.IsFinite(dt)||dt<=0||!birds||!butterflies)return;
            clock=Mathf.Repeat(clock+Mathf.Min(dt,.1f),Mathf.PI*20);
            bool near=!cameraPosition.HasValue||(cameraPosition.Value-transform.position).sqrMagnitude<75*75;
            birdRenderer.enabled=butterflyRenderer.enabled=near;
            if(!near||clock<nextMesh&&nextMesh-clock<.2f)return;
            nextMesh=clock+.05f;DrawBirds();DrawButterflies();
        }
        private void DrawBirds()
        {
            int v=0;
            for(int i=0;i<birdCount;i++)
            {
                float a=clock*.3f+i*Mathf.PI*2/birdCount;
                Vector3 centre=new Vector3(Mathf.Sin(a)*11,5.4f+Mathf.Sin(clock*.4f+i)*.65f,-2+Mathf.Cos(a)*9);
                Quaternion direction=Quaternion.LookRotation(new Vector3(Mathf.Cos(a),0,-Mathf.Sin(a)));
                Vector3 nose=centre+direction*new Vector3(0,0,.22f),tail=centre+direction*new Vector3(0,0,-.26f),top=centre+Vector3.up*.09f;
                Vector3 left=centre+direction*new Vector3(-.075f,-.02f,0),right=centre+direction*new Vector3(.075f,-.02f,0);
                Tri(birdVertices,birdNormals,ref v,nose,left,top);Tri(birdVertices,birdNormals,ref v,nose,top,right);
                Tri(birdVertices,birdNormals,ref v,left,tail,top);Tri(birdVertices,birdNormals,ref v,top,tail,right);
                Vector3 fork=tail-direction*Vector3.forward*.12f;
                Tri(birdVertices,birdNormals,ref v,tail,fork-direction*Vector3.right*.13f,fork+direction*Vector3.right*.13f);
                Tri(birdVertices,birdNormals,ref v,tail,fork+direction*Vector3.right*.13f,fork-direction*Vector3.right*.13f);
                float flap=Mathf.Sin(clock*8+i)*.24f;
                for(int side=-1;side<=1;side+=2)
                {
                    Vector3 tip=centre+direction*new Vector3(side*.61f,flap,-.12f);
                    Tri(birdVertices,birdNormals,ref v,nose,tip,tail);Tri(birdVertices,birdNormals,ref v,tail,tip,nose);
                }
            }
            birds.vertices=birdVertices;birds.normals=birdNormals;
        }
        private void DrawButterflies()
        {
            int v=0;
            for(int i=0;i<ButterflyCount;i++)
            {
                float a=clock*.6f+i*1.7f;
                Vector3 centre=AcademyWorld.PetRestGardenPosition+new Vector3(Mathf.Sin(a)*(1.5f+i*.18f),.65f+Mathf.Sin(clock*.8f+i)*.26f,Mathf.Cos(a*.5f)*2.1f);
                float flap=.25f+Mathf.Sin(clock*12+i)*.65f;
                for(int side=-1;side<=1;side+=2)
                {
                    Vector3 wing=new Vector3(side*.17f,Mathf.Abs(flap)*.16f,0);
                    Vector3 a0=centre+Vector3.forward*.08f,b=centre+wing+Vector3.forward*.13f,c=centre+wing*.8f-Vector3.forward*.12f,d=centre-Vector3.forward*.04f;
                    Tri(butterflyVertices,butterflyNormals,ref v,a0,b,c);Tri(butterflyVertices,butterflyNormals,ref v,a0,c,d);
                    Tri(butterflyVertices,butterflyNormals,ref v,c,b,a0);Tri(butterflyVertices,butterflyNormals,ref v,d,c,a0);
                }
            }
            butterflies.vertices=butterflyVertices;butterflies.normals=butterflyNormals;
        }
        private static void Tri(Vector3[] vertices,Vector3[] normals,ref int cursor,Vector3 a,Vector3 b,Vector3 c)
        {
            Vector3 n=Vector3.Cross(b-a,c-a).normalized;
            vertices[cursor]=a;normals[cursor++]=n;vertices[cursor]=b;normals[cursor++]=n;vertices[cursor]=c;normals[cursor++]=n;
        }
        private void OnDestroy()
        {
            foreach(var mesh in owned)if(mesh){if(Application.isPlaying)Destroy(mesh);else DestroyImmediate(mesh);}
            owned.Clear();
        }
    }
}
