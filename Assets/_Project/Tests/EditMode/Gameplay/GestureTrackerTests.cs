using Curlaway.Gameplay;
using NUnit.Framework;
using UnityEngine;

namespace Curlaway.Tests.Gameplay
{
    public class GestureTrackerTests
    {
        const float Slop = 20f;
        const double MaxTap = 0.5;
        static readonly Vector2 A = new Vector2(100, 100);

        static GestureTracker Make() => new GestureTracker(MaxTap);

        [Test]
        public void Tap_PressRelease_WithinSlop()
        {
            var t = Make();
            Assert.AreEqual(GestureKind.None, t.Step(0.0, 1, A, default, Slop).Kind);
            Assert.AreEqual(GestureKind.None, t.Step(0.05, 1, A + new Vector2(5, 0), default, Slop).Kind);
            GestureFrame f = t.Step(0.1, 0, default, default, Slop);
            Assert.AreEqual(GestureKind.Tap, f.Kind);
            Assert.AreEqual(A.x + 5, f.Position.x, 1e-3f);
            Assert.AreEqual(GestureKind.None, t.Step(0.2, 0, default, default, Slop).Kind);
        }

        [Test]
        public void NoTap_WhenMovedPastSlop()
        {
            var t = Make();
            t.Step(0.0, 1, A, default, Slop);
            GestureFrame pan = t.Step(0.05, 1, A + new Vector2(50, 0), default, Slop);
            Assert.AreEqual(GestureKind.Pan, pan.Kind);
            Assert.AreEqual(50f, pan.PanDelta.x, 1e-3f);
            GestureFrame more = t.Step(0.1, 1, A + new Vector2(60, 10), default, Slop);
            Assert.AreEqual(10f, more.PanDelta.x, 1e-3f);
            Assert.AreEqual(10f, more.PanDelta.y, 1e-3f);
            Assert.AreEqual(GestureKind.None, t.Step(0.15, 0, default, default, Slop).Kind);
        }

        [Test]
        public void NoTap_WhenSecondFingerJoined()
        {
            var t = Make();
            var b = A + new Vector2(100, 0);
            t.Step(0.0, 1, A, default, Slop);
            GestureFrame start = t.Step(0.05, 2, A, b, Slop);
            Assert.AreEqual(GestureKind.Pinch, start.Kind);
            Assert.AreEqual(1f, start.PinchScale, 1e-4f);
            GestureFrame spread = t.Step(0.1, 2, A, A + new Vector2(200, 0), Slop);
            Assert.AreEqual(GestureKind.Pinch, spread.Kind);
            Assert.AreEqual(2f, spread.PinchScale, 1e-4f);
            Assert.AreEqual(A.x + 100, spread.PinchCenter.x, 1e-3f);
            Assert.AreEqual(GestureKind.None, t.Step(0.15, 1, A, default, Slop).Kind);
            Assert.AreEqual(GestureKind.None, t.Step(0.2, 0, default, default, Slop).Kind);
        }

        [Test]
        public void NoTap_WhenHeldPastMaxTapSeconds()
        {
            var t = Make();
            t.Step(0.0, 1, A, default, Slop);
            t.Step(0.4, 1, A, default, Slop);
            Assert.AreEqual(GestureKind.None, t.Step(0.8, 0, default, default, Slop).Kind);
        }

        [Test]
        public void IsDown_DuringSinglePress_FalseAfterRelease()
        {
            var t = Make();
            Assert.IsFalse(t.IsDown);
            t.Step(0.0, 1, A, default, Slop);
            Assert.IsTrue(t.IsDown);
            Assert.AreEqual(A.x, t.DownPosition.x, 1e-3f);
            t.Step(0.05, 1, A + new Vector2(5, 0), default, Slop);
            Assert.IsTrue(t.IsDown);
            t.Step(0.1, 0, default, default, Slop);
            Assert.IsFalse(t.IsDown);
        }

        [Test]
        public void IsDown_FalseOncePanning()
        {
            var t = Make();
            t.Step(0.0, 1, A, default, Slop);
            t.Step(0.05, 1, A + new Vector2(50, 0), default, Slop);
            Assert.IsFalse(t.IsDown);
        }

        [Test]
        public void IsDown_FalseWhenPinching()
        {
            var t = Make();
            t.Step(0.0, 1, A, default, Slop);
            t.Step(0.05, 2, A, A + new Vector2(100, 0), Slop);
            Assert.IsFalse(t.IsDown);
            t.Step(0.1, 1, A, default, Slop);
            Assert.IsFalse(t.IsDown);
        }

        [Test]
        public void DoubleTap_TwoTapsInWindow_True()
        {
            var d = new DoubleTap();
            Assert.IsFalse(d.Register(1.0, A, Slop, 0.3));
            Assert.IsTrue(d.Register(1.2, A + new Vector2(5, 5), Slop, 0.3));
            Assert.IsFalse(d.Register(1.3, A, Slop, 0.3), "a third tap starts over");
        }

        [Test]
        public void DoubleTap_TooFarOrTooLate_False()
        {
            var d = new DoubleTap();
            d.Register(1.0, A, Slop, 0.3);
            Assert.IsFalse(d.Register(1.1, A + new Vector2(100, 0), Slop, 0.3));
            Assert.IsFalse(d.Register(1.6, A + new Vector2(100, 0), Slop, 0.3));
        }
    }
}
