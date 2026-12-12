using System.Collections.Generic;
using UnityEngine;

namespace Lumen.World
{
    /// <summary>Original shared anatomical and tailored surface meshes. Generated once, reused by world, portraits and network actors.</summary>
    public static partial class AvatarCraftDetails
    {
        private static readonly Dictionary<int,Mesh> meshes=new Dictionary<int,Mesh>();
        public static Mesh HeadMesh=>Shared(1,BuildHead);
        public static Mesh BootMesh => Shared(2, () => BuildBoot(0));
        public static Mesh BootForStyle(int style) => style switch
        {
            14 or 15 => Shared(110 + style, () => BuildBoot(style)),
            26 or 27 or 33 => Shared(2600 + style, () => BuildBoot(style)),
            _ => BootMesh
        };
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
            Transform handLeft,Transform handRight,Transform bootLeft,Transform bootRight,Color skin,Color outfit,Color sleeve,int jacketStyle,int bootStyle)
        {
            Color stitch=Color.Lerp(outfit,new Color(.17f,.22f,.25f),.55f),brass=new Color(.69f,.55f,.32f);
            if (jacketStyle == 0)
            {
                Attach("Explorer crafted garment seams",body,Shared(20,GarmentSeams),stitch);
                Attach("Explorer crafted zip and fasteners",body,Shared(21,Fasteners),brass,false,.35f);
                Attach("Explorer tailored jacket panels",body,Shared(29,JacketPanels),Color.Lerp(outfit,new Color(.14f,.19f,.23f),.16f));
            }
            else if (jacketStyle is 24 or 25)
                AddAcademyJacket(body, jacketStyle);
            else if (jacketStyle == 32)
                AddMeridianCoat(body);
            else
            {
                bool vest = jacketStyle == 12;
                Attach(vest ? "Wardrobe utility vest" : "Wardrobe bomber jacket", body,
                    Shared(90 + jacketStyle, () => Outerwear(jacketStyle)), Color.Lerp(outfit, stitch, .60f), true);
                Attach("Outerwear piping and hardware", body, Shared(94 + jacketStyle, () => OuterwearTrim(jacketStyle)),
                    vest ? brass : new Color(.93f, .84f, .65f));
            }
            Attach("Explorer crafted nose",head,Shared(22,Nose),skin,true);
            Attach("Explorer crafted inner ears",head,Shared(23,InnerEars),Color.Lerp(skin,new Color(.34f,.22f,.20f),.22f));
            foreach(Transform item in head.GetComponentsInChildren<Transform>(true))if(item.name=="Eye")
            {
                Attach("Explorer crafted iris",item,Shared(24,Iris),new Color(.38f,.29f,.19f));
                Attach("Explorer crafted pupil",item,Shared(27,Pupil),new Color(.075f,.095f,.11f));
            }
            Attach("Explorer crafted lower eyelids",head,Shared(28,LowerEyelids),Color.Lerp(skin,new Color(.31f,.22f,.18f),.18f));
            foreach(var arm in new[]{armLeft,armRight})
                AvatarFactory.Part("Rounded tailored shoulder",PrimitiveType.Sphere,arm,new Vector3(0,-.06f,0),new Vector3(.24f,.20f,.275f),sleeve);
            foreach(var forearm in new[]{forearmLeft,forearmRight})
                AvatarFactory.Part("Woven sleeve cuff",PrimitiveType.Cube,forearm,new Vector3(0,-.224f,0),new Vector3(.197f,.055f,.229f),stitch);
            foreach(var hand in new[]{handLeft,handRight})
                Attach("Explorer crafted hand creases",hand,Shared(25,HandCreases),Color.Lerp(skin,new Color(.28f,.23f,.23f),.3f));
            foreach (var boot in new[]{bootLeft,bootRight})
            {
                if (bootStyle == 0)
                    Attach("Explorer crafted boot laces", boot, Shared(26,Laces), new Color(.28f,.32f,.29f));
                else if (bootStyle is 26 or 27)
                    AddAcademyBootTrim(boot, bootStyle);
                else if (bootStyle == 33)
                    AddTidalBootTrim(boot);
                else
                    Attach(bootStyle == 14 ? "Wardrobe hiking boot trim" : "Wardrobe high-top trim", boot,
                        Shared(120 + bootStyle, () => BootTrim(bootStyle)), new Color(.95f, .85f, .63f));
            }
        }
        public static Transform AddCape(Transform body,Color tint)
        {
            var upper=new GameObject("Tailored cape shoulder pivot").transform;upper.SetParent(body,false);upper.localPosition=new Vector3(0,1.25f,-.26f);
            Attach("Tailored folded upper cape",upper,Shared(30,()=>Cape(false)),tint,true);
            var lower=new GameObject("Tailored cape hem pivot").transform;lower.SetParent(upper,false);lower.localPosition=new Vector3(0,-.42f,-.015f);
            Attach("Tailored folded lower cape",lower,Shared(31,()=>Cape(true)),tint,true);return lower;
        }

        public static void AddHairDetail(Transform head,int style,Color tint)
        { if(style>=0&&style<3)Attach("Explorer sculpted hair parting",head,Shared(80+style,()=>HairParting(style)),Color.Lerp(tint,new Color(.70f,.59f,.43f),.17f)); }

