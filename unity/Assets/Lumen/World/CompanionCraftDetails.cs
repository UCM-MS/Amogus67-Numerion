using System.Collections.Generic;
using UnityEngine;

namespace Lumen.World
{
    /// <summary>Shared, bounded surface geometry. Fine lines are merged per moving attachment, never spawned during animation.</summary>
    public static class CompanionCraftDetails
    {
        private static readonly Dictionary<int,Mesh> meshes=new Dictionary<int,Mesh>();
        private static readonly Color Ink=new Color(.16f,.22f,.27f),Bone=new Color(.82f,.77f,.59f),Brass=new Color(.70f,.53f,.29f);
        private static readonly string[] Feet={"Fox dark paw","Robot track foot","Owl foot","","Dragon paw","Guardian hoof","Turtle broad foot","","Beetle six foot pads","Rabbit hind paw"};

        public static void Add(Transform visual,int style)
        {
            if(!visual||style<1||style>10)return;
            // Capture only authored parts: details cannot recursively decorate themselves.
            var parts=visual.GetComponentsInChildren<Transform>(true);
            foreach(var part in parts)
            {
                if(part.name=="Companion eye"||part.name=="Owl pupil")
                    Attach("Companion crafted iris",part,Shared(1,Iris),style==2||style==9?new Color(.19f,.55f,.61f):Brass);
                if(Feet[style-1].Length>0&&part.name==Feet[style-1])
                {
                    if(style==1||style==3||style==5||style==7||style==10)
                    {
                        var filter=part.GetComponent<MeshFilter>();float height=filter.sharedMesh.bounds.size.y;
                        filter.sharedMesh=AvatarCraftDetails.PawMesh;var size=part.localScale;size.y*=height;part.localScale=size;
                    }
                    else if(style==6)part.GetComponent<MeshFilter>().sharedMesh=AvatarCraftDetails.ClovenHoofMesh;
                    Attach("Companion crafted toe seams",part,Shared(style==6?3:style==2?4:2,()=>Toes(style==6,style==2)),style==6?Bone:Ink);
                }
                if(part.name=="Owl wing"||part.name=="Dragon wing membrane"||part.name=="Manta swept wing"||part.name=="Beetle wing casing")
                {
                    bool diamond=style==5||style==8;
                    Attach("Companion crafted wing inlay",part,Shared(diamond?6:5,()=>Wing(diamond)),style==3?Bone:Brass);
                }
            }
            Transform face=style==7?visual.Find("Turtle head pivot"):visual;
            Vector3 at=style==1?new Vector3(0,.075f,.585f):style==2?new Vector3(0,.205f,.400f):style==3?new Vector3(0,.065f,.416f)
                :style==4?new Vector3(0,-.145f,.363f):style==5?new Vector3(0,.225f,.678f):style==6?new Vector3(0,.035f,.642f)
                :style==7?new Vector3(0,-.025f,.248f):style==8?new Vector3(0,-.005f,.394f):style==9?new Vector3(0,-.035f,.555f):new Vector3(0,.125f,.459f);
            var mouth=new GameObject("Companion crafted mouth pivot").transform;mouth.SetParent(face,false);mouth.localPosition=at;
            Attach("Companion crafted mouth line",mouth,Shared(20+style,()=>Mouth(style)),style==2?new Color(.19f,.55f,.61f):Ink);
            Attach("Companion crafted body inlays",visual,Shared(40+style,()=>Body(style)),style==2||style==5||style==9||style==10?Brass:Bone);
        }

