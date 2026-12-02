using System.Collections.Generic;
using UnityEngine;

namespace Lumen.World
{
    /// <summary>Original shared anatomical and tailored surface meshes. Generated once, reused by world, portraits and network actors.</summary>
    public static class AvatarCraftDetails
    {
        private static readonly Dictionary<int,Mesh> meshes=new Dictionary<int,Mesh>();
        public static Mesh HeadMesh=>Shared(1,BuildHead);
        public static Mesh BootMesh=>Shared(2,BuildBoot);
        public static Mesh SmileMesh=>Shared(3,BuildSmile);
        public static Mesh HandMesh(int side)=>Shared(side<0?4:5,()=>BuildHand(side<0?-1:1));
        public static Mesh HairMesh(int style)=>Shared(10+Mathf.Clamp(style,0,2),()=>BuildHair(Mathf.Clamp(style,0,2)));
        public static Mesh PawMesh=>Shared(40,BuildPaw);
        public static Mesh ClovenHoofMesh=>Shared(41,BuildHoof);
        private static Mesh Shared(int key,System.Func<Mesh> build)
        { if(!meshes.TryGetValue(key,out var mesh)||!mesh){mesh=build();meshes[key]=mesh;}return mesh; }

        public static Transform Attach(string name,Transform parent,Mesh mesh,Color tint,bool castShadow=false,float metallic=0)
        {
            var part=new GameObject(name).transform;part.SetParent(parent,false);
            part.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
            var renderer=part.gameObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterial=LumenMaterials.Get("explorer-craft-"+ColorUtility.ToHtmlStringRGB(tint)+"-"+metallic,tint,metallic,.36f);
            renderer.shadowCastingMode=castShadow?UnityEngine.Rendering.ShadowCastingMode.On:UnityEngine.Rendering.ShadowCastingMode.Off;
            return part;
        }
        public static void Add(Transform body,Transform head,Transform armLeft,Transform armRight,Transform forearmLeft,Transform forearmRight,
            Transform handLeft,Transform handRight,Transform bootLeft,Transform bootRight,Color skin,Color outfit,Color hair)
        {
            Color stitch=Color.Lerp(outfit,new Color(.17f,.22f,.25f),.55f),brass=new Color(.69f,.55f,.32f);
            Attach("Explorer crafted garment seams",body,Shared(20,GarmentSeams),stitch);
            Attach("Explorer crafted zip and fasteners",body,Shared(21,Fasteners),brass,false,.35f);
            Attach("Explorer crafted nose",head,Shared(22,Nose),skin,true);
            Attach("Explorer crafted inner ears",head,Shared(23,InnerEars),Color.Lerp(skin,new Color(.34f,.22f,.20f),.22f));
            foreach(Transform item in head.GetComponentsInChildren<Transform>(true))if(item.name=="Eye")
                Attach("Explorer crafted iris",item,Shared(24,Iris),new Color(.38f,.29f,.19f));
            foreach(var arm in new[]{armLeft,armRight})
                AvatarFactory.Part("Rounded tailored shoulder",PrimitiveType.Sphere,arm,new Vector3(0,-.06f,0),new Vector3(.24f,.20f,.275f),outfit);
            foreach(var forearm in new[]{forearmLeft,forearmRight})
                AvatarFactory.Part("Woven sleeve cuff",PrimitiveType.Cube,forearm,new Vector3(0,-.224f,0),new Vector3(.197f,.055f,.229f),stitch);
            foreach(var hand in new[]{handLeft,handRight})
                Attach("Explorer crafted hand creases",hand,Shared(25,HandCreases),Color.Lerp(skin,new Color(.28f,.23f,.23f),.3f));
            foreach(var boot in new[]{bootLeft,bootRight})
                Attach("Explorer crafted boot laces",boot,Shared(26,Laces),new Color(.28f,.32f,.29f));
        }
        public static Transform AddCape(Transform body,Color tint)
        {
            var upper=new GameObject("Tailored cape shoulder pivot").transform;upper.SetParent(body,false);upper.localPosition=new Vector3(0,1.25f,-.26f);
            Attach("Tailored folded upper cape",upper,Shared(30,()=>Cape(false)),tint,true);
            var lower=new GameObject("Tailored cape hem pivot").transform;lower.SetParent(upper,false);lower.localPosition=new Vector3(0,-.42f,-.015f);
            Attach("Tailored folded lower cape",lower,Shared(31,()=>Cape(true)),tint,true);return lower;
        }