        public static Transform AddGlasses(Transform head,Color tint)
        {
            var root=new GameObject("Wardrobe round glasses").transform;root.SetParent(head,false);
            Attach("Round metal frames and fitted temples",root,Shared(50,Glasses),tint,true,.48f);return root;
        }
        public static Transform AddScarf(Transform body,Color tint,Color trim)
        {
            var root=new GameObject("Wardrobe woven scarf").transform;root.SetParent(body,false);
            Attach("Folded woven neck loop",root,Shared(51,ScarfLoop),tint,true);
            var tail=new GameObject("Woven scarf tail pivot").transform;tail.SetParent(root,false);tail.localPosition=new Vector3(.075f,1.235f,.237f);
            Attach("Folded two-sided scarf tail",tail,Shared(52,ScarfTail),tint,true);
            Attach("Woven scarf edge and fringe",tail,Shared(53,ScarfTrim),trim);return tail;
        }
        public static Transform AddHeadset(Transform head,Color dark,Color trim,Color accent)
        {
            var root=new GameObject("Wardrobe field headset").transform;root.SetParent(head,false);
            Attach("Padded earcups and fitted headband",root,Shared(54,HeadsetPads),dark,true);
            Attach("Headset housings and microphone",root,Shared(55,HeadsetShell),trim,true,.32f);
            Attach("Headset signal insets",root,Shared(56,HeadsetSignal),accent);return root;
        }
        public static Transform AddExpeditionCape(Transform body,Color tint,Color trim)
        {
            var root=new GameObject("Wardrobe expedition cape").transform;root.SetParent(body,false);
            var hem=AddCape(root,tint);
            Attach("Cape shoulder border and clasp",hem.parent,Shared(57,CapeShoulderTrim),trim,false,.22f);
            Attach("Cape embroidered lower border",hem,Shared(58,CapeHemTrim),trim);
            Attach("Cape front toggle",body,Shared(59,CapeClasp),trim,false,.45f);return hem;
        }

        public static void AddHood(Transform head, Color tint, Color trim)
        {
            Attach("Wardrobe storm hood", head, Shared(60, HoodShell), tint, true);
            Attach("Bound hood opening", head, Shared(61, HoodTrim), trim);
        }

        public static void AddGoggles(Transform head, Color tint, Color trim)
        {
            Attach("Wardrobe field goggles", head, Shared(62, Goggles), tint, true);
            Attach("Goggle lens rims", head, Shared(63, GoggleTrim), trim, false, .4f);
        }

        public static Transform AddBandana(Transform body, Color tint, Color trim)
        {
            var root = new GameObject("Wardrobe trail bandana").transform;
            root.SetParent(body, false);
            Attach("Wrapped bandana collar and knot", root, Shared(64, BandanaCollar), tint, true);
            var tail = new GameObject("Folded bandana pivot").transform;
            tail.SetParent(root, false);
            tail.localPosition = new Vector3(0, 1.25f, .262f);
            Attach("Folded triangular bandana", tail, Shared(65, BandanaPanel), tint, true);
            Attach("Stitched bandana border", tail, Shared(66, BandanaTrim), trim);
            return tail;
        }

        public static void AddTrailPack(Transform body, Color tint, Color trim, int jacketStyle)
        {
            Attach("Wardrobe trail pack", body, Shared(67, TrailPackBody), tint, true);
            Attach("Trail pack roll and buckles", body, Shared(68, TrailPackTrim), trim);
            AddPackHarness(body, tint, jacketStyle, trim);
        }

        internal static void AddPackHarness(Transform body, Color tint, int jacketStyle, Color? trim = null)
        {
            int fit = jacketStyle switch { 12 => 1, 13 => 2, 24 or 25 or 32 => 3, _ => 0 };
            int meshOffset = fit == 3 ? 2200 : 0; // The three legacy strap and buckle cache keys remain unchanged.
            Attach("Fitted shoulder straps", body, Shared(140 + fit + meshOffset, () => PackHarness(fit)), tint);
            if (trim.HasValue)
                Attach("Shoulder strap buckles", body, Shared(143 + fit + meshOffset, () => PackHarnessBuckles(fit)), trim.Value, false, .20f);
        }

        internal static Transform AddFieldPack(Transform body, Color outfit, Color dark)
        {
            var pack = new GameObject("Field backpack").transform;
            pack.SetParent(body, false);
            pack.localPosition = new Vector3(0, 1.055f, -.28f);
            Attach("Padded canvas shell", pack, Shared(76, FieldPackShell), Color.Lerp(outfit, dark, .45f), true);
            Attach("Backpack pocket and storm flap", pack, Shared(77, FieldPackPanels), Color.Lerp(outfit, new Color(.94f, .88f, .73f), .22f));
            Attach("Pack piping, clasps and survey badge", pack, Shared(78, FieldPackTrim), new Color(.87f, .72f, .44f), false, .28f);
            return pack;
        }

