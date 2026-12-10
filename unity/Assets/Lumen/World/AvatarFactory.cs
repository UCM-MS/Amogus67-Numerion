using System;
using System.Collections.Generic;
using System.Text;
using Lumen.Core;
using UnityEngine;

namespace Lumen.World
{
    public enum AvatarGesture { None, Wave, Explain, Read, Think, Point, Encourage }

    [Serializable]
    public sealed class AvatarAppearance
    {
        public int ColorIndex;
        public int SkinIndex;
        public int Hair;
        public int Hat;
        public int Backpack = 1;
        public int Pet;
        public int PetGear;
        public int Accessory;
        public AvatarAppearance Copy() => (AvatarAppearance)MemberwiseClone();
    }

    public static class AvatarFactory
    {
        private static readonly Dictionary<PrimitiveType, Mesh> Meshes = new Dictionary<PrimitiveType, Mesh>();

        public static AvatarVisual Create(string playerName, AvatarAppearance appearance = null)
        {
            var root = new GameObject("Explorer / " + playerName);
            var avatar = root.AddComponent<AvatarVisual>();
            avatar.Initialize(playerName, appearance ?? new AvatarAppearance());
            return avatar;
        }

        internal static Transform Part(string name, PrimitiveType type, Transform parent, Vector3 position, Vector3 scale, Color color, float metallic = 0)
        {
            if (!Meshes.TryGetValue(type, out var mesh) || !mesh)
            {
                if (type == PrimitiveType.Cube) mesh = ExplorerCraftMesh.SoftBox;
                else
                {
                    var sample = GameObject.CreatePrimitive(type); sample.SetActive(false);
                    mesh = sample.GetComponent<MeshFilter>().sharedMesh;
                    if (Application.isPlaying) UnityEngine.Object.Destroy(sample); else UnityEngine.Object.DestroyImmediate(sample);
                }
                Meshes[type] = mesh;
            }
            var obj = new GameObject(name);
            obj.transform.SetParent(parent, false); obj.transform.localPosition = position; obj.transform.localScale = scale;
            obj.AddComponent<MeshFilter>().sharedMesh = mesh;
            obj.AddComponent<MeshRenderer>().sharedMaterial = LumenMaterials.Get("avatar-" + ColorUtility.ToHtmlStringRGB(color) + "-" + metallic, color, metallic, 0.48f);
            return obj.transform;
        }
    }

    public sealed partial class AvatarVisual : MonoBehaviour
    {
        public GameObject Root => gameObject;
        public AvatarAppearance Appearance { get; private set; }
        public string PlayerName { get; private set; }
        private Transform model;
        private Transform armLeft, armRight, legLeft, legRight, head;
        private Transform elbowLeft,elbowRight,kneeLeft,kneeRight,handLeft,handRight,ankleLeft,ankleRight,jacket,capeHem;
        private MeshRenderer soleLeft,soleRight;
        private float turnWeight,craftClock;
        private float travelPace, airPose, landingPose;
        private Transform fieldPack;
        private Vector3 jacketRestScale;
        private Quaternion lastRootRotation;
        private bool rigSampled;
        private readonly Transform[] eyes = new Transform[2];
        private readonly Transform[] glints = new Transform[2];
        private readonly Transform[] brows = new Transform[2];
        private Transform mouth;
        private Transform mentorProp;
        private int mentorRole = -1;
        private Transform pet;
        private CompanionLife companionLife;
        private bool companionWorld;
        public CompanionLife CompanionBehaviour => companionLife;
        private TextMesh label;
        private float gait, locomotion;
        private bool visible = true;
        private bool nameVisible = true;

        internal void Initialize(string playerName, AvatarAppearance appearance)
        {
            label = WorldLabels.Create(transform, "", new Vector3(0, 2.32f, 0), 0.62f, new Color(0.15f, 0.2f, 0.3f));
            SetName(playerName); ApplyAppearance(appearance);
        }

        public void SetName(string playerName)
        {
            var clean = new StringBuilder(20);
            foreach (char ch in playerName ?? "Objaviteľ")
            {
                if (!char.IsControl(ch)) clean.Append(ch);
                if (clean.Length == 20) break;
            }
            PlayerName = clean.ToString().Trim();
            if (PlayerName.Length == 0) PlayerName = "Objaviteľ";
            gameObject.name = "Explorer / " + PlayerName;
            if (label) label.text = PlayerName;
        }

