using Lumen.World;
using UnityEngine;
using UnityEngine.UI;

namespace Lumen.Runtime
{
    public static class LumenEmotes
    {
        public static readonly string[] Ids = {
            "wave", "cheer", "heart", "laugh", "think", "gg", "clap", "salute", "point", "dance",
            "shuffle", "moonwalk", "robot", "spin", "highfive", "bow",
            "victory", "drumroll", "starlight", "orbit",
            "copper-step", "portal-groove", "field-flute", "star-sketch"
        };
        public static float Duration(string id) => id switch
        {
            "shuffle" => 4,
            "moonwalk" => 4.1f,
            "robot" => 3.8f,
            "spin" => 3.2f,
            "highfive" => 2.4f,
            "bow" => 2.65f,
            "victory" => 2.4f,
            "drumroll" => 2.8f,
            "starlight" => 3.1f,
            "orbit" => 3.4f,
            "copper-step" => 4f,
            "portal-groove" => 4.4f,
            "field-flute" => 3.2f,
            "star-sketch" => 3.6f,
            _ => 2.8f
        };
        public static bool IsValid(string id) => System.Array.IndexOf(Ids, id) >= 0;
        public static string Label(string id)
        {
            switch (id)
            {
                case "wave": return "Ahoj";
                case "cheer": return "Super";
                case "heart": return "Srdce";
                case "laugh": return "Smiech";
                case "think": return "Myslím";
                case "gg": return "GG";
                case "clap": return "Potlesk";
                case "salute": return "Pozdrav";
                case "point": return "Tadiaľ";
                case "dance": return "Tanec";
                case "shuffle": return "Shuffle";
                case "moonwalk": return "Moonwalk";
                case "robot": return "Robot";
                case "spin": return "Otočka";
                case "highfive": return "Daj päť";
                case "bow": return "Poklona";
                case "victory": return "Víťazný postoj";
                case "drumroll": return "Vzdušné bicie";
                case "starlight": return "Svetlo hviezd";
                case "orbit": return "Orbita";
                case "copper-step": return "Medený krok";
                case "portal-groove": return "Portálový rytmus";
                case "field-flute": return "Lesná píšťala";
                case "star-sketch": return "Kresba súhvezdia";
                default: return "Reakcia";
            }
        }
    }