        private static Mesh BuildHead()
        {
            var d=new Draft();
            float[] ys={-.50f,-.40f,-.22f,0,.22f,.40f,.50f},xs={.19f,.34f,.45f,.50f,.48f,.40f,.18f},zs={.23f,.36f,.46f,.50f,.48f,.40f,.21f};
            const int count=20;
            for(int ring=0;ring<ys.Length;ring++)for(int i=0;i<count;i++)
            {
                float a=i*Mathf.PI*2/count;d.Vertex(new Vector3(Mathf.Sin(a)*xs[ring],ys[ring],Mathf.Cos(a)*zs[ring]));
            }
            for(int ring=0;ring<ys.Length-1;ring++)for(int i=0;i<count;i++)
                d.Quad(ring*count+i,ring*count+(i+1)%count,(ring+1)*count+(i+1)%count,(ring+1)*count+i);
            int bottom=d.Vertex(new Vector3(0,-.5f,0)),top=d.Vertex(new Vector3(0,.5f,0));
            for(int i=0;i<count;i++){d.Triangle(bottom,(i+1)%count,i);d.Triangle(top,(ys.Length-1)*count+i,(ys.Length-1)*count+(i+1)%count);}
            return d.Finish("shared sculpted explorer cheekbones and jaw");
        }
        private static Mesh BuildHand(int side)
        {
            var d=new Draft();d.Ellipsoid(new Vector3(0,-.012f,0),new Vector3(.16f,.155f,.12f),Quaternion.identity);
            for(int finger=0;finger<4;finger++)
            {
                float x=-.052f+finger*.035f,length=finger==0?.077f:finger==3?.066f:.091f;
                d.Ellipsoid(new Vector3(x,-.075f-length*.27f,.006f),new Vector3(.033f,length,.037f),Quaternion.Euler(-10,0,(finger-1.5f)*-3));
                d.Ellipsoid(new Vector3(x,-.087f-length*.50f,.023f),new Vector3(.032f,length*.58f,.038f),Quaternion.Euler(-40,0,0));
            }
            d.Ellipsoid(new Vector3(-side*.075f,-.018f,.022f),new Vector3(.046f,.085f,.049f),Quaternion.Euler(-22,0,-side*32));
            d.Ellipsoid(new Vector3(-side*.082f,-.054f,.044f),new Vector3(.040f,.055f,.043f),Quaternion.Euler(-40,0,-side*12));
            return d.Finish(side<0?"shared relaxed left palm and five fingers":"shared relaxed right palm and five fingers");
        }
        private static Mesh BuildBoot()
        {
            var d=new Draft();float[] zs={-.50f,-.38f,-.08f,.24f,.43f,.50f},widths={.33f,.46f,.50f,.48f,.36f,.16f},tops={.40f,.50f,.48f,.30f,.15f,.06f};
            for(int ring=0;ring<zs.Length;ring++)
            {
                float w=widths[ring],h=tops[ring],z=zs[ring];
                foreach(var p in new[]{new Vector2(-w*.8f,-.5f),new Vector2(w*.8f,-.5f),new Vector2(w,-.30f),new Vector2(w,h*.65f),new Vector2(w*.65f,h),new Vector2(-w*.65f,h),new Vector2(-w,h*.65f),new Vector2(-w,-.30f)})
                    d.Vertex(new Vector3(p.x,p.y,z));
            }
            for(int ring=0;ring<zs.Length-1;ring++)for(int i=0;i<8;i++)d.Quad(ring*8+i,ring*8+(i+1)%8,(ring+1)*8+(i+1)%8,(ring+1)*8+i);
            int back=d.Vertex(new Vector3(0,0,-.5f)),front=d.Vertex(new Vector3(0,-.2f,.5f));
            for(int i=0;i<8;i++){d.Triangle(back,(i+1)%8,i);d.Triangle(front,(zs.Length-1)*8+i,(zs.Length-1)*8+(i+1)%8);}
            return d.Finish("shared shaped explorer boot toe and heel");
        }
        private static Mesh BuildPaw()
        {
            var d=new Draft();d.Ellipsoid(new Vector3(0,0,-.10f),new Vector3(.95f,1,.75f),Quaternion.identity);
            for(int toe=-1;toe<=1;toe++)d.Ellipsoid(new Vector3(toe*.26f,-.12f,.29f),new Vector3(.34f,.58f,.42f),Quaternion.identity);
            return d.Finish("shared grounded companion ankle and three rounded toes");
        }
        private static Mesh BuildHoof()
        {
            var d=new Draft();for(int side=-1;side<=1;side+=2)d.Box(new Vector3(side*.26f,0,0),new Vector3(.48f,1,.96f));
            return d.Finish("shared separated cloven guardian hoof");
        }
        private static Mesh BuildHair(int style)
        {
            var d=new Draft();d.Ellipsoid(new Vector3(0,.235f,-.035f),new Vector3(.61f,.265f,.55f),Quaternion.identity,14,6);
            if(style==0)
            {
                for(int i=0;i<5;i++)d.Ellipsoid(new Vector3(-.20f+i*.078f,.22f+Mathf.Sin(i*.7f)*.045f,.17f),new Vector3(.145f,.22f-i*.012f,.15f),Quaternion.Euler(12,0,-28+i*4));
                for(int side=-1;side<=1;side+=2)d.Ellipsoid(new Vector3(side*.25f,.12f,-.005f),new Vector3(.12f,.22f,.20f),Quaternion.Euler(-8,0,side*12));
            }
            else if(style==1)
            {
                for(int i=0;i<7;i++)
                {
                    float a=i*Mathf.PI*2/7;
                    d.Ellipsoid(new Vector3(Mathf.Sin(a)*.18f,.32f+(i%2)*.055f,Mathf.Cos(a)*.14f-.02f),new Vector3(.18f,.28f,.17f),Quaternion.Euler(Mathf.Cos(a)*18,0,-Mathf.Sin(a)*23));
                }
            }
            else
            {
                for(int side=-1;side<=1;side+=2)
                {
                    d.Ellipsoid(new Vector3(side*.235f,-.015f,-.15f),new Vector3(.18f,.55f,.25f),Quaternion.Euler(-8,0,-side*7));
                    d.Ellipsoid(new Vector3(side*.10f,.18f,.17f),new Vector3(.20f,.26f,.13f),Quaternion.Euler(0,0,side*18));
                }
                d.Ellipsoid(new Vector3(0,.37f,-.15f),new Vector3(.34f,.32f,.32f),Quaternion.identity);
                d.Ellipsoid(new Vector3(.015f,.40f,-.17f),new Vector3(.28f,.18f,.33f),Quaternion.Euler(15,15,10));
            }
            return d.Finish("shared authored explorer hair silhouette "+style);
        }
        private static Mesh BuildSmile()
        {
            var d=new Draft();
            for(int i=0;i<10;i++)
            {
                float x=i/10f-.5f,next=(i+1)/10f-.5f;
                d.Stroke(new Vector3(x,x*x*2-.25f,0),new Vector3(next,next*next*2-.25f,0),.11f);
            }
            return d.Finish("shared curved explorer expression");
        }
        private static Mesh Nose()
        { var d=new Draft();d.Ellipsoid(new Vector3(0,-.025f,.266f),new Vector3(.075f,.105f,.070f),Quaternion.Euler(-5,0,0));return d.Finish("shared small sculpted explorer nose"); }
        private static Mesh InnerEars()
        { var d=new Draft();for(int side=-1;side<=1;side+=2)d.Ellipsoid(new Vector3(side*.293f,-.010f,.028f),new Vector3(.040f,.080f,.018f),Quaternion.Euler(0,side*12,0));return d.Finish("shared inset explorer ears"); }
        private static Mesh Iris()
        {var d=new Draft();for(int i=0;i<8;i++){float a=(-155+i*16)*Mathf.Deg2Rad,b=(-155+(i+1)*16)*Mathf.Deg2Rad;d.Stroke(new Vector3(Mathf.Cos(a)*.29f,Mathf.Sin(a)*.32f,.51f),new Vector3(Mathf.Cos(b)*.29f,Mathf.Sin(b)*.32f,.51f),.037f);}return d.Finish("shared warm explorer iris inset");}
        private static Mesh GarmentSeams()
        {
            var d=new Draft();
            for(int side=-1;side<=1;side+=2)
            {
                d.Stroke(new Vector3(side*.025f,.76f,.202f),new Vector3(side*.025f,1.24f,.202f),.0025f);
                float x=side*.215f;
                d.Stroke(new Vector3(x-.065f,.845f,.211f),new Vector3(x+.065f,.845f,.211f),.0025f);
                for(int edge=-1;edge<=1;edge+=2)d.Stroke(new Vector3(x+edge*.065f,.845f,.211f),new Vector3(x+edge*.065f,.94f,.211f),.0025f);
                d.Stroke(new Vector3(side*.19f,1.235f,.181f),new Vector3(side*.30f,1.17f,.181f),.003f);
            }
            return d.Finish("shared merged jacket tailoring seams");
        }
        private static Mesh Fasteners()
        {
            var d=new Draft();d.Box(new Vector3(0,1.075f,.213f),new Vector3(.028f,.055f,.013f));
            for(int side=-1;side<=1;side+=2)d.Ellipsoid(new Vector3(side*.215f,.958f,.228f),Vector3.one*.018f,Quaternion.identity,8,4);
            return d.Finish("shared jacket zip pull and pocket snaps");
        }
        private static Mesh HandCreases()
        {
            var d=new Draft();for(int i=0;i<3;i++)d.Stroke(new Vector3(-.042f+i*.034f,-.072f,-.053f),new Vector3(-.026f+i*.034f,-.072f,-.053f),.0018f);
            return d.Finish("shared subtle knuckle creases");
        }
        private static Mesh Laces()
        {
            var d=new Draft();
            for(int row=0;row<3;row++)
            {
                float y=.084f-row*.008f,z=-.04f+row*.05f;
                d.Stroke(new Vector3(-.072f,y,z-.012f),new Vector3(.072f,y,z+.012f),.003f);
                d.Stroke(new Vector3(.072f,y+.001f,z-.012f),new Vector3(-.072f,y+.001f,z+.012f),.003f);
            }
            return d.Finish("shared crossed explorer boot laces");
        }
        private static Mesh Cape(bool lower)
        {
            var d=new Draft();const int across=12,down=4;
            for(int row=0;row<down;row++)for(int col=0;col<across;col++)
            {
                Vector3 Point(int rowIndex,int colIndex){float x=(colIndex/(float)across-.5f)*.67f,t=rowIndex/(float)down;return new Vector3(x,-t*.42f,-Mathf.Cos(colIndex*Mathf.PI/2)*(.012f+t*.018f)-(lower?t*.018f:0));}
                var a=Point(row,col);var b=Point(row,col+1);var c=Point(row+1,col+1);var e=Point(row+1,col);
                // Reverse faces own vertices so their calculated normals never cancel each other.
                d.Quad(a,b,c,e);d.Quad(e,c,b,a);
            }
            return d.Finish(lower?"shared folded articulated cape hem":"shared folded cape shoulders");
        }

