using System;
using System.Globalization;
using Lumen.Networking;
using NUnit.Framework;
using UnityEngine;

namespace Lumen.Tests
{
    public sealed class NetworkValidationTests
    {
        [Test]
        public void SequenceOrderingRejectsReplayAndHandlesUintWrap()
        {
            Assert.That(NetworkMovement.IsNewer(5, 5), Is.False);
            Assert.That(NetworkMovement.IsNewer(4, 5), Is.False);
            Assert.That(NetworkMovement.IsNewer(6, 5), Is.True);
            Assert.That(NetworkMovement.IsNewer(0, uint.MaxValue), Is.True);
            Assert.That(NetworkMovement.IsNewer(uint.MaxValue, 0), Is.False);
        }

        [Test]
        public void FixedCatchUpAndTeleportsKeepMonotonicSnapshotTime()
        {
            double first = NetworkMovement.SnapshotTime(double.NegativeInfinity, 15d, true);
            double next = NetworkMovement.SnapshotTime(first, 15d, true);
            double teleport = NetworkMovement.SnapshotTime(next, 15d, false);
            double resumed = NetworkMovement.SnapshotTime(teleport, 15d, true);
            Assert.That(first, Is.EqualTo(15d).Within(.000001d));
            Assert.That(next - first, Is.EqualTo(NetworkMovement.Step).Within(.000001d));
            Assert.That(teleport, Is.GreaterThan(next));
            Assert.That(resumed - teleport, Is.EqualTo(NetworkMovement.Step).Within(.000001d));
        }

        [Test]
        public void RenderPoseInterpolatesAndBoundsShortExtrapolation()
        {
            var from = new ExplorerSnapshot { ServerTime = 3d, Position = Vector3.zero };
            var to = new ExplorerSnapshot { ServerTime = 3.05d, Position = Vector3.right * .4f };
            Assert.That(NetworkMovement.RenderBlend(3d + NetworkMovement.Step * .5d, 3d), Is.EqualTo(.5f).Within(.00001f));
            Assert.That(NetworkMovement.RemoteRenderPosition(from, to, 3.025d).x, Is.EqualTo(.2f).Within(.00001f));
            float latest = NetworkMovement.RemoteRenderPosition(from, to, 8d).x;
            Assert.That(latest, Is.EqualTo(.4f + 8f * NetworkMovement.Step * 2f).Within(.00001f));
            to.Position = Vector3.right * 25f;
            Assert.That(NetworkMovement.RemoteRenderPosition(from, to, 3.025d), Is.EqualTo(to.Position));
        }

        [Test]
        public void InputCannotInjectNanInfiniteOrOversizedMotion()
        {
            Assert.That(NetworkMovement.TrySanitize(new ExplorerInput { Move = new Vector2(float.NaN, 0) }, out _), Is.False);
            Assert.That(NetworkMovement.TrySanitize(new ExplorerInput { Yaw = float.PositiveInfinity }, out _), Is.False);
            Assert.That(NetworkMovement.TrySanitize(new ExplorerInput { Move = new Vector2(20, 0) }, out _), Is.False);
            Assert.That(NetworkMovement.TrySanitize(new ExplorerInput { Move = Vector2.one, Yaw = -10 }, out var safe), Is.True);
            Assert.That(safe.Move.magnitude, Is.EqualTo(1).Within(.0001));
            Assert.That(safe.Yaw, Is.EqualTo(350).Within(.0001));
        }

        [Test]
        public void DisplayNamesKeepUnicodeWholeAndRemoveControlMarkup()
        {
            string emoji = string.Concat(System.Linq.Enumerable.Repeat("🚀", 30));
            string clean = PlayerNamePolicy.Sanitize(emoji);
            Assert.That(new StringInfo(clean).LengthInTextElements, Is.EqualTo(20));
            Assert.That(System.Text.Encoding.UTF8.GetByteCount(clean), Is.LessThanOrEqualTo(100));
            clean = PlayerNamePolicy.Sanitize("<b>Žofia\n\u202e</b>");
            Assert.That(clean.IndexOf("<", StringComparison.Ordinal), Is.EqualTo(-1));
            Assert.That(clean.IndexOf(">", StringComparison.Ordinal), Is.EqualTo(-1));
            Assert.That(clean.IndexOf("\n", StringComparison.Ordinal), Is.EqualTo(-1));
            Assert.That(clean.IndexOf("\u202e", StringComparison.Ordinal), Is.EqualTo(-1));
            Assert.That(PlayerNamePolicy.Sanitize("\uD800"), Is.EqualTo("Objaviteľ"));
        }

        [Test]
        public void AppearanceIdsCannotEscapeRegisteredPalette()
        {
            var safe = new NetworkAppearance(-5, int.MaxValue, 99, -99).Sanitized();
            Assert.That(safe.SkinTone, Is.EqualTo(0));
            Assert.That(safe.OutfitColor, Is.EqualTo(7));
            Assert.That(safe.HairStyle, Is.EqualTo(3));
            Assert.That(safe.Accessory, Is.EqualTo(0));
            foreach (int accessory in new[] {4,5,6,7}) Assert.That(new NetworkAppearance(0,0,0,accessory).Sanitized().Accessory, Is.EqualTo(accessory));
            Assert.That(new NetworkAppearance(0,0,0,int.MaxValue).Sanitized().Accessory, Is.EqualTo(7));
        }

    }
}
