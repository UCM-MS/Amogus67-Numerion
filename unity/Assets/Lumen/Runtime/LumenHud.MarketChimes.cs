using System.Collections;
using Lumen.Core;
using Lumen.World;
using UnityEngine;
using UnityEngine.UI;

namespace Lumen.Runtime
{
    public sealed partial class LumenHud
    {
        private void ShowMarketChimes()
        {
            if (!game.IsAtAcademyShop || game.Save?.Profile?.Progress == null) return;
            Open("Zvonkohra", "ZVONÁRSKA DIELŇA");
            FeaturePanel = "MARKET-CHIMES";
            SetModalScrollContext("market-chimes");
            SetArtifactBackButton(ShowAcademyShop);
            var deck = CompactCard(body, ShopStage);
            var count = CompactLabel(deck, "", 16, PaperHighlight);
            var question = CompactLabel(deck, "", 23, PaperHighlight);
            var bellRow = CSSRow(body, 108, true);
            bellRow.GetComponent<LumenAdaptiveRow>().MinimumHorizontalWidth = 0;
            var keys = new Button[3];
            var art = new MarketBellGraphic[3];
            var conductor = modal.AddComponent<MarketTunePlayback>();
            var metal = new Color32[] {
                new Color32(205, 128, 90, 255), new Color32(100, 185, 168, 255), new Color32(234, 192, 105, 255)
            };
            var random = new System.Random();
            int round = 0;
            bool answered = false;
            MarketMusicChallenge.Bar bar = null;
            Text feedback = null;
            Button listen = null, next = null;

            for (int i = 0; i < keys.Length; i++)
            {
                int index = i;
                var key = CompactButton(bellRow, "", () => Hit(index), ShopBand);
                SetHeight((RectTransform)key.transform, 108);
                var label = ButtonText(key);
                label.alignment = TextAnchor.LowerCenter;
                label.fontSize = 21;
                label.color = PaperHighlight;
                var graphic = new GameObject("Zvon", typeof(RectTransform), typeof(MarketBellGraphic)).GetComponent<MarketBellGraphic>();
                graphic.rectTransform.SetParent(key.transform, false);
                graphic.rectTransform.anchorMin = new Vector2(.15f, .36f);
                graphic.rectTransform.anchorMax = new Vector2(.85f, .95f);
                graphic.rectTransform.offsetMin = graphic.rectTransform.offsetMax = Vector2.zero;
                graphic.raycastTarget = false;
                graphic.color = metal[i];
                graphic.Note = i;
                keys[i] = key;
                art[i] = graphic;
            }

            var info = CompactCard(body, ShopListing);
            feedback = CompactLabel(info, "", 17, Ink);
            var row = CSSRow(body, MinimumTargetSize);
            listen = CompactButton(row, "Vypočuť zvony", () => conductor.Play(PlayBell), ShopTabs);
            next = CompactButton(row, "Ďalší takt", () =>
            {
                if (!answered) return;
                if (round + 1 == MarketMusicChallenge.RoundCount) { ShowMarketChimes(); return; }
                round++;
                Draw();
            }, Lime);
            Draw();

            void PlayBell(int note)
            {
                game.Audio?.ShopCue((AcademyShopCue)((int)AcademyShopCue.LowBell + note));
                MarketBellMotion.Strike(note);
                art[note].Ring(game.Save.Options?.ReduceMotion == true);
            }

            void Draw()
            {
                answered = false;
                bar = MarketMusicChallenge.Create(game.Profile.Grade, round, random);
                count.text = "Takt " + (round + 1) + " / " + MarketMusicChallenge.RoundCount;
                question.text = bar.Question;
                feedback.text = round == 0 && !game.Save.Purchases.Contains(MarketMusicChallenge.RewardReceipt)
                    ? "Rozozvuč zvon s výsledkom. Za prvú skladbu získaš 30 mincí a 12 XP."
                    : "Rozozvuč zvon s číslom, ktoré vyšlo.";
                for (int i = 0; i < 3; i++)
                {
                    keys[i].interactable = true;
                    ButtonText(keys[i]).text = bar.Values[i].ToString();
                }
                next.gameObject.SetActive(false);
                listen.interactable = true;
            }

            void Hit(int index)
            {
                if (answered || !game.IsAtAcademyShop) return;
                conductor.StopAllCoroutines();
                PlayBell(index);
                if (index != bar.Correct)
                {
                    feedback.text = bar.Hint;
                    keys[index].interactable = false;
                    return;
                }
                answered = true;
                foreach (var key in keys) key.interactable = false;
                listen.interactable = false;
                next.gameObject.SetActive(true);
                feedback.text = "Správne. Výsledok je " + bar.Values[index] + ".";
                if (round + 1 < MarketMusicChallenge.RoundCount) return;
                bool first = !game.Save.Purchases.Contains(MarketMusicChallenge.RewardReceipt);
                game.ApplyProgressReward(MarketMusicChallenge.RewardReceipt, MarketMusicChallenge.RewardXP, MarketMusicChallenge.RewardCoins, 0);
                feedback.text = first ? "Skladba je hotová. Získavaš 30 mincí a 12 XP." : "Skladba je hotová. Môžeš si skúsiť nové zadania.";
                ButtonText(next).text = "Nová skladba";
                conductor.Play(PlayBell, descending: true);
            }
        }
    }

