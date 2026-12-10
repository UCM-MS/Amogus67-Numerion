using UnityEngine;

namespace Lumen.World
{
    /// <summary>Original short gestures, layered over the existing rig. No root movement or combat effect.</summary>
    public sealed partial class AvatarVisual
    {
        private string emote = "";
        private float emoteTime;
        private Transform gestureFlute, gestureSketch;
        private readonly Transform[] sketchStars = new Transform[4];
        private readonly Transform[] sketchLines = new Transform[3];
        private static readonly Vector3[] Constellation = {
            new Vector3(.35f, 1.66f, .61f), new Vector3(.61f, 1.37f, .67f),
            new Vector3(.91f, 1.96f, .65f), new Vector3(1.18f, 1.62f, .59f)
        };
        private static readonly float[] StrokeEnds = { .58f, 1.25f, 1.93f };
        public string ActiveEmote => emote;
        public float EmoteTime => emoteTime;
        public bool PlayEmote(string id)
        {
            if (!model || mentorRole >= 0 || !Lumen.Runtime.LumenEmotes.IsValid(id)) return false;
            CancelEmote();
            emote = id; return true;
        }
        public void CancelEmote()
        {
            emote = "";
            emoteTime = 0;
            if (gestureFlute && gestureFlute.gameObject.activeSelf) gestureFlute.gameObject.SetActive(false);
            if (gestureSketch && gestureSketch.gameObject.activeSelf) gestureSketch.gameObject.SetActive(false);
        }
        private void AdvanceEmote(float dt, bool moving)
        {
            if (emote.Length == 0) return;
            if (moving) { CancelEmote(); return; }
            emoteTime += dt;
            float duration = Lumen.Runtime.LumenEmotes.Duration(emote);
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

        private struct EmotePose
        {
            public Vector3 Offset, Body, Head, LeftArm, RightArm, LeftHip, RightHip;
            public Vector2 Elbows, Knees, Heels, Wrists;
            public float Hop;
        }

        private static readonly Vector3[] RobotStops =
        {
            new Vector3(-1, 0, 0), new Vector3(-1, 1, -.7f),
            new Vector3(1, 1, .6f), new Vector3(1, -.5f, -.2f),
            new Vector3(0, -.8f, 1), new Vector3(-1, .8f, .6f),
            new Vector3(1, -.8f, -.6f), new Vector3(0, 1, 0)
        };

        private void ApplyNewEmotePose()
        {
            float time = emoteTime;
            EmotePose pose;
            switch (emote)
            {
                case "shuffle": pose = ShufflePose(time); break;
                case "moonwalk": pose = MoonwalkPose(time); break;
                case "robot": pose = RobotPose(time); break;
                case "spin": pose = SpinPose(time); break;
                case "highfive": pose = HighFivePose(time); break;
                case "bow": pose = BowPose(time); break;
                case "victory": pose = VictoryPose(time); break;
                case "drumroll": pose = DrumrollPose(time); break;
                case "starlight": pose = StarlightPose(time); break;
                case "orbit": pose = OrbitPose(time); break;
                case "copper-step": pose = CopperStepPose(time); break;
                case "portal-groove": pose = PortalGroovePose(time); break;
                case "field-flute": pose = FieldFlutePose(time); break;
                case "star-sketch": pose = StarSketchPose(time); break;
                default: return;
            }

            float blend = Mathf.SmoothStep(0, 1,
                Mathf.Min(time / .18f, (Lumen.Runtime.LumenEmotes.Duration(emote) - time) / .36f));
            model.localPosition += pose.Offset * blend;
            model.localRotation = BlendRotation(model, pose.Body, blend);
            head.localRotation = BlendRotation(head, pose.Head, blend);
            armLeft.localRotation = BlendRotation(armLeft, pose.LeftArm, blend);
            armRight.localRotation = BlendRotation(armRight, pose.RightArm, blend);
            legLeft.localRotation = BlendRotation(legLeft, pose.LeftHip, blend);
            legRight.localRotation = BlendRotation(legRight, pose.RightHip, blend);
            elbowLeft.localRotation = BlendRotation(elbowLeft, new Vector3(pose.Elbows.x, 0, 0), blend);
            elbowRight.localRotation = BlendRotation(elbowRight, new Vector3(pose.Elbows.y, 0, 0), blend);
            kneeLeft.localRotation = BlendRotation(kneeLeft, new Vector3(pose.Knees.x, 0, 0), blend);
            kneeRight.localRotation = BlendRotation(kneeRight, new Vector3(pose.Knees.y, 0, 0), blend);
            handLeft.localRotation = BlendRotation(handLeft, new Vector3(0, pose.Wrists.x, 0), blend);
            handRight.localRotation = BlendRotation(handRight, new Vector3(0, pose.Wrists.y, 0), blend);
            ankleLeft.localRotation = Quaternion.Inverse(model.localRotation * legLeft.localRotation * kneeLeft.localRotation)
                * Quaternion.Euler(pose.Heels.x * blend, 0, 0);
            ankleRight.localRotation = Quaternion.Inverse(model.localRotation * legRight.localRotation * kneeRight.localRotation)
                * Quaternion.Euler(pose.Heels.y * blend, 0, 0);

            if (soleLeft && soleRight)
            {
                float contact = Mathf.Min(soleLeft.bounds.min.y, soleRight.bounds.min.y);
                float ground = transform.position.y - .0025f + pose.Hop * blend;
                model.position += Vector3.up * Mathf.Clamp(ground - contact, -.18f, .18f);
            }
            if (emote == "field-flute") UpdateFluteProp(time, blend);
            if (emote == "star-sketch") UpdateSketchProp(time, blend);
        }

        private static Quaternion BlendRotation(Transform part, Vector3 angles, float blend)
            => Quaternion.Slerp(part.localRotation, Quaternion.Euler(angles), blend);

        private static EmotePose ShufflePose(float time)
        {
            // Tap accents at .12 + .45 * beat. Knees lift between contacts.
            float beat = Mathf.Max(0, (time - .12f) / .45f);
            float step = Mathf.Sin(beat * Mathf.PI);
            float cross = Mathf.Sin(beat * Mathf.PI * .5f);
            float flourish = Envelope(time, 1.82f, .18f, 3.52f, .35f);
            float left = Mathf.Max(step, 0), right = Mathf.Max(-step, 0);
            return new EmotePose
            {
                Offset = new Vector3(cross * .16f, 0, Mathf.Abs(step) * .055f),
                Body = new Vector3(7 + step * 5, step * 25, -cross * 9),
                Head = new Vector3(-6, -step * 13, cross * 4),
                LeftArm = new Vector3(-29 - step * 35, 4, -27 - 34 * flourish * left),
                RightArm = new Vector3(-29 + step * 35, -4, 27 + 34 * flourish * right),
                LeftHip = new Vector3(-left * 32, 15 * step, -12 + cross * 17),
                RightHip = new Vector3(-right * 32, 15 * step, 12 + cross * 17),
                Elbows = new Vector2(-24 - right * 52, -24 - left * 52),
                Knees = new Vector2(left * 52, right * 52),
                Heels = new Vector2(left * 34, right * 34),
                Wrists = new Vector2(-18 - step * 22, 18 - step * 22),
                Hop = flourish * Mathf.Abs(step) * .055f
            };
        }

        private static EmotePose MoonwalkPose(float time)
        {
            // Toe switches land every .50 seconds. The visual rig glides a short distance over the stationary root.
            float beat = Mathf.Max(0, (time - .18f) / .5f);
            float travel = Mathf.InverseLerp(.20f, 3.17f, time);
            float profile = Envelope(time, .05f, .46f, 3.9f, .65f);
            float toe = Mathf.Sin(Mathf.PI * beat), left = Mathf.Max(0, toe), right = Mathf.Max(0, -toe);
            float finish = Envelope(time, 3.12f, .22f, 3.88f, .34f);
            return new EmotePose
            {
                Offset = new Vector3(-.23f * travel * profile, 0, .12f * (1 - travel) * profile),
                Body = new Vector3(11 + finish * 8, 77 * profile, -6 * toe),
                Head = new Vector3(-8 - finish * 9, -36 * profile, 5 * toe),
                LeftArm = new Vector3(-12 - toe * 29, 10, -15 - finish * 35),
                RightArm = new Vector3(-12 + toe * 29, -10, 15 + finish * 45),
                LeftHip = new Vector3(15 * toe - left * 13, -7, -4),
                RightHip = new Vector3(-15 * toe - right * 13, 7, 4),
                Elbows = new Vector2(-20 - right * 25, -20 - left * 25),
                Knees = new Vector2(12 + left * 35, 12 + right * 35),
                Heels = new Vector2(left * 57, right * 57),
                Wrists = new Vector2(-24 * finish, 26 * finish)
            };
        }

        private static EmotePose RobotPose(float time)
        {
            // Short shifts followed by mechanical holds on .12 + .40 * beat.
            float beat = Mathf.Max(0, (time - .12f) / .40f);
            int index = Mathf.Min(Mathf.FloorToInt(beat), RobotStops.Length - 1);
            Vector3 old = index > 0 ? RobotStops[index - 1] : Vector3.zero;
            float snap = Mathf.SmoothStep(0, 1, Mathf.Clamp01((beat - index) * 4));
            Vector3 stop = Vector3.Lerp(old, RobotStops[index], snap);
            return new EmotePose
            {
                Offset = new Vector3(stop.x * .085f, -.02f, .04f * stop.z),
                Body = new Vector3(-6 + stop.z * 12, stop.x * 29, stop.y * 12),
                Head = new Vector3(stop.z * 18, -stop.x * 23, -stop.y * 9),
                LeftArm = new Vector3(-65 - 28 * stop.y, 5, -23 + stop.x * 22),
                RightArm = new Vector3(-65 + 28 * stop.y, -5, 23 + stop.x * 22),
                LeftHip = new Vector3(-9 - 11 * stop.z, 4, -8),
                RightHip = new Vector3(-9 + 11 * stop.z, -4, 8),
                Elbows = new Vector2(-75 + stop.y * 31, -75 - stop.y * 31),
                Knees = new Vector2(15 + stop.z * 12, 15 - stop.z * 12),
                Heels = new Vector2(0, Mathf.Max(0, stop.y) * 17),
                Wrists = new Vector2(68 + stop.z * 18, -68 + stop.z * 18)
            };
        }

        private static EmotePose SpinPose(float time)
        {
            float windup = Envelope(time, .12f, .34f, .68f, .16f);
            float pivot = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.61f, 1.64f, time));
            float reveal = Envelope(time, 1.66f, .23f, 2.8f, .42f);
            return new EmotePose
            {
                Body = new Vector3(-6 * reveal, pivot * 360 - windup * 37, windup * 9 - reveal * 7),
                Head = new Vector3(-11 * reveal, 18 * windup, 0),
                LeftArm = new Vector3(-15 - 30 * windup, 15, -20 - 104 * reveal),
                RightArm = new Vector3(-28 - 36 * windup, -15, 20 + 104 * reveal),
                LeftHip = new Vector3(-14 * windup, -8, -6),
                RightHip = new Vector3(-14 * windup, 12, 6),
                Elbows = new Vector2(-43 * windup - 12, -43 * windup - 12),
                Knees = new Vector2(25 * windup + 6, 18 * windup + 6),
                Heels = new Vector2(windup * 14, Mathf.Sin(pivot * Mathf.PI) * 34),
                Hop = Mathf.Sin(pivot * Mathf.PI) * .045f
            };
        }

