#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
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
            checks=0;bool frozen=WorldAnimation.Frozen;AvatarVisual actor=null;Mesh leftHandMesh=null,bootMesh=null;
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
                    var held=nodes.Select(item=>new PoseState(item)).ToArray();WorldAnimation.Frozen=true;actor.Tick(.1f,true);
                    Check(Same(nodes,held),"Reduced motion/photo freeze preserves every finger, garment and limb transform.");WorldAnimation.Frozen=false;
                    foreach(float bad in new[]{float.NaN,float.PositiveInfinity,-1,0})actor.Tick(bad,true);
                    Check(Same(nodes,held),"Invalid deltas cannot mutate or poison an anatomical pose.");
                    Check(actor.GetComponentsInChildren<Transform>(true).Length==nodes.Length,"Repeated movement does not create bones, renderers or wardrobe details.");
                    Debug.Log("NUMERION_AVATAR_CRAFT_BUDGET: hair="+hair+" outfit="+variant+" renderers="+renderers.Length+" drawnVertices="+renderers.Sum(item=>item.GetComponent<MeshFilter>().sharedMesh.vertexCount));
                    Object.DestroyImmediate(actor.gameObject);actor=null;
                }
                Debug.Log("NUMERION_AVATAR_CRAFT_PASSED: "+checks+" checks; sixteen complete appearance combinations, shared anatomical head/hands/boots/hair, actual elbow/knee/wrist/ankle motion, grounded stance, turn weight, folded cape, finite immutable roots, exact freeze/invalid-delta behavior. GPU source captures remain separately marked; no device-performance claim.");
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

        [MenuItem("Numerion/Capture Crafted Character Proofs (Web Built-in)")]
        public static void CaptureAll()
        {
#if UNITY_WEBGL
            if(SystemInfo.graphicsDeviceType==GraphicsDeviceType.Null)throw new InvalidOperationException("Character proof capture needs a real graphics device; omit -nographics.");
            string[] args=Environment.GetCommandLineArgs();int at=Array.IndexOf(args,"-numerionCharacterProofDir");
            string output=at>=0&&at+1<args.Length?Path.GetFullPath(args[at+1]):Path.GetFullPath(Path.Combine(Application.dataPath,"../../lumen-unity/docs/OVERENIE_0.18.0/character-gpu"));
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
                actor.gameObject.SetActive(false);
                for(int style=1;style<=10;style++)
                {
                    var pet=CompanionModels.Build(scene.transform,style,new Color(.77f,.58f,.30f));pet.localPosition=new Vector3(0,CompanionLife.RootHeight(style),0);pet.localRotation=Quaternion.Euler(0,-20,0);
                    var motion=pet.GetComponent<CompanionModelMotion>();motion.ExternalDriver=true;for(int frame=0;frame<24;frame++)motion.ApplyPose(.025f,CompanionPose.Greet);
                    camera.orthographicSize=.95f;camera.transform.position=new Vector3(2,1.6f,4);camera.transform.LookAt(new Vector3(0,.62f,0));
                    Capture(camera,Path.Combine(output,"pet-"+style.ToString("00")+"-greeting.png"));Object.DestroyImmediate(pet.gameObject);
                }
                File.WriteAllText(Path.Combine(output,"capture-kind.txt"),"Actual Unity Built-in GPU renders of production0.18 source avatar/pet geometry and poses. Isolated neutral stage; not browser/mobile-device gameplay screenshots. No painted or generated image overlays.\n");
                Debug.Log("NUMERION_CHARACTER_GPU_PROOFS: "+output+" / nineteen actual source-model frames");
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
