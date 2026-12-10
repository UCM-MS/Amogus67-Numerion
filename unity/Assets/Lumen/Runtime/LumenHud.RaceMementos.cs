using Lumen.Core;
using Lumen.World;
using UnityEngine;

namespace Lumen.Runtime
{
    public sealed partial class LumenHud
    {
        private void ShowRaceMementos()
        {
            Open("Pečate okruhov", "NEBESKÉ PRETEKY");
            FeaturePanel = "RACE-MEMENTOS";
            Put(ButtonText(modalClose), "Preteky");
            modalClose.onClick.RemoveAllListeners();
            modalClose.onClick.AddListener(() => { game.Audio?.Click(); ShowRaceHub(); });
            CompactLabel(body,
                "Prvý riadny dojazd na každom okruhu ti dá jednu kozmetickú pečať. Kompas, Oblak a Iskra majú rovnakú šancu 1 z 3.",
                18, Ink);
            for (int track = 0; track < RaceTracks.Count; track++)
                BuildRaceMementoCard(track, false);
            ApplyViewportLayout(true);
        }

        private void BuildRaceMementoCard(int track, bool onlyOwned)
        {
            if (game.Save?.Purchases == null) return;
            int motif = RaceMementos.Find(game.Save.Purchases, track);
            if (onlyOwned && motif < 0) return;
            var card = CompactCard(body, motif < 0 ? Cream : Mint);
            var row = CSSRow(card, MinimumTargetSize, true);
            var symbol = ImageNode("Motív pečate", row, motif switch
            {
                0 => Seal,
                1 => new Color32(47, 91, 121, 255),
                2 => new Color32(138, 76, 46, 255),
                _ => Lavender
            });
            symbol.raycastTarget = false;
            SetWidth(symbol.rectTransform, 42);
            if (motif >= 0) DrawRaceMementoMark(symbol.rectTransform, motif);
            var text = TextColumn(row);
            string title = (onlyOwned && game.JustAwardedRaceMemento(track) ? "Nová pečať · " : "") + RaceTracks.Get(track).Name;
            CompactLabel(text, title, 19, Ink);
            CompactLabel(text, motif < 0 ? "Získaš po prvom dojazde" : RaceMementos.MotifName(motif), 15, Muted);
            if (onlyOwned)
            {
                var album = CompactButton(card, "Pečate okruhov", ShowRaceMementos, PaperHighlight, 16);
                ButtonText(album).alignment = TextAnchor.MiddleCenter;
            }
        }

        private void DrawRaceMementoMark(RectTransform symbol, int motif)
        {
            if (motif == 1)
            {
                AtlasGlyph(symbol, new Vector2(0,-3), new Vector2(21,5), 0);
                AtlasGlyph(symbol, new Vector2(-5,0), new Vector2(7,7), 45);
                AtlasGlyph(symbol, new Vector2(1,4), new Vector2(8,8), 45);
                AtlasGlyph(symbol, new Vector2(7,0), new Vector2(7,7), 45);
                return;
            }
            DrawAtlasMark(symbol, motif == 0 ? AtlasMark.Compass : AtlasMark.Gestures);
        }
    }
}
