using Lumen.World;
using UnityEngine;
using UnityEngine.UI;

namespace Lumen.Runtime
{
    public sealed partial class LumenHud
    {
        private RectTransform navigationHud;
        private LumenNavigationArrow navigationArrow;
        private Text navigationTitle, navigationStep;
        private Button navigationClear;
        private readonly Vector3[] navigationCornersA=new Vector3[4],navigationCornersB=new Vector3[4];

        private void BuildNavigationHud()
        {
            var surface = ImageNode("Selected destination guidance", hudRoot, SoftInk);
            surface.raycastTarget = false; navigationHud = surface.rectTransform;
            var arrow = new GameObject("Direction to next landmark", typeof(RectTransform), typeof(LumenNavigationArrow));
            arrow.transform.SetParent(navigationHud, false); navigationArrow = arrow.GetComponent<LumenNavigationArrow>();
            navigationArrow.color = Brass; navigationArrow.raycastTarget = false;
            navigationTitle = CompactLabel(navigationHud, "", 17, Chalk);
            navigationTitle.raycastTarget = false; navigationTitle.horizontalOverflow = HorizontalWrapMode.Wrap;
            navigationTitle.verticalOverflow = VerticalWrapMode.Truncate;
            navigationStep = CompactLabel(navigationHud, "", 14, Muted);
            navigationStep.raycastTarget = false; navigationStep.horizontalOverflow = HorizontalWrapMode.Wrap;
            navigationStep.verticalOverflow = VerticalWrapMode.Truncate;
            navigationClear = CompactButton(navigationHud, "×", ClearMapDestination, Lavender, 22);
            navigationHud.gameObject.SetActive(false);
        }

        private void RefreshNavigation()
        {
            if (!navigationHud || game == null) return;
            bool visible = mapDestination.HasValue && !titleOpen && !ModalOpen && !game.PhotoMode
                && !(game.VR != null && game.VR.OwnsCamera);
            if (!visible) { navigationHud.gameObject.SetActive(false); return; }
            Vector3 player = game.PlayerPosition, destination = mapDestination.Value;
            if (AcademyNavigation.Distance(player, destination) <= 2.1f && Mathf.Abs(player.y - destination.y) < 3f)
            {
                ClearMapDestination(); navigationHud.gameObject.SetActive(false); game.Notify("Dorazil si k vybranému cieľu."); return;
            }
            // Keep guidance visible when an unrelated kiosk is nearby. At the destination,
            // the interaction prompt takes over; otherwise the two cards occupy separate rows.
            bool otherInteraction = game.Target != null;
            if (otherInteraction && AcademyNavigation.Distance(game.Target.transform.position, destination) < game.Target.InteractionRadius + .5f)
            { navigationHud.gameObject.SetActive(false); return; }
            navigationHud.gameObject.SetActive(true);
            bool touch=TouchInterface;float unit=touch?1/interfaceScale:1;
            float width = Mathf.Min(hudRoot.rect.width-16*unit,Mathf.Clamp(hudRoot.rect.width-32*unit,240*unit,380*unit));
            float bottom = touch?164*unit:16;
            if (otherInteraction) bottom += 74*unit;
            Anchor(navigationHud, new Vector2(.5f, 0), new Vector2(.5f, 0), new Vector2(0, bottom), new Vector2(width, 58*unit));
            Anchor(navigationArrow.rectTransform, new Vector2(0, .5f), new Vector2(.5f, .5f), new Vector2(26*unit, 0), new Vector2(32*unit, 32*unit));
            float targetSize=touch?44*unit:MinimumTargetSize;
            Anchor(navigationClear.GetComponent<RectTransform>(), new Vector2(1, .5f), new Vector2(1, .5f), new Vector2(-8*unit, 0), new Vector2(targetSize,targetSize));
            float textWidth = Mathf.Max(90*unit, width - 72*unit - targetSize);
            Anchor(navigationTitle.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(50*unit, -7*unit), new Vector2(textWidth, 22*unit));
            Anchor(navigationStep.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(50*unit, -30*unit), new Vector2(textWidth, 22*unit));
            navigationTitle.fontSize=Mathf.Max(10,Mathf.RoundToInt(16*unit));navigationStep.fontSize=Mathf.Max(10,Mathf.RoundToInt(13*unit));
            if(touch&&(NavigationOverlaps(hudStats)||NavigationOverlaps(hudQuest)||NavigationOverlaps(hudGuide)))
            {
                // Preserve the destination while a higher-priority instruction occupies a short screen.
                navigationHud.gameObject.SetActive(false);return;
            }
            string title = mapDestinationName ?? "Vybraný cieľ";
            int maxTitle = Mathf.Max(10, Mathf.FloorToInt(textWidth / (8f*unit)));
            Put(navigationTitle, title.Length > maxTitle ? title.Substring(0, maxTitle - 1) + "…" : title);
            var step = AcademyNavigation.Next(game.World, player, destination);
            int metres = Mathf.CeilToInt(AcademyNavigation.Distance(player, step.Position));
            Put(navigationStep, step.Caption + (step.Portal && metres <= 3 ? "" : " · " + metres + " m"));
            Vector3 direction = step.Position - player; direction.y = 0;
            Vector3 forward = game.ViewCamera ? game.ViewCamera.transform.forward : Quaternion.Euler(0, game.PlayerYaw, 0) * Vector3.forward;
            forward.y = 0;
            float angle = direction.sqrMagnitude < .001f ? 0 : Vector3.SignedAngle(forward, direction, Vector3.up);
            navigationArrow.rectTransform.localRotation = Quaternion.Euler(0, 0, -angle);
        }
        private bool NavigationOverlaps(RectTransform other)
        {
            if(!other||!other.gameObject.activeInHierarchy)return false;
            navigationHud.GetWorldCorners(navigationCornersA);other.GetWorldCorners(navigationCornersB);
            return Rect.MinMaxRect(navigationCornersA[0].x,navigationCornersA[0].y,navigationCornersA[2].x,navigationCornersA[2].y)
                .Overlaps(Rect.MinMaxRect(navigationCornersB[0].x,navigationCornersB[0].y,navigationCornersB[2].x,navigationCornersB[2].y));
        }
    }

    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class LumenNavigationArrow : MaskableGraphic
    {
        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear(); Rect r = rectTransform.rect; float s = Mathf.Min(r.width, r.height) * .41f;
            Vector2 c = r.center;
            mesh.AddVert(c + new Vector2(0, s), color, Vector2.zero);
            mesh.AddVert(c + new Vector2(-s * .8f, -s * .65f), color, Vector2.zero);
            mesh.AddVert(c + new Vector2(0, -s * .24f), color, Vector2.zero);
            mesh.AddVert(c + new Vector2(s * .8f, -s * .65f), color, Vector2.zero);
            mesh.AddTriangle(0, 1, 2); mesh.AddTriangle(0, 2, 3);
        }
    }
}
