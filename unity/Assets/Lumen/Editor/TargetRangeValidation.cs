using System;
using System.Reflection;
using Lumen.Runtime;
using UnityEngine;
using UnityEngine.UI;

namespace Lumen.Editor
{
    public static class TargetRangeValidation
    {
        public static void Run()
        {
            var fixture = new GameObject("Target range validation");
            try
            {
                var board = Node<LumenTargetRange>(fixture.transform, "Gallery");
                var counter = Node<Text>(fixture.transform, "Counter");
                var feedback = Node<Text>(fixture.transform, "Feedback");
                var begin = Node<Button>(fixture.transform, "Start");
                Node<Text>(begin.transform, "Caption");
                var lanes = new[] { Node<Button>(fixture.transform, "1"), Node<Button>(fixture.transform, "2"), Node<Button>(fixture.transform, "3") };
                int record = -1, soundHits = 0;
                board.Configure(counter, feedback, begin, lanes, true, 0, score => record = score,
                    hit => soundHits += hit ? 1 : -1);
                Require(begin.interactable && !lanes[0].interactable && counter.text.StartsWith("30 s"), "ready state");
                board.Fire(0);
                Require(soundHits == 0, "no shots before the start");
                board.StartRound();
                Require(!begin.interactable && lanes[0].interactable, "round enables lane inputs");

                var type = typeof(LumenTargetRange);
                const BindingFlags fields = BindingFlags.Instance | BindingFlags.NonPublic;
                var lane = type.GetField("lane", fields);
                var shot = type.GetField("nextShot", fields);
                var next = type.GetMethod("NextTarget", fields);
                var finish = type.GetMethod("FinishRound", fields);
                int first = (int)lane.GetValue(board);
                board.Fire(first);
                Require(soundHits == 1 && counter.text.Contains("100 bodov"), "first shot scores once");
                next.Invoke(board, null);
                int second = (int)lane.GetValue(board);
                Require(second != first, "next target changes lane");
                board.Fire(second);
                Require(soundHits == 1, "rapid duplicate input is ignored");
                shot.SetValue(board, 0f);
                board.Fire(second);
                Require(soundHits == 2 && counter.text.Contains("225 bodov"), "consecutive hit scores a streak bonus");
                next.Invoke(board, null);
                shot.SetValue(board, 0f);
                board.Fire(((int)lane.GetValue(board) + 1) % 3);
                Require(soundHits == 1 && counter.text.EndsWith("Séria 0"), "miss breaks the streak");
                finish.Invoke(board, null);
                Require(begin.interactable && !lanes[0].interactable && record == 225, "result is issued once and disables firing");
                board.StartRound();
                Require(counter.text.Contains("0 bodov") && counter.text.StartsWith("30 s"), "retry resets timer and score");
                Debug.Log("NUMERION_TARGET_RANGE_PASSED: score, streak, miss, input debounce, replay, and results.");
            }
            finally { UnityEngine.Object.DestroyImmediate(fixture); }
        }

        private static T Node<T>(Transform parent, string name) where T : Component
        {
            var node = new GameObject(name, typeof(RectTransform), typeof(T));
            node.transform.SetParent(parent, false);
            return node.GetComponent<T>();
        }

        private static void Require(bool ok, string scenario)
        {
            if (!ok) throw new InvalidOperationException("Target range validation failed: " + scenario);
        }
    }
}
