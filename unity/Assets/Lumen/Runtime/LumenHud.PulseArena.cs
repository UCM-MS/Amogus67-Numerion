using UnityEngine;
using UnityEngine.UI;

namespace Lumen.Runtime
{
    public sealed partial class LumenHud
    {
        private RectTransform pulseArenaReticle, pulseIncomingMarker;
        private RectTransform pulseArenaMeters, pulseReloadTrack, pulseReloadFill;
        private Image[] pulseArenaMarks, pulseHitMarks, pulseShieldMarks, pulseChargeMarks;
        private Image[] pulseIncomingArms;
        private int pulseMeterCapacity;
        private Text pulseArenaNotice;
        private static readonly Color PulseShieldColor = new Color(.43f, .80f, .98f);
        private static readonly Color PulseSpentColor = new Color(.33f, .40f, .45f);
        private static readonly Color PulseDamageColor = new Color(1f, .57f, .40f);

        public void ShowPulseArena()
        {
            if (game.PulseArenaActive) { ShowPulseArenaPause(); return; }
            Open("Pulzná aréna", "");
            FeaturePanel = "PULSE-ARENA";

            var briefing = CompactCard(body, Mint);
            CompactLabel(briefing, PulseMapName(game.PulseArenaMapIndex), 21, Ink);
            CompactLabel(briefing, PulseDifficultyName(game.PulseArenaBotDifficulty) + " · " + PulseWeaponName(game.PulseArenaWeaponIndex), 16, Brass);
            var modeRow = CSSRow(briefing, MinimumTargetSize);
            modeRow.GetComponent<LumenAdaptiveRow>().MinimumHorizontalWidth = 265;
            Button solo = null;
            Button team = null;
            var rules = CompactLabel(briefing, "", 16, Muted);
            solo = CompactButton(modeRow, "Voľný zápas", () => SelectSoloMode(0), Lavender, 16);
            team = CompactButton(modeRow, "Tímový 2 na 2", () => SelectSoloMode(1), Lavender, 16);
            SelectSoloMode(game.PulseArenaSoloMode);
            var start = CompactButton(body, "Vstúpiť do arény", game.StartPulseArena, Lime, 18);
            start.interactable = game.CanStartPulseArena;
            if (!start.interactable)
                CompactLabel(body, "Ak chceš hrať s postavami z akadémie, prejdi do sólo sveta.", 15, Muted);
            CompactButton(body, "Aréna s priateľmi", ShowPulseArenaOnline, game.SharedConnected ? Lime : Lavender, 17);
            CompactButton(body, "Nastavenia zápasu", () => ShowPulseArenaSetup(false), Lavender, 17);

            CompactLabel(body, PulseArenaControls(), 16, Ink);
            CompactButton(body, "Tréning na terče", ShowTargetRange, Lavender, 16);
            ApplyViewportLayout(true);

            void SelectSoloMode(int mode)
            {
                game.SelectPulseArenaSoloMode(mode);
                Tint(solo, mode == 0 ? Selected : Lavender);
                Tint(team, mode == 1 ? Selected : Lavender);
                Put(rules, mode == 0 ? "Každý hrá za seba. Vyhrá prvý s 10 bodmi alebo líder po 90 sekundách."
                    : "Dvaja proti dvom. Po vyradení počkáš na ďalšie kolo. Vyhráva tím so štyrmi kolami.");
            }
        }

        private void ShowPulseArenaPause()
        {
            Open("Pulzná aréna", "PAUZA");
            FeaturePanel = "PULSE-PAUSE";
            if (game.PulseArenaOnlineActive)
            {
                var match = game.Online?.Arena;
                CompactLabel(body, "Čas spoločného zápasu beží aj v ponuke.", 15, Brass);
                var standings = CompactCard(body, Mint);
                CompactLabel(standings, "Priebežné poradie", 18, Ink);
                BuildPulseMatchStandings(standings, match, game.Online?.IdentityId);
            }
            CompactButton(body, "Pokračovať v zápase", CloseModal, Lime, 18);
            BuildPulseViewButton(body);
            CompactLabel(body, PulseArenaControls(), 16, Muted);
            CompactButton(body, "Odísť z arény", game.PulseArenaOnlineActive
                ? (System.Action)game.LeaveOnlinePulseArena : game.LeavePulseArena, Lavender);
            ApplyViewportLayout(true);
        }