        public void ApplyAppearance(AvatarAppearance appearance)
        {
            Appearance = (appearance ?? new AvatarAppearance()).Copy();
            if (model) { model.gameObject.SetActive(false); if (Application.isPlaying) Destroy(model.gameObject); else DestroyImmediate(model.gameObject); }
            if (pet) { pet.gameObject.SetActive(false); if (Application.isPlaying) Destroy(pet.gameObject); else DestroyImmediate(pet.gameObject); }
            var group = new GameObject("Customizable explorer"); group.transform.SetParent(transform, false); model = group.transform;
            mentorProp = null;
            capeHem=null;
            fieldPack = null;
            scarfTail=null;
            mentorRole = -1;
            locomotion = travelPace = airPose = landingPose = 0;
            turnWeight=craftClock=0;rigSampled=false;
            companionLife = null;
            Color outfit = LumenMaterials.OutfitColors[LumenMaterials.Wrap(Appearance.ColorIndex, LumenMaterials.OutfitColors.Length)];
            Color skin = LumenMaterials.SkinColors[LumenMaterials.Wrap(Appearance.SkinIndex, LumenMaterials.SkinColors.Length)];
            Color dark = new Color(0.17f, 0.22f, 0.32f);
            Color hair = Appearance.SkinIndex % 2 == 0 ? new Color(0.25f, 0.19f, 0.22f) : new Color(0.4f, 0.26f, 0.16f);
            Color pale = new Color(0.98f, 0.95f, 0.86f);
            int headwear = WardrobeCatalog.GetSlot(Appearance.Accessory, WardrobeSlot.Head);
            int jacketStyle = WardrobeCatalog.GetSlot(Appearance.Accessory, WardrobeSlot.Jacket);
            int bootStyle = WardrobeCatalog.GetSlot(Appearance.Accessory, WardrobeSlot.Boots);
            Color cloth = jacketStyle switch
            {
                24 or 25 => AvatarCraftDetails.AcademyJacketColor(jacketStyle, outfit),
                32 => AvatarCraftDetails.MeridianCoatColor(outfit),
                _ => outfit
            };
            Color sleeve = jacketStyle switch
            {
                12 => Color.Lerp(outfit, dark, .68f),
                13 => Color.Lerp(outfit, pale, .38f),
                24 => Color.Lerp(cloth, new Color(.29f, .32f, .49f), .48f),
                25 => Color.Lerp(cloth, new Color(.20f, .32f, .26f), .48f),
                32 => Color.Lerp(cloth, new Color(.28f, .33f, .43f), .29f),
                _ => outfit
            };
            jacketRestScale = jacketStyle switch
            {
                13 => new Vector3(.71f, .58f, .405f),
                24 => new Vector3(.69f, .58f, .39f),
                25 => new Vector3(.70f, .58f, .40f),
                32 => new Vector3(.69f, .58f, .39f),
                _ => new Vector3(.67f, .58f, .36f)
            };
            jacket = AvatarFactory.Part("Explorer jacket", PrimitiveType.Cube, model, new Vector3(0, 1, 0), jacketRestScale, cloth);
            if (jacketStyle == 0)
            {
                AvatarFactory.Part("Jacket zip", PrimitiveType.Cube, model, new Vector3(0, 1, 0.19f), new Vector3(0.025f, 0.55f, 0.02f), pale);
                AvatarFactory.Part("Academy badge", PrimitiveType.Sphere, model, new Vector3(-0.19f, 1.15f, 0.2f), Vector3.one * 0.1f, new Color(0.97f, 0.81f, 0.35f), 0.7f);
            }
            head = new GameObject("Expressive head pivot").transform; head.SetParent(model, false); head.localPosition = new Vector3(0, 1.52f, 0);
            FacePart("Face", PrimitiveType.Sphere, new Vector3(0, 1.52f, 0), new Vector3(0.58f, 0.58f, 0.53f), skin).GetComponent<MeshFilter>().sharedMesh=AvatarCraftDetails.HeadMesh;
            AvatarFactory.Part("Explorer neck",PrimitiveType.Cylinder,model,new Vector3(0,1.285f,0),new Vector3(.235f,.11f,.22f),skin);
            for (int side = -1; side <= 1; side += 2)
            {
                int index = side < 0 ? 0 : 1;
                eyes[index] = FacePart("Eye", PrimitiveType.Sphere, new Vector3(side * 0.12f, 1.56f, 0.247f), new Vector3(0.055f, 0.07f, 0.035f), pale);
                glints[index] = FacePart("Eye glint", PrimitiveType.Sphere, new Vector3(side * 0.12f - 0.006f, 1.571f, 0.269f), Vector3.one * 0.013f, pale);
                FacePart("Ear", PrimitiveType.Sphere, new Vector3(side * .285f, 1.51f, -.005f), new Vector3(.085f,.14f,.085f), skin);
                var brow = FacePart("Eyebrow", PrimitiveType.Cube, new Vector3(side * .12f,1.64f,.235f), new Vector3(.083f,.021f,.025f), hair);
                brow.localRotation = Quaternion.Euler(0,0,-side*7);
                brows[index] = brow;
            }
            mouth = FacePart("Smile", PrimitiveType.Cube, new Vector3(0, 1.405f, 0.255f), new Vector3(0.13f, 0.025f, 0.02f), dark);
            mouth.GetComponent<MeshFilter>().sharedMesh=AvatarCraftDetails.SmileMesh;
            armLeft = Limb("Left arm", new Vector3(-0.42f, 1.2f, 0), new Vector3(0.22f, 0.29f, 0.25f), sleeve);
            armRight = Limb("Right arm", new Vector3(0.42f, 1.2f, 0), new Vector3(0.22f, 0.29f, 0.25f), sleeve);
            elbowLeft=ChildLimb("Left forearm",armLeft,new Vector3(0,-.27f,0),new Vector3(.19f,.235f,.22f),sleeve);
            elbowRight=ChildLimb("Right forearm",armRight,new Vector3(0,-.27f,0),new Vector3(.19f,.235f,.22f),sleeve);
            handLeft=Hand("Left hand",elbowLeft,skin,-1);handRight=Hand("Right hand",elbowRight,skin,1);
            legLeft = Limb("Left leg", new Vector3(-0.18f, 0.72f, 0), new Vector3(0.26f, 0.30f, 0.29f), dark);
            legRight = Limb("Right leg", new Vector3(0.18f, 0.72f, 0), new Vector3(0.26f, 0.30f, 0.29f), dark);
            kneeLeft=ChildLimb("Left shin",legLeft,new Vector3(0,-.28f,0),new Vector3(.235f,.30f,.255f),dark);
            kneeRight=ChildLimb("Right shin",legRight,new Vector3(0,-.28f,0),new Vector3(.235f,.30f,.255f),dark);
            ankleLeft = Boot("Left", kneeLeft, bootStyle, outfit, pale); ankleRight = Boot("Right", kneeRight, bootStyle, outfit, pale);
            BuildGarmentCraft(outfit, pale, dark, jacketStyle, bootStyle);
            if (headwear is 16 or 17 or 28)
            {
                if (LumenMaterials.Wrap(Appearance.Hair, 4) != 3) AvatarCraftDetails.AddCappedHair(head, hair);
            }
            else if (headwear != 8) BuildHair(hair);
            AvatarCraftDetails.Add(model,head,armLeft,armRight,elbowLeft,elbowRight,handLeft,handRight,ankleLeft,ankleRight,skin,cloth,sleeve,jacketStyle,bootStyle);
            BuildWardrobe(outfit, dark, pale);
            BuildPet(Appearance.Pet, outfit);
            SetVisible(visible);
        }

