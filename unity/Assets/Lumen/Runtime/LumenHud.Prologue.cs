using Lumen.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Lumen.Runtime
{
    public sealed partial class LumenHud
    {
        private static readonly Color PrologueNight = new Color32(30, 40, 55, 255);
        private static readonly Color PrologueLettering = new Color32(248, 238, 218, 255);
        private static readonly Color PrologueGold = new Color32(243, 185, 125, 255);
        private static readonly Color PrologueMint = new Color32(174, 239, 222, 255);
        private Button prologueNext;
        private AcademyArrivalBanner prologueArrivalBanner;

        internal void ShowPrologue(bool questionOpen = false)
        {
            var scene = game.Prologue;
            if (scene == null) return;

            rebuildingBattleFrame = true;
            try { Open("Prasknutá brána", "PROLÓG"); }
            finally { rebuildingBattleFrame = false; }
            FeaturePanel = "PROLOGUE";
            windowKind = WindowKind.Battle;
            Put(ButtonText(modalClose), "Preskočiť");
            SetWidth(modalClose.GetComponent<RectTransform>(), 108);

            var battle = scene.Battle;
            string phase = battle.Complete ? "SÚBOJ UKONČENÝ" : questionOpen ? "VYRIEŠ ÚLOHU" : battle.Round switch
            {
                1 => "VYBER ŤAH",
                2 => "NALADIŤ KOMPAS",
                _ => "OTVORENÁ BRÁNA"
            };
            BuildBattleFrame(body, battle, 0, phase);
            prologueNext = null;

            if (battle.Complete)
            {
                AddPrologueBeat("Únik sa podaril", "Výboj zrazil Iskru. Mira vás v poslednej chvíli zachytila a pretiahla za bránu.", true);
                prologueNext = CompactButton(body, "Vstúpiť do akadémie", game.EndPrologue, Lime);
            }
            else if (battle.Round == 1)
            {
                AddPrologueBeat("Strážca prahu sa prebudil", "Mira potrebuje čas. Ochráň Iskru pred výbojom alebo riskni rýchly výpad.");
                var choices = CSSRow(body);
                CompactButton(choices, "Ochranný štít", () => game.ChoosePrologueMove(PetBattleActionKind.Guard), Lime);
                CompactButton(choices, "Rýchly výpad", () => game.ChoosePrologueMove(PetBattleActionKind.QuickStrike), Lavender);
            }
            else if (questionOpen)
            {
                BuildQuestionBlock(body, scene.CompassQuestion, game.AnswerPrologue);
            }
            else if (battle.Round == 2)
            {
                string response = scene.OpeningTactic == PetBattleActionKind.Guard
                    ? "Štít stlmil výboj."
                    : "Iskra zasiahla, no Strážca odpovedal výbojom.";
                AddPrologueBeat("Nalaď kompas", response + " Kompas dodá Iskre silu na ďalší útok.");
                prologueNext = CompactButton(body, "Naladiť kompas", () => ShowPrologue(true), Lime);
            }
            else
            {
                string feedback = scene.AnswerIndex == scene.CompassQuestion.CorrectOption
                    ? "Iskra trafila Strážcu. Mira medzitým otvorila priechod."
                    : "Kompas minul správnu hodnotu. Mira aj tak stihla otvoriť priechod.";
                AddPrologueBeat("Brána sa otvára", feedback, true);
                CompactLabel(body, scene.CompassQuestion.Explanation, 16, Muted);
                prologueNext = CompactButton(body, "Prebehnúť cez bránu", game.RetreatFromPrologue, Lime);
            }

            if (prologueNext) prologueNext.interactable = !IsBattlePlaybackBusy(battle.Id);
            ApplyViewportLayout(true);
            RefreshBattleViewport();
        }

        private void AddPrologueBeat(string headline, string instruction, bool passage = false)
        {
            var note = CompactCard(body, PrologueNight);
            CompactLabel(note, headline, 19, passage ? PrologueMint : PrologueGold);
            CompactLabel(note, instruction, 17, PrologueLettering);
        }

        internal void ShowPrologueArrival(bool escaped)
        {
            if (!canvas) return;
            if (prologueArrivalBanner) Destroy(prologueArrivalBanner.gameObject);
            var arrival = new GameObject("Arrival at Discovery Square", typeof(RectTransform), typeof(CanvasGroup)).GetComponent<RectTransform>();
            arrival.SetParent(canvas.transform, false);
            Stretch(arrival, Vector2.zero, Vector2.one);
            var veil = ImageNode("Arrival fade", arrival, new Color32(25, 38, 55, 175));
            Stretch(veil.rectTransform, Vector2.zero, Vector2.one);
            var plate = ImageNode("Arrival caption", arrival, PrologueNight);
            var center = new Vector2(.5f, .72f);
            float width = Mathf.Min(405, Mathf.Max(218, UiViewportSize.x / interfaceScale - 30));
            Anchor(plate.rectTransform, center, new Vector2(.5f,.5f), Vector2.zero, new Vector2(width,80));
            var lettering = Stack(plate.rectTransform, 9, 3);
            CompactLabel(lettering, "Námestie objavov", 23, PrologueMint).alignment = TextAnchor.MiddleCenter;
            CompactLabel(lettering, escaped ? "Mira a Iskra ťa dostali do bezpečia." : "Mira ťa čaká v Akadémii.", 16, PrologueLettering)
                .alignment = TextAnchor.MiddleCenter;
            foreach (Graphic artwork in arrival.GetComponentsInChildren<Graphic>()) artwork.raycastTarget = false;
            prologueArrivalBanner = arrival.gameObject.AddComponent<AcademyArrivalBanner>();
            prologueArrivalBanner.Initialize(plate.gameObject.AddComponent<CanvasGroup>(), veil, game.Save.Options?.ReduceMotion == true);
        }
    }

    [RequireComponent(typeof(CanvasGroup))]
    internal sealed class AcademyArrivalBanner : MonoBehaviour
    {
        private const float Duration = 3.2f;
        private CanvasGroup lettering;
        private Image veil;
        private Color veilTint;
        private float start;
        private bool staticMotion;

        internal void Initialize(CanvasGroup caption, Image background, bool reduceMotion)
        {
            var group = GetComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            group.interactable = false;
            lettering = caption;
            veil = background;
            veilTint = veil.color;
            staticMotion = reduceMotion;
            start = Time.unscaledTime;
            lettering.alpha = staticMotion ? 1 : 0;
            veil.enabled = !staticMotion;
        }

        private void Update()
        {
            float elapsed = Time.unscaledTime - start;
            if (elapsed >= Duration)
            {
                Destroy(gameObject);
                return;
            }
            if (!staticMotion)
            {
                lettering.alpha = Mathf.Min(Mathf.SmoothStep(0, 1, elapsed / .28f),
                    Mathf.SmoothStep(0, 1, (Duration - elapsed) / .55f));
                Color shade = veilTint;
                shade.a *= 1 - Mathf.SmoothStep(0, 1, elapsed / .65f);
                veil.color = shade;
            }
        }
    }
}