    /// <summary>Original vector reactions. No emoji font, sprites, per-frame arrays or generated assets.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class LumenEmoteGraphic : MaskableGraphic
    {
        public string EmoteId = "wave";
        public bool ReduceMotion;
        public bool Animate = true;
        internal bool BubbleBackdrop;

        private static readonly Color Ink = new Color(.10f,.15f,.19f);
        private static readonly Color Gold = new Color(.96f,.74f,.35f);
        private static readonly Color Pale = new Color(1,.95f,.80f);
        private static readonly Color Coral = new Color(.94f,.43f,.46f);
        private static readonly Color Copper = new Color(.71f, .39f, .22f);
        private static readonly Color Violet = new Color(.74f, .63f, .98f);
        private static readonly Color Aqua = new Color(.48f, .88f, .90f);
        private static readonly Vector2[] Heart = CreateHeart();
        private static readonly Vector2[] Frame = {
            new Vector2(-.88f,-.87f),new Vector2(.88f,-.87f),new Vector2(1.02f,-.73f),new Vector2(1.02f,.77f),
            new Vector2(.88f,.91f),new Vector2(-.88f,.91f),new Vector2(-1.02f,.77f),new Vector2(-1.02f,-.73f)
        };
        private float phase, nextMeshTime;
        private bool lastMotion;
        private string lastId;
        private bool lastBackdrop;
        private Vector2 center, iconOffset;
        private float unit, cosine = 1, sine, zoom = 1;

        protected override void Awake()
        {
            base.Awake(); raycastTarget = false;
        }

        protected override void OnEnable()
        {
            base.OnEnable(); raycastTarget = false;
            lastId = null; nextMeshTime = 0; SetVerticesDirty();
        }

        private void Update()
        {
            bool motion = Animate && !ReduceMotion && !WorldAnimation.Frozen;
            bool changed = lastId != EmoteId || lastMotion != motion || lastBackdrop != BubbleBackdrop;
            if (motion) phase += Mathf.Min(Time.unscaledDeltaTime,.10f);
            // UI meshes update at most thirty times per second, independent of game time scale.
            if (changed || (motion && Time.unscaledTime >= nextMeshTime))
            {
                lastId = EmoteId; lastMotion = motion; lastBackdrop = BubbleBackdrop;
                nextMeshTime = Time.unscaledTime + 1f/30f; SetVerticesDirty();
            }
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            Rect rect = GetPixelAdjustedRect();
            if (rect.width <= 0 || rect.height <= 0) return;
            center = rect.center; unit = Mathf.Min(rect.width,rect.height)*.43f;
            TransformIcon(0,1,Vector2.zero);
            if (BubbleBackdrop)
            {
                Polygon(mesh,Frame,0,0,1,new Color(.055f,.08f,.11f,.98f));
                Triangle(mesh,new Vector2(-.19f,-.82f),new Vector2(.19f,-.82f),new Vector2(0,-1.12f),new Color(.055f,.08f,.11f,.98f));
                Polygon(mesh,Frame,0,.015f,.95f,new Color(.16f,.21f,.25f,.98f));
                Line(mesh,-.29f,.88f,.29f,.88f,.025f,new Color(.85f,.66f,.34f));
            }
            float t = Animate && !ReduceMotion && !WorldAnimation.Frozen ? phase : 0;
            float size = BubbleBackdrop ? .77f : 1;
            switch (EmoteId)
            {
                case "cheer": DrawCheer(mesh,t,size); break;
                case "heart": DrawHeart(mesh,t,size); break;
                case "laugh": DrawLaugh(mesh,t,size); break;
                case "think": DrawThink(mesh,t,size); break;
                case "gg": DrawRibbon(mesh,t,size); break;
                case "clap": DrawClap(mesh,t,size); break;
                case "salute": DrawSalute(mesh,t,size); break;
                case "point": DrawPoint(mesh,t,size); break;
                case "dance": DrawDance(mesh,t,size); break;
                case "shuffle": DrawDance(mesh,t*1.3f,size); break;
                case "moonwalk": DrawDance(mesh,-t*.85f,size*.87f); break;
                case "robot": DrawRobot(mesh,t,size); break;
                case "spin": DrawSpin(mesh,t,size); break;
                case "highfive": DrawClap(mesh,t,size); break;
                case "bow": DrawBow(mesh,t,size); break;
                case "victory": DrawVictory(mesh, t, size); break;
                case "drumroll": DrawDrumroll(mesh, t, size); break;
                case "starlight": DrawStarlight(mesh, t, size); break;
                case "orbit": DrawOrbit(mesh, t, size); break;
                case "copper-step": DrawCopperStep(mesh, t, size); break;
                case "portal-groove": DrawPortalGroove(mesh, t, size); break;
                case "field-flute": DrawFieldFlute(mesh, t, size); break;
                case "star-sketch": DrawStarSketch(mesh, t, size); break;
                default: DrawWave(mesh,t,size); break;
            }
        }

        private void DrawWave(VertexHelper mesh,float t,float size)
        {
            TransformIcon(Mathf.Sin(t*7)*.16f,size,new Vector2(0,.02f));
            // Individual rounded fingers and the thumb make a hand readable at forty-four pixels.
            Finger(mesh,-.26f,.02f,-.27f,.56f,.14f);
            Finger(mesh,-.08f,.10f,-.08f,.82f,.14f);
            Finger(mesh,.10f,.10f,.12f,.76f,.14f);
            Finger(mesh,.27f,.02f,.30f,.56f,.13f);
            Finger(mesh,-.23f,-.15f,-.56f,.19f,.16f);
            Box(mesh,-.22f,-.65f,.43f,.43f,Ink);
            Box(mesh,-.16f,-.63f,.31f,.40f,Gold);
            Disc(mesh,.015f,-.13f,.38f,.39f,Ink);
            Disc(mesh,.015f,-.12f,.325f,.34f,Gold);
            Arc(mesh,-.02f,-.07f,.21f,.19f,3.7f,5.0f,.027f,new Color(.66f,.40f,.14f),5);
            Line(mesh,.48f,.57f,.62f,.68f,.035f,Gold);
            Line(mesh,.59f,.30f,.79f,.34f,.035f,Gold);
        }

        private void Finger(VertexHelper mesh,float x0,float y0,float x1,float y1,float width)
        {
            Capsule(mesh,x0,y0,x1,y1,width+.055f,Ink);
            Capsule(mesh,x0,y0,x1,y1,width,Gold);
        }

        private void DrawCheer(VertexHelper mesh,float t,float size)
        {
            TransformIcon(0,size*(1+Mathf.Sin(t*4)*.035f),Vector2.zero);
            Triangle(mesh,new Vector2(-.32f,-.32f),new Vector2(-.10f,-.35f),new Vector2(-.39f,-.90f),Gold);
            Triangle(mesh,new Vector2(.10f,-.35f),new Vector2(.32f,-.32f),new Vector2(.39f,-.90f),Gold);
            Star(mesh,0,.04f,.73f,.35f,Ink);
            Star(mesh,0,.04f,.64f,.31f,Gold);
            Spark(mesh,-.77f,.60f,.10f+.025f*Mathf.Sin(t*5),Pale);
            Spark(mesh,.78f,.69f,.12f+.025f*Mathf.Sin(t*5+1.8f),Gold);
            Spark(mesh,.78f,-.40f,.08f+.02f*Mathf.Sin(t*5+3),Pale);
        }

        private void DrawHeart(VertexHelper mesh,float t,float size)
        {
            TransformIcon(0,size*(1+Mathf.Sin(t*5)*.075f),new Vector2(0,.035f));
            Polygon(mesh,Heart,0,-.04f,.93f,Ink);
            Polygon(mesh,Heart,0,-.025f,.83f,Coral);
            Capsule(mesh,-.40f,.25f,-.28f,.36f,.065f,new Color(1,.79f,.75f));
        }

        private void DrawLaugh(VertexHelper mesh,float t,float size)
        {
            TransformIcon(Mathf.Sin(t*6)*.035f,size,new Vector2(0,Mathf.Sin(t*6)*.045f));
            Disc(mesh,0,0,.76f,.76f,Ink,24); Disc(mesh,0,.015f,.68f,.68f,Gold,24);
            Capsule(mesh,-.43f,.17f,-.29f,.29f,.065f,Ink); Capsule(mesh,-.29f,.29f,-.15f,.17f,.065f,Ink);
            Capsule(mesh,.15f,.17f,.29f,.29f,.065f,Ink); Capsule(mesh,.29f,.29f,.43f,.17f,.065f,Ink);
            Disc(mesh,0,-.23f,.31f,.255f,Ink,20);
            Box(mesh,-.205f,-.12f,.41f,.08f,Pale);
            Disc(mesh,0,-.36f,.17f,.07f,Coral);
        }

        private void DrawThink(VertexHelper mesh,float t,float size)
        {
            TransformIcon(0,size,new Vector2(-.07f,-.02f));
            Disc(mesh,-.10f,-.04f,.64f,.64f,Ink,24); Disc(mesh,-.10f,-.025f,.57f,.57f,Gold,24);
            Capsule(mesh,-.44f,.23f,-.24f,.28f,.05f,Ink);
            Capsule(mesh,.03f,.28f,.22f,.20f,.05f,Ink);
            Disc(mesh,-.31f,.10f,.05f,.065f,Ink); Disc(mesh,.12f,.07f,.05f,.065f,Ink);
            Line(mesh,-.09f,-.20f,.17f,-.15f,.045f,Ink);
            Capsule(mesh,.26f,-.49f,.04f,-.31f,.15f,Ink);
            Capsule(mesh,.24f,-.48f,.04f,-.32f,.10f,Pale);
            for(int i=0;i<3;i++)
            {
                float emphasis=.82f+.18f*Mathf.Sin(t*4-i*1.5f);
                Disc(mesh,.27f+i*.26f,.50f+i*.12f,.065f*emphasis,.065f*emphasis,Pale);
            }
        }

        private void DrawRibbon(VertexHelper mesh,float t,float size)
        {
            TransformIcon(Mathf.Sin(t*2.5f)*.025f,size,new Vector2(0,Mathf.Sin(t*3)*.025f));
            Triangle(mesh,new Vector2(-.72f,-.16f),new Vector2(-.40f,-.18f),new Vector2(-.72f,-.63f),Gold);
            Triangle(mesh,new Vector2(.40f,-.18f),new Vector2(.72f,-.16f),new Vector2(.72f,-.63f),Gold);
            Box(mesh,-.89f,-.39f,1.78f,.92f,Ink);
            Box(mesh,-.81f,-.31f,1.62f,.76f,Gold);
            for(int i=0;i<2;i++)
            {
                float x=i==0?-.34f:.34f;
                Arc(mesh,x,.075f,.235f,.235f,Mathf.PI*.23f,Mathf.PI*1.78f,.075f,Ink,12);
                Line(mesh,x+.025f,.015f,x+.225f,.015f,.075f,Ink);
                Line(mesh,x+.225f,.015f,x+.225f,-.12f,.075f,Ink);
            }
        }

        private void DrawClap(VertexHelper mesh,float t,float size)
        {
            TransformIcon(0,size,Vector2.zero);
            float gap=.15f+.08f*Mathf.Sin(t*10);
            Finger(mesh,-gap-.31f,-.49f,-gap+.03f,.34f,.25f);
            Finger(mesh,gap+.31f,-.49f,gap-.03f,.34f,.25f);
            Line(mesh,-.40f,.61f,-.50f,.80f,.05f,Gold);
            Line(mesh,0,.66f,0,.90f,.05f,Pale);
            Line(mesh,.40f,.61f,.50f,.80f,.05f,Gold);
        }
        private void DrawSalute(VertexHelper mesh,float t,float size)
        {
            TransformIcon(0,size,Vector2.zero);
            Disc(mesh,-.10f,.18f,.36f,.39f,Ink);Disc(mesh,-.10f,.20f,.30f,.32f,Gold);
            Capsule(mesh,-.43f,-.65f,-.33f,-.16f,.18f,Gold);
            Capsule(mesh,.23f,-.54f,.61f,-.03f,.18f,Gold);
            Finger(mesh,.61f,-.03f,.25f,.37f,.14f);
            Line(mesh,-.30f,.22f,.06f,.22f,.045f,Ink);
            Box(mesh,-.30f,-.72f,.52f,.59f,Gold);
        }
        private void DrawPoint(VertexHelper mesh,float t,float size)
        {
            TransformIcon(0,size,new Vector2(Mathf.Sin(t*4)*.035f,0));
            Capsule(mesh,-.70f,-.17f,.16f,-.17f,.36f,Ink);
            Capsule(mesh,-.68f,-.17f,.14f,-.17f,.28f,Gold);
            Finger(mesh,.04f,.05f,.76f,.05f,.15f);
            Disc(mesh,.05f,-.20f,.27f,.27f,Gold);
            Line(mesh,.73f,.46f,.88f,.46f,.035f,Pale);
            Line(mesh,.84f,.29f,.94f,.36f,.035f,Gold);
        }
        private void DrawDance(VertexHelper mesh,float t,float size)
        {
            TransformIcon(Mathf.Sin(t*5)*.10f,size,Vector2.zero);
            Disc(mesh,0,.56f,.17f,.17f,Gold);
            Capsule(mesh,0,.23f,0,-.20f,.16f,Gold);
            Capsule(mesh,0,.13f,-.43f,.40f,.13f,Gold);
            Capsule(mesh,0,.13f,.42f,-.03f,.13f,Gold);
            Capsule(mesh,0,-.20f,-.33f,-.70f,.14f,Gold);
            Capsule(mesh,0,-.20f,.39f,-.51f,.14f,Gold);
            Spark(mesh,-.66f,.05f,.10f,Pale);Spark(mesh,.63f,.58f,.11f,Gold);
        }

        private void DrawRobot(VertexHelper mesh, float t, float size)
        {
            TransformIcon(0, size, Vector2.zero);
            Box(mesh,-.35f,.06f,.7f,.62f,Gold);
            Disc(mesh,-.15f,.44f,.064f,.064f,Ink);
            Disc(mesh,.15f,.44f,.064f,.064f,Ink);
            Line(mesh,-.13f,.23f,.13f,.23f,.06f,Ink);
            Line(mesh,0,.68f,0,.85f,.08f,Gold);
            Disc(mesh,0,.88f,.055f,.055f,Pale);
            Box(mesh,-.24f,-.50f,.48f,.48f,Gold);
            float arms = Mathf.PingPong(Mathf.Floor(t*3),2)*.13f;
            Line(mesh,-.25f,-.17f,-.53f,.22f-arms,.12f,Gold);
            Line(mesh,.25f,-.17f,.53f,.03f+arms,.12f,Gold);
            Line(mesh,-.14f,-.49f,-.23f,-.77f,.13f,Gold);
            Line(mesh,.14f,-.49f,.23f,-.77f,.13f,Gold);
        }

        private void DrawSpin(VertexHelper mesh, float t, float size)
        {
            TransformIcon(t*2.4f,size,Vector2.zero);
            Arc(mesh,0,0,.65f,.65f,.2f,4.8f,.09f,Gold,18);
            Triangle(mesh,new Vector2(.27f,-.68f),new Vector2(-.10f,-.83f),new Vector2(-.06f,-.46f),Gold);
            Star(mesh,0,0,.31f,.12f,Pale);
        }

        private void DrawBow(VertexHelper mesh, float t, float size)
        {
            TransformIcon(-.32f-.18f*Mathf.Sin(t*3),size,new Vector2(.04f,-.06f));
            Disc(mesh,.12f,.53f,.19f,.19f,Gold);
            Capsule(mesh,.04f,.27f,-.17f,-.18f,.17f,Gold);
            Capsule(mesh,.01f,.19f,-.49f,-.09f,.13f,Gold);
            Capsule(mesh,.03f,.19f,.49f,.02f,.13f,Gold);
            Capsule(mesh,-.16f,-.18f,-.39f,-.63f,.14f,Gold);
            Capsule(mesh,-.16f,-.18f,.10f,-.66f,.14f,Gold);
        }

        private void DrawVictory(VertexHelper mesh, float time, float size)
        {
            TransformIcon(Mathf.Sin(time * 4f) * .055f, size, Vector2.zero);
            Arc(mesh, -.40f, .34f, .27f, .23f, Mathf.PI * .5f, Mathf.PI * 1.5f, .12f, Gold, 9);
            Arc(mesh, .40f, .34f, .27f, .23f, -Mathf.PI * .5f, Mathf.PI * .5f, .12f, Gold, 9);
            Box(mesh, -.39f, .30f, .78f, .29f, Gold);
            Disc(mesh, 0, .31f, .39f, .33f, Gold);
            Box(mesh, -.075f, -.37f, .15f, .45f, Gold);
            Box(mesh, -.33f, -.53f, .66f, .17f, Gold);
            Line(mesh, -.37f, .51f, .37f, .51f, .065f, Pale);
            Star(mesh, 0, .24f, .19f, .09f, Copper);
            Spark(mesh, -.67f, -.37f, .12f + .025f * Mathf.Sin(time * 6f), Pale);
            Spark(mesh, .65f, -.20f, .11f, Pale);
        }

        private void DrawDrumroll(VertexHelper mesh, float time, float size)
        {
            TransformIcon(0, size, Vector2.zero);
            float beat = Mathf.Sin(time * 10.5f) * .15f;
            Capsule(mesh, -.72f, .70f + beat, -.15f, .23f + beat, .085f, Pale);
            Capsule(mesh, .72f, .70f - beat, .15f, .23f - beat, .085f, Gold);
            Disc(mesh, 0, -.55f, .58f, .16f, Gold);
            Box(mesh, -.55f, -.55f, 1.1f, .48f, Copper);
            Line(mesh, -.43f, -.12f, -.27f, -.53f, .07f, Gold);
            Line(mesh, -.13f, -.53f, .04f, -.12f, .07f, Gold);
            Line(mesh, .22f, -.12f, .38f, -.53f, .07f, Gold);
            Disc(mesh, 0, -.07f, .61f, .23f, Gold);
            Disc(mesh, 0, -.045f, .48f, .149f, Pale);
        }

        private void DrawStarlight(VertexHelper mesh, float time, float size)
        {
            TransformIcon(-.15f, size, Vector2.zero);
            float glimmer = .78f + .22f * Mathf.Sin(time * 4.1f);
            Line(mesh, -.68f, -.54f, -.20f, -.21f, .065f, Violet);
            Line(mesh, -.20f, -.21f, .32f, .11f, .065f, Aqua);
            Spark(mesh, .35f, .17f, .60f, Aqua);
            Spark(mesh, .35f, .17f, .34f, Pale);
            Spark(mesh, -.24f, .42f, .27f * glimmer, Violet);
            Spark(mesh, -.65f, -.52f, .20f, Aqua);
            Disc(mesh, -.20f, -.21f, .10f, .10f, Pale, 10);
        }

        private void DrawOrbit(VertexHelper mesh, float time, float size)
        {
            TransformIcon(-.45f + .095f * Mathf.Sin(time * 2f), size, Vector2.zero);
            Arc(mesh, 0, 0, .79f, .31f, 0, Mathf.PI, .075f, Violet, 15);
            Disc(mesh, 0, 0, .36f, .36f, Aqua, 20);
            Disc(mesh, -.11f, .13f, .17f, .095f, Pale, 12);
            Arc(mesh, 0, 0, .79f, .31f, Mathf.PI, Mathf.PI * 2, .10f, Violet, 15);
            float bearing = time * 1.9f + 4.75f;
            Disc(mesh, Mathf.Cos(bearing) * .79f, Mathf.Sin(bearing) * .31f, .105f, .105f, Pale, 12);
            Spark(mesh, -.61f, .60f, .12f, Aqua);
        }

        private void DrawCopperStep(VertexHelper mesh, float time, float size)
        {
            float alternating = Mathf.Sin(time * Mathf.PI / .45f);
            TransformIcon(.26f, size, new Vector2(-.27f, .14f + alternating * .12f));
            DrawTapShoe(mesh, Copper, Gold);
            TransformIcon(-.28f, size, new Vector2(.29f, -.15f - alternating * .10f));
            DrawTapShoe(mesh, new Color(.66f, .35f, .26f), Pale);
            TransformIcon(0, size, Vector2.zero);
            Spark(mesh, -.68f, -.45f, .13f + Mathf.Max(0, alternating) * .08f, Gold);
            Spark(mesh, .66f, .53f, .12f + Mathf.Max(0, -alternating) * .08f, Pale);
        }

        private void DrawTapShoe(VertexHelper mesh, Color leather, Color metal)
        {
            Capsule(mesh, -.10f, -.12f, .21f, -.12f, .33f, leather);
            Capsule(mesh, -.16f, -.08f, -.21f, .24f, .25f, leather);
            Capsule(mesh, -.28f, -.24f, .36f, -.24f, .085f, metal);
            Line(mesh, -.10f, .027f, .06f, .018f, .067f, metal);
        }

        private void DrawPortalGroove(VertexHelper mesh, float time, float size)
        {
            float pulse = Mathf.Sin(time * Mathf.PI * 4) * .045f;
            TransformIcon(-.39f, size, Vector2.zero);
            Arc(mesh, 0, 0, .46f + pulse, .76f + pulse, -.18f, 2.78f, .12f, Aqua, 13);
            Arc(mesh, 0, 0, .46f + pulse, .76f + pulse, 3.0f, 6.0f, .11f, Violet, 13);
            Capsule(mesh, -.68f, -.26f, .11f, -.04f, .095f, Violet);
            Capsule(mesh, .09f, -.04f, -.05f, .14f, .095f, Pale);
            Capsule(mesh, -.05f, .14f, .68f, .34f, .095f, Aqua);
            Spark(mesh, .68f, .34f, .19f + pulse, Pale);
        }

        private void DrawFieldFlute(VertexHelper mesh, float time, float size)
        {
            TransformIcon(-.55f, size, new Vector2(-.04f, 0));
            Capsule(mesh, -.74f, 0, .69f, 0, .255f, Copper);
            Capsule(mesh, -.74f, .065f, .69f, .065f, .09f, Gold);
            for (int hole = 0; hole < 4; hole++)
                Disc(mesh, -.29f + hole * .204f, -.02f, .05f, .05f, Ink, 9);
            Disc(mesh, .72f, -.005f, .076f, .113f, Gold, 10);
            TransformIcon(0, size, Vector2.zero);
            float rise = .07f * Mathf.Sin(time * 4);
            Capsule(mesh, -.55f, .40f + rise, -.55f, .63f + rise, .055f, Aqua);
            Disc(mesh, -.61f, .41f + rise, .088f, .056f, Aqua, 10);
            Capsule(mesh, -.55f, .63f + rise, -.40f, .58f + rise, .055f, Aqua);
            Spark(mesh, .57f, .37f - rise, .17f, Pale);
        }

        private void DrawStarSketch(VertexHelper mesh, float time, float size)
        {
            TransformIcon(0, size, Vector2.zero);
            Vector2 left = new Vector2(-.71f, .08f), low = new Vector2(-.15f, -.52f),
                top = new Vector2(.22f, .62f), right = new Vector2(.68f, -.04f);
            Line(mesh, left.x, left.y, low.x, low.y, .078f, Violet);
            Line(mesh, low.x, low.y, top.x, top.y, .078f, Violet);
            Line(mesh, top.x, top.y, right.x, right.y, .078f, Violet);
            Spark(mesh, left.x, left.y, .16f, Aqua);
            Spark(mesh, low.x, low.y, .19f, Pale);
            Spark(mesh, top.x, top.y, .25f, Pale);
            Spark(mesh, right.x, right.y, .17f, Aqua);
            float progress = .5f + Mathf.Sin(time * 3) * .5f;
            Vector2 pen = Vector2.Lerp(low, top, progress);
            Disc(mesh, pen.x, pen.y, .064f, .064f, Gold, 9);
        }

        private void TransformIcon(float angle,float scale,Vector2 offset)
        { cosine=Mathf.Cos(angle);sine=Mathf.Sin(angle);zoom=scale;iconOffset=offset; }

        private void Vertex(VertexHelper mesh,float x,float y,Color fill)
        {
            float rx=(x*cosine-y*sine)*zoom+iconOffset.x, ry=(x*sine+y*cosine)*zoom+iconOffset.y;
            var vertex=UIVertex.simpleVert;
            vertex.position=new Vector3(center.x+rx*unit,center.y+ry*unit,0);
            vertex.color=fill*color; vertex.uv0=Vector2.zero; mesh.AddVert(vertex);
        }

        private void Triangle(VertexHelper mesh,Vector2 a,Vector2 b,Vector2 c,Color fill)
        {
            int start=mesh.currentVertCount;Vertex(mesh,a.x,a.y,fill);Vertex(mesh,b.x,b.y,fill);Vertex(mesh,c.x,c.y,fill);
            mesh.AddTriangle(start,start+1,start+2);
        }

        private void Box(VertexHelper mesh,float x,float y,float width,float height,Color fill)
        {
            int start=mesh.currentVertCount;
            Vertex(mesh,x,y,fill);Vertex(mesh,x,y+height,fill);Vertex(mesh,x+width,y+height,fill);Vertex(mesh,x+width,y,fill);
            mesh.AddTriangle(start,start+1,start+2);mesh.AddTriangle(start,start+2,start+3);
        }

        private void Line(VertexHelper mesh,float x0,float y0,float x1,float y1,float width,Color fill)
        {
            Vector2 direction=new Vector2(x1-x0,y1-y0);
            if(direction.sqrMagnitude<.000001f)return;
            Vector2 n=new Vector2(-direction.y,direction.x).normalized*(width*.5f);
            int start=mesh.currentVertCount;
            Vertex(mesh,x0+n.x,y0+n.y,fill);Vertex(mesh,x1+n.x,y1+n.y,fill);Vertex(mesh,x1-n.x,y1-n.y,fill);Vertex(mesh,x0-n.x,y0-n.y,fill);
            mesh.AddTriangle(start,start+1,start+2);mesh.AddTriangle(start,start+2,start+3);
        }

        private void Capsule(VertexHelper mesh,float x0,float y0,float x1,float y1,float width,Color fill)
        { Line(mesh,x0,y0,x1,y1,width,fill);Disc(mesh,x0,y0,width*.5f,width*.5f,fill,10);Disc(mesh,x1,y1,width*.5f,width*.5f,fill,10); }

        private void Disc(VertexHelper mesh,float x,float y,float rx,float ry,Color fill,int sides=16)
        {
            int start=mesh.currentVertCount;Vertex(mesh,x,y,fill);
            for(int i=0;i<=sides;i++){float a=i*Mathf.PI*2/sides;Vertex(mesh,x+Mathf.Cos(a)*rx,y+Mathf.Sin(a)*ry,fill);}
            for(int i=0;i<sides;i++)mesh.AddTriangle(start,start+i+1,start+i+2);
        }

        private void Arc(VertexHelper mesh,float x,float y,float rx,float ry,float from,float to,float width,Color fill,int segments)
        {
            float oldX=x+Mathf.Cos(from)*rx,oldY=y+Mathf.Sin(from)*ry;
            for(int i=1;i<=segments;i++)
            {
                float a=Mathf.Lerp(from,to,i/(float)segments),newX=x+Mathf.Cos(a)*rx,newY=y+Mathf.Sin(a)*ry;
                Line(mesh,oldX,oldY,newX,newY,width,fill);oldX=newX;oldY=newY;
            }
        }

        private void Polygon(VertexHelper mesh,Vector2[] points,float x,float y,float scale,Color fill)
        {
            int start=mesh.currentVertCount;Vertex(mesh,x,y,fill);
            for(int i=0;i<points.Length;i++)Vertex(mesh,x+points[i].x*scale,y+points[i].y*scale,fill);
            for(int i=0;i<points.Length;i++)mesh.AddTriangle(start,start+i+1,start+(i+1)%points.Length+1);
        }

        private void Star(VertexHelper mesh,float x,float y,float outer,float inner,Color fill)
        {
            int start=mesh.currentVertCount;Vertex(mesh,x,y,fill);
            for(int i=0;i<10;i++){float a=Mathf.PI*.5f+i*Mathf.PI/5,r=i%2==0?outer:inner;Vertex(mesh,x+Mathf.Cos(a)*r,y+Mathf.Sin(a)*r,fill);}
            for(int i=0;i<10;i++)mesh.AddTriangle(start,start+i+1,start+(i+1)%10+1);
        }

        private void Spark(VertexHelper mesh,float x,float y,float radius,Color fill)
        {
            Triangle(mesh,new Vector2(x-radius*.5f,y),new Vector2(x,y+radius),new Vector2(x+radius*.5f,y),fill);
            Triangle(mesh,new Vector2(x-radius*.5f,y),new Vector2(x,y-radius),new Vector2(x+radius*.5f,y),fill);
        }

        private static Vector2[] CreateHeart()
        {
            var points=new Vector2[36];
            for(int i=0;i<points.Length;i++)
            {
                float a=i*Mathf.PI*2/points.Length,s=Mathf.Sin(a);
                points[i]=new Vector2(s*s*s*.85f,(13*Mathf.Cos(a)-5*Mathf.Cos(2*a)-2*Mathf.Cos(3*a)-Mathf.Cos(4*a))/19f);
            }
            return points;
        }
    }

