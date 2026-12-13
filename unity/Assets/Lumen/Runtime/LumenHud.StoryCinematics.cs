using System;
using Lumen.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Lumen.Runtime
{
    public sealed partial class LumenHud
    {
        private const string ChronicleCinematicPanel = "STORY-CINEMATIC";
        private static readonly Color ScenicCaption = new Color32(24, 39, 53, 255);
        private static readonly Color ScenicSpeaker = new Color32(249, 198, 133, 255);
        private static readonly Color ScenicInk = new Color32(252, 240, 218, 255);

        private readonly struct ChronicleShot
        {
            public readonly ChronicleSetting Setting;
            public readonly string Speaker, Line;
            public readonly int Cue;

            public ChronicleShot(ChronicleSetting setting, string speaker, string line, int cue)
            {
                Setting = setting;
                Speaker = speaker;
                Line = line;
                Cue = cue;
            }
        }

        private static readonly ChronicleShot[] FountainScene =
        {
            new ChronicleShot(ChronicleSetting.Fracture, "Mira", "Keď sa prebudil Strážca, zadržal nás výboj. Kým si s Iskrou ladil kompas, stihla som otvoriť bránu do Akadémie.", 0),
            new ChronicleShot(ChronicleSetting.Court, "Tobi", "Odvtedy kompas vo fontáne ukazuje opačne. Zlomko práve vylovil prvý úlomok. Vyskúšajme jeho silu v cvičnom súboji.", 1),
        };

        private static readonly ChronicleShot[] DomeScene =
        {
            new ChronicleShot(ChronicleSetting.Dome, "Klára", "Tobiho úlomok rozsvietil polovicu kompasu. Druhú polovicu chráni Rovnik pod kupolou.", 0),
            new ChronicleShot(ChronicleSetting.Dome, "Klára", "Vidíš, ako obruč okolo Rovnika stíchla? Sústreďuje sa. Kým naberie silu na ďalší výpad, priprav si štít.", 1),
        };

        private static readonly ChronicleShot[] ThresholdScene =
        {
            new ChronicleShot(ChronicleSetting.Fracture, "Mira", "Tu nás Strážca zahnal na útek. Vtedy sme bránu otvorili len na pár sekúnd.", 0),
            new ChronicleShot(ChronicleSetting.Threshold, "Mira", "Teraz viem, kam mieri lúč. Zlom kryštálový obal, ale odlož si energiu aj na druhú fázu. Za obalom je ešte niečo živé.", 1),
        };

        private static readonly ChronicleShot[] WeirScene =
        {
            new ChronicleShot(ChronicleSetting.Threshold, "Mira", "Astra útočila, kým sa za bránou vzdúval príliv. Teraz nás vedie k prasknutému prívodu pod Akadémiou.", 0),
            new ChronicleShot(ChronicleSetting.Weir, "Tobi", "Voda stúpa proti prúdu. Štyri rysky ukazujú, kam siaha. Pri plnej nádrži zachyť vlnu štítom a správnou odpoveďou.", 1),
        };

        private static readonly ChronicleShot[] MirrorScene =
        {
            new ChronicleShot(ChronicleSetting.Mirror, "Klára", "Archív zachytil náš útek cez Prasknutú bránu. V odraze chodby vidím cestu, ktorú sme vtedy prehliadli.", 0),
            new ChronicleShot(ChronicleSetting.Mirror, "Klára", "Kartograf ju schoval do zrkadla. Počkaj na zatvorený uhol, vyrieš úlohu pri Sústredení a potom využi otvorenú škáru.", 1),
        };

        private static readonly ChronicleShot[] SignalScene =
        {
            new ChronicleShot(ChronicleSetting.Signal, "Mira", "Tá melódia mi je povedomá. Veža ju spustila už pri našom úteku. Znie ako núdzový signál Akadémie.", 0),
            new ChronicleShot(ChronicleSetting.Signal, "Mira", "Na veži sú štyri svetlá. Počítaj tie červené. Keď svietia tri, blíži sa výboj a treba sa pripraviť na obranu.", 1),
        };

        private static readonly ChronicleShot[] HomeScene =
        {
            new ChronicleShot(ChronicleSetting.Signal, "Mira", "Počtár zopakoval celý signál. Veža konečne posiela majáku správne znamenie. Pozri sa cez bránu.", 0),
            new ChronicleShot(ChronicleSetting.Court, "Mira", "Tentoraz ukazuje kompas domov. Keď najbližšie za bránou niekto zablúdi, svetlá na pobreží ho dovedú sem.", 2),
        };

        internal bool ShowChronicleCinematic(AcademyStoryChapter chapter, Action onward, Action back)
        {
            var shots = chapter?.Id switch
            {
                "fountain" => FountainScene,
                "dome" => DomeScene,
                "threshold" => ThresholdScene,
                "weir" => WeirScene,
                "mirror" => MirrorScene,
                "signal" => SignalScene,
                _ => null,
            };
            if (shots == null) return false;
            OpenChronicleCinematic(chapter.Title, shots, "Do súboja", onward, back);
            return true;
        }

        internal bool ShowChronicleEpilogue(Action onward)
        {
            OpenChronicleCinematic("Svetlá ukazujú domov", HomeScene, "Do kroniky", onward, onward);
            return true;
        }

        private void OpenChronicleCinematic(string title, ChronicleShot[] shots, string lastAction, Action onward, Action back)
        {
            Open(title, "");
            FeaturePanel = ChronicleCinematicPanel;
            SetModalScrollContext(null);
            SetStudyBack(back);
            GameObject sceneModal = modal;

            var picture = new GameObject("Kronika · ilustrovaná scéna", typeof(RectTransform), typeof(RectMask2D), typeof(LayoutElement));
            picture.transform.SetParent(body, false);
            var sizing = picture.GetComponent<LayoutElement>();
            sizing.flexibleHeight = 0;
            var mount = (RectTransform)picture.transform;
            var artwork = new GameObject("Kronika · obraz", typeof(RectTransform), typeof(CanvasRenderer), typeof(ChronicleStoryboardGraphic))
                .GetComponent<ChronicleStoryboardGraphic>();
            artwork.rectTransform.SetParent(mount, false);
            Stretch(artwork.rectTransform, Vector2.zero, Vector2.one);
            artwork.raycastTarget = false;
            artwork.FitToViewport(sizing, body, sceneModal.GetComponentInChildren<LumenScrollRect>().viewport);
            var film = new GameObject("Kronika · 3D záber", typeof(RectTransform), typeof(CanvasRenderer), typeof(RawImage)).GetComponent<RawImage>();
            film.rectTransform.SetParent(mount, false);
            Stretch(film.rectTransform, Vector2.zero, Vector2.one);
            film.raycastTarget = false;
            film.enabled = false;
            var stage = picture.AddComponent<LumenBattlePresentation>();

            var caption = CompactCard(body, ScenicCaption);
            var speaker = CompactLabel(caption, "", 18, ScenicSpeaker);
            var line = CompactLabel(caption, "", 20, ScenicInk);
            var controls = CSSRow(body);
            int index = 0;
            bool leaving = false;
            Button advance = null;
            Button skip = null;
            advance = CompactButton(controls, "Pokračovať", Advance, Lime, 18);
            skip = CompactButton(controls, "Preskočiť scénu", Finish, Lavender, 16);
            RenderShot();
            if (!TouchInterface) EventSystem.current?.SetSelectedGameObject(advance.gameObject);

            void Finish()
            {
                if (leaving || modal != sceneModal) return;
                leaving = true;
                onward?.Invoke();
            }

            void Advance()
            {
                if (leaving || modal != sceneModal) return;
                if (index >= shots.Length - 1) Finish();
                else
                {
                    index++;
                    RenderShot();
                }
            }

            void RenderShot()
            {
                var shot = shots[index];
                Put(line, shot.Line);
                Put(speaker, shot.Speaker);
                Put(ButtonText(advance), index == shots.Length - 1 ? lastAction : "Pokračovať");
                skip.gameObject.SetActive(index < shots.Length - 1);
                float available = UiViewportSize.y / interfaceScale;
                sizing.preferredHeight = Mathf.Clamp(available * .41f, 124, 338);
                artwork.Show(shot.Setting, index, true);
                stage.ShowChronicleShot(film, shot.Setting, index, game.Save.Options?.ReduceMotion == true);
                int scene = shot.Setting switch
                {
                    ChronicleSetting.Court => 0,
                    ChronicleSetting.Dome => 1,
                    ChronicleSetting.Weir => 3,
                    ChronicleSetting.Mirror => 4,
                    ChronicleSetting.Signal => 5,
                    _ => 2
                };
                game.Audio?.PresentChronicleCue(scene, shot.Cue switch
                {
                    0 => ChronicleEncounterCue.Reveal,
                    1 => ChronicleEncounterCue.Windup,
                    _ => ChronicleEncounterCue.Resolve
                });
                ApplyViewportLayout(true);
            }
        }

        private BattleVisualCue PlayChronicleBattleCue(BattleVisualCue cue, int side)
        {
            if (!game || game.ActiveStoryChapterIndex < 0
                || game.StoryBattleState?.Id != battlePresentation.Tracker.BattleId) return cue;
            int chapter = game.ActiveStoryEncounterScore;
            if ((cue & BattleVisualCue.Finish) != 0 && game.StoryBattleState.Winner == battlePresentation.ViewerSide)
            {
                game.Audio?.PresentChronicleCue(chapter, ChronicleEncounterCue.Resolve);
                cue &= ~BattleVisualCue.Finish;
            }
            if (side == battlePresentation.ViewerSide) return cue;
            if (chapter == AcademyAudio.AstraScoreIndex && (cue & BattleVisualCue.Switch) != 0)
            {
                game.Audio?.PresentChronicleCue(chapter, ChronicleEncounterCue.Reveal);
                cue &= ~BattleVisualCue.Switch;
            }
            else if ((cue & (BattleVisualCue.Switch | BattleVisualCue.ShieldBreak)) != 0)
                game.Audio?.PresentChronicleCue(chapter, ChronicleEncounterCue.Break);
            else if ((cue & (BattleVisualCue.Focus | BattleVisualCue.Guard)) != 0)
            {
                game.Audio?.PresentChronicleCue(chapter, ChronicleEncounterCue.Windup);
                cue &= ~(BattleVisualCue.Focus | BattleVisualCue.Guard);
            }
            else if ((cue & BattleVisualCue.Strike) != 0)
            {
                game.Audio?.PresentChronicleCue(chapter, ChronicleEncounterCue.Strike);
                cue &= ~BattleVisualCue.Strike;
            }
            return cue;
        }
    }
}
