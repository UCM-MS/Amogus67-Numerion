#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Lumen.Core;
using Lumen.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Object=UnityEngine.Object;

namespace Lumen.Editor
{
    /// <summary>Real anatomy/wardrobe/joint checks and an opt-in GPU contact sheet of the production source models.</summary>
    public static class AvatarCraftValidation
    {
        private static int checks;
        [MenuItem("Numerion/Validate Crafted Characters")]
        public static void Run()
        {
            checks=0;bool frozen=WorldAnimation.Frozen;AvatarVisual actor=null;Mesh leftHandMesh=null,bootMesh=null,fieldPackMesh=null;
            try
            {
                WorldAnimation.Frozen=false;
                for(int hair=0;hair<4;hair++)for(int variant=0;variant<4;variant++)
                {
                    actor=AvatarFactory.Create("Crafted anatomy validation",new AvatarAppearance{Hair=hair,Hat=(variant+hair)%4,Backpack=variant,ColorIndex=variant,SkinIndex=variant});
                    actor.SetNameVisible(false);actor.transform.position=new Vector3(170,3,240);
                    var model=actor.transform.Find("Customizable explorer");var nodes=actor.GetComponentsInChildren<Transform>(true);
                    var renderers=actor.GetComponentsInChildren<MeshRenderer>(true).Where(item=>item.GetComponent<MeshFilter>()).ToArray();
                    Check(renderers.Length<=80&&renderers.All(item=>item.sharedMaterial&&item.GetComponent<MeshFilter>().sharedMesh),"Every outfit keeps a bounded shared geometry/material budget.");
                    foreach(var mesh in renderers.Select(item=>item.GetComponent<MeshFilter>().sharedMesh).Distinct())
                        Check(mesh.vertexCount>0&&mesh.normals.All(normal=>Finite(normal)&&normal.sqrMagnitude>.25f),"Authored anatomical and folded-cloth meshes keep finite outward shading normals.");
                    Check(actor.GetComponentsInChildren<Collider>(true).Length==0&&actor.GetComponentsInChildren<Light>(true).Length==0,"Anatomical detail creates no extra collision or light source.");
                    var elbow=model.Find("Left arm/Left forearm");var knee=model.Find("Left leg/Left shin");
                    var hand=elbow.Find("Left hand");var ankle=knee.Find("Left ankle");
                    Check(elbow&&knee&&hand&&ankle,"Real elbow, wrist, knee and ankle pivots form an articulated hierarchy.");
                    var handMesh=hand.GetComponentInChildren<MeshFilter>().sharedMesh;
                    var shoe=ankle.Find("Left shoe").GetComponent<MeshFilter>().sharedMesh;
                    Check(handMesh.vertexCount>=200&&shoe.vertexCount<150&&shoe.bounds.size.y>.99f,"Fingers and shaped toe/heel are actual bounded source geometry.");
                    if(!leftHandMesh){leftHandMesh=handMesh;bootMesh=shoe;}
                    else Check(handMesh==leftHandMesh&&shoe==bootMesh,"Appearance changes reuse anatomical meshes rather than allocating per-player geometry.");
                    Check(model.Find("Expressive head pivot/Face").GetComponent<MeshFilter>().sharedMesh==AvatarCraftDetails.HeadMesh,"Every skin uses the same authored jaw/cheekbone silhouette.");
                    Check(hair==3?model.Find("Expressive head pivot/Sculpted layered hair")==null:model.Find("Expressive head pivot/Sculpted layered hair")!=null,"Hair selection preserves all four original options.");
                    if (hair < 3 && variant == 0)
                    {
                        var hairMesh = model.Find("Expressive head pivot/Sculpted layered hair").GetComponent<MeshFilter>().sharedMesh;
                        Check(hairMesh.vertices.Count(vertex => vertex.y < -.07f && vertex.z < -.19f) >= 5,
                            "Styled hair covers the rear silhouette down to the nape.");
                        Check(!hairMesh.vertices.Any(vertex => vertex.y < .10f && vertex.z > .215f),
                            "The rear hair shape leaves the eyes and face clear.");
                    }
                    var soleLeft=model.Find("Left leg/Left shin/Left ankle/Left boot sole").GetComponent<MeshRenderer>();
                    var soleRight=model.Find("Right leg/Right shin/Right ankle/Right boot sole").GetComponent<MeshRenderer>();
                    float maxKnee=0,maxElbow=0;
                    for(int frame=0;frame<140;frame++)
                    {
                        actor.transform.position+=Vector3.forward*.035f;actor.transform.rotation=Quaternion.Euler(0,frame*.7f,0);
                        var before=actor.transform.position;var rotation=actor.transform.rotation;actor.Tick(.025f,true);
                        Check(actor.transform.position==before&&actor.transform.rotation==rotation,"Walk/turn weight never changes the authoritative player root.");
                        maxKnee=Mathf.Max(maxKnee,Quaternion.Angle(knee.localRotation,Quaternion.identity));maxElbow=Mathf.Max(maxElbow,Quaternion.Angle(elbow.localRotation,Quaternion.identity));
                        Check(Mathf.Abs(Mathf.Min(soleLeft.bounds.min.y,soleRight.bounds.min.y)-(actor.transform.position.y-.0025f))<.012f,"A walking stance keeps an actual boot sole at the source floor height.");
                        foreach(var node in nodes)Check(Finite(node.localPosition)&&Finite(node.localScale)&&node.localScale.sqrMagnitude<20&&float.IsFinite(node.localRotation.w),"All articulated wardrobe parts stay finite and bounded.");
                    }
                    Check(maxKnee>20&&maxElbow>10,"Locomotion bends actual knees and forearms instead of swinging four rigid blocks.");
                    for(int frame=0;frame<65;frame++)actor.Tick(.025f,false);
                    Check(Quaternion.Angle(knee.localRotation,Quaternion.identity)<.1f,"A stopped character settles its knee instead of cycling a walking leg.");
                    if(variant==2)Check(model.Find("Tailored cape shoulder pivot/Tailored cape hem pivot")!=null,"Cape clothing has a real folded articulated hem.");
                    if (variant == 1 || variant == 3)
                    {
                        var shell = model.Find("Field backpack/Padded canvas shell").GetComponent<MeshFilter>().sharedMesh;
                        Check(shell.vertexCount > 100 && (!fieldPackMesh || shell == fieldPackMesh),
                            "Both field backpack looks share the sculpted canvas silhouette.");
                        fieldPackMesh = shell;
                    }
                    var held=nodes.Select(item=>new PoseState(item)).ToArray();WorldAnimation.Frozen=true;actor.Tick(.1f,true);
                    Check(Same(nodes,held),"Reduced motion/photo freeze preserves every finger, garment and limb transform.");WorldAnimation.Frozen=false;
                    foreach(float bad in new[]{float.NaN,float.PositiveInfinity,-1,0})actor.Tick(bad,true);
                    Check(Same(nodes,held),"Invalid deltas cannot mutate or poison an anatomical pose.");
                    Check(actor.GetComponentsInChildren<Transform>(true).Length==nodes.Length,"Repeated movement does not create bones, renderers or wardrobe details.");
                    Debug.Log("NUMERION_AVATAR_CRAFT_BUDGET: hair="+hair+" outfit="+variant+" renderers="+renderers.Length+" drawnVertices="+renderers.Sum(item=>item.GetComponent<MeshFilter>().sharedMesh.vertexCount));
                    Object.DestroyImmediate(actor.gameObject);actor=null;
                }
                CheckTravelPose();
                CheckWardrobe();
                CheckCombinedWardrobe();
                CheckAcademyCollection();
                Debug.Log("NUMERION_AVATAR_CRAFT_PASSED: "+checks+" checks; legacy and six-slot wardrobe looks, shared geometry budgets, articulated cloth and limbs, original emotes, grounded stance, immutable roots and freeze behavior.");
            }
            finally {WorldAnimation.Frozen=frozen;if(actor)Object.DestroyImmediate(actor.gameObject);}
        }
        private struct PoseState
        {
            public Vector3 Position,Scale;public Quaternion Rotation;
            public PoseState(Transform node){Position=node.localPosition;Scale=node.localScale;Rotation=node.localRotation;}
        }
        private static bool Same(Transform[] nodes,PoseState[] states)
        {for(int i=0;i<nodes.Length;i++)if(nodes[i].localPosition!=states[i].Position||nodes[i].localScale!=states[i].Scale||nodes[i].localRotation!=states[i].Rotation)return false;return true;}
        private static bool Finite(Vector3 p)=>float.IsFinite(p.x)&&float.IsFinite(p.y)&&float.IsFinite(p.z);
        private static void Check(bool value,string message){checks++;if(!value)throw new InvalidOperationException("Avatar craft: "+message);}