        private static Mesh FieldPackShell()
        {
            var draft = new Draft();
            draft.Box(new Vector3(0, -.055f, -.025f), new Vector3(.51f, .41f, .33f));
            draft.Ellipsoid(new Vector3(0, .142f, -.03f), new Vector3(.54f, .32f, .34f), Quaternion.identity, 14, 8);
            for (int side = -1; side <= 1; side += 2)
                draft.Ellipsoid(new Vector3(side * .25f, -.112f, -.018f), new Vector3(.13f, .23f, .22f), Quaternion.identity);
            return draft.Finish("shared expedition canvas backpack");
        }

        private static Mesh FieldPackPanels()
        {
            var draft = new Draft();
            draft.Ellipsoid(new Vector3(0, .131f, -.17f), new Vector3(.49f, .27f, .14f), Quaternion.identity, 14, 8);
            draft.Box(new Vector3(0, -.11f, -.184f), new Vector3(.41f, .20f, .106f));
            return draft.Finish("shared expedition backpack panels");
        }

        private static Mesh FieldPackTrim()
        {
            var draft = new Draft();
            draft.Stroke(new Vector3(-.194f, -.06f, -.235f), new Vector3(.194f, -.06f, -.235f), .007f);
            draft.Stroke(new Vector3(-.077f, .268f, -.055f), new Vector3(.077f, .268f, -.055f), .017f);
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * .144f;
                draft.Box(new Vector3(x, .055f, -.234f), new Vector3(.047f, .074f, .021f));
                draft.Stroke(new Vector3(x, .092f, -.237f), new Vector3(x, .151f, -.235f), .012f);
            }
            const float badgeDepth = -.244f;
            draft.Quad(new Vector3(0, .17f, badgeDepth), new Vector3(.045f, .115f, badgeDepth),
                new Vector3(0, .06f, badgeDepth), new Vector3(-.045f, .115f, badgeDepth));
            return draft.Finish("shared expedition backpack hardware");
        }

        private static Mesh BuildHead()
        {
            var d=new Draft();
            float[] ys={-.50f,-.40f,-.22f,0,.22f,.40f,.50f},xs={.19f,.34f,.45f,.50f,.48f,.40f,.18f},zs={.23f,.36f,.46f,.50f,.48f,.40f,.21f};
            const int count=28;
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
        private static Mesh BuildBoot(int style)
        {
            var d=new Draft();float[] zs={-.50f,-.38f,-.08f,.24f,.43f,.50f},widths={.33f,.46f,.50f,.48f,.36f,.16f},tops={.40f,.50f,.48f,.30f,.15f,.06f};
            if (style == 14) tops = new[]{.69f, .97f, .84f, .43f, .19f, .08f};
            if (style == 15) tops = new[]{.91f, 1.13f, .90f, .30f, .17f, .07f};
            if (style is 26 or 27 or 33) tops = AcademyBootTopProfile(style);
            for(int ring=0;ring<zs.Length;ring++)
            {
                float w=widths[ring],h=tops[ring],z=zs[ring];
                foreach(var p in new[]{new Vector2(-w*.8f,-.5f),new Vector2(w*.8f,-.5f),new Vector2(w,-.30f),new Vector2(w,h*.65f),new Vector2(w*.65f,h),new Vector2(-w*.65f,h),new Vector2(-w,h*.65f),new Vector2(-w,-.30f)})
                    d.Vertex(new Vector3(p.x,p.y,z));
            }
            for(int ring=0;ring<zs.Length-1;ring++)for(int i=0;i<8;i++)d.Quad(ring*8+i,ring*8+(i+1)%8,(ring+1)*8+(i+1)%8,(ring+1)*8+i);
            int back=d.Vertex(new Vector3(0,0,-.5f)),front=d.Vertex(new Vector3(0,-.2f,.5f));
            for(int i=0;i<8;i++){d.Triangle(back,(i+1)%8,i);d.Triangle(front,(zs.Length-1)*8+i,(zs.Length-1)*8+(i+1)%8);}
            return d.Finish(style switch
            {
                14 => "shared padded hiking boot",
                15 => "shared high-top sneaker",
                26 => "shared copper scout boot",
                27 => "shared sandstone hiker boot",
                33 => "shared tidal boot with a raised heel",
                _ => "shared shaped explorer boot toe and heel"
            });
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
            var d = new Draft();
            const int segments = 24, rings = 7;
            for (int ring = 1; ring <= rings; ring++)
                for (int i = 0; i < segments; i++)
                    d.Vertex(HairSurface(style, i * Mathf.PI * 2 / segments, ring / (float)rings));
            int crown = d.Vertex(new Vector3(0, .347f, -.018f));
            for (int i = 0; i < segments; i++)
            {
                int next = (i + 1) % segments;
                d.Triangle(crown, i, next);
                for (int ring = 0; ring < rings - 1; ring++)
                {
                    int top = ring * segments, bottom = top + segments;
                    d.Quad(top + i, bottom + i, bottom + next, top + next);
                }
            }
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

        private static Vector3 HairSurface(int style, float angle, float down, float relief = 0)
        {
            float front = Mathf.Cos(angle);
            float nape = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.35f, -.85f, front));
            float edge = Mathf.Lerp(1.16f, style == 2 ? 2.45f : style == 1 ? 2.23f : 2.15f, nape);
            edge += Mathf.Sin(angle * 5 + style) * (.025f + .027f * nape);
            float latitude = edge * down, radius = Mathf.Sin(latitude);
            return new Vector3(
                Mathf.Sin(angle) * (.313f + relief) * radius,
                .052f + (.295f + relief) * Mathf.Cos(latitude),
                -.018f + front * (.286f + relief) * radius);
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
        {var d=new Draft();d.Ellipsoid(new Vector3(0,.015f,.47f),new Vector3(.70f,.78f,.10f),Quaternion.identity,16,6);return d.Finish("shared warm explorer iris inset");}
        private static Mesh Pupil()
        {var d=new Draft();d.Ellipsoid(new Vector3(0,.02f,.53f),new Vector3(.34f,.49f,.055f),Quaternion.identity,12,5);return d.Finish("shared explorer pupil");}
        private static Mesh LowerEyelids()
        {
            var d=new Draft();for(int side=-1;side<=1;side+=2)
                for(int i=0;i<4;i++)
                {
                    float x=-.024f+i*.012f,n=x+.012f;
                    d.Stroke(new Vector3(side*.12f+x,.0005f+x*x*6,.259f),new Vector3(side*.12f+n,.0005f+n*n*6,.259f),.002f);
                }
            return d.Finish("shared subtle lower lid contours");
        }
        private static Mesh JacketPanels()
        {
            var d=new Draft();for(int side=-1;side<=1;side+=2)
            {
                d.Box(new Vector3(side*.277f,1.055f,.181f),new Vector3(.105f,.32f,.014f));
                d.Box(new Vector3(side*.18f,1.20f,-.183f),new Vector3(.235f,.14f,.014f));
            }
            return d.Finish("shared tailored field jacket shoulder and side panels");
        }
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
                d.Stroke(new Vector3(0, 1.20f, -.199f), new Vector3(side * .15f, 1.165f, -.199f), .006f);
                d.Stroke(new Vector3(side * .15f, 1.165f, -.199f), new Vector3(side * .32f, 1.205f, -.199f), .006f);
                d.Stroke(new Vector3(side * .27f, .78f, -.184f), new Vector3(side * .30f, 1.04f, -.184f), .0035f);
            }
            return d.Finish("shared merged jacket tailoring seams");
        }
        private static Mesh Fasteners()
        {
            var d=new Draft();d.Box(new Vector3(0,1.075f,.213f),new Vector3(.028f,.055f,.013f));
            for(int side=-1;side<=1;side+=2)d.Ellipsoid(new Vector3(side*.215f,.958f,.228f),Vector3.one*.018f,Quaternion.identity,8,4);
            const float back = -.193f;
            Vector3 north = new Vector3(0, 1.13f, back), south = new Vector3(0, .97f, back);
            Vector3 west = new Vector3(-.063f, 1.05f, back), east = new Vector3(.063f, 1.05f, back);
            d.Stroke(north, west, .008f);
            d.Stroke(west, south, .008f);
            d.Stroke(south, east, .008f);
            d.Stroke(east, north, .008f);
            d.Stroke(new Vector3(-.023f, 1.05f, back), new Vector3(.023f, 1.05f, back), .006f);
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

        private static Mesh HairParting(int style)
        {
            var d=new Draft();
            if(style==0)for(int i=0;i<5;i++)
            {
                float x=-.20f+i*.078f,y=.265f+Mathf.Sin(i*.7f)*.043f;
                d.Stroke(new Vector3(x,y,.235f),new Vector3(x+.013f,y+.045f,.192f),.0025f);
                d.Stroke(new Vector3(x+.013f,y+.045f,.192f),new Vector3(x+.025f,.36f,.10f),.0025f);
            }
            else if(style==1)for(int i=0;i<7;i++)
            {
                float a=i*Mathf.PI*2/7;var p=new Vector3(Mathf.Sin(a)*.18f,.32f+(i%2)*.055f,Mathf.Cos(a)*.14f-.02f);
                d.Stroke(p+new Vector3(-.025f,.10f,.035f),p+new Vector3(0,.133f,0),.0028f);
            }
            else for(int side=-1;side<=1;side+=2)for(int i=0;i<3;i++)
            {
                float z=-.16f+i*.055f;
                d.Stroke(new Vector3(side*.312f,.13f,z),new Vector3(side*.317f,-.04f,z-.018f),.0025f);
                d.Stroke(new Vector3(side*.317f,-.04f,z-.018f),new Vector3(side*.28f,-.22f,z-.025f),.0025f);
            }
            // Swept seams follow the shell around the nape and catch the light from behind.
            for (int lockIndex = -2; lockIndex <= 2; lockIndex++)
            {
                float direction = Mathf.PI + lockIndex * .26f;
                Vector3 previous = HairSurface(style, direction, .40f, .006f);
                for (int i = 1; i <= 5; i++)
                {
                    Vector3 point = HairSurface(style, direction + i * (style == 2 ? .009f : .021f),
                        .40f + i * .106f, .006f);
                    d.Stroke(previous, point, .0027f);
                    previous = point;
                }
            }
            return d.Finish("shared sculpted hair parting "+style);
        }
        private static Mesh Glasses()
        {
            var d=new Draft();for(int side=-1;side<=1;side+=2)
            {
                d.OvalRing(new Vector3(side*.12f,.04f,.291f),new Vector2(.085f,.065f),.0065f,Quaternion.identity);
                d.Stroke(new Vector3(side*.202f,.055f,.291f),new Vector3(side*.29f,.055f,.12f),.0055f);
                d.Stroke(new Vector3(side*.29f,.055f,.12f),new Vector3(side*.295f,.035f,-.035f),.0055f);
            }
            d.Stroke(new Vector3(-.035f,.045f,.291f),new Vector3(0,.058f,.301f),.0055f);
            d.Stroke(new Vector3(0,.058f,.301f),new Vector3(.035f,.045f,.291f),.0055f);
            return d.Finish("shared fitted round metal spectacles");
        }
        private static Mesh ScarfLoop()
        {
            var d=new Draft();d.OvalRing(new Vector3(0,1.30f,.015f),new Vector2(.175f,.155f),.041f,Quaternion.Euler(90,0,0));
            d.Ellipsoid(new Vector3(.075f,1.265f,.194f),new Vector3(.14f,.105f,.095f),Quaternion.Euler(0,0,-18),12,6);
            return d.Finish("shared woven folded scarf neck loop");
        }
        private static Mesh ScarfTail()
        {
            var d=new Draft();const int across=6,down=5;
            Vector3 Point(int x,int y){float u=x/(float)across,t=y/(float)down;return new Vector3((u-.5f)*(.11f+t*.025f),-t*.34f,Mathf.Sin(u*Mathf.PI*3)*(.003f+t*.006f)+Mathf.Sin(t*Mathf.PI)*.014f);}
            for(int y=0;y<down;y++)for(int x=0;x<across;x++)
            {var a=Point(x,y);var b=Point(x+1,y);var c=Point(x+1,y+1);var e=Point(x,y+1);d.Quad(a,b,c,e);d.Quad(e,c,b,a);}
            return d.Finish("shared two-sided folded scarf tail");
        }
        private static Mesh ScarfTrim()
        {
            var d=new Draft();for(int side=-1;side<=1;side+=2)
                d.Stroke(new Vector3(side*.052f,-.015f,.006f),new Vector3(side*.063f,-.323f,.009f),.0023f);
            for(int stripe=0;stripe<2;stripe++)d.Stroke(new Vector3(-.061f,-.27f-stripe*.018f,.016f),new Vector3(.061f,-.27f-stripe*.018f,.016f),.003f);
            for(int i=0;i<6;i++){float x=-.052f+i*.021f;d.Stroke(new Vector3(x,-.335f,.004f),new Vector3(x+.004f,-.365f,.009f),.0025f);}
            return d.Finish("shared woven scarf selvage and fringe");
        }
        private static Mesh HeadsetPads()
        {
            var d=new Draft();for(int side=-1;side<=1;side+=2)
                d.Ellipsoid(new Vector3(side*.315f,.02f,-.015f),new Vector3(.105f,.19f,.155f),Quaternion.identity,12,6);
            d.OvalRing(new Vector3(0,.11f,-.015f),new Vector2(.318f,.26f),.015f,Quaternion.identity,0,Mathf.PI);
            d.Ellipsoid(new Vector3(-.11f,-.09f,.30f),new Vector3(.045f,.025f,.025f),Quaternion.identity,10,5);
            return d.Finish("shared headset pads and fitted overhead band");
        }
        private static Mesh HeadsetShell()
        {
            var d=new Draft();for(int side=-1;side<=1;side+=2)
                d.Ellipsoid(new Vector3(side*.357f,.02f,-.015f),new Vector3(.055f,.145f,.115f),Quaternion.identity,12,6);
            d.Stroke(new Vector3(-.346f,-.02f,.065f),new Vector3(-.31f,-.075f,.25f),.007f);
            d.Stroke(new Vector3(-.31f,-.075f,.25f),new Vector3(-.11f,-.09f,.30f),.007f);
            return d.Finish("shared headset housings and microphone boom");
        }
        private static Mesh HeadsetSignal()
        {
            var d=new Draft();for(int side=-1;side<=1;side+=2)
                for(int bar=0;bar<3;bar++)d.Box(new Vector3(side*.386f,-.005f+bar*.025f,-.015f),new Vector3(.005f,.014f,.038f));
            return d.Finish("shared headset signal enamel insets");
        }
        private static Mesh CapeShoulderTrim()
        {
            var d=new Draft();for(int i=0;i<12;i++)
            {
                float x=(i/12f-.5f)*.67f,n=((i+1)/12f-.5f)*.67f;
                d.Stroke(new Vector3(x,-.012f,-.012f-Mathf.Cos(i*Mathf.PI/2)*.012f),new Vector3(n,-.012f,-.012f-Mathf.Cos((i+1)*Mathf.PI/2)*.012f),.004f);
            }
            for(int side=-1;side<=1;side+=2)d.Stroke(new Vector3(side*.328f,-.02f,-.005f),new Vector3(side*.328f,-.40f,-.005f),.004f);
            return d.Finish("shared expedition cape shoulder binding");
        }
        private static Mesh CapeHemTrim()
        {
            var d=new Draft();for(int row=0;row<2;row++)for(int i=0;i<12;i++)
            {
                float x=(i/12f-.5f)*.67f,n=((i+1)/12f-.5f)*.67f,y=-.36f-row*.035f;
                d.Stroke(new Vector3(x,y,-.015f-Mathf.Cos(i*Mathf.PI/2)*.03f),new Vector3(n,y,-.015f-Mathf.Cos((i+1)*Mathf.PI/2)*.03f),.003f);
            }
            for(int side=-1;side<=1;side+=2)d.Stroke(new Vector3(side*.328f,-.01f,-.005f),new Vector3(side*.328f,-.40f,-.02f),.004f);
            d.Stroke(new Vector3(0,-.13f,-.018f),new Vector3(.052f,-.18f,-.018f),.003f);
            d.Stroke(new Vector3(.052f,-.18f,-.018f),new Vector3(0,-.23f,-.018f),.003f);
            d.Stroke(new Vector3(0,-.23f,-.018f),new Vector3(-.052f,-.18f,-.018f),.003f);
            d.Stroke(new Vector3(-.052f,-.18f,-.018f),new Vector3(0,-.13f,-.018f),.003f);
            return d.Finish("shared expedition cape hem embroidery");
        }
        private static Mesh CapeClasp()
        {
            var d=new Draft();d.Stroke(new Vector3(-.18f,1.27f,.17f),new Vector3(-.045f,1.245f,.23f),.008f);
            d.Stroke(new Vector3(.18f,1.27f,.17f),new Vector3(.045f,1.245f,.23f),.008f);
            d.Ellipsoid(new Vector3(0,1.245f,.23f),new Vector3(.10f,.06f,.025f),Quaternion.identity,12,6);
            return d.Finish("shared expedition cape front toggle clasp");
        }

        private static Vector3 HoodOpening(float angle)
        {
            float x = Mathf.Cos(angle), y = Mathf.Sin(angle);
            return new Vector3(x * .323f, .082f + y * .311f, .191f + y * .063f);
        }

        private static Mesh HoodShell()
        {
            const int segments = 20;
            var d = new Draft();
            for (int i = 0; i < segments; i++)
            {
                float angle = i * (Mathf.PI * 2 / segments);
                d.Vertex(HoodOpening(angle));
            }
            for (int ring = 0; ring < 3; ring++)
            {
                float radius = ring == 0 ? 1.08f : ring == 1 ? .97f : .57f;
                float depth = ring == 0 ? .015f : ring == 1 ? -.177f : -.291f;
                for (int i = 0; i < segments; i++)
                {
                    Vector3 opening = HoodOpening(i * (Mathf.PI * 2 / segments));
                    d.Vertex(new Vector3(opening.x * radius, .082f + (opening.y - .082f) * radius, depth));
                }
            }
            for (int ring = 0; ring < 3; ring++)
                for (int i = 0; i < segments; i++)
                {
                    int current = ring * segments + i, next = ring * segments + (i + 1) % segments;
                    d.Quad(current, current + segments, next + segments, next);
                }
            int back = d.Vertex(new Vector3(0, .082f, -.326f));
            for (int i = 0; i < segments; i++) d.Triangle(3 * segments + i, back, 3 * segments + (i + 1) % segments);
            return d.Finish("shared sculpted open storm hood");
        }

        private static Mesh HoodTrim()
        {
            const int segments = 20;
            var d = new Draft();
            for (int i = 0; i < segments; i++)
                d.Stroke(HoodOpening(i * (Mathf.PI * 2 / segments)), HoodOpening((i + 1) * (Mathf.PI * 2 / segments)), .011f);
            return d.Finish("shared rolled storm hood binding");
        }

        private static Mesh Goggles()
        {
            var d = new Draft();
            for (int side = -1; side <= 1; side += 2)
            {
                d.OvalRing(new Vector3(side * .123f, .044f, .29f), new Vector2(.093f, .071f), .018f, Quaternion.identity);
                d.Stroke(new Vector3(side * .216f, .043f, .29f), new Vector3(side * .311f, .041f, .14f), .015f);
            }
            d.OvalRing(new Vector3(0, .044f, 0), new Vector2(.31f, .246f), .016f, Quaternion.Euler(90, 0, 0), Mathf.PI, Mathf.PI * 2);
            d.Stroke(new Vector3(-.033f, .041f, .297f), new Vector3(.033f, .041f, .297f), .012f);
            return d.Finish("shared padded field goggles and strap");
        }

        private static Mesh GoggleTrim()
        {
            var d = new Draft();
            for (int side = -1; side <= 1; side += 2)
            {
                d.OvalRing(new Vector3(side * .123f, .044f, .309f), new Vector2(.088f, .066f), .006f, Quaternion.identity);
                d.Box(new Vector3(side * .236f, .043f, .27f), new Vector3(.027f, .048f, .025f));
            }
            return d.Finish("shared brass field goggle rims and rivets");
        }

        private static Mesh BandanaCollar()
        {
            var d = new Draft();
            d.OvalRing(new Vector3(0, 1.29f, .02f), new Vector2(.186f, .165f), .025f, Quaternion.Euler(90, 0, 0));
            d.Ellipsoid(new Vector3(-.132f, 1.265f, -.12f), new Vector3(.102f, .079f, .062f), Quaternion.Euler(0, -30, -15), 10, 5);
            return d.Finish("shared trail bandana wrap and tied corner");
        }

        private static Vector3 BandanaPoint(float u, float t) =>
            new Vector3(u * Mathf.Lerp(.176f, .014f, t), -t * .267f, (1 - u * u) * .022f + Mathf.Sin(t * Mathf.PI) * .016f);

        private static Mesh BandanaPanel()
        {
            const int across = 8, down = 5;
            var d = new Draft();
            for (int y = 0; y < down; y++) for (int x = 0; x < across; x++)
            {
                float u = -1 + 2 * x / (float)across, nextU = -1 + 2 * (x + 1) / (float)across;
                float t = y / (float)down, nextT = (y + 1) / (float)down;
                var a = BandanaPoint(u, t); var b = BandanaPoint(nextU, t);
                var c = BandanaPoint(nextU, nextT); var e = BandanaPoint(u, nextT);
                d.Quad(a, b, c, e);
                d.Quad(e, c, b, a);
            }
            return d.Finish("shared reversible folded triangular bandana");
        }

        private static Mesh BandanaTrim()
        {
            var d = new Draft();
            for (int side = -1; side <= 1; side += 2)
                for (int stitch = 0; stitch < 7; stitch++)
                    d.Stroke(BandanaPoint(side * .91f, .08f + stitch * .12f) + Vector3.forward * .004f,
                        BandanaPoint(side * .91f, .13f + stitch * .12f) + Vector3.forward * .004f, .003f);
            return d.Finish("shared bandana contrast topstitching");
        }

        private static Mesh TrailPackBody()
        {
            var d = new Draft();
            d.Box(new Vector3(0, 1.035f, -.329f), new Vector3(.545f, .55f, .32f));
            d.Box(new Vector3(0, 1.15f, -.46f), new Vector3(.528f, .19f, .115f));
            d.Box(new Vector3(0, .946f, -.49f), new Vector3(.35f, .19f, .13f));
            d.Ellipsoid(new Vector3(.285f, .969f, -.35f), new Vector3(.142f, .28f, .15f), Quaternion.identity, 10, 5);
            return d.Finish("shared padded trail pack and pockets");
        }

        private static Mesh TrailPackTrim()
        {
            var d = new Draft();
            d.Ellipsoid(new Vector3(0, 1.315f, -.372f), new Vector3(.53f, .133f, .155f), Quaternion.identity, 14, 8);
            for (int side = -1; side <= 1; side += 2)
                d.Box(new Vector3(side * .15f, 1.123f, -.525f), new Vector3(.051f, .053f, .017f));
            d.Stroke(new Vector3(-.123f, .945f, -.558f), new Vector3(.123f, .945f, -.558f), .005f);
            return d.Finish("shared trail pack rolled mat and fasteners");
        }

        private static float HarnessDepth(int fit, float height)
        {
            // Model-local shell in front of the jacket and its applied pocket panels.
            float baseDepth = fit switch { 2 => .215f, 3 => .236f, _ => .203f };
            float lowerPocket = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.759f, .804f, height))
                * (1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(1.018f, 1.067f, height)));
            float raised = fit switch { 1 => .267f, 3 => .248f, _ => .235f };
            float depth = Mathf.Lerp(baseDepth, raised, lowerPocket);
            if (fit == 1)
            {
                float upperPocket = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(1.039f, 1.073f, height))
                    * (1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(1.239f, 1.274f, height)));
                depth = Mathf.Max(depth, Mathf.Lerp(baseDepth, .242f, upperPocket));
            }
            return depth;
        }

        private static Mesh PackHarness(int fit)
        {
            var d = new Draft();
            float[] heights = { .76f, .786f, .804f, .84f, .96f, 1.018f, 1.039f,
                1.067f, 1.073f, 1.16f, 1.239f, 1.274f, 1.302f };
            for (int side = -1; side <= 1; side += 2)
            {
                int previous = -1;
                foreach (float height in heights)
                {
                    float x = side * Mathf.Lerp(.235f, .229f, Mathf.InverseLerp(.76f, 1.302f, height));
                    int section = HarnessSection(d, x, height, HarnessDepth(fit, height));
                    if (previous < 0) d.Quad(section, section + 1, section + 2, section + 3);
                    else JoinHarnessSections(d, previous, section);
                    previous = section;
                }
                foreach (float depth in new[] { .11f, -.03f, -.14f, -.218f })
                {
                    int section = HarnessSection(d, side * .229f, depth > -.14f ? 1.315f : 1.301f, depth, true);
                    JoinHarnessSections(d, previous, section);
                    previous = section;
                }
                d.Quad(previous + 3, previous + 2, previous + 1, previous);
            }
            return d.Finish("shared fitted woven pack straps " + fit);
        }

        private static int HarnessSection(Draft draft, float x, float y, float z, bool overShoulder = false)
        {
            Vector3 left = new Vector3(x - .028f, y, z);
            Vector3 right = new Vector3(x + .028f, y, z);
            Vector3 outward = (overShoulder ? Vector3.up : Vector3.forward) * .009f;
            int first = draft.Vertex(left - outward);
            draft.Vertex(right - outward);
            draft.Vertex(right + outward);
            draft.Vertex(left + outward);
            return first;
        }

        private static void JoinHarnessSections(Draft draft, int from, int to)
        {
            for (int side = 0; side < 4; side++)
            {
                int next = (side + 1) % 4;
                draft.Quad(from + side, to + side, to + next, from + next);
            }
        }

        private static Mesh PackHarnessBuckles(int fit)
        {
            var d = new Draft();
            float depth = HarnessDepth(fit, 1.004f) + .014f;
            for (int side = -1; side <= 1; side += 2)
                d.Box(new Vector3(side * .232f, 1.004f, depth), new Vector3(.065f, .038f, .012f));
            return d.Finish("shared fitted harness buckles " + fit);
        }

        private static Mesh Outerwear(int style)
        {
            var d = new Draft();
            bool vest = style == 12;
            for (int side = -1; side <= 1; side += 2)
            {
                if (vest)
                {
                    d.Box(new Vector3(side * .207f, .895f, .205f), new Vector3(.207f, .182f, .102f));
                    d.Box(new Vector3(side * .228f, 1.155f, .195f), new Vector3(.187f, .158f, .059f));
                }
                else
                    d.Box(new Vector3(side * .269f, .915f, .204f), new Vector3(.116f, .201f, .04f));
            }
            d.OvalRing(new Vector3(0, .755f, 0), new Vector2(vest ? .321f : .331f, vest ? .165f : .191f), .028f, Quaternion.Euler(90, 0, 0));
            if (!vest) d.OvalRing(new Vector3(0, 1.29f, 0), new Vector2(.153f, .128f), .021f, Quaternion.Euler(90, 0, 0));
            return d.Finish(vest ? "shared utility vest pouches and ribbed hem" : "shared bomber pocket panels and ribbed edges");
        }

        private static Mesh OuterwearTrim(int style)
        {
            var d = new Draft();
            bool vest = style == 12;
            float front = vest ? .192f : .209f;
            d.Stroke(new Vector3(0, .796f, front), new Vector3(0, 1.257f, front), .006f);
            for (int side = -1; side <= 1; side += 2)
            {
                if (vest)
                {
                    d.Stroke(new Vector3(side * .134f, .937f, .257f), new Vector3(side * .28f, .937f, .257f), .005f);
                    d.Box(new Vector3(side * .215f, .909f, .257f), new Vector3(.028f, .043f, .013f));
                }
                else
                {
                    d.Stroke(new Vector3(side * .198f, .994f, .229f), new Vector3(side * .284f, .861f, .229f), .005f);
                    d.Stroke(new Vector3(side * .128f, 1.159f, .209f), new Vector3(side * .268f, 1.159f, .209f), .008f);
                }
            }
            return d.Finish(vest ? "shared utility vest clips and piping" : "shared bomber pocket and chest piping");
        }

        private static Mesh BootTrim(int style)
        {
            var d = new Draft();
            for (int row = 0; row < 3; row++)
            {
                float y = .134f - row * .018f, z = -.048f + row * .055f;
                d.Stroke(new Vector3(-.064f, y, z - .012f), new Vector3(.064f, y, z + .012f), .003f);
                d.Stroke(new Vector3(.064f, y, z - .012f), new Vector3(-.064f, y, z + .012f), .003f);
            }
            for (int side = -1; side <= 1; side += 2)
            {
                if (style == 14)
                {
                    for (int lug = 0; lug < 3; lug++)
                        d.Box(new Vector3(side * .146f, -.069f, -.101f + lug * .096f), new Vector3(.016f, .027f, .038f));
                }
                else
                    d.Stroke(new Vector3(side * .123f, .064f, -.117f), new Vector3(side * .145f, -.019f, .096f), .008f);
            }
            return d.Finish(style == 14 ? "shared hiking boot lace and grip detail" : "shared high-top sneaker lace and side stripe");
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
            public void OvalRing(Vector3 p,Vector2 radius,float tube,Quaternion rotation,float start=0,float end=Mathf.PI*2)
            {
                const int around=24,cross=6;bool closed=Mathf.Abs(end-start-Mathf.PI*2)<.001f;int count=closed?around:around+1,first=vertices.Count;
                for(int i=0;i<count;i++)for(int j=0;j<cross;j++)
                {
                    float a=Mathf.Lerp(start,end,i/(float)around),b=j*Mathf.PI*2/cross;
                    Vector3 center=new Vector3(Mathf.Cos(a)*radius.x,Mathf.Sin(a)*radius.y,0),normal=new Vector3(Mathf.Cos(a),Mathf.Sin(a),0);
                    Vertex(p+rotation*(center+normal*(Mathf.Cos(b)*tube)+Vector3.forward*(Mathf.Sin(b)*tube)));
                }
                for(int i=0;i<around;i++)for(int j=0;j<cross;j++)
                {int n=(i+1)%count,k=(j+1)%cross;Quad(first+i*cross+j,first+n*cross+j,first+n*cross+k,first+i*cross+k);}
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