        private static EmotePose HighFivePose(float time)
        {
            float reach = Envelope(time, .20f, .49f, 1.51f, .44f);
            float recoil = Envelope(time, .76f, .10f, 1.13f, .22f);
            return new EmotePose
            {
                Body = new Vector3(8 * reach, -13 * reach, -7 * reach),
                Head = new Vector3(-10 * reach, 18 * reach, 7 * recoil),
                LeftArm = new Vector3(-9, 0, -9 - reach * 15),
                RightArm = new Vector3(-38 * reach + recoil * 18, 5, 138 * reach),
                Elbows = new Vector2(-11, -26 - 21 * recoil),
                Knees = new Vector2(6, 14 * recoil),
                Wrists = new Vector2(0, 54 * reach)
            };
        }

        private static EmotePose BowPose(float time)
        {
            float bow = Envelope(time, .24f, .63f, 2.3f, .67f);
            return new EmotePose
            {
                Offset = new Vector3(0, -.04f * bow, -.04f * bow),
                Body = new Vector3(43 * bow, -10 * bow, 0),
                Head = new Vector3(15 * bow, 10 * bow, -4 * bow),
                LeftArm = new Vector3(10 * bow, -8, -20 * bow),
                RightArm = new Vector3(-42 * bow, -31 * bow, 10 * bow),
                Elbows = new Vector2(-9, -61 * bow),
                Knees = new Vector2(10 * bow, 12 * bow),
                Wrists = new Vector2(0, 18 * bow)
            };
        }