        private static Mesh Shared(int key,System.Func<Mesh> build)
        {
            if(!meshes.TryGetValue(key,out var mesh)||!mesh){mesh=build();meshes[key]=mesh;}
            return mesh;
        }
        private static Transform Attach(string name,Transform parent,Mesh mesh,Color tint)
        {
            var part=new GameObject(name).transform;part.SetParent(parent,false);
            part.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
            var renderer=part.gameObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterial=LumenMaterials.Get("companion-craft-"+ColorUtility.ToHtmlStringRGB(tint),tint,.18f,.42f);
            // Thin surface seams need surface shading, never their own noisy shadow-map geometry.
            renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            return part;
        }
        private static Mesh Iris()
        {
            var d=new CampusMeshDraft();
            // Inset lower iris follows its existing eye, including its blink and head aim.
            Arc(d,new Vector3(0,.025f,.51f),.29f,.34f,-155,-25,7,.036f);
            return d.ToMesh("shared inset companion iris");
        }
        private static Mesh Toes(bool hoof,bool track)
        {
            var d=new CampusMeshDraft();
            if(hoof)for(int side=-1;side<=1;side+=2)Stroke(d,new Vector3(side*.08f,.20f,.491f),new Vector3(side*.43f,.20f,.491f),.012f);
            else if(track)
            {
                for(int i=-1;i<=1;i++)Stroke(d,new Vector3(-.39f,i*.22f,.512f),new Vector3(.39f,i*.22f,.512f),.025f);
            }
            else
            {
                for(int side=-1;side<=1;side+=2)
                {
                    Vector3 a=new Vector3(side*.16f,.025f,.481f),b=new Vector3(side*.17f,.12f,.412f);
                    Stroke(d,a,b,.021f);
                }
            }
            return d.ToMesh(hoof?"shared cloven hoof seam":track?"shared track tread etching":"shared articulated toe etching");
        }
        private static Mesh Wing(bool diamond)
        {
            var d=new CampusMeshDraft();
            for(int rib=-1;rib<=1;rib++)
            {
                Vector3 from=new Vector3(-.23f,-.22f,0),to=new Vector3(rib*.14f,.30f-Mathf.Abs(rib)*.12f,0);
                for(int i=0;i<4;i++)
                {
                    Vector3 a=Vector3.Lerp(from,to,i/4f),b=Vector3.Lerp(from,to,(i+1)/4f);
                    a.z=Surface(a,diamond);b.z=Surface(b,diamond);Stroke(d,a,b,.010f);
                }
            }
            return d.ToMesh(diamond?"shared faceted wing veins":"shared curved feather and carapace inlays");
        }
        private static float Surface(Vector3 p,bool diamond)=>diamond?.5f-Mathf.Abs(p.x)-Mathf.Abs(p.y)+.012f
            :.5f*Mathf.Sqrt(Mathf.Max(0,1-4*(p.x*p.x+p.y*p.y)))+.012f;

        private static Mesh Mouth(int style)
        {
            var d=new CampusMeshDraft();float width=style==6?.22f:style==1||style==5?.18f:style==2?.19f:style==3?.055f:style==7?.15f:style==9?.11f:.13f;
            if(style==2)
            {
                Stroke(d,new Vector3(-width*.5f,.009f,0),new Vector3(-width*.35f,-.008f,0),.0055f);
                Stroke(d,new Vector3(-width*.35f,-.008f,0),new Vector3(width*.35f,-.008f,0),.0055f);
                Stroke(d,new Vector3(width*.35f,-.008f,0),new Vector3(width*.5f,.009f,0),.0055f);
            }
            else
            {
                for(int i=0;i<8;i++)
                {
                    float x=i/8f-.5f,next=(i+1)/8f-.5f;
                    Stroke(d,new Vector3(x*width,x*x*.09f-.009f,-x*x*.05f),new Vector3(next*width,next*next*.09f-.009f,-next*next*.05f),style==3?.0035f:.005f);
                }
                if(style==1||style==6||style==10)Stroke(d,new Vector3(0,.014f,0),new Vector3(0,-.009f,0),.004f);
            }
            return d.ToMesh("species "+style+" sculpted mouth");
        }