        private Transform Limb(string name, Vector3 position, Vector3 size, Color tint)
        {
            var pivot = new GameObject(name).transform; pivot.SetParent(model, false); pivot.localPosition = position;
            AvatarFactory.Part("Clothing", PrimitiveType.Cube, pivot, Vector3.down * size.y * 0.5f, size, tint);
            return pivot;
        }
        private static Transform ChildLimb(string name,Transform parent,Vector3 position,Vector3 size,Color tint)
        {
            var pivot=new GameObject(name).transform;pivot.SetParent(parent,false);pivot.localPosition=position;
            AvatarFactory.Part("Tailored articulated sleeve or trouser",PrimitiveType.Cube,pivot,Vector3.down*size.y*.5f,size,tint);return pivot;
        }
        private static Transform Hand(string name,Transform parent,Color skin,int side)
        {
            var pivot=new GameObject(name).transform;pivot.SetParent(parent,false);pivot.localPosition=new Vector3(0,-.25f,0);
            AvatarCraftDetails.Attach("Sculpted palm and relaxed fingers",pivot,AvatarCraftDetails.HandMesh(side),skin,true);return pivot;
        }
        private static Transform Boot(string side, Transform parent, int style, Color outfit, Color pale)
        {
            var pivot = new GameObject(side + " ankle").transform;
            pivot.SetParent(parent, false);
            pivot.localPosition = new Vector3(0, -.35f, .07f);
            Color tint = style switch
            {
                14 => new Color(.34f, .24f, .17f),
                15 => Color.Lerp(outfit, pale, .3f),
                26 or 27 => AvatarCraftDetails.AcademyBootColor(style),
                33 => AvatarCraftDetails.TidalBootColor,
                _ => pale
            };
            var boot = AvatarFactory.Part(side + " shoe", PrimitiveType.Cube, pivot, Vector3.zero, new Vector3(.29f, .17f, .42f), tint);
            boot.GetComponent<MeshFilter>().sharedMesh = AvatarCraftDetails.BootForStyle(style);
            return pivot;
        }

        private Transform FacePart(string name, PrimitiveType type, Vector3 position, Vector3 size, Color color, float metallic = 0)
        { return AvatarFactory.Part(name, type, head, position - Vector3.up * 1.52f, size, color, metallic); }