    /// <summary>One retained, non-interactive canvas per avatar. Avatar destruction owns all cleanup.</summary>
    public sealed class LumenEmoteBubble : MonoBehaviour
    {
        private RectTransform bubble;
        private Canvas bubbleCanvas;
        private LumenEmoteGraphic graphic;
        private Camera billboardCamera;
        private float expiresAt;

        public static void Show(Transform avatar,string emoteId,bool reduceMotion)
        {
            if(!avatar||!LumenEmotes.IsValid(emoteId))return;
            var holder=avatar.GetComponent<LumenEmoteBubble>();
            if(!holder)holder=avatar.gameObject.AddComponent<LumenEmoteBubble>();
            holder.Display(emoteId,reduceMotion);
        }

        public static void Clear(Transform avatar)
        {
            if(!avatar)return;
            var holder=avatar.GetComponent<LumenEmoteBubble>();if(holder)holder.Hide();
        }

        private void Display(string emoteId,bool reduceMotion)
        {
            if(!bubble)CreateBubble();
            graphic.EmoteId=emoteId;graphic.ReduceMotion=reduceMotion;graphic.Animate=true;
            graphic.SetVerticesDirty();expiresAt=Time.unscaledTime+Mathf.Max(4,LumenEmotes.Duration(emoteId)+.35f);
            bubble.gameObject.SetActive(true);enabled=true;FaceCamera();
        }