        private static Mesh Body(int style)
        {
            var d=new CampusMeshDraft();
            if(style==1)
            {
                for(int i=-1;i<=1;i++)Stroke(d,new Vector3(.356f,-.11f+i*.055f,-.20f),new Vector3(.356f,-.11f+i*.055f,-.02f),.005f);
                Stroke(d,new Vector3(.356f,-.15f,-.20f),new Vector3(.356f,.065f,-.20f),.005f);
            }
            else if(style==2)
            {
                for(int side=-1;side<=1;side+=2)
                {
                    Stroke(d,new Vector3(side*.22f,-.22f,.247f),new Vector3(side*.22f,.10f,.247f),.006f);
                    Stroke(d,new Vector3(side*.22f,.10f,.247f),new Vector3(side*.13f,.10f,.247f),.006f);
                }
            }
            else if(style==3||style==5)
            {
                for(int row=0;row<3;row++)
                {
                    float y=.025f-row*.075f,z=style==3?.326f:.283f;
                    float width=style==3?.085f:.10f;
                    Stroke(d,new Vector3(-width,y,z),new Vector3(0,y-.035f,z+.008f),.006f);
                    Stroke(d,new Vector3(0,y-.035f,z+.008f),new Vector3(width,y,z),.006f);
                }
            }
            else if(style==4)
            {
                GelBubble(d,new Vector2(.29f,-.15f),new Vector2(.026f,.038f),20,250,6,.004f);
                GelBubble(d,new Vector2(-.28f,-.19f),new Vector2(.018f,.025f),-70,150,5,.0035f);
            }
            else if(style==6)
            {
                for(int side=-1;side<=1;side+=2)
                {
                    Stroke(d,new Vector3(side*.29f,-.18f,.263f),new Vector3(side*.29f,.15f,.263f),.006f);
                    Stroke(d,new Vector3(side*.29f,.15f,.263f),new Vector3(side*.16f,.15f,.263f),.006f);
                }
            }
            else if(style==7)
            {
                for(int i=0;i<6;i++)
                {
                    float a=i*Mathf.PI/3,b=(i+1)*Mathf.PI/3;
                    Vector3 p=ShellPoint(a,.19f),q=ShellPoint(b,.19f);Stroke(d,p,q,.005f);Stroke(d,p,ShellPoint(a,.31f),.005f);
                }
            }
            else if(style==8)
            {
                for(int side=-1;side<=1;side+=2)Stroke(d,new Vector3(side*.08f,.13f,.10f),new Vector3(side*.18f,.10f,-.16f),.006f);
            }
            else if(style==9)
            {
                for(int side=-1;side<=1;side+=2)
                    for(int i=0;i<3;i++)Stroke(d,new Vector3(side*.22f,-.02f,.15f-i*.12f),new Vector3(side*.30f,-.02f,.15f-i*.12f),.006f);
            }
            else
            {
                for(int side=-1;side<=1;side+=2)
                {
                    Stroke(d,new Vector3(side*.15f,-.055f,-.430f),new Vector3(side*.15f,.175f,-.430f),.005f);
                    Stroke(d,new Vector3(side*.15f,.175f,-.430f),new Vector3(side*.065f,.175f,-.430f),.005f);
                }
                Stroke(d,new Vector3(-.15f,-.055f,-.430f),new Vector3(.15f,-.055f,-.430f),.005f);
            }
            return d.ToMesh("species "+style+" merged crafted surface inlays");
        }
        private static Vector3 ShellPoint(float angle,float radius)
        {
            float x=Mathf.Cos(angle)*radius,z=Mathf.Sin(angle)*radius;
            float y=.02f+.27f*Mathf.Sqrt(Mathf.Max(0,1-(x*x/(.38f*.38f)+z*z/(.39f*.39f))));
            return new Vector3(x,y+.007f,z-.06f);
        }
        private static void GelBubble(CampusMeshDraft d,Vector2 center,Vector2 size,float start,float end,int segments,float radius)
        {
            for(int i=0;i<segments;i++)
            {
                float a=Mathf.Lerp(start,end,i/(float)segments)*Mathf.Deg2Rad,b=Mathf.Lerp(start,end,(i+1)/(float)segments)*Mathf.Deg2Rad;
                Vector2 p=center+new Vector2(Mathf.Cos(a)*size.x,Mathf.Sin(a)*size.y),q=center+new Vector2(Mathf.Cos(b)*size.x,Mathf.Sin(b)*size.y);
                Stroke(d,GelSurface(p),GelSurface(q),radius);
            }
        }
        private static Vector3 GelSurface(Vector2 p)=>new Vector3(p.x,p.y,.36f*Mathf.Sqrt(Mathf.Max(0,1-p.x*p.x/(.39f*.39f)-(p.y+.10f)*(p.y+.10f)/(.30f*.30f)))+.004f);
        private static void Arc(CampusMeshDraft d,Vector3 center,float width,float height,float start,float end,int segments,float radius)
        {
            for(int i=0;i<segments;i++)
            {
                float a=Mathf.Lerp(start,end,i/(float)segments)*Mathf.Deg2Rad,b=Mathf.Lerp(start,end,(i+1)/(float)segments)*Mathf.Deg2Rad;
                Stroke(d,center+new Vector3(Mathf.Cos(a)*width,Mathf.Sin(a)*height,0),center+new Vector3(Mathf.Cos(b)*width,Mathf.Sin(b)*height,0),radius);
            }
        }
        private static void Stroke(CampusMeshDraft d,Vector3 a,Vector3 b,float radius)
        {
            Vector3 axis=(b-a).normalized,u=Vector3.Cross(axis,Mathf.Abs(axis.y)>.9f?Vector3.right:Vector3.up).normalized*radius,v=Vector3.Cross(axis,u);
            for(int side=0;side<5;side++)
            {
                float from=side*Mathf.PI*2/5,to=(side+1)*Mathf.PI*2/5;
                Vector3 p=u*Mathf.Cos(from)+v*Mathf.Sin(from),q=u*Mathf.Cos(to)+v*Mathf.Sin(to);
                d.Quad(a+p,a+q,b+q,b+p);d.Triangle(a,a+q,a+p);d.Triangle(b,b+p,b+q);
            }
        }
    }
}