        private static EmotePose VictoryPose(float time)
        {
            float first = AccentPulse(time, .35f, .13f, .20f);
            float second = AccentPulse(time, .86f, .16f, .23f);
            float final = AccentPulse(time, 1.35f, .18f, .31f);
            float hold = Envelope(time, 1.26f, .18f, 2.4f, .35f);
            float left = Mathf.Max(second, final);
            float right = Mathf.Max(first, final);
            float lift = Mathf.Max(left, right);
            return new EmotePose
            {
                Offset = new Vector3((left - right) * .034f, 0, 0),
                Body = new Vector3(5 - lift * 12, (right - left) * 21, (left - right) * 11),
                Head = new Vector3(-5 - 11 * lift, (left - right) * 12, (right - left) * 3),
                LeftArm = new Vector3(-18 - left * 14, 8, -43 - left * 70 - hold * 38),
                RightArm = new Vector3(-18 - right * 14, -8, 43 + right * 70 + hold * 38),
                LeftHip = new Vector3(-4 - right * 12, -6, -8),
                RightHip = new Vector3(-4 - left * 12, 6, 8),
                Elbows = new Vector2(-57 + left * 46 + hold * 19, -57 + right * 46 + hold * 19),
                Knees = new Vector2(7 + right * 18, 7 + left * 18),
                Heels = new Vector2(right * 12, left * 12),
                Wrists = new Vector2(-left * 13, right * 13),
                Hop = final * .034f
            };
        }