        public void ShowPulseArenaResults(int score, int opponentScore, string opponentName, int shots, int hits)
        {
            Open(score > opponentScore ? "Víťazstvo" : score == opponentScore ? "Remíza" : "Koniec zápasu", "PULZNÁ ARÉNA");
            FeaturePanel = "PULSE-RESULTS";
            var result = CompactCard(body, Mint);
            CompactLabel(result, PulseMapName(game.PulseArenaMapIndex), 16, Muted);
            CompactLabel(result, $"{score}  :  {opponentScore}", 38, Ink);
            string rival = string.IsNullOrWhiteSpace(opponentName) ? "najlepší súper" : opponentName;
            CompactLabel(result, "Ty  ·  " + rival, 17, Brass);
            CompactLabel(result, $"Zásahy {hits}/{shots}", 16, Muted);
            BuildSoloPulseResultActions();
        }

        internal void ShowSoloPulseTeamResults(int teamScore, int rivalScore, int winner, int shots, int hits, string teammate)
        {
            Open(winner == 0 ? "Víťazstvo tímu" : winner == 1 ? "Súperi vyhrali" : "Remíza", "PULZNÁ ARÉNA");
            FeaturePanel = "PULSE-RESULTS";
            var result = CompactCard(body, Mint);
            CompactLabel(result, PulseMapName(game.PulseArenaMapIndex) + " · Tímový 2 na 2", 16, Muted);
            CompactLabel(result, $"{teamScore}  :  {rivalScore}", 38, Ink);
            CompactLabel(result, $"Ty a {teammate} proti jantárovému tímu", 17, Brass);
            CompactLabel(result, $"Zásahy {hits}/{shots}", 16, Muted);
            BuildSoloPulseResultActions();
        }

        private void BuildSoloPulseResultActions()
        {
            CompactButton(body, "Hrať znova", game.StartPulseArena, Lime, 18).interactable = game.CanStartPulseArena;
            CompactButton(body, "Zmeniť zápas", ShowPulseArena, Lavender, 17);
            CompactButton(body, "Späť do akadémie", CloseModal, Lavender, 17);
            ApplyViewportLayout(true);
        }

        private string PulseArenaControls() => TouchInterface
            ? (game.Touch && game.Touch.LeftHanded
                ? "Pohyb páčkou · mierenie ťahom po ľavej strane · Pulz strieľa, Dobiť doplní zásobník."
                : "Pohyb páčkou · mierenie ťahom po pravej strane · Pulz strieľa, Dobiť doplní zásobník.")
            : "WASD pohyb · myš mieri · klik strieľa · R dobíja · V mení pohľad. Ovládač · pravá páčka mieri · RT/R2 strieľa · X/□ dobíja.";

        private void BuildPulseArenaHud()
        {
            // The aim point follows the full camera viewport, including asymmetric device insets.
            pulseArenaReticle = new GameObject("Pulse Arena reticle", typeof(RectTransform)).GetComponent<RectTransform>();
            pulseArenaReticle.SetParent(canvas.transform, false);
            Vector2 centre = new Vector2(.5f, .5f);
            Anchor(pulseArenaReticle, centre, centre, Vector2.zero, new Vector2(32, 32));
            pulseArenaMarks = new Image[4];
            pulseHitMarks = new Image[4];
            for (int index = 0; index < pulseArenaMarks.Length; index++)
            {
                bool horizontal = index < 2;
                float side = index % 2 == 0 ? -1 : 1;
                Vector2 position = (horizontal ? Vector2.right : Vector2.up) * side * 7;
                Vector2 size = horizontal ? new Vector2(7, 2) : new Vector2(2, 7);
                var arm = ImageNode("Aim mark", pulseArenaReticle, Chalk);
                arm.raycastTarget = false;
                Anchor(arm.rectTransform, centre, centre, position, size);
                var outline = arm.gameObject.AddComponent<Outline>();
                outline.effectColor = new Color(.025f, .045f, .06f, .93f);
                outline.effectDistance = new Vector2(1, -1);
                pulseArenaMarks[index] = arm;

                var direction = new Vector2(index < 2 ? -1 : 1, index % 2 == 0 ? -1 : 1).normalized;
                var hit = ImageNode("Confirmed hit", pulseArenaReticle, Color.clear);
                hit.raycastTarget = false;
                Anchor(hit.rectTransform, centre, centre, direction * 9, new Vector2(7, 2));
                hit.rectTransform.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg);
                pulseHitMarks[index] = hit;
            }