        private void BuildGarmentCraft(Color outfit, Color pale, Color dark, int jacketStyle, int bootStyle)
        {
            Color seam = Color.Lerp(outfit, dark, .35f);
            if (jacketStyle == 0)
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    var collar = AvatarFactory.Part("Folded field-jacket collar", PrimitiveType.Cube, model,
                        new Vector3(side * .105f, 1.29f,.17f),new Vector3(.16f,.12f,.08f),pale);
                    collar.localRotation=Quaternion.Euler(15,0,side*22);
                    AvatarFactory.Part("Jacket stitched pocket",PrimitiveType.Cube,model,new Vector3(side*.215f,.89f,.19f),new Vector3(.17f,.13f,.025f),seam);
                    AvatarFactory.Part("Pocket flap",PrimitiveType.Cube,model,new Vector3(side*.215f,.965f,.21f),new Vector3(.18f,.035f,.025f),outfit);
                }
                AvatarFactory.Part("Jacket lower hem",PrimitiveType.Cube,model,new Vector3(0,.725f,0),new Vector3(.67f,.045f,.37f),seam);
            }
            Color sole = bootStyle switch
            {
                15 => pale,
                26 => new Color(.19f, .13f, .13f),
                27 => new Color(.37f, .26f, .19f),
                _ => dark
            };
            soleLeft=AvatarFactory.Part("Left boot sole",PrimitiveType.Cube,ankleLeft,new Vector3(0,-.075f,0),new Vector3(.30f,.035f,.43f),sole).GetComponent<MeshRenderer>();
            soleRight=AvatarFactory.Part("Right boot sole",PrimitiveType.Cube,ankleRight,new Vector3(0,-.075f,0),new Vector3(.30f,.035f,.43f),sole).GetComponent<MeshRenderer>();
        }

        private void BuildHair(Color hairColor)
        {
            int style = LumenMaterials.Wrap(Appearance.Hair, 4);
            if (style == 3) return;
            AvatarCraftDetails.Attach("Sculpted layered hair",head,AvatarCraftDetails.HairMesh(style),hairColor,true);
            AvatarCraftDetails.AddHairDetail(head,style,hairColor);
        }

        private void BuildHat(Color outfit, Color pale, int style)
        {
            switch (style)
            {
                case 1:
                    FacePart("Explorer cap", PrimitiveType.Sphere, new Vector3(0, 1.8f, 0), new Vector3(0.69f, 0.24f, 0.66f), outfit);
                    FacePart("Cap visor", PrimitiveType.Cube, new Vector3(0, 1.77f, 0.3f), new Vector3(0.56f, 0.055f, 0.34f), outfit);
                    break;
                case 2:
                    FacePart("Academy hat brim", PrimitiveType.Cylinder, new Vector3(0, 1.85f, 0), new Vector3(0.85f, 0.04f, 0.85f), outfit);
                    FacePart("Academy hat", PrimitiveType.Cylinder, new Vector3(0, 2, 0), new Vector3(0.55f, 0.18f, 0.55f), outfit);
                    FacePart("Hat band", PrimitiveType.Cylinder, new Vector3(0, 1.91f, 0), new Vector3(0.57f, 0.035f, 0.57f), pale);
                    break;
                case 3:
                    FacePart("Achievement crown", PrimitiveType.Cylinder, new Vector3(0, 1.84f, 0), new Vector3(0.64f, 0.07f, 0.64f), new Color(0.97f, 0.8f, 0.3f), 0.6f);
                    for (int point = 0; point < 5; point++)
                    {
                        float a = point * Mathf.PI * 2 / 5;
                        FacePart("Crown point", PrimitiveType.Cube, new Vector3(Mathf.Cos(a) * 0.25f, 1.98f, Mathf.Sin(a) * 0.25f), new Vector3(0.1f, 0.23f, 0.1f), new Color(0.97f, 0.8f, 0.3f), 0.6f);
                    }
                    break;
            }
        }

        private void BuildBackpack(Color outfit, Color dark, int style, int jacketStyle)
        {
            if (style == 0) return;
            AvatarCraftDetails.AddPackHarness(model, Color.Lerp(outfit, dark, .55f), jacketStyle);
            if (style == 2)
                capeHem=AvatarCraftDetails.AddCape(model,outfit);
            else
            {
                fieldPack = AvatarCraftDetails.AddFieldPack(model, outfit, dark);
                if (style == 3)
                    for (int side = -1; side <= 1; side += 2)
                        AvatarFactory.Part("Science pack cylinder", PrimitiveType.Cylinder, fieldPack, new Vector3(side * .27f, -.055f, -.07f), new Vector3(.16f, .3f, .16f), new Color(.73f, .82f, .88f), .75f);
            }
        }

        private void BuildPet(int style, Color accent)
        {
            pet = CompanionModels.Build(transform, style, accent, Appearance.PetGear);
            if (pet) pet.localPosition = new Vector3(1.1f, 0.5f, -0.8f);
            if (companionWorld) ConfigureCompanionWorld();
        }

        /// <summary>Opt-in only for actual world avatars. Portraits, statues and battle models keep presentation-only pets.</summary>
        public void ConfigureCompanionWorld(bool active = true)
        {
            companionWorld = active;
            if (!pet) { companionLife = null; return; }
            var motion = pet.GetComponent<CompanionModelMotion>();
            if (active)
            {
                companionLife = pet.GetComponent<CompanionLife>() ?? pet.gameObject.AddComponent<CompanionLife>();
                companionLife.enabled = true; companionLife.Initialize(transform,motion);
            }
            else
            {
                if (companionLife) { companionLife.enabled = false; if (Application.isPlaying) Destroy(companionLife); else DestroyImmediate(companionLife); }
                companionLife = null;if(motion){motion.ExternalDriver=false;if(motion.VisualRig)motion.VisualRig.gameObject.SetActive(true);motion.ResetPose();}
                pet.localPosition = new Vector3(1.1f,.5f,-.8f);pet.localRotation=Quaternion.identity;
            }
        }

        public void Tick(float deltaTime, bool moving) => TickPose(deltaTime, moving ? 1 : 0, true, 0, 0);

        public void TickTravel(float deltaTime, float groundSpeed, bool grounded, float verticalSpeed, float landingSpeed)
        {
            if (!float.IsFinite(groundSpeed) || !float.IsFinite(verticalSpeed) || !float.IsFinite(landingSpeed)) return;
            TickPose(deltaTime, Mathf.Clamp(groundSpeed / 5.4f, 0, 1.5f), grounded, verticalSpeed, landingSpeed);
        }

        private void TickPose(float deltaTime, float travel, bool grounded, float verticalSpeed, float landingSpeed)
        {
            if (!model || WorldAnimation.Frozen) return;
            if (!float.IsFinite(deltaTime) || deltaTime <= 0) return;
            float dt = Mathf.Min(deltaTime,.1f);
            float turn=rigSampled?Mathf.Clamp(Mathf.DeltaAngle(lastRootRotation.eulerAngles.y,transform.eulerAngles.y)/(dt*180),-1,1):0;
            lastRootRotation=transform.rotation;rigSampled=true;craftClock+=dt;
            turnWeight=Mathf.Lerp(turnWeight,turn,1-Mathf.Exp(-dt*7));
            travelPace = Mathf.Lerp(travelPace, travel, 1 - Mathf.Exp(-dt * 12));
            airPose = Mathf.Lerp(airPose, grounded ? 0 : 1, 1 - Mathf.Exp(-dt * 16));
            landingPose = Mathf.Max(landingPose * Mathf.Exp(-dt * 13), Mathf.InverseLerp(2, 9, landingSpeed));
            float sprint = Mathf.InverseLerp(1, 7.8f / 5.4f, travelPace);
            float ascent = Mathf.InverseLerp(-4, 5, verticalSpeed);
            locomotion = Mathf.MoveTowards(locomotion, grounded ? Mathf.Clamp01(travel) : 0, dt * 6);
            gait = Mathf.Repeat(gait + dt * (2.4f + locomotion * (7.4f + sprint * 3.4f)) * locomotion, Mathf.PI * 2);
            float stride = Mathf.Sin(gait), transfer = Mathf.Cos(gait), idle = Mathf.Sin(craftClock * 1.65f);
            float strideAngle = stride * locomotion * (28 + sprint * 10);
            float armSwing = Mathf.Sin(gait - .25f) * locomotion * (24 + sprint * 11);
            armLeft.localRotation = Quaternion.Euler(armSwing + idle, stride * locomotion * 3, -4 - locomotion * 3);
            armRight.localRotation = Quaternion.Euler(-armSwing + idle, stride * locomotion * 3, 4 + locomotion * 3);
            legLeft.localRotation = Quaternion.Euler(-strideAngle, transfer * locomotion * -3, -transfer * locomotion * 2);
            legRight.localRotation = Quaternion.Euler(strideAngle, transfer * locomotion * 3, -transfer * locomotion * 2);
            model.localPosition = new Vector3(transfer * locomotion * .026f,
                idle * .004f + (1 - Mathf.Cos(gait * 2)) * locomotion * .012f - landingPose * .11f, 0);
            model.localRotation = Quaternion.Euler(locomotion * (3 + sprint * 7 + transfer * 1.2f) + landingPose * 13, stride * 4 * locomotion,
                transfer * locomotion * 2.5f - turnWeight * (1.5f + locomotion * 3));
            if (head) head.localRotation = Quaternion.Euler(Mathf.Lerp(idle * 1.5f, -2 - transfer, locomotion),
                Mathf.Sin(craftClock * .68f) * 3 + turnWeight * 10 - stride * locomotion * 3, turnWeight * 2 - transfer * locomotion * 2);
            if (mouth) mouth.localScale = new Vector3(.13f,.025f,.02f);
            // A short eyelid motion, rather than constantly changing the whole facial expression.
            float blinkPhase = Mathf.Repeat(craftClock + .7f + Appearance.SkinIndex * .41f, 5.7f);
            float open = blinkPhase < .20f ? Mathf.Abs(blinkPhase - .10f) / .10f : 1;
            for (int i=0;i<eyes.Length;i++)
            {
                if (eyes[i]) eyes[i].localScale = new Vector3(.055f, .07f * Mathf.Max(.06f,open), .035f);
                if (glints[i]) glints[i].localScale = Vector3.one * (.013f * Mathf.Max(.06f,open));
                if (brows[i]) brows[i].localRotation = Quaternion.Euler(0,0,i == 0 ? 7 : -7);
            }
            if (pet && !companionLife)
            {
                pet.localPosition = new Vector3(1.1f, 0.5f + Mathf.Sin(craftClock * 1.8f) * 0.07f, -0.8f);
                pet.localRotation = Quaternion.Euler(0, Mathf.Sin(craftClock * .9f) * 8, 0);
            }
            if (airPose > .001f)
            {
                float tuck = Mathf.Lerp(12, 36, ascent);
                armLeft.localRotation = Quaternion.Slerp(armLeft.localRotation, Quaternion.Euler(-tuck, 8, -27), airPose);
                armRight.localRotation = Quaternion.Slerp(armRight.localRotation, Quaternion.Euler(8, -8, 26), airPose);
                legLeft.localRotation = Quaternion.Slerp(legLeft.localRotation, Quaternion.Euler(-tuck, 0, -5), airPose);
                legRight.localRotation = Quaternion.Slerp(legRight.localRotation, Quaternion.Euler(Mathf.Lerp(4, -13, ascent), 0, 6), airPose);
                model.localRotation = Quaternion.Slerp(model.localRotation, Quaternion.Euler(Mathf.Lerp(11, 3, ascent), -4, 3), airPose);
            }
            AdvanceEmote(dt, travel > .06f || !grounded);
            AdvanceCraftRig(dt, grounded, ascent);
            ApplyNewEmotePose();
            AdvanceWardrobeCraft();
        }

        private void AdvanceCraftRig(float dt, bool grounded, float ascent)
        {
            if(!elbowLeft||!kneeLeft||!ankleLeft)return;
            float blend=1-Mathf.Exp(-dt*15),beat=Mathf.Sin(gait);
            float leftBend=-7-locomotion*(11+beat*5),rightBend=-7-locomotion*(11-beat*5),leftWrist=0,rightWrist=0,rightElbowRoll=0;
            switch(ActiveEmote)
            {
                case "wave":rightBend=-14;break;
                case "clap":leftBend=rightBend=-4;leftWrist=75;rightWrist=-75;break;
                case "salute":rightBend=0;rightElbowRoll=100;rightWrist=-6;break;
                case "point":rightBend=-8;rightWrist=-12;break;
                case "heart":leftBend=rightBend=-38;leftWrist=20;rightWrist=-20;break;
                case "laugh":leftBend=rightBend=-22;break;
                case "think":rightBend=-37;leftBend=-15;break;
                case "cheer":case "dance":leftBend=-26-Mathf.Sin(EmoteTime*6)*12;rightBend=-26+Mathf.Sin(EmoteTime*6)*12;break;
            }
            elbowLeft.localRotation=Quaternion.Slerp(elbowLeft.localRotation,Quaternion.Euler(leftBend,0,0),blend);
            elbowRight.localRotation=Quaternion.Slerp(elbowRight.localRotation,Quaternion.Euler(rightBend,0,rightElbowRoll),blend);
            float swingPhase = Mathf.Sin(gait + .44f);
            float leftLift = Mathf.Max(0, -swingPhase) * locomotion, rightLift = Mathf.Max(0, swingPhase) * locomotion;
            float leftKnee = Mathf.Lerp(leftLift * 39, Mathf.Lerp(17, 44, ascent), airPose) + landingPose * 26;
            float rightKnee = Mathf.Lerp(rightLift * 39, Mathf.Lerp(13, 29, ascent), airPose) + landingPose * 26;
            if(ActiveEmote=="dance"||ActiveEmote=="cheer")
            {leftKnee+=Mathf.Max(0,Mathf.Sin(EmoteTime*6))*14;rightKnee+=Mathf.Max(0,-Mathf.Sin(EmoteTime*6))*14;}
            kneeLeft.localRotation=Quaternion.Slerp(kneeLeft.localRotation,Quaternion.Euler(leftKnee,0,0),blend);
            kneeRight.localRotation=Quaternion.Slerp(kneeRight.localRotation,Quaternion.Euler(rightKnee,0,0),blend);
            handLeft.localRotation=Quaternion.Slerp(handLeft.localRotation,Quaternion.Euler(-3-locomotion*beat*3,leftWrist,locomotion*3),blend);
            handRight.localRotation=Quaternion.Slerp(handRight.localRotation,Quaternion.Euler(-3+locomotion*beat*3,rightWrist,-locomotion*3),blend);
            // The planted foot keeps a level sole. The swinging ankle rolls through the step.
            ankleLeft.localRotation = Quaternion.Inverse(model.localRotation * legLeft.localRotation * kneeLeft.localRotation)
                * Quaternion.Euler(leftLift * Mathf.Cos(gait) * 15, 0, 0);
            ankleRight.localRotation = Quaternion.Inverse(model.localRotation * legRight.localRotation * kneeRight.localRotation)
                * Quaternion.Euler(-rightLift * Mathf.Cos(gait) * 15, 0, 0);
            if(grounded&&ActiveEmote.Length==0&&soleLeft&&soleRight)
            {
                float contact=Mathf.Min(soleLeft.bounds.min.y,soleRight.bounds.min.y),floor=transform.position.y-.0025f;
                model.position+=Vector3.up*Mathf.Clamp(floor-contact,-.16f,.16f);
            }
            float breath = Mathf.Sin(craftClock * 1.65f);
            if(jacket)jacket.localScale=Vector3.Scale(jacketRestScale,new Vector3(1,1+breath*.004f,1+breath*.006f));
            if (fieldPack)
            {
                var packPose = Quaternion.Euler(locomotion * beat * 4 - airPose * 8 + landingPose * 13, 0, -turnWeight * 6);
                fieldPack.localRotation = Quaternion.Slerp(fieldPack.localRotation, packPose, 1 - Mathf.Exp(-dt * 8));
            }
            if(capeHem)
            {
                capeHem.parent.localRotation=Quaternion.Euler(2+locomotion*9,Mathf.Sin(craftClock)*1.2f,turnWeight*-3);
                capeHem.localRotation=Quaternion.Euler(3+Mathf.Sin(craftClock*2+gait)*(2+locomotion*7),0,Mathf.Sin(craftClock*1.3f)*1.5f+turnWeight*2);
            }
        }

        /// <summary>Small role props are created only for mentors and their dialogue portraits.</summary>
        public void ConfigureMentor(int role)
        {
            if (!model || mentorProp) return;
            mentorRole = Mathf.Clamp(role,0,2);
            mentorProp = new GameObject(role == 1 ? "Tobi / open field textbook" : role == 2 ? "Ema / arena tactics folio" : "Mira / explorer compass").transform;
            mentorProp.SetParent(model,false);
            Color brass = new Color(.72f,.56f,.29f), paper = new Color(.90f,.86f,.72f), ink = new Color(.18f,.27f,.29f);
            if (role == 1)
            {
                mentorProp.localPosition = new Vector3(0,1.14f,.40f); mentorProp.localRotation=Quaternion.Euler(18,0,0);
                for (int side=-1;side<=1;side+=2)
                {
                    var cover=AvatarFactory.Part("Cloth-bound textbook cover",PrimitiveType.Cube,mentorProp,new Vector3(side*.15f,-.025f,0),new Vector3(.29f,.038f,.30f),ink);
                    cover.localRotation=Quaternion.Euler(0,0,side*9);
                    var pages=AvatarFactory.Part("Ivory paper pages",PrimitiveType.Cube,mentorProp,new Vector3(side*.14f,.014f,0),new Vector3(.26f,.035f,.275f),paper);
                    pages.localRotation=cover.localRotation;
                    for(int line=0;line<3;line++)
                        AvatarFactory.Part("Fine ruled explanation",PrimitiveType.Cube,mentorProp,new Vector3(side*.14f,.042f,-.07f+line*.055f),new Vector3(.15f,.004f,.008f),new Color(.49f,.49f,.42f));
                }
                AvatarFactory.Part("Book spine",PrimitiveType.Cube,mentorProp,Vector3.down*.03f,new Vector3(.027f,.05f,.31f),brass);
            }
            else if (role == 2)
            {
                mentorProp.localPosition = new Vector3(-.43f,.83f,.20f); mentorProp.localRotation=Quaternion.Euler(-15,0,-8);
                AvatarFactory.Part("Leather tactics folio",PrimitiveType.Cube,mentorProp,Vector3.zero,new Vector3(.27f,.35f,.055f),ink);
                AvatarFactory.Part("Paper insert",PrimitiveType.Cube,mentorProp,new Vector3(0,.015f,.034f),new Vector3(.22f,.29f,.008f),paper);
                AvatarFactory.Part("Folio brass clasp",PrimitiveType.Cube,mentorProp,new Vector3(0,.17f,.045f),new Vector3(.10f,.045f,.02f),brass,.45f);
            }
            else
            {
                mentorProp.localPosition=new Vector3(-.39f,.79f,.13f); mentorProp.localRotation=Quaternion.Euler(25,0,0);
                AvatarFactory.Part("Compass brass rim",PrimitiveType.Cylinder,mentorProp,Vector3.zero,new Vector3(.19f,.025f,.19f),brass,.55f);
                AvatarFactory.Part("Compass face",PrimitiveType.Cylinder,mentorProp,Vector3.up*.027f,new Vector3(.15f,.004f,.15f),paper);
                var needle=AvatarFactory.Part("Compass needle",PrimitiveType.Cube,mentorProp,Vector3.up*.035f,new Vector3(.018f,.008f,.11f),ink);
                needle.localRotation=Quaternion.Euler(0,28,0);
            }
            if (role != 1) mentorProp.SetParent(handLeft,true);
        }

        public void TickMentor(float deltaTime, bool moving, AvatarGesture gesture, float phase, bool speaking = false)
        {
            if (!model || WorldAnimation.Frozen || !float.IsFinite(phase) || !float.IsFinite(deltaTime) || deltaTime <= 0) return;
            Quaternion previousLeft = armLeft.localRotation, previousRight = armRight.localRotation, previousHead = head.localRotation;
            Tick(deltaTime,moving);
            if (mentorProp) mentorProp.gameObject.SetActive(!moving && gesture != AvatarGesture.Wave && (mentorRole != 1 || gesture == AvatarGesture.Read));
            float beat = Mathf.Sin(phase*2.8f);
            if (!moving && gesture == AvatarGesture.Wave)
            {
                armRight.localRotation=Quaternion.Euler(-14,5,150+Mathf.Sin(phase*8)*13);
                head.localRotation=Quaternion.Euler(0,-5,Mathf.Sin(phase*2)*3);
            }
            else if (!moving && gesture == AvatarGesture.Read)
            {
                armLeft.localRotation=Quaternion.Euler(-62,-12,-18);
                armRight.localRotation=Quaternion.Euler(-62,12,18);
                head.localRotation=Quaternion.Euler((speaking ? 6 : 13)+beat*1.2f,Mathf.Sin(phase*.5f)*3,0);
            }
            else if (!moving && gesture == AvatarGesture.Think)
            {
                armRight.localRotation=Quaternion.Euler(-125,16,14);
                armLeft.localRotation=Quaternion.Euler(-28,-12,-12);
                head.localRotation=Quaternion.Euler(-3,7,4);
                if (brows[1]) brows[1].localRotation=Quaternion.Euler(0,0,4);
            }
            else if (!moving && gesture == AvatarGesture.Explain)
            {
                armRight.localRotation=Quaternion.Euler(-48+beat*8,-14,-30+beat*6);
                armLeft.localRotation=Quaternion.Euler(-15,0,-8);
                head.localRotation=Quaternion.Euler(beat*2.3f,Mathf.Sin(phase*.7f)*4,0);
            }
            else if (!moving && gesture == AvatarGesture.Point)
            {
                armRight.localRotation=Quaternion.Euler(-76,-12,28+beat*4);
                armLeft.localRotation=Quaternion.Euler(-12,0,-10);
                head.localRotation=Quaternion.Euler(-2,Mathf.Sin(phase*.6f)*5,-2);
            }
            else if (!moving && gesture == AvatarGesture.Encourage)
            {
                armLeft.localRotation=Quaternion.Euler(-50+beat*4,-8,-32);
                armRight.localRotation=Quaternion.Euler(-58+beat*4,8,32);
                head.localRotation=Quaternion.Euler(Mathf.Sin(phase*1.7f)*3,0,0);
            }
            // Poses blend through the previous rig instead of snapping between walk, book and welcome.
            float blend = 1 - Mathf.Exp(-Mathf.Min(deltaTime,.1f) * 12);
            armLeft.localRotation = Quaternion.Slerp(previousLeft,armLeft.localRotation,blend);
            armRight.localRotation = Quaternion.Slerp(previousRight,armRight.localRotation,blend);
            head.localRotation = Quaternion.Slerp(previousHead,head.localRotation,1-Mathf.Exp(-Mathf.Min(deltaTime,.1f)*8));
            if (!moving && mouth && (speaking || gesture == AvatarGesture.Explain))
                mouth.localScale = new Vector3(.12f,.025f+Mathf.Max(0,Mathf.Sin(phase*11))*.018f,.02f);
            if(!moving&&elbowLeft)
            {
                float left=gesture==AvatarGesture.Read?-33:gesture==AvatarGesture.Encourage?-25:-9;
                float right=gesture==AvatarGesture.Read?-33:gesture==AvatarGesture.Think?-37:gesture==AvatarGesture.Encourage?-25:gesture==AvatarGesture.Explain?-18:-10;
                elbowLeft.localRotation=Quaternion.Slerp(elbowLeft.localRotation,Quaternion.Euler(left,0,0),blend);
                elbowRight.localRotation=Quaternion.Slerp(elbowRight.localRotation,Quaternion.Euler(right,0,0),blend);
            }
        }

        public void SetVisible(bool show)
        { visible = show; if (model) model.gameObject.SetActive(show); if (label) label.gameObject.SetActive(show && nameVisible); if (pet) pet.gameObject.SetActive(show); }

        public void SetNameVisible(bool show) { nameVisible = show; if (label) label.gameObject.SetActive(show && visible); }
    }
}