        private static void CheckTravelPose()
        {
            var actor = AvatarFactory.Create("Travel pose validation", new AvatarAppearance { Backpack = 1 });
            try
            {
                actor.transform.position = new Vector3(43, 4, 62);
                var root = actor.transform.position;
                var model = actor.transform.Find("Customizable explorer");
                var knee = model.Find("Left leg/Left shin");
                var pack = model.Find("Field backpack");
                var sole = model.Find("Left leg/Left shin/Left ankle/Left boot sole").GetComponent<MeshRenderer>();
                for (int frame = 0; frame < 12; frame++) actor.TickTravel(.025f, 0, false, 5, 0);
                Check(Quaternion.Angle(knee.localRotation, Quaternion.identity) > 25 && Quaternion.Angle(pack.localRotation, Quaternion.identity) > 2,
                    "A standing jump tucks the knee and moves the pack without movement input.");
                actor.TickTravel(.025f, 0, false, -6, 0);
                actor.TickTravel(.025f, 0, true, 0, 8);
                Check(Quaternion.Angle(model.localRotation, Quaternion.identity) > 8, "Touchdown drives visible torso compression.");
                for (int frame = 0; frame < 65; frame++) actor.TickTravel(.025f, 0, true, 0, 0);
                Check(Quaternion.Angle(knee.localRotation, Quaternion.identity) < .1f && Mathf.Abs(sole.bounds.min.y - root.y) < .015f,
                    "Touchdown settles into a grounded stance.");
                Check(actor.transform.position == root && actor.transform.rotation == Quaternion.identity, "Travel animation leaves the collision root untouched.");
            }
            finally { Object.DestroyImmediate(actor.gameObject); }
        }