            pulseIncomingMarker = new GameObject("Shield hit direction", typeof(RectTransform)).GetComponent<RectTransform>();
            pulseIncomingMarker.SetParent(pulseArenaReticle, false);
            Anchor(pulseIncomingMarker, centre, centre, Vector2.zero, new Vector2(22, 12));
            pulseIncomingArms = new Image[2];
            for (int index = 0; index < pulseIncomingArms.Length; index++)
            {
                float side = index == 0 ? -1f : 1f;
                var arm = ImageNode("Damage chevron arm", pulseIncomingMarker, PulseDamageColor);
                arm.raycastTarget = false;
                Anchor(arm.rectTransform, centre, centre, new Vector2(3.8f * side, 0), new Vector2(10, 2.6f));
                arm.rectTransform.localRotation = Quaternion.Euler(0, 0, -42f * side);
                var outline = arm.gameObject.AddComponent<Outline>();
                outline.effectColor = new Color(.06f, .04f, .025f, .85f);
                outline.effectDistance = new Vector2(1, -1);
                pulseIncomingArms[index] = arm;
            }
            pulseIncomingMarker.gameObject.SetActive(false);

            var noticePlate = ImageNode("Arena status plate", pulseArenaReticle, SoftInk);
            noticePlate.raycastTarget = false;
            Anchor(noticePlate.rectTransform, centre, centre, new Vector2(0, -38), new Vector2(188, 30));
            pulseArenaNotice = Label(noticePlate.rectTransform, "", 19, Chalk);
            pulseArenaNotice.alignment = TextAnchor.MiddleCenter;
            pulseArenaNotice.raycastTarget = false;
            Stretch(pulseArenaNotice.rectTransform, Vector2.zero, Vector2.one);
            pulseReloadTrack = ImageNode("Recharge track", noticePlate.transform, PulseSpentColor).rectTransform;
            pulseReloadTrack.GetComponent<Image>().raycastTarget = false;
            pulseReloadTrack.anchorMin = new Vector2(.17f, 0);
            pulseReloadTrack.anchorMax = new Vector2(.83f, 0);
            pulseReloadTrack.offsetMin = new Vector2(0, 2);
            pulseReloadTrack.offsetMax = new Vector2(0, 4);
            pulseReloadFill = ImageNode("Recharge progress", pulseReloadTrack, Lime).rectTransform;
            pulseReloadFill.GetComponent<Image>().raycastTarget = false;
            Stretch(pulseReloadFill, Vector2.zero, Vector2.up);
            pulseReloadTrack.gameObject.SetActive(false);
            pulseArenaReticle.gameObject.SetActive(false);

            pulseArenaMeters = new GameObject("Shield and pulse meter", typeof(RectTransform), typeof(LayoutElement)).GetComponent<RectTransform>();
            pulseArenaMeters.SetParent(hudQuest, false);
            SetHeight(pulseArenaMeters, 4);
            pulseShieldMarks = BuildPulseSegments(pulseArenaMeters, 3, 0f, .38f, PulseShieldColor);
            pulseChargeMarks = BuildPulseSegments(pulseArenaMeters, 8, .48f, 1f, Lime);
            pulseArenaMeters.gameObject.SetActive(false);
        }

        private Image[] BuildPulseSegments(RectTransform parent, int count, float from, float to, Color color)
        {
            var segments = new Image[count];
            float step = (to - from) / count;
            for (int index = 0; index < count; index++)
            {
                float x = from + index * step;
                var cell = ImageNode("Meter segment", parent, color);
                cell.raycastTarget = false;
                Stretch(cell.rectTransform, new Vector2(x, 0), new Vector2(x + step, 1));
                cell.rectTransform.offsetMax = new Vector2(-3, 0);
                segments[index] = cell;
            }
            return segments;
        }