        private sealed class Draft
        {
            private readonly List<Vector3> vertices=new List<Vector3>();
            private readonly List<int> triangles=new List<int>();
            public int Vertex(Vector3 p){int i=vertices.Count;vertices.Add(p);return i;}
            public void Triangle(int a,int b,int c){triangles.Add(a);triangles.Add(b);triangles.Add(c);}
            public void Quad(int a,int b,int c,int d){Triangle(a,b,c);Triangle(a,c,d);}
            public void Triangle(Vector3 a,Vector3 b,Vector3 c)=>Triangle(Vertex(a),Vertex(b),Vertex(c));
            public void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d)=>Quad(Vertex(a),Vertex(b),Vertex(c),Vertex(d));
            public void Box(Vector3 p,Vector3 size)
            {
                var source=ExplorerCraftMesh.SoftBox;var points=source.vertices;var indices=source.triangles;int first=vertices.Count;
                foreach(var point in points)Vertex(p+Vector3.Scale(point,size));for(int i=0;i<indices.Length;i++)triangles.Add(first+indices[i]);
            }
            public void Ellipsoid(Vector3 p,Vector3 scale,Quaternion rotation,int around=10,int down=5)
            {
                int first=vertices.Count,bottom=Vertex(p+rotation*new Vector3(0,-scale.y*.5f,0));
                for(int row=1;row<down;row++)for(int i=0;i<around;i++)
                {
                    float latitude=row*Mathf.PI/down-Mathf.PI*.5f,angle=i*Mathf.PI*2/around;
                    Vertex(p+rotation*Vector3.Scale(new Vector3(Mathf.Cos(latitude)*Mathf.Sin(angle),Mathf.Sin(latitude),Mathf.Cos(latitude)*Mathf.Cos(angle))*.5f,scale));
                }
                int top=Vertex(p+rotation*new Vector3(0,scale.y*.5f,0));
                for(int i=0;i<around;i++)
                {
                    Triangle(bottom,first+1+(i+1)%around,first+1+i);
                    Triangle(top,first+1+(down-2)*around+i,first+1+(down-2)*around+(i+1)%around);
                    for(int row=0;row<down-2;row++)Quad(first+1+row*around+i,first+1+row*around+(i+1)%around,first+1+(row+1)*around+(i+1)%around,first+1+(row+1)*around+i);
                }
            }
            public void Stroke(Vector3 a,Vector3 b,float radius)
            {
                Vector3 axis=(b-a).normalized,u=Vector3.Cross(axis,Mathf.Abs(axis.y)>.9f?Vector3.right:Vector3.up).normalized*radius,v=Vector3.Cross(axis,u);
                for(int side=0;side<5;side++)
                {
                    float from=side*Mathf.PI*2/5,to=(side+1)*Mathf.PI*2/5;Vector3 p=u*Mathf.Cos(from)+v*Mathf.Sin(from),q=u*Mathf.Cos(to)+v*Mathf.Sin(to);
                    Quad(a+p,a+q,b+q,b+p);Triangle(a,a+q,a+p);Triangle(b,b+p,b+q);
                }
            }
            public Mesh Finish(string name)
            {
                var mesh=new Mesh{name="Numerion / "+name};mesh.SetVertices(vertices);mesh.SetTriangles(triangles,0);
                var uv=new List<Vector2>(vertices.Count);foreach(var p in vertices)uv.Add(new Vector2(p.x,p.y));mesh.SetUVs(0,uv);
                mesh.RecalculateNormals();mesh.RecalculateBounds();return mesh;
            }
        }
    }
}