        private static EmotePose DrumrollPose(float time)
        {
            // The two hands share one drum, with alternate strikes on the .30-second accents.
            int index = Mathf.Clamp(Mathf.RoundToInt((time - .38f) / .30f), 0, 6);
            float hit = AccentPulse(time, .38f + index * .30f, .105f, .14f);
            float left = (index & 1) == 0 ? hit : 0;
            float right = hit - left;
            float finish = Envelope(time, 2.21f, .17f, 2.79f, .29f);
            float sway = left - right;
            return new EmotePose
            {
                Offset = new Vector3(sway * .048f, -hit * .018f, .013f * hit),
                Body = new Vector3(9 + hit * 7 - finish * 14, sway * 12, sway * 7),
                Head = new Vector3(11 + hit * 8 - finish * 17, -sway * 8, sway * 3),
                LeftArm = new Vector3(-69 + left * 37 - finish * 34, 16 - left * 18, -22 - finish * 55),
                RightArm = new Vector3(-69 + right * 37 - finish * 34, -16 + right * 18, 22 + finish * 55),
                LeftHip = new Vector3(-5 - left * 7, -5, -7),
                RightHip = new Vector3(-5 - right * 7, 5, 7),
                Elbows = new Vector2(-59 + left * 46 - finish * 12, -59 + right * 46 - finish * 12),
                Knees = new Vector2(10 + left * 13, 10 + right * 13),
                Heels = new Vector2(right * 10, left * 10),
                Wrists = new Vector2(-18 + left * 22, 18 - right * 22)
            };
        }

