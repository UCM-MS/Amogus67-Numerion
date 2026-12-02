using UnityEngine;

namespace Lumen.World
{
    /// <summary>Original short gestures, layered over the existing rig. No root movement or combat effect.</summary>
    public sealed partial class AvatarVisual
    {
        private string emote = "";
        private float emoteTime;
        public string ActiveEmote => emote;
        public float EmoteTime => emoteTime;
        public bool PlayEmote(string id)
        {
            if (!model || mentorRole >= 0 || !Lumen.Runtime.LumenEmotes.IsValid(id)) return false;
            emote = id; emoteTime = 0; return true;
        }
        public void CancelEmote() { emote = ""; emoteTime = 0; }
        private void AdvanceEmote(float dt, bool moving)
        {
            if (emote.Length == 0) return;
            if (moving) { CancelEmote(); return; }
            emoteTime += dt;
            const float duration = 2.8f;
            if (emoteTime >= duration) { CancelEmote(); return; }
            float t = emoteTime, blend = Mathf.SmoothStep(0, 1, Mathf.Min(t / .22f, (duration - t) / .32f));
            float rhythm = Mathf.Sin(t * Mathf.PI * 4);
            Quaternion left = armLeft.localRotation, right = armRight.localRotation, face = head.localRotation;
            Vector3 body = model.localPosition;
            switch (emote)
            {
                case "wave":
                    right = Quaternion.Euler(-12 + Mathf.Sin(t * 11) * 12, 0, 143 + Mathf.Sin(t * 9) * 13);
                    face = Quaternion.Euler(-3, -8 + Mathf.Sin(t * 3) * 5, -5); break;
                case "cheer":
                    // An original planted two-step: alternating elbows and a shoulder turn, without travelling.
                    left = Quaternion.Euler(-25 - rhythm * 28, 0, -62 - rhythm * 16);
                    right = Quaternion.Euler(-25 + rhythm * 28, 0, 62 - rhythm * 16);
                    model.localRotation = Quaternion.Euler(0, rhythm * 15 * blend, -rhythm * 4 * blend);
                    legLeft.localRotation = Quaternion.Euler(Mathf.Max(0, rhythm) * 11 * blend, 0, -rhythm * 3 * blend);
                    legRight.localRotation = Quaternion.Euler(Mathf.Max(0, -rhythm) * 11 * blend, 0, -rhythm * 3 * blend);
                    body.y += Mathf.Abs(rhythm) * .035f; break;
                case "heart":
                    left = Quaternion.Euler(-48, 20, -28); right = Quaternion.Euler(-48, -20, 28);
                    face = Quaternion.Euler(-7, 0, Mathf.Sin(t * 3) * 4); break;
                case "laugh":
                    left = Quaternion.Euler(-32, 0, -17); right = Quaternion.Euler(-32, 0, 17);
                    face = Quaternion.Euler(-9 + Mathf.Sin(t * 13) * 4, 0, 0);
                    body.y += Mathf.Abs(Mathf.Sin(t * 13)) * .025f;
                    if (mouth) mouth.localScale = Vector3.Lerp(mouth.localScale, new Vector3(.14f, .07f, .02f), blend); break;
                case "think":
                    right = Quaternion.Euler(-96, -12, 22); face = Quaternion.Euler(8, -11, 7);
                    left = Quaternion.Euler(-12, 0, -8); break;
                case "gg":
                    float bow = Mathf.Sin(Mathf.Clamp01(t / 1.8f) * Mathf.PI) * 17;
                    model.localRotation = Quaternion.Euler(bow * blend, 0, 0);
                    left = Quaternion.Euler(-12, 0, -27); right = Quaternion.Euler(-12, 0, 27);
                    face = Quaternion.Euler(bow * .4f, 0, 0); break;
                case "clap":
                    float clap = .5f + .5f * Mathf.Sin(t * 13);
                    left = Quaternion.Euler(-82, 20 + clap * 25, 0);
                    right = Quaternion.Euler(-82, -20 - clap * 25, 0);
                    face = Quaternion.Euler(-3, 0, Mathf.Sin(t * 6.5f) * 2);
                    body.y += clap * .012f; break;
                case "salute":
                    right = Quaternion.Euler(12, -5, 140);
                    left = Quaternion.Euler(4, 0, -4);
                    face = Quaternion.Euler(-5, 8, -2); break;
                case "point":
                    right = Quaternion.Euler(-88, -12, 18);
                    left = Quaternion.Euler(-8, 0, -9);
                    face = Quaternion.Euler(-2, 18, 0);
                    model.localRotation = Quaternion.Euler(0, 9 * blend, 0); break;
                case "dance":
                    // Original heel-toe shuffle. The collision root stays planted throughout.
                    float step = Mathf.Sin(t * Mathf.PI * 3);
                    left = Quaternion.Euler(-20 + step * 34, 0, -32 - step * 12);
                    right = Quaternion.Euler(-20 - step * 34, 0, 32 - step * 12);
                    model.localRotation = Quaternion.Euler(0, -step * 19 * blend, step * 3 * blend);
                    legLeft.localRotation = Quaternion.Euler(Mathf.Max(0, step) * 22 * blend, step * 8 * blend, 0);
                    legRight.localRotation = Quaternion.Euler(Mathf.Max(0, -step) * 22 * blend, step * 8 * blend, 0);
                    face = Quaternion.Euler(-3, step * 9, -step * 4);
                    body.y += Mathf.Abs(step) * .026f; break;
            }
            armLeft.localRotation = Quaternion.Slerp(armLeft.localRotation, left, blend);
            armRight.localRotation = Quaternion.Slerp(armRight.localRotation, right, blend);
            head.localRotation = Quaternion.Slerp(head.localRotation, face, blend);
            model.localPosition = Vector3.Lerp(model.localPosition, body, blend);
        }
    }
}