        private void CreateBubble()
        {
            var host=new GameObject("Room reaction bubble",typeof(RectTransform),typeof(Canvas),typeof(CanvasGroup));
            bubble=host.GetComponent<RectTransform>();bubble.SetParent(transform,false);
            bubble.localPosition=new Vector3(0,2.9f,0);bubble.localScale=Vector3.one*.01f;bubble.sizeDelta=new Vector2(88,82);
            bubbleCanvas=host.GetComponent<Canvas>();bubbleCanvas.renderMode=RenderMode.WorldSpace;bubbleCanvas.sortingOrder=80;
            var group=host.GetComponent<CanvasGroup>();group.interactable=false;group.blocksRaycasts=false;
            var art=new GameObject("Original vector reaction",typeof(RectTransform),typeof(CanvasRenderer),typeof(LumenEmoteGraphic));
            var rect=art.GetComponent<RectTransform>();rect.SetParent(bubble,false);rect.anchorMin=rect.anchorMax=new Vector2(.5f,.5f);
            rect.anchoredPosition=new Vector2(0,4);rect.sizeDelta=new Vector2(80,74);
            graphic=art.GetComponent<LumenEmoteGraphic>();graphic.BubbleBackdrop=true;graphic.raycastTarget=false;graphic.color=Color.white;
        }

        private void LateUpdate()
        {
            if(!bubble){enabled=false;return;}
            if(Time.unscaledTime>=expiresAt){Hide();return;}
            FaceCamera();
        }

        private void FaceCamera()
        {
            if(!billboardCamera||!billboardCamera.isActiveAndEnabled)billboardCamera=Camera.main;
            if(!billboardCamera||!bubble)return;
            bubble.rotation=billboardCamera.transform.rotation;
            if(bubbleCanvas.worldCamera!=billboardCamera)bubbleCanvas.worldCamera=billboardCamera;
        }

        private void Hide()
        { if(bubble)bubble.gameObject.SetActive(false);expiresAt=0;enabled=false; }

        private void OnDisable()
        { if(bubble)bubble.gameObject.SetActive(false); }
    }
}