        private void RefreshPulseArenaReticle()
        {
            if (!pulseArenaReticle) return;
            bool visible = game.PulseArenaActive && !ModalOpen && !titleOpen;
            if (pulseArenaReticle.gameObject.activeSelf != visible)
                pulseArenaReticle.gameObject.SetActive(visible);
            if (pulseArenaMeters.gameObject.activeSelf != game.PulseArenaActive)
                pulseArenaMeters.gameObject.SetActive(game.PulseArenaActive);
            if (!visible) return;

            float flash = Mathf.Clamp01(game.PulseArenaHitFlash);
            float broken = game.PulseArenaShieldBreakFlash;
            Color impact = Color.Lerp(Lime, PulseDamageColor, broken);
            Color tint = Color.Lerp(Chalk, impact, flash);
            foreach (var mark in pulseArenaMarks) mark.color = tint;
            var hitColor = new Color(impact.r, impact.g, impact.b, flash);
            foreach (var mark in pulseHitMarks) mark.color = hitColor;

            bool incoming = game.TryPulseIncomingBearing(out float bearing);
            if (pulseIncomingMarker.gameObject.activeSelf != incoming)
                pulseIncomingMarker.gameObject.SetActive(incoming);
            if (incoming)
            {
                float radians = bearing * Mathf.Deg2Rad;
                pulseIncomingMarker.anchoredPosition = 76f * new Vector2(Mathf.Sin(radians), Mathf.Cos(radians));
                pulseIncomingMarker.localRotation = Quaternion.Euler(0, 0, -bearing);
                var incomingColor = PulseDamageColor;
                incomingColor.a = game.PulseArenaDamageFlash;
                foreach (var arm in pulseIncomingArms) arm.color = incomingColor;
            }

            float reload = game.PulseArenaReloadProgress;
            pulseReloadTrack.gameObject.SetActive(reload >= 0f);
            if (reload >= 0f) pulseReloadFill.anchorMax = new Vector2(Mathf.Clamp01(reload), 1);
        }

        private void RefreshPulseArenaHud()
        {
            int seconds = Mathf.Max(0, Mathf.CeilToInt(game.PulseArenaTimeLeft));
            string score = game.PulseArenaTeamMode
                ? $"Tím {game.PulseArenaTeamScore}:{game.PulseArenaOpponentTeamScore}"
                : $"Ty {game.PulseArenaPlayerScore}:{game.PulseArenaLeaderScore}";
            Put(objective, $"{score}  ·  {seconds / 60}:{seconds % 60:00}");
            int capacity = Mathf.Clamp(game.PulseArenaMaxCharge, 1, pulseChargeMarks.Length);
            Put(status, $"Štít {game.PulseArenaTagsRemaining}/3  ·  Pulzy {game.PulseArenaCharge}/{capacity}");
            float damage = Mathf.Clamp01(game.PulseArenaDamageFlash);
            status.color = Color.Lerp(Chalk, PulseDamageColor, damage);
            status.gameObject.SetActive(true);
            Put(hudMenuCaption, "PAUZA");
            hudQuest.sizeDelta = new Vector2(hudQuest.sizeDelta.x, 86);
            hudQuest.gameObject.SetActive(true);
            hudChat.gameObject.SetActive(false);
            targetCard.SetActive(false);
            toastCard.SetActive(false);
            tutorialCard.SetActive(false);
            navigationHud.gameObject.SetActive(false);
            string hint = game.PulseArenaHint;
            if (string.IsNullOrEmpty(hint) && game.PulseArenaShieldBreakFlash > 0) hint = "Štít súpera praskol";
            if (string.IsNullOrEmpty(hint)) hint = game.PulseArenaRoundHint;
            bool showHint = !string.IsNullOrEmpty(hint);
            pulseArenaNotice.transform.parent.gameObject.SetActive(showHint);
            if (showHint) Put(pulseArenaNotice, hint);
            for (int index = 0; index < pulseShieldMarks.Length; index++)
                pulseShieldMarks[index].color = Color.Lerp(index < game.PulseArenaTagsRemaining ? PulseShieldColor : PulseSpentColor,
                    PulseDamageColor, damage);
            if (pulseMeterCapacity != capacity)
            {
                pulseMeterCapacity = capacity;
                float step = .52f / capacity;
                for (int index = 0; index < pulseChargeMarks.Length; index++)
                {
                    var mark = pulseChargeMarks[index];
                    mark.gameObject.SetActive(index < capacity);
                    if (index >= capacity) continue;
                    mark.rectTransform.anchorMin = new Vector2(.48f + index * step, 0);
                    mark.rectTransform.anchorMax = new Vector2(.48f + (index + 1) * step, 1);
                }
            }
            for (int index = 0; index < pulseChargeMarks.Length; index++)
                pulseChargeMarks[index].color = index < game.PulseArenaCharge ? Lime : PulseSpentColor;
        }
    }
}