        private static void CheckWardrobe()
        {
            AvatarVisual actor=null;var shared=new Dictionary<string,Mesh>();
            string[] names={"Wardrobe round glasses","Wardrobe woven scarf","Wardrobe field headset","Wardrobe expedition cape"};
            try
            {
                for(int accessory=4;accessory<=7;accessory++)for(int variant=0;variant<2;variant++)
                {
                    var look=new AvatarAppearance{Accessory=accessory,Hair=variant==0?0:2,ColorIndex=variant==0?1:5,SkinIndex=variant==0?0:6,Backpack=0};
                    actor=AvatarFactory.Create("Wardrobe source validation",look);actor.SetNameVisible(false);actor.transform.position=new Vector3(95,4,121);
                    var model=actor.transform.Find("Customizable explorer");var head=model.Find("Expressive head pivot");
                    Transform wardrobe=(accessory==4||accessory==6?head:model).Find(names[accessory-4]);
                    Check(wardrobe&&actor.Appearance.Accessory==accessory,"Each purchased visual ID creates its own correctly parented head/body accessory.");
                    Check(model.Find("Explorer tailored jacket panels")&&head.Find("Explorer crafted lower eyelids"),"Actual tailoring and facial contours are present on the production model.");
                    var renderers=actor.GetComponentsInChildren<MeshRenderer>(true).Where(item=>item.GetComponent<MeshFilter>()).ToArray();
                    Check(renderers.Length<=80&&renderers.Sum(item=>item.GetComponent<MeshFilter>().sharedMesh.vertexCount)<=22000,
                        "Premium details stay within80 shared renderers and22000 drawn vertices for an individual source actor.");
                    Check(actor.GetComponentsInChildren<Collider>(true).Length==0&&actor.GetComponentsInChildren<Light>(true).Length==0,
                        "New wearable detail does not change hitboxes or introduce per-player lighting.");
                    foreach(var filter in wardrobe.GetComponentsInChildren<MeshFilter>(true))
                    {
                        Mesh mesh=filter.sharedMesh;
                        Check(mesh&&mesh.vertices.All(Finite)&&mesh.normals.All(n=>Finite(n)&&n.sqrMagnitude>.25f),"Every new fitted mesh has finite actual vertices and shading normals.");
                        Check(mesh.triangles.All(index=>index>=0&&index<mesh.vertexCount),"Wearable geometry has no invalid index.");
                        if(shared.TryGetValue(filter.name,out var prior))Check(mesh==prior,"Clothing colors/skin changes reuse the same shared wardrobe geometry.");
                        else shared[filter.name]=mesh;
                    }
                    var nodes=actor.GetComponentsInChildren<Transform>(true);var beforeRoot=actor.transform.position;var rootRotation=actor.transform.rotation;
                    var scarf=wardrobe.Find("Woven scarf tail pivot");var initialTail=scarf?scarf.localRotation:Quaternion.identity;
                    for(int frame=0;frame<18;frame++)actor.Tick(.025f,true);
                    Check(actor.transform.position==beforeRoot&&actor.transform.rotation==rootRotation,"Woven clothing cannot move the authoritative avatar root.");
                    if(accessory==5)Check(scarf&&Quaternion.Angle(initialTail,scarf.localRotation)>1,"The actual two-sided scarf tail responds to locomotion.");
                    if(accessory==7)Check(wardrobe.Find("Tailored cape shoulder pivot/Tailored cape hem pivot"),"Premium cape uses the existing articulated shoulder/hem rig.");
                    foreach(string emote in new[]{"wave","cheer","heart","laugh","think","gg","clap","salute","point","dance"})
                    {
                        actor.CancelEmote();Check(actor.PlayEmote(emote),"Every original gesture is compatible with the actual fitted wearable.");
                        for(int frame=0;frame<12;frame++)actor.Tick(.025f,false);
                        Check(actor.transform.position==beforeRoot&&actor.transform.rotation==rootRotation,"Cosmetic gesture animation leaves the source root unchanged.");
                        Check(nodes.All(node=>Finite(node.localPosition)&&Finite(node.localScale)&&float.IsFinite(node.localRotation.w)),"Fitted scarf, headset, glasses and cape remain finite in gestures.");
                    }
                    var held=nodes.Select(node=>new PoseState(node)).ToArray();WorldAnimation.Frozen=true;actor.Tick(.1f,true);
                    Check(Same(nodes,held),"Photo/reduced-motion freeze also freezes the woven tail and cape.");WorldAnimation.Frozen=false;
                    foreach(float invalid in new[]{float.NaN,float.PositiveInfinity,0,-1})actor.Tick(invalid,true);
                    Check(Same(nodes,held),"Invalid animation deltas leave every new wearable transform untouched.");
                    Check(actor.GetComponentsInChildren<Transform>(true).Length==nodes.Length,"Walking and gestures allocate no replacement wearable nodes.");
                    Debug.Log("NUMERION_WARDROBE_ART_BUDGET: accessory="+accessory+" variant="+variant+" renderers="+renderers.Length+" drawnVertices="+renderers.Sum(item=>item.GetComponent<MeshFilter>().sharedMesh.vertexCount));
                    Object.DestroyImmediate(actor.gameObject);actor=null;
                }
            }
            finally{WorldAnimation.Frozen=false;if(actor)Object.DestroyImmediate(actor.gameObject);}
        }

