using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Lumen.World
{
    /// <summary>Original cloud layers, cliff vegetation and bounded water/leaf motion; physics stays unchanged.</summary>
    public sealed class CampusAtmosphere : MonoBehaviour
    {
        public const int MaximumRenderers=8;
        private readonly List<Mesh> owned=new List<Mesh>(8);
        private Mesh fallingWater,leaves;
        private Vector3[] waterVertices,waterNormals,leafVertices,leafNormals;
        private MeshRenderer waterRenderer,leafRenderer;
        private Transform clouds;
        private Camera view;
        private float clock,nextMesh,nextCamera;
        public float Phase=>clock;
        public Mesh WaterMesh=>fallingWater;
        public Mesh LeafMesh=>leaves;
        public Transform CloudLayer=>clouds;
        public static CampusAtmosphere Attach(Transform parent)
        {
            if(!parent)throw new ArgumentNullException(nameof(parent));
            var go=new GameObject("Numerion / sky and seasons");go.transform.SetParent(parent,false);
            var atmosphere=go.AddComponent<CampusAtmosphere>();atmosphere.Initialize();return atmosphere;
        }
        private void Initialize()
        {
            var foliage=new CampusMeshDraft();var gold=new CampusMeshDraft();var stems=new CampusMeshDraft();
            for(int area=0;area<7;area++)
            {
                Vector3 center=area==0?Vector3.zero:AcademyWorld.SectionPositions[area-1];
                for(int bed=0;bed<3;bed++)
                {
                    float angle=(bed*120+area*31+18)*Mathf.Deg2Rad;
                    float radius=area==0?17.4f:14.0f;
                    Vector3 at=center+new Vector3(Mathf.Sin(angle)*radius,.09f,Mathf.Cos(angle)*radius);
                    if(area>0&&Vector3.Dot((at-center).normalized,-center.normalized)>.85f)continue;
                    for(int tuft=0;tuft<8;tuft++)
                    {
                        float a=tuft*2.39996f;Vector3 p=at+new Vector3(Mathf.Sin(a)*.65f,0,Mathf.Cos(a)*.5f);
                        float h=.20f+(tuft%4)*.10f;
                        stems.Stem(p,h,.012f);
                        for(int side=-1;side<=1;side+=2)
                            foliage.Leaf(p+Vector3.up*h*.35f,new Vector3(side*.25f,h*.7f,side*.1f),.065f);
                        if(tuft%3==0)gold.Flower(p+Vector3.up*h,.07f,a);
                    }
                    // Trailing plants sit outside the walkable rim, so they cannot obscure a path.
                    Vector3 outside=center+(at-center).normalized*(area==0?20.15f:16.65f)+Vector3.down*.4f;
                    for(int leaf=0;leaf<5;leaf++)
                        foliage.Leaf(outside+Vector3.down*leaf*.22f,new Vector3(.12f,-.32f,.14f),.13f);
                }
            }
            foreach(var crown in transform.parent.GetComponentsInChildren<MeshRenderer>())
            {
                if(crown.name!="Faceted canopy"||new Vector2(crown.bounds.center.x,crown.bounds.center.z).sqrMagnitude>22*22)continue;
                Bounds b=crown.bounds;
                for(int leaf=0;leaf<12;leaf++)
                {
                    float a=leaf*2.39996f;Vector3 radial=new Vector3(Mathf.Sin(a),.12f+(leaf%3)*.14f,Mathf.Cos(a)).normalized;
                    Vector3 at=transform.InverseTransformPoint(b.center+Vector3.Scale(radial,b.extents)*.9f);
                    foliage.Leaf(at,new Vector3(radial.x*.52f,.20f,radial.z*.52f),.16f);
                }
            }
            Render("Cliff gardens / layered foliage",foliage.ToMesh("trailing cliff gardens"),new Color(.25f,.38f,.27f));
            Render("Cliff gardens / ochre seed heads",gold.ToMesh("gold meadow heads"),new Color(.80f,.66f,.38f));
            Render("Cliff gardens / fine stems",stems.ToMesh("fine meadow stems"),new Color(.37f,.42f,.26f));
            clouds=new GameObject("Drifting high cloud layers").transform;clouds.SetParent(transform,false);
            var cloudTop=new CampusMeshDraft();var cloudShade=new CampusMeshDraft();
            var topNormals=new List<Vector3>();var shadeNormals=new List<Vector3>();
            for(int i=0;i<14;i++)
            {
                float a=(i*360f/14+12)*Mathf.Deg2Rad;float r=105+(i%3)*21;
                Vector3 p=new Vector3(Mathf.Sin(a)*r,18+(i%4)*2.3f,Mathf.Cos(a)*r);
                Ellipsoid(cloudShade,p-new Vector3(0,.7f,0),new Vector3(8.5f,1.8f,4.2f),shadeNormals);
                for(int puff=0;puff<3;puff++)
                    Ellipsoid(cloudTop,p+new Vector3((puff-1)*4.8f,puff==1?1.6f:Mathf.Sin(i)*.35f,0),
                        puff==1?new Vector3(6,5,4.8f):new Vector3(5.5f,3.2f+i%2*.4f,4.2f),topNormals);
            }
            var topMesh=cloudTop.ToMesh("sculpted high cloud crowns");topMesh.normals=topNormals.ToArray();
            var shadeMesh=cloudShade.ToMesh("layered cloud undersides");shadeMesh.normals=shadeNormals.ToArray();
            Render("Sky / warm cloud crowns",topMesh,new Color(.94f,.93f,.87f),clouds);
            Render("Sky / blue-grey cloud undersides",shadeMesh,new Color(.78f,.82f,.81f),clouds);
            var horizon=new CampusMeshDraft();
            for(int i=0;i<3;i++)
            {
                float a=(i*120+22)*Mathf.Deg2Rad;Vector3 p=new Vector3(Mathf.Sin(a)*154,-11,Mathf.Cos(a)*154);
                Ellipsoid(horizon,p,new Vector3(16,4,11));
                horizon.Rock(p+Vector3.down*5,new Vector3(10,7,8),a);
                for(int root=0;root<4;root++)
                    horizon.Rock(p+new Vector3((root-1.5f)*5,-6-root%2*2,Mathf.Sin(root)*4),new Vector3(2.3f,6,2.5f),a+root);
            }
            Render("Horizon / weathered archive island shelves",horizon.ToMesh("distant floating archive strata"),new Color(.37f,.49f,.52f));
            fallingWater=Dynamic("Waterfall highlights",6*9*12,out waterVertices,out waterNormals);
            leaves=Dynamic("Drifting garden leaves",18*12,out leafVertices,out leafNormals);
            waterRenderer=Render("Moving falling water / six cliffs",fallingWater,new Color(.76f,.87f,.83f));
            leafRenderer=Render("Sunlit leaves / courtyard",leaves,new Color(.74f,.62f,.34f));
            DrawMotion();
        }
        private static void Ellipsoid(CampusMeshDraft mesh,Vector3 center,Vector3 size,List<Vector3> smoothNormals=null)
        {
            const int rings=5,slices=10;
            Vector3 Point(int r,int s)
            {float a=r*Mathf.PI/rings,b=s*Mathf.PI*2/slices;return center+Vector3.Scale(new Vector3(Mathf.Sin(a)*Mathf.Cos(b),Mathf.Cos(a),Mathf.Sin(a)*Mathf.Sin(b)),size);}
            Vector3 Normal(Vector3 point)
            {Vector3 d=point-center;return new Vector3(d.x/(size.x*size.x),d.y/(size.y*size.y),d.z/(size.z*size.z)).normalized;}
            void Face(Vector3 a,Vector3 b,Vector3 c)
            {mesh.Triangle(a,b,c);if(smoothNormals!=null){smoothNormals.Add(Normal(a));smoothNormals.Add(Normal(b));smoothNormals.Add(Normal(c));}}
            for(int r=0;r<rings;r++)for(int s=0;s<slices;s++)
            {
                if(r>0)Face(Point(r,s),Point(r,s+1),Point(r+1,s));
                if(r<rings-1)Face(Point(r,s+1),Point(r+1,s+1),Point(r+1,s));
            }
        }
        private MeshRenderer Render(string name,Mesh mesh,Color color,Transform parent=null)
        {
            owned.Add(mesh);var item=new GameObject(name,typeof(MeshFilter),typeof(MeshRenderer));item.transform.SetParent(parent?parent:transform,false);
            item.GetComponent<MeshFilter>().sharedMesh=mesh;var renderer=item.GetComponent<MeshRenderer>();
            renderer.sharedMaterial=LumenMaterials.Get("atmosphere-"+name,color,0,.28f);
            renderer.shadowCastingMode=ShadowCastingMode.Off;renderer.receiveShadows=false;
            renderer.lightProbeUsage=LightProbeUsage.Off;renderer.reflectionProbeUsage=ReflectionProbeUsage.Off;return renderer;
        }
        private static Mesh Dynamic(string name,int count,out Vector3[] vertices,out Vector3[] normals)
        {
            vertices=new Vector3[count];normals=new Vector3[count];var indices=new int[count];for(int i=0;i<count;i++)indices[i]=i;
            var mesh=new Mesh{name="Numerion / "+name};mesh.MarkDynamic();mesh.vertices=vertices;mesh.triangles=indices;
            mesh.bounds=new Bounds(Vector3.zero,new Vector3(160,50,160));return mesh;
        }
        private void Update()
        {
            if(!view&&Time.unscaledTime>=nextCamera){view=Camera.main;nextCamera=Time.unscaledTime+1;}
            Advance(Time.deltaTime,view?view.transform.position:(Vector3?)null);
        }
        public void Advance(float dt,Vector3? cameraPosition=null)
        {
            if(WorldAnimation.Frozen||!float.IsFinite(dt)||dt<=0||!fallingWater)return;
            clock=Mathf.Repeat(clock+Mathf.Min(dt,.1f),600);
            bool near=!cameraPosition.HasValue||(cameraPosition.Value-transform.position).sqrMagnitude<150*150;
            waterRenderer.enabled=near;
            leafRenderer.enabled=!cameraPosition.HasValue||(cameraPosition.Value-transform.position).sqrMagnitude<48*48;
            clouds.localRotation=Quaternion.Euler(0,Mathf.Sin(clock*Mathf.PI/300)*2.3f,0);
            if(!near||clock<nextMesh&&nextMesh-clock<.2f)return;
            nextMesh=clock+.05f;DrawMotion();
        }
        private void DrawMotion()
        {
            int v=0;
            for(int area=0;area<6;area++)
            {
                Vector3 outward=AcademyWorld.SectionPositions[area].normalized;
                Vector3 tangent=Vector3.Cross(Vector3.up,outward);
                for(int streak=0;streak<9;streak++)
                {
                    float age=Mathf.Repeat(clock*.65f+streak*.113f+area*.17f,1);
                    Vector3 p=AcademyWorld.SectionPositions[area]+outward*16.20f+Vector3.down*(.7f+age*13.8f)+tangent*((streak%3-1)*.42f);
                    float width=.018f+Mathf.Sin(age*Mathf.PI)*.026f;
                    Vector3 side=tangent*width,down=Vector3.down*(.12f+Mathf.Sin(age*Mathf.PI)*.32f);
                    Triangle(waterVertices,waterNormals,ref v,p-side,p+side,p+down+side);
                    Triangle(waterVertices,waterNormals,ref v,p-side,p+down+side,p+down-side);
                    Triangle(waterVertices,waterNormals,ref v,p+down+side,p+side,p-side);
                    Triangle(waterVertices,waterNormals,ref v,p+down-side,p+down+side,p-side);
                }
            }
            v=0;
            for(int i=0;i<18;i++)
            {
                float a=i*2.39996f;float u=clock*Mathf.PI/15+i;
                Vector3 p=new Vector3(Mathf.Sin(a)*(8+i%4),1.4f+Mathf.Sin(u)*.8f,Mathf.Cos(a)*(7+i%3));
                p+=new Vector3(Mathf.Sin(u*.5f)*.65f,0,Mathf.Cos(u*.5f)*.5f);
                Vector3 side=new Vector3(Mathf.Cos(u),.3f,Mathf.Sin(u))*.065f,tip=new Vector3(.03f,.02f,.10f);
                Triangle(leafVertices,leafNormals,ref v,p-side,p+tip,p+side);Triangle(leafVertices,leafNormals,ref v,p-side,p+side,p-tip);
                Triangle(leafVertices,leafNormals,ref v,p+side,p+tip,p-side);Triangle(leafVertices,leafNormals,ref v,p-tip,p+side,p-side);
            }
            fallingWater.vertices=waterVertices;fallingWater.normals=waterNormals;
            leaves.vertices=leafVertices;leaves.normals=leafNormals;
        }
        private static void Triangle(Vector3[] vertices,Vector3[] normals,ref int n,Vector3 a,Vector3 b,Vector3 c)
        {
            Vector3 normal=Vector3.Cross(b-a,c-a).normalized;
            vertices[n]=a;normals[n++]=normal;vertices[n]=b;normals[n++]=normal;vertices[n]=c;normals[n++]=normal;
        }
        public void Release()
        {
            foreach(var mesh in owned)if(mesh){if(Application.isPlaying)Destroy(mesh);else DestroyImmediate(mesh);}
            owned.Clear();fallingWater=leaves=null;waterVertices=waterNormals=leafVertices=leafNormals=null;
        }
        private void OnDestroy()=>Release();
    }
}
