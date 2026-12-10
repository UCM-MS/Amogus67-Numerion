using System;
using Lumen.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Lumen.Runtime
{
    public sealed partial class LumenHud
    {
        internal void ShowWildCatch(CompanionSpecies species, string habitat, bool rare, Action<float> throwCapsule,
            bool weakened = false)
        {
            Open("Chytiť " + species.Name, "");
            FeaturePanel = LumenGame.WildCapturePanel;

            var identity = CSSRow(body, 0, true);
            SetWidth(PetPortrait(identity, species.Id, false, 64f), 64f);
            var text = TextColumn(identity);
            CompactLabel(text, habitat, 18, Chalk);
            if (rare) CompactLabel(text, "Vzácne stretnutie", 16, Brass);
            if (weakened) CompactLabel(text, "Spoločník je oslabený. Zóna hodu je širšia.", 16, Brass);

            bool reducedMotion = game.Save.Options.ReduceMotion;
            CompactLabel(body, reducedMotion ? "Zamierené. Hoď kapsulu."
                : "Hoď kapsulu, keď je značka v zelenej zóne.", 17, Muted);
            var node = new GameObject("Field capture aim", typeof(RectTransform), typeof(WildCaptureAimMeter));
            node.transform.SetParent(body, false);
            var meter = node.GetComponent<WildCaptureAimMeter>();
            meter.Configure(species.Id, rare, reducedMotion, throwCapsule, weakened);
            SetHeight(meter.rectTransform, 42f);

            CompactButton(body, "Hodiť kapsulu", meter.RequestThrow, Lime, 18);
            if (!TouchInterface) CompactLabel(body, "E alebo medzerník", 15, Muted);
            ApplyViewportLayout(true);
        }
    }

    [RequireComponent(typeof(CanvasRenderer))]
    internal sealed class WildCaptureAimMeter : MaskableGraphic
    {
        private static readonly Color Background = new Color(.08f, .13f, .15f);
        private static readonly Color Rail = new Color(.20f, .29f, .31f);
        private static readonly Color Target = new Color(.29f, .77f, .59f);
        private static readonly Color Pointer = new Color(.98f, .95f, .81f);
        private float clock, aim, start, end, sampledAim;
        private bool still, releaseRequested;
        private int openingFrame;
        private Action<float> launch;

        public void Configure(string speciesId, bool rare, bool reducedMotion, Action<float> throwCapsule,
            bool weakened = false)
        {
            float center = WildCaptureRules.WindowCenter(speciesId);
            float radius = WildCaptureRules.WindowRadius(rare, weakened);
            start = center - radius;
            end = center + radius;
            still = reducedMotion;
            aim = still ? center : .03f;
            launch = throwCapsule;
            openingFrame = Time.frameCount;
            raycastTarget = false;
            SetVerticesDirty();
        }

        public void RequestThrow()
        {
            if (launch == null || releaseRequested) return;
            sampledAim = aim;
            releaseRequested = true;
        }

        private void LateUpdate()
        {
            if (launch == null || Time.frameCount == openingFrame || !Application.isFocused) return;
            var keyboard = Keyboard.current;
            if (keyboard != null && (keyboard.eKey.wasPressedThisFrame || keyboard.spaceKey.wasPressedThisFrame))
                RequestThrow();
            if (releaseRequested)
            {
                var action = launch;
                launch = null;
                action(sampledAim);
                return;
            }
            if (still) return;
            clock += Mathf.Min(Time.unscaledDeltaTime, .05f);
            aim = Mathf.PingPong(.03f + clock * .61f, 1f);
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            Rect box = GetPixelAdjustedRect();
            AddQuad(mesh, box, Background);
            const float margin = 9f;
            float inset = box.xMin + margin;
            float width = Mathf.Max(0f, box.width - 2f * margin);
            float centerY = box.center.y;
            AddQuad(mesh, new Rect(inset, centerY - 5f, width, 10f), Rail);
            AddQuad(mesh, new Rect(inset + width * start, centerY - 7f, width * (end - start), 14f), Target);
            float marker = inset + width * aim;
            AddQuad(mesh, new Rect(marker - 3f, centerY - 14f, 6f, 28f), Background);
            AddQuad(mesh, new Rect(marker - 1.5f, centerY - 13f, 3f, 26f), Pointer);
        }

        private static void AddQuad(VertexHelper mesh, Rect rect, Color32 color)
        {
            int i = mesh.currentVertCount;
            mesh.AddVert(new Vector3(rect.xMin, rect.yMin), color, Vector2.zero);
            mesh.AddVert(new Vector3(rect.xMin, rect.yMax), color, Vector2.zero);
            mesh.AddVert(new Vector3(rect.xMax, rect.yMax), color, Vector2.zero);
            mesh.AddVert(new Vector3(rect.xMax, rect.yMin), color, Vector2.zero);
            mesh.AddTriangle(i, i + 1, i + 2);
            mesh.AddTriangle(i + 2, i + 3, i);
        }
    }
}