        private static void CheckCombinedWardrobe()
        {
            AvatarVisual actor = null;
            try
            {
                actor = AvatarFactory.Create("Combined wardrobe validation");
                for (int legacy = 1; legacy <= 3; legacy++)
                {
                    actor.ApplyAppearance(new AvatarAppearance { Accessory = legacy, Hat = 3, Backpack = 3 });
                    var model = actor.transform.Find("Customizable explorer");
                    var head = model.Find("Expressive head pivot");
                    Check(!head.Find("Achievement crown") && !model.Find("Science pack cylinder"), "Legacy wardrobe IDs ignore authored aliases.");
                    Check(legacy != 1 || head.Find("Explorer cap"), "Legacy cap ID creates the correct visual.");
                    Check(legacy != 2 || model.Find("Field backpack"), "Legacy backpack ID creates the correct visual.");
                    Check(legacy != 3 || head.Find("Academy hat"), "Legacy academy hat ID creates the correct visual.");
                }

                string[][] looks = {
                    new[]{"Expressive head pivot/Wardrobe storm hood", "Expressive head pivot/Wardrobe field goggles", "Wardrobe trail bandana/Folded bandana pivot",
                        "Wardrobe trail pack", "Wardrobe utility vest", "Left leg/Left shin/Left ankle/Wardrobe hiking boot trim"},
                    new[]{"Expressive head pivot/Wardrobe field headset", "Expressive head pivot/Wardrobe round glasses", "Wardrobe woven scarf/Woven scarf tail pivot",
                        "Wardrobe expedition cape", "Wardrobe bomber jacket", "Left leg/Left shin/Left ankle/Wardrobe high-top trim"}
                };
                int[][] items = { new[]{8, 9, 10, 11, 12, 14}, new[]{6, 4, 5, 7, 13, 15} };
                for (int combination = 0; combination < items.Length; combination++)
                {
                    int encoded = 0;
                    for (int slot = 0; slot < items[combination].Length; slot++)
                        encoded = WardrobeCatalog.WithSlot(encoded, (WardrobeSlot)slot, items[combination][slot]);
                    actor.ApplyAppearance(new AvatarAppearance { Accessory = encoded, Hair = 1, Hat = 3, Backpack = 3 });
                    var model = actor.transform.Find("Customizable explorer");
                    var renderers = actor.GetComponentsInChildren<MeshFilter>(true);
                    Check(looks[combination].All(path => model.Find(path)), "All six selected wardrobe items are simultaneously visible on the actual rig.");
                    Check(renderers.Length <= 80 && renderers.Sum(item => item.sharedMesh.vertexCount) <= 22000, "Six simultaneous items stay within the source avatar budget.");
                    Check(renderers.All(item => item.sharedMesh.normals.All(normal => Finite(normal) && normal.sqrMagnitude > .25f)), "Fitted combinations have valid shading normals.");
                    Check(actor.GetComponentsInChildren<Collider>(true).Length == 0 && actor.GetComponentsInChildren<Light>(true).Length == 0, "Layered cosmetics preserve hitboxes and lighting budget.");
                    Check(!model.Find("Field backpack") && !model.Find("Science pack cylinder"), "No legacy pack duplicates the active back slot.");
                    var tail = model.Find(looks[combination][2]);
                    var previousPose = tail.localRotation;
                    for (int frame = 0; frame < 16; frame++) actor.Tick(.025f, true);
                    Check(Quaternion.Angle(previousPose, tail.localRotation) > 1, "Both neck pieces have stride-driven fabric motion.");
                    Debug.Log("NUMERION_COMBINED_WARDROBE_BUDGET: combination=" + combination + " renderers=" + renderers.Length
                        + " drawnVertices=" + renderers.Sum(item => item.sharedMesh.vertexCount));
                }
                CheckWardrobeLayering(actor);
            }
            finally { if (actor) Object.DestroyImmediate(actor.gameObject); }
        }