    internal sealed class MarketTunePlayback : MonoBehaviour
    {
        public void Play(System.Action<int> strike, bool descending = false)
        {
            StopAllCoroutines();
            StartCoroutine(Phrase());
            IEnumerator Phrase()
            {
                for (int i = 0; i < 3; i++)
                {
                    strike(descending ? 2 - i : i);
                    yield return new WaitForSecondsRealtime(.24f);
                }
            }
        }
    }

    internal sealed class MarketBellGraphic : MaskableGraphic
    {
        public int Note;
        private float until;
        private bool steady;

        public void Ring(bool reduceMotion)
        {
            steady = reduceMotion;
            until = Time.unscaledTime + .66f;
            SetVerticesDirty();
        }

        private void Update()
        {
            if (until <= 0) return;
            if (Time.unscaledTime >= until) until = 0;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            Rect rect = GetPixelAdjustedRect();
            float scale = Mathf.Min(rect.width * .72f, rect.height) * (1f - Note * .045f);
            float pulse = Mathf.Clamp01((until - Time.unscaledTime) / .66f);
            float wave = steady ? 0 : Mathf.Sin((1 - pulse) * 14f) * 13f * pulse;
            var rotation = Quaternion.Euler(0, 0, wave);
            Vector2 pivot = rect.center + Vector2.up * (.36f * scale);
            Vector2 At(float x, float y) => pivot + (Vector2)(rotation * new Vector3(x * scale, y * scale));
            Color shell = Color.Lerp(color, Color.white, .35f * pulse);
            Color gleam = Color.Lerp(shell, Color.white, .49f);
            Color shadow = Color.Lerp(shell, Color.black, .31f);
            void Panel(float x1, float y1, float x2, float y2, float x3, float y3, float x4, float y4, Color tint)
            {
                int k = vh.currentVertCount;
                vh.AddVert(At(x1, y1), tint, Vector2.zero); vh.AddVert(At(x2, y2), tint, Vector2.zero);
                vh.AddVert(At(x3, y3), tint, Vector2.zero); vh.AddVert(At(x4, y4), tint, Vector2.zero);
                vh.AddTriangle(k, k + 1, k + 2); vh.AddTriangle(k, k + 2, k + 3);
            }
            Panel(-.038f, .04f, .038f, .04f, .035f, -.13f, -.035f, -.13f, gleam);
            Panel(-.07f, -.11f, .07f, -.11f, .185f, -.23f, -.185f, -.23f, shell);
            Panel(-.185f, -.23f, .185f, -.23f, .224f, -.50f, -.224f, -.50f, shell);
            Panel(-.224f, -.50f, .224f, -.50f, .305f, -.63f, -.305f, -.63f, shell);
            Panel(.103f, -.17f, .185f, -.23f, .224f, -.50f, .136f, -.49f, shadow);
            Panel(-.305f, -.63f, .305f, -.63f, .296f, -.68f, -.296f, -.68f, gleam);
            Panel(-.062f, -.68f, .062f, -.68f, .034f, -.76f, -.034f, -.76f, shadow);
        }
    }
}
