using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Lumen.Runtime
{
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class LumenTargetRange : MaskableGraphic, IPointerClickHandler
    {
        private const float RoundLength = 30f;
        private const float TargetGap = .24f;
        private static readonly Color32 Night = new Color32(13, 26, 37, 255);
        private static readonly Color32 Wall = new Color32(22, 43, 54, 255);
        private static readonly Color32 Floor = new Color32(29, 54, 63, 255);
        private static readonly Color32 Rail = new Color32(73, 109, 119, 255);
        private static readonly Color32 Dormant = new Color32(44, 72, 82, 255);
        private static readonly Color32 Glow = new Color32(110, 241, 214, 255);
        private static readonly Color32 Bright = new Color32(232, 254, 233, 255);
        private static readonly Color32 Gold = new Color32(255, 204, 113, 255);
        private Text counter, feedback;
        private Button begin;
        private Button[] lanes;
        private Action<int> onFinished;
        private Action<bool> cue;
        private float remaining, phaseTime, nextDraw, nextShot;
        private int score, streak, hits, shots, best, lane = -1, previousLane = -1, shownSeconds = -1;
        private bool active, reduceMotion;

        public void Configure(Text stats, Text info, Button start, Button[] fireButtons, bool still, int record,
            Action<int> finished, Action<bool> sound)
        {
            counter = stats;
            feedback = info;
            begin = start;
            lanes = fireButtons;
            reduceMotion = still;
            best = record;
            remaining = RoundLength;
            onFinished = finished;
            cue = sound;
            SetFireButtons(false);
            UpdateReadout();
            feedback.text = "Klikni alebo ťukni na rozsvietený terč. Môžeš použiť aj tlačidlá 1–3.";
        }

        public void StartRound()
        {
            if (active || begin == null) return;
            active = true;
            remaining = RoundLength;
            score = streak = hits = shots = 0;
            previousLane = -1;
            nextShot = 0f;
            begin.interactable = false;
            SetFireButtons(true);
            if (EventSystem.current && EventSystem.current.currentSelectedGameObject == begin.gameObject)
                lanes[0].Select();
            NextTarget();
            UpdateReadout();
            feedback.text = "Zasiahni terč skôr, než zhasne.";
        }

        private void Update()
        {
            if (!active || !Application.isFocused) return;
            float dt = Mathf.Min(Time.unscaledDeltaTime, .12f);
            remaining = Mathf.Max(0f, remaining - dt);
            if (remaining <= 0f)
            {
                FinishRound();
                return;
            }
            phaseTime -= dt;
            if (phaseTime <= 0f)
            {
                if (lane < 0) NextTarget();
                else
                {
                    streak = 0;
                    RetireTarget();
                    UpdateReadout();
                }
            }

            var keyboard = Keyboard.current;
            if (keyboard != null)
            {
                if (keyboard.digit1Key.wasPressedThisFrame || keyboard.numpad1Key.wasPressedThisFrame) Fire(0);
                else if (keyboard.digit2Key.wasPressedThisFrame || keyboard.numpad2Key.wasPressedThisFrame) Fire(1);
                else if (keyboard.digit3Key.wasPressedThisFrame || keyboard.numpad3Key.wasPressedThisFrame) Fire(2);
            }
            if (shownSeconds != Mathf.CeilToInt(remaining)) UpdateReadout();
            if (!reduceMotion && lane >= 0 && Time.unscaledTime >= nextDraw)
            {
                nextDraw = Time.unscaledTime + 1f / 30f;
                SetVerticesDirty();
            }
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (!active || eventData.button != PointerEventData.InputButton.Left ||
                !RectTransformUtility.ScreenPointToLocalPointInRectangle(rectTransform, eventData.position, eventData.pressEventCamera, out var point)) return;
            Rect rect = rectTransform.rect;
            bool onTarget = lane >= 0 && (point - TargetCenter(rect, lane, true)).sqrMagnitude <= Mathf.Pow(TargetRadius(rect) + 4, 2);
            Fire(onTarget ? lane : -1);
        }

        public void Fire(int selected)
        {
            if (!active || Time.unscaledTime < nextShot) return;
            nextShot = Time.unscaledTime + .16f;
            shots++;
            bool hit = lane >= 0 && selected == lane;
            if (hit)
            {
                hits++;
                streak++;
                int points = 100 + Mathf.Min(streak - 1, 5) * 25;
                score += points;
                feedback.text = $"+{points} bodov";
                RetireTarget();
            }
            else
            {
                streak = 0;
                feedback.text = "Vedľa. Počkaj na rozsvietený terč.";
            }
            cue?.Invoke(hit);
            UpdateReadout();
        }

        private void NextTarget()
        {
            lane = previousLane < 0 ? UnityEngine.Random.Range(0, 3) : (previousLane + UnityEngine.Random.Range(1, 3)) % 3;
            previousLane = lane;
            phaseTime = Mathf.Max(.85f, 1.75f - hits * .04f);
            SetVerticesDirty();
        }

        private void RetireTarget()
        {
            lane = -1;
            phaseTime = TargetGap;
            SetVerticesDirty();
        }

        private void FinishRound()
        {
            active = false;
            lane = -1;
            best = Mathf.Max(best, score);
            onFinished?.Invoke(score);
            begin.interactable = true;
            begin.GetComponentInChildren<Text>().text = "Znova";
            SetFireButtons(false);
            if (EventSystem.current)
                foreach (var button in lanes)
                    if (EventSystem.current.currentSelectedGameObject == button.gameObject) begin.Select();
            feedback.text = $"Zásahy {hits}/{shots}  ·  Rekord tejto relácie {best}";
            UpdateReadout();
            SetVerticesDirty();
        }

        private void SetFireButtons(bool enabled)
        {
            foreach (var button in lanes) button.interactable = enabled;
        }

        private void UpdateReadout()
        {
            shownSeconds = Mathf.CeilToInt(remaining);
            counter.text = $"{shownSeconds} s   ·   {score} bodov   ·   Séria {streak}";
        }

        private static float TargetRadius(Rect area) => Mathf.Clamp(Mathf.Min(area.width * .09f, area.height * .25f), 11f, 34f);
        private Vector2 TargetCenter(Rect area, int index, bool lit)
        {
            float drift = lit && !reduceMotion ? Mathf.Sin(phaseTime * 5f + index * 1.6f) * area.height * .085f : 0f;
            return new Vector2(area.xMin + area.width * (index + .5f) / 3f,
                area.yMin + area.height * .60f + drift);
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            Rect area = rectTransform.rect;
            if (area.width < 24 || area.height < 24) return;
            float floor = area.yMin + area.height * .27f;
            Quad(mesh, area.min, area.max, Night);
            Quad(mesh, new Vector2(area.xMin, floor), new Vector2(area.xMax, area.yMax - 12), Wall);
            Quad(mesh, area.min, new Vector2(area.xMax, floor), Floor);
            Quad(mesh, new Vector2(area.xMin, floor), new Vector2(area.xMax, floor + 2), Rail);

            float radius = TargetRadius(area);
            for (int i = 0; i < 3; i++)
            {
                bool lit = i == lane;
                Vector2 centre = TargetCenter(area, i, lit);
                Quad(mesh, new Vector2(centre.x - 1, floor), new Vector2(centre.x + 1, centre.y), lit ? Glow : Rail);
                Disc(mesh, centre, radius + 3, lit ? Glow : Rail);
                Disc(mesh, centre, radius, Night);
                Disc(mesh, centre, radius * .77f, lit ? Bright : Dormant);
                Disc(mesh, centre, radius * .53f, lit ? Glow : Night);
                Disc(mesh, centre, radius * .26f, lit ? Gold : Rail);
            }
        }

        private static void Disc(VertexHelper mesh, Vector2 centre, float radius, Color32 colour)
        {
            const int sides = 24;
            int first = mesh.currentVertCount;
            mesh.AddVert(centre, colour, Vector2.zero);
            for (int i = 0; i < sides; i++)
            {
                float angle = -i * Mathf.PI * 2f / sides;
                mesh.AddVert(centre + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius, colour, Vector2.zero);
                mesh.AddTriangle(first, first + i + 1, first + (i + 1) % sides + 1);
            }
        }

        private static void Quad(VertexHelper mesh, Vector2 low, Vector2 high, Color32 colour)
        {
            int index = mesh.currentVertCount;
            mesh.AddVert(low, colour, Vector2.zero);
            mesh.AddVert(new Vector2(low.x, high.y), colour, Vector2.zero);
            mesh.AddVert(high, colour, Vector2.zero);
            mesh.AddVert(new Vector2(high.x, low.y), colour, Vector2.zero);
            mesh.AddTriangle(index, index + 1, index + 2);
            mesh.AddTriangle(index, index + 2, index + 3);
        }
    }
}