        private static void CheckAcademyCollection()
        {
            var actor = AvatarFactory.Create("Academy collection validation");
            int[][] looks = {
                new[] {16, 18, 20, 22, 24, 26},
                new[] {17, 19, 21, 23, 25, 27},
                new[] {28, 29, 30, 31, 32, 33}
            };
            string[][] details = {
                new[] {"Airship cap /", "Survey visor /", "Wind braid /", "Survey satchel /", "Northstar crossover", "Scout cuff"},
                new[] {"Sunwatch helmet /", "Jade monocle /", "Compass pendant /", "Explorer astrolabe /", "Herbarium folded", "Sandstone"},
                new[] {"Navigator hat /", "Mirror glasses /", "Tidal knot /", "Mirror prism /", "Meridian coat /", "Tidal boot /"}
            };
            string[] packPivots = { "Survey satchel pivot", "Explorer astrolabe pivot", "Mirror prism pivot" };
            try
            {
                for (int i = 0; i < looks.Length; i++)
                {
                    int look = 0;
                    for (int slot = 0; slot < looks[i].Length; slot++)
                        look = WardrobeCatalog.WithSlot(look, (WardrobeSlot)slot, looks[i][slot]);
                    actor.ApplyAppearance(new AvatarAppearance { Accessory = look, Hair = (i + 1) % 3, SkinIndex = i + 1 });
                    var model = actor.transform.Find("Customizable explorer");
                    var filters = model.GetComponentsInChildren<MeshFilter>(true);
                    Check(details[i].All(name => filters.Any(filter => filter.name.StartsWith(name, StringComparison.Ordinal))),
                        "Every academy item provides its own visible geometry alongside the other five selected slots.");
                    Check(filters.Length <= 80 && filters.Sum(filter => filter.sharedMesh.vertexCount) <= 22000,
                        "A full academy outfit fits the shared avatar render budget.");
                    Check(filters.All(filter => filter.sharedMesh && filter.sharedMesh.normals.All(n => Finite(n) && n.sqrMagnitude > .25f)),
                        "The academy collection has valid shaded geometry on all layers.");
                    Check(actor.GetComponentsInChildren<Collider>(true).Length == 0 && actor.GetComponentsInChildren<Light>(true).Length == 0,
                        "Academy cosmetics leave the collision and light budget intact.");
                    var straps = model.Find("Fitted shoulder straps").GetComponent<MeshFilter>().sharedMesh;
                    var chest = straps.vertices.Where(v => v.y >= .804f && v.y <= 1.239f).ToArray();
                    Check(chest.Length >= 16 && chest.All(v => v.z > .225f), "The new coats fit underneath the full front harness.");
                    var pack = model.Find(packPivots[i]);
                    for (int frame = 0; frame < 15; frame++) actor.TickTravel(.025f, 0, false, 5, 0);
                    Check(Quaternion.Angle(pack.localRotation, Quaternion.identity) > 2, "Academy field packs move with the travel rig.");
                    if (i == 2)
                    {
                        var hair = model.Find("Expressive head pivot/Short hair fitted under cap and helmet");
                        bool compassWearable = filters.Any(filter => filter.name == "Navigator hat / compass rose and bound brim");
                        Check(hair && compassWearable, "Navigator hair is trimmed beneath the felt crown and its compass pin is visible.");
                        var scarf = model.Find("Tidal knot flutter pivot");
                        foreach (var filter in scarf.GetComponentsInChildren<MeshFilter>())
                        {
                            var placement = model.worldToLocalMatrix * filter.transform.localToWorldMatrix;
                            Check(filter.sharedMesh.vertices.All(vertex => placement.MultiplyPoint3x4(vertex).z > .238f),
                                "The coiled tidal braid stays ahead of the Meridian coat while turning.");
                        }
                    }
                    var nodes = model.GetComponentsInChildren<Transform>(true);
                    var pose = nodes.Select(node => new PoseState(node)).ToArray();
                    WorldAnimation.Frozen = true;
                    actor.Tick(.1f, true);
                    Check(Same(nodes, pose), "Reduced motion freezes the academy wearable pivots.");
                    WorldAnimation.Frozen = false;
                    Debug.Log("NUMERION_ACADEMY_WARDROBE_BUDGET: combination=" + i + " renderers=" + filters.Length
                        + " drawnVertices=" + filters.Sum(filter => filter.sharedMesh.vertexCount));
                }
            }
            finally
            {
                WorldAnimation.Frozen = false;
                Object.DestroyImmediate(actor.gameObject);
            }
        }