        private static EmotePose StarlightPose(float time)
        {
            float sweep = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.42f, 1.55f, time));
            float spark = AccentPulse(time, 2.08f, .25f, .39f);
            float arc = Mathf.Sin(sweep * Mathf.PI);
            return new EmotePose
            {
                Offset = new Vector3(.05f * arc + .022f * spark, -.018f * arc, 0),
                Body = new Vector3(8 - 16 * sweep, 15 - 33 * sweep, -6 + arc * 15),
                Head = new Vector3(8 - 30 * sweep - 8 * spark, -14 + sweep * 35, arc * 7 - spark * 9),
                LeftArm = new Vector3(-39 + sweep * 20, 12 - arc * 21, -28 - spark * 51),
                RightArm = new Vector3(-59 - arc * 35 + sweep * 39, -22 + arc * 43, 22 + sweep * 115 + spark * 12),
                LeftHip = new Vector3(-7 - spark * 6, -9, -6),
                RightHip = new Vector3(-3 - arc * 13, 8, 9),
                Elbows = new Vector2(-37 + sweep * 13, -51 + sweep * 41 - spark * 19),
                Knees = new Vector2(9 + spark * 9, 7 + arc * 13),
                Heels = new Vector2(0, arc * 14),
                Wrists = new Vector2(8 + spark * 24, -18 + sweep * 69 - spark * 28)
            };
        }

        private static EmotePose OrbitPose(float time)
        {
            const float firstPivot = .62f;
            const float interval = .55f;
            float phase = (time - firstPivot) / interval;
            int index = Mathf.Clamp(Mathf.RoundToInt(phase), 0, 4);
            float land = AccentPulse(time, firstPivot + index * interval, .11f, .16f);
            float dance = Envelope(time, .22f, .38f, 3.19f, .38f);
            float swing = Mathf.Cos(phase * Mathf.PI) * dance;
            float step = Mathf.Sin(phase * Mathf.PI) * dance;
            float left = Mathf.Max(0, step), right = Mathf.Max(0, -step);
            float turn = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.62f, 2.82f, time));
            return new EmotePose
            {
                Offset = new Vector3(swing * .12f, -.024f * land, step * .10f),
                Body = new Vector3(7 + land * 8, turn * 360 - step * 24, -swing * 12),
                Head = new Vector3(-3 - land * 7, -step * 21, swing * 6),
                LeftArm = new Vector3(-22 - step * 42, 9, -31 - left * 47),
                RightArm = new Vector3(-22 + step * 42, -9, 31 + right * 47),
                LeftHip = new Vector3(-left * 29 + right * 12, -10 - swing * 18, -9 + swing * 7),
                RightHip = new Vector3(-right * 29 + left * 12, 10 - swing * 18, 9 + swing * 7),
                Elbows = new Vector2(-29 - right * 34, -29 - left * 34),
                Knees = new Vector2(12 + left * 43 + land * 9, 12 + right * 43 + land * 9),
                Heels = new Vector2(left * 26, right * 26),
                Wrists = new Vector2(-step * 35, -step * 35),
                Hop = Mathf.Abs(step) * .035f
            };
        }

        private static EmotePose CopperStepPose(float time)
        {
            const float firstTap = .36f, interval = .45f;
            float step = (time - firstTap) / interval;
            int beat = Mathf.Clamp(Mathf.RoundToInt(step), 0, 7);
            float weight = Mathf.Cos(step * Mathf.PI);
            float swing = Mathf.Sin(step * Mathf.PI);
            float leftLift = Mathf.Max(swing, 0), rightLift = Mathf.Max(-swing, 0);
            float tap = AccentPulse(time, firstTap + interval * beat, .075f, .135f);
            float flourish = AccentPulse(time, 3.51f, .41f, .31f);
            return new EmotePose
            {
                Offset = new Vector3(.055f * weight, 0, .045f * flourish),
                Body = new Vector3(5 + 8 * tap, 19 * weight, -7 * weight),
                Head = new Vector3(7 + 7 * tap - 14 * flourish, 11 * weight, 5 * swing),
                LeftArm = new Vector3(-24 + 30 * swing, 9, -22 - 18 * leftLift - 34 * flourish),
                RightArm = new Vector3(-24 - 30 * swing, -9, 22 + 18 * rightLift + 34 * flourish),
                LeftHip = new Vector3(-8 - 25 * leftLift + 10 * tap, -13 + 11 * weight, -8 - 12 * leftLift),
                RightHip = new Vector3(-8 - 25 * rightLift + 10 * tap, 13 + 11 * weight, 8 + 12 * rightLift),
                Elbows = new Vector2(-36 + 22 * swing, -36 - 22 * swing),
                Knees = new Vector2(13 + 34 * leftLift + 9 * tap, 13 + 34 * rightLift + 9 * tap),
                Heels = new Vector2(26 * leftLift - 13 * tap, 26 * rightLift - 13 * tap),
                Wrists = new Vector2(12 * swing, 12 * swing),
                Hop = .022f * flourish
            };
        }

        private static EmotePose PortalGroovePose(float time)
        {
            const float firstBeat = .40f, interval = .50f;
            float step = (time - firstBeat) / interval;
            int beat = Mathf.Clamp(Mathf.RoundToInt(step), 0, 7);
            float kick = AccentPulse(time, firstBeat + interval * beat, .09f, .19f);
            float bank = Mathf.Sin(step * Mathf.PI * .5f);
            float switchStep = Mathf.Sin(step * Mathf.PI);
            float vault = Mathf.Max(AccentPulse(time, 1.40f, .24f, .24f),
                AccentPulse(time, 3.40f, .24f, .24f));
            float turn = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(1.56f, 2.92f, time));
            float finish = AccentPulse(time, 3.90f, .23f, .23f);
            float cross = AccentPulse(time, .90f, .22f, .20f) + AccentPulse(time, 2.90f, .22f, .20f);
            return new EmotePose
            {
                Offset = new Vector3(.14f * bank, 0, .06f * switchStep),
                Body = new Vector3(5 + 10 * kick - 15 * vault, turn * 360 + 32 * bank, -12 * bank),
                Head = new Vector3(-6 - 13 * vault + 7 * kick, -24 * bank, 8 * bank),
                LeftArm = new Vector3(-31 - 48 * cross + 40 * bank, 12 + 34 * cross, -30 - 67 * vault),
                RightArm = new Vector3(-37 - 48 * cross - 40 * bank, -12 - 34 * cross, 32 + 64 * vault + 61 * finish),
                LeftHip = new Vector3(-13 - 28 * Mathf.Max(0, bank), 10 * switchStep, -13 - 10 * cross),
                RightHip = new Vector3(-13 + 28 * Mathf.Min(0, bank), 10 * switchStep, 13 + 10 * cross),
                Elbows = new Vector2(-41 - 30 * cross + 29 * vault, -41 - 30 * cross + 29 * vault),
                Knees = new Vector2(17 + 28 * kick + 21 * vault, 17 + 28 * kick + 21 * vault),
                Heels = new Vector2(13 * bank, -13 * bank),
                Wrists = new Vector2(-29 * bank, 29 * bank - 52 * finish),
                Hop = .13f * vault
            };
        }

        private static EmotePose FieldFlutePose(float time)
        {
            float raise = Envelope(time, .13f, .36f, 3.02f, .40f);
            float breath = Mathf.Sin((time - .38f) * 5f) * raise;
            float fingerLeft = Mathf.Max(AccentPulse(time, .80f, .10f, .17f), AccentPulse(time, 1.62f, .10f, .17f));
            float fingerRight = Mathf.Max(AccentPulse(time, 1.24f, .10f, .17f), AccentPulse(time, 2.05f, .10f, .17f));
            float flourish = AccentPulse(time, 2.52f, .24f, .41f);
            return new EmotePose
            {
                Offset = new Vector3(.028f * breath, 0, 0),
                Body = new Vector3(-4 * raise + 4 * flourish, 9 * breath - 12 * raise, -4 * breath),
                Head = new Vector3(10 * raise - 11 * flourish, 12 * raise + 7 * breath, 4 * raise),
                LeftArm = new Vector3(-13 - 59 * raise, -6, -10 + 43 * raise),
                RightArm = new Vector3(-12 - 58 * raise, -11 * raise, 10 - 23 * raise),
                LeftHip = new Vector3(-4, -10, -5),
                RightHip = new Vector3(3, 12, 6),
                Elbows = new Vector2(-11 - 61 * raise + 5 * fingerLeft, -12 - 55 * raise - 8 * fingerRight),
                Knees = new Vector2(9 + 6 * flourish, 7 + 4 * flourish),
                Wrists = new Vector2(-22 * raise + 13 * fingerLeft, 28 * raise - 19 * fingerRight)
            };
        }

        private static EmotePose StarSketchPose(float time)
        {
            float down = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.21f, .58f, time));
            float up = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.65f, 1.25f, time));
            float across = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(1.33f, 1.93f, time));
            float reveal = AccentPulse(time, 2.72f, .53f, .56f);
            float handHeight = -18 * down + 83 * up - 56 * across;
            float lateral = -34 + 13 * down + 32 * up + 28 * across;
            return new EmotePose
            {
                Offset = new Vector3(.055f * Mathf.Sin(up * Mathf.PI) + .032f * reveal, 0, .015f),
                Body = new Vector3(5 + 9 * down - 16 * up + 5 * across, lateral * .38f, -7 * up + 11 * reveal),
                Head = new Vector3(-handHeight * .26f - 10 * reveal, lateral * .64f, -6 * reveal),
                LeftArm = new Vector3(-25 - 36 * reveal, 12, -24 - 29 * reveal),
                RightArm = new Vector3(-69 - handHeight * .51f + 35 * reveal, lateral * .64f, 9 + 25 * across + 36 * reveal),
                LeftHip = new Vector3(-9, -13, -10),
                RightHip = new Vector3(-6 - 14 * reveal, 11, 10),
                Elbows = new Vector2(-19 - 28 * reveal, -21 - down * 15 + across * 10 - 24 * reveal),
                Knees = new Vector2(12 + 8 * down - 6 * up, 10 + 12 * reveal),
                Wrists = new Vector2(-16 * reveal, 21 * up - 36 * across + 37 * reveal),
                Heels = new Vector2(0, 12 * reveal)
            };
        }

        private Transform CreateGestureProp(string title)
        {
            var item = new GameObject(title) { layer = model.gameObject.layer };
            item.transform.SetParent(model, false);
            return item.transform;
        }

        private void UpdateFluteProp(float time, float blend)
        {
            if (!gestureFlute)
            {
                gestureFlute = CreateGestureProp("Field flute");
                var wood = new Color(.60f, .34f, .17f);
                var brass = new Color(.93f, .69f, .35f);
                AvatarFactory.Part("Wooden flute body", PrimitiveType.Cylinder, gestureFlute,
                    Vector3.zero, new Vector3(.075f, .24f, .075f), wood);
                for (int ring = -1; ring <= 1; ring += 2)
                    AvatarFactory.Part("Brass ring", PrimitiveType.Cylinder, gestureFlute,
                        Vector3.up * (ring * .201f), new Vector3(.081f, .013f, .081f), brass, .3f);
                for (int hole = 0; hole < 4; hole++)
                    AvatarFactory.Part("Finger hole", PrimitiveType.Sphere, gestureFlute,
                        new Vector3(0, -.086f + hole * .062f, .034f), new Vector3(.028f, .025f, .010f),
                        new Color(.20f, .11f, .075f));
                SetGesturePropLayers(gestureFlute);
            }
            float raised = Envelope(time, .20f, .28f, 3.03f, .31f);
            gestureFlute.gameObject.SetActive(blend > .1f && raised > .05f);
            Vector3 left = model.InverseTransformPoint(handLeft.TransformPoint(Vector3.down * .04f));
            Vector3 right = model.InverseTransformPoint(handRight.TransformPoint(Vector3.down * .04f));
            Vector3 axis = right - left;
            gestureFlute.localPosition = (left + right) * .5f + new Vector3(.015f, .02f, .026f);
            gestureFlute.localRotation = Quaternion.FromToRotation(Vector3.up, axis.sqrMagnitude > .0001f ? axis : Vector3.right);
            gestureFlute.localScale = Vector3.one * Mathf.Lerp(.66f, 1.08f, raised);
        }

        private void UpdateSketchProp(float time, float blend)
        {
            if (!gestureSketch)
            {
                gestureSketch = CreateGestureProp("Drawn constellation");
                var lineTint = new Color(.55f, .56f, .92f);
                var starTint = new Color(.97f, .79f, .40f);
                for (int i = 0; i < sketchStars.Length; i++)
                {
                    sketchStars[i] = AvatarFactory.Part("Star point", PrimitiveType.Cube, gestureSketch,
                        Constellation[i], Vector3.zero, starTint, .15f);
                    sketchStars[i].localRotation = Quaternion.Euler(22, 19, 45);
                }
                for (int i = 0; i < sketchLines.Length; i++)
                    sketchLines[i] = AvatarFactory.Part("Light stroke", PrimitiveType.Cube, gestureSketch,
                        Constellation[i], Vector3.zero, lineTint);
                SetGesturePropLayers(gestureSketch);
            }
            gestureSketch.gameObject.SetActive(blend > .1f);
            float finish = AccentPulse(time, 2.72f, .34f, .59f);
            for (int i = 0; i < sketchStars.Length; i++)
            {
                float at = i == 0 ? .28f : StrokeEnds[i - 1];
                float glow = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(at, at + .16f, time)) * blend;
                sketchStars[i].localScale = Vector3.one * glow * (.052f + .032f * finish);
            }
            for (int i = 0; i < sketchLines.Length; i++)
            {
                float start = i == 0 ? .27f : StrokeEnds[i - 1] + .075f;
                float drawing = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(start, StrokeEnds[i], time));
                Vector3 direction = Constellation[i + 1] - Constellation[i];
                sketchLines[i].localPosition = Constellation[i] + direction * (drawing * .5f);
                sketchLines[i].localRotation = Quaternion.FromToRotation(Vector3.up, direction);
                sketchLines[i].localScale = new Vector3(.021f + .007f * finish, direction.magnitude * drawing, .021f) * blend;
            }
        }

        // The shop preview uses its own camera layer. Props created once still belong to that camera.
        private static void SetGesturePropLayers(Transform prop)
        {
            for (int i = 0; i < prop.childCount; i++) prop.GetChild(i).gameObject.layer = prop.gameObject.layer;
        }

        private static float AccentPulse(float time, float impact, float attack, float release)
            => Envelope(time, impact - attack, attack, impact + release, release);

        private static float Envelope(float time, float start, float attack, float end, float release)
            => Mathf.SmoothStep(0, 1, Mathf.Min(Mathf.InverseLerp(start, start + attack, time),
                Mathf.InverseLerp(end, end - release, time)));
    }
}