        private static void CheckWardrobeLayering(AvatarVisual actor)
        {
            foreach (int jacket in new[] { 0, 12, 13 })
            foreach (int back in new[] { 2, 11 })
            {
                int look = WardrobeCatalog.WithSlot(0, WardrobeSlot.Back, back);
                look = WardrobeCatalog.WithSlot(look, WardrobeSlot.Jacket, jacket);
                actor.ApplyAppearance(new AvatarAppearance { Accessory = look });
                var model = actor.transform.Find("Customizable explorer");
                var straps = model.Find("Fitted shoulder straps").GetComponent<MeshFilter>().sharedMesh;
                var vertices = straps.vertices;
                float frontPocket = jacket == 12 ? .256f : .224f;
                var acrossPocket = vertices.Where(p => p.y >= .804f && p.y <= 1.018f).ToArray();
                Check(acrossPocket.Length >= 16 && acrossPocket.All(p => p.z > frontPocket),
                    "Both woven straps stay entirely over the jacket pocket across its full lower extent.");
                if (jacket == 12)
                    Check(vertices.Where(p => p.y >= 1.073f && p.y <= 1.239f).All(p => p.z > .2245f),
                        "Both woven straps also clear the utility vest upper pockets.");
                Check(straps.normals.All(n => Finite(n) && n.sqrMagnitude > .25f),
                    "Bending the harness over the shoulders preserves valid shading normals.");
                if (back == 11)
                    Check(model.Find("Shoulder strap buckles").GetComponent<MeshFilter>().sharedMesh.bounds.min.z > frontPocket,
                        "The expedition pack buckles follow their straps instead of vanishing into a vest.");
            }

            foreach (int neck in new[] { 5, 10 })
            foreach (int jacket in new[] { 12, 13 })
            {
                int look = WardrobeCatalog.WithSlot(0, WardrobeSlot.Neck, neck);
                look = WardrobeCatalog.WithSlot(look, WardrobeSlot.Jacket, jacket);
                actor.ApplyAppearance(new AvatarAppearance { Accessory = look });
                var model = actor.transform.Find("Customizable explorer");
                var tail = model.Find(neck == 5 ? "Wardrobe woven scarf/Woven scarf tail pivot"
                    : "Wardrobe trail bandana/Folded bandana pivot");
                var surfaces = tail.GetComponentsInChildren<MeshFilter>().Select(filter =>
                    (Filter: filter, Vertices: filter.sharedMesh.vertices)).ToArray();
                for (int frame = 0; frame < 36; frame++)
                {
                    actor.transform.localRotation = Quaternion.Euler(0, frame * 2.3f, 0);
                    actor.TickTravel(.025f, frame < 8 ? 0 : 7.8f, true, 0, 0);
                    float front = jacket == 13 ? .204f : .182f;
                    float clear = float.PositiveInfinity;
                    foreach (var surface in surfaces)
                    {
                        Matrix4x4 toBody = model.worldToLocalMatrix * surface.Filter.transform.localToWorldMatrix;
                        foreach (var vertex in surface.Vertices)
                            clear = Mathf.Min(clear, toBody.MultiplyPoint3x4(vertex).z - front);
                    }
                    Check(clear > .012f, "Animated neck cloth remains visible outside the torso while idling, running and turning.");
                }
            }
        }

        [MenuItem("Numerion/Capture Crafted Character Proofs (Web Built-in)")]
        public static void CaptureAll()
        {
#if UNITY_WEBGL
            if(SystemInfo.graphicsDeviceType==GraphicsDeviceType.Null)throw new InvalidOperationException("Character proof capture needs a real graphics device; omit -nographics.");
            string[] args=Environment.GetCommandLineArgs();int at=Array.IndexOf(args,"-numerionCharacterProofDir");
            string output=at>=0&&at+1<args.Length?Path.GetFullPath(args[at+1]):Path.GetFullPath(Path.Combine(Application.dataPath,"../../lumen-unity/docs/OVERENIE_0.20.0/character-gpu"));
            if(Directory.Exists(output)&&Directory.EnumerateFiles(output).Any())throw new IOException("Character proof destination must be empty.");Directory.CreateDirectory(output);
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);bool frozen=WorldAnimation.Frozen;WorldAnimation.Frozen=false;
            GameObject scene=null;Camera camera=null;
            try
            {
                scene=new GameObject("Numerion isolated actual character GPU proof");
                RenderSettings.ambientMode=AmbientMode.Flat;RenderSettings.ambientLight=new Color(.47f,.51f,.55f);
                var key=new GameObject("Proof key",typeof(Light));key.transform.SetParent(scene.transform,false);key.transform.rotation=Quaternion.Euler(48,-32,0);
                var light=key.GetComponent<Light>();light.type=LightType.Directional;light.intensity=1.15f;light.shadows=LightShadows.Soft;light.color=new Color(1,.94f,.84f);
                var fill=new GameObject("Proof fill",typeof(Light));fill.transform.SetParent(scene.transform,false);fill.transform.rotation=Quaternion.Euler(20,140,0);
                var fillLight=fill.GetComponent<Light>();fillLight.type=LightType.Directional;fillLight.intensity=.36f;fillLight.shadows=LightShadows.None;fillLight.color=new Color(.74f,.84f,1);
                var floor=GameObject.CreatePrimitive(PrimitiveType.Cube);floor.name="Neutral source-model proof floor";
                floor.transform.SetParent(scene.transform,false);floor.transform.localPosition=new Vector3(0,-.075f,0);floor.transform.localScale=new Vector3(20,.14f,15);
                floor.GetComponent<MeshRenderer>().sharedMaterial=LumenMaterials.Get("character-proof-neutral-floor",new Color(.26f,.29f,.28f));
                var cameraObject=new GameObject("Character proof camera",typeof(Camera));cameraObject.transform.SetParent(scene.transform,false);camera=cameraObject.GetComponent<Camera>();
                camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.065f,.085f,.095f);camera.orthographic=true;camera.orthographicSize=1.27f;camera.nearClipPlane=.1f;camera.farClipPlane=50;camera.allowHDR=false;
                var actor=AvatarFactory.Create("Actual source model",new AvatarAppearance{Hair=0,Backpack=1,ColorIndex=2});actor.transform.SetParent(scene.transform,false);actor.SetNameVisible(false);
                camera.transform.position=new Vector3(3.4f,2,6);camera.transform.LookAt(new Vector3(0,1,0));
                for(int frame=0;frame<30;frame++)actor.Tick(.025f,false);
                Capture(camera,Path.Combine(output,"avatar-front-three-quarter.png"));
                actor.transform.rotation=Quaternion.Euler(0,165,0);Capture(camera,Path.Combine(output,"avatar-back-tailoring.png"));actor.transform.rotation=Quaternion.identity;
                for(int hair=0;hair<3;hair++)
                {
                    actor.ApplyAppearance(new AvatarAppearance{Hair=hair,Backpack=hair==2?2:1,ColorIndex=hair+1,SkinIndex=hair});actor.SetNameVisible(false);
                    for(int frame=0;frame<31;frame++)actor.Tick(.025f,true);Capture(camera,Path.Combine(output,"avatar-walk-hair-"+hair+".png"));
                }
                foreach(string gesture in new[]{"clap","salute","point","dance"})
                {
                    actor.ApplyAppearance(new AvatarAppearance{Hair=0,Backpack=0,ColorIndex=2});actor.SetNameVisible(false);actor.CancelEmote();
                    if(!actor.PlayEmote(gesture))throw new InvalidOperationException("Expected production gesture: "+gesture);
                    for(int frame=0;frame<30;frame++)actor.Tick(.02f,false);
                    Capture(camera,Path.Combine(output,"avatar-gesture-"+gesture+".png"));
                }
                for(int accessory=4;accessory<=7;accessory++)
                {
                    actor.ApplyAppearance(new AvatarAppearance{Accessory=accessory,Hair=accessory==5?2:0,Backpack=0,ColorIndex=accessory-3,SkinIndex=accessory-4});
                    actor.SetNameVisible(false);actor.CancelEmote();actor.transform.rotation=Quaternion.Euler(0,-10,0);
                    for(int frame=0;frame<30;frame++)actor.Tick(.025f,false);
                    Capture(camera,Path.Combine(output,"avatar-wardrobe-"+accessory+".png"));
                    if(accessory==7){actor.transform.rotation=Quaternion.Euler(0,165,0);Capture(camera,Path.Combine(output,"avatar-wardrobe-7-back.png"));}
                }
                actor.gameObject.SetActive(false);
                for(int style=1;style<=10;style++)
                {
                    var pet=CompanionModels.Build(scene.transform,style,new Color(.77f,.58f,.30f));pet.localPosition=new Vector3(0,CompanionLife.RootHeight(style),0);pet.localRotation=Quaternion.Euler(0,-20,0);
                    var motion=pet.GetComponent<CompanionModelMotion>();motion.ExternalDriver=true;for(int frame=0;frame<24;frame++)motion.ApplyPose(.025f,CompanionPose.Greet);
                    camera.orthographicSize=.95f;camera.transform.position=new Vector3(2,1.6f,4);camera.transform.LookAt(new Vector3(0,.62f,0));
                    Capture(camera,Path.Combine(output,"pet-"+style.ToString("00")+"-greeting.png"));Object.DestroyImmediate(pet.gameObject);
                }
                File.WriteAllText(Path.Combine(output,"capture-kind.txt"),"Actual Unity Built-in GPU renders of production0.20 source avatar/pet geometry, original poses and four wardrobe accessories. Isolated neutral stage; not browser/mobile-device gameplay screenshots. No painted or generated image overlays.\n");
                Debug.Log("NUMERION_CHARACTER_GPU_PROOFS: "+output+" / twenty-four actual source-model frames");
            }
            finally {WorldAnimation.Frozen=frozen;if(scene)Object.DestroyImmediate(scene);}
#else
            throw new InvalidOperationException("Run character GPU capture in the exported Built-in Web project, with this Editor source copied to it.");
#endif
        }
#if UNITY_WEBGL
        private static void Capture(Camera camera,string path)
        {
            var target=new RenderTexture(1600,1200,24,RenderTextureFormat.ARGB32);var previous=RenderTexture.active;Texture2D pixels=null;
            try
            {
                target.Create();camera.targetTexture=target;camera.Render();RenderTexture.active=target;
                pixels=new Texture2D(target.width,target.height,TextureFormat.RGB24,false);pixels.ReadPixels(new Rect(0,0,target.width,target.height),0,0);pixels.Apply();File.WriteAllBytes(path,pixels.EncodeToPNG());
            }
            finally {camera.targetTexture=null;RenderTexture.active=previous;target.Release();Object.DestroyImmediate(target);if(pixels)Object.DestroyImmediate(pixels);}
        }
#endif
    }
}
#endif
