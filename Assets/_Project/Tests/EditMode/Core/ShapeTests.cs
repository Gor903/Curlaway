using System;
using Curlaway.Core;
using NUnit.Framework;
using static Curlaway.Tests.Core.TestBoards;

namespace Curlaway.Tests.Core
{
    public class ShapeTests
    {
        const float Tol = 1e-3f;

        static void Near(Vec2 expected, Vec2 actual)
        {
            Assert.AreEqual(expected.X, actual.X, Tol, "x of " + actual);
            Assert.AreEqual(expected.Y, actual.Y, Tol, "y of " + actual);
        }

        [Test]
        public void StraightLineRunsFromTailCentreToHeadEdge()
        {
            Polyline p = LineShape.Build(L(0, Direction.Right, 0, 0, 1, 0, 2, 0), 8);
            Near(new Vec2(0.5f, 0.5f), p.Points[0]);
            Near(new Vec2(3f, 0.5f), p.Points[p.Points.Count - 1]);
            Assert.AreEqual(2.5f, p.Length, Tol);
        }

        [Test]
        public void SingleCellIsHalfACell()
        {
            Polyline p = LineShape.Build(L(0, Direction.Down, 2, 2), 8);
            Near(new Vec2(2.5f, 2f), p.Points[p.Points.Count - 1]);
            Assert.AreEqual(0.5f, p.Length, Tol);
        }

        [Test]
        public void CornerIsAQuarterArcOfHalfACell()
        {
            // right into (1,0), then up into (1,1), arrow up
            Polyline p = LineShape.Build(L(0, Direction.Up, 0, 0, 1, 0, 1, 1), 16);
            // tail half + arc (pi/4) + head half-cell + half to edge
            float expected = 0.5f + (float)(Math.PI / 4) + 0.5f + 0.5f;
            Assert.AreEqual(expected, p.Length, 2e-3f);
            // every arc point sits half a cell from the corner (1,1)
            foreach (Vec2 point in p.Points)
                if (point.X > 1.01f && point.Y < 0.99f)
                    Assert.AreEqual(0.5f, Vec2.Distance(point, new Vec2(1f, 1f)), Tol);
            Near(new Vec2(1.5f, 2f), p.Points[p.Points.Count - 1]);
        }

        [Test]
        public void TurnIntoTheArrowIsAnArc()
        {
            Polyline p = LineShape.Build(L(0, Direction.Down, 0, 1, 1, 1), 16);
            Near(new Vec2(1.5f, 1f), p.Points[p.Points.Count - 1]);
            Assert.AreEqual(0.5f + (float)(Math.PI / 4), p.Length, 2e-3f);
        }

        [Test]
        public void HeadStraightLeavesTheLastStretchPointingTheRealWay()
        {
            // down into (0,1)... right into (1,1), arrow Down: the turn sits in the head cell
            Polyline p = LineShape.Build(L(0, Direction.Down, 0, 1, 1, 1), 16, 0.3f);
            Near(new Vec2(1.5f, 1f), p.Points[p.Points.Count - 1]);
            Vec2 back = p.PointAt(p.Length - 0.3f);
            Near(new Vec2(1.5f, 1.3f), back);
            // every point of the last 0.3 lies on the head's own axis
            foreach (Vec2 point in p.Slice(p.Length - 0.3f, p.Length))
                Assert.AreEqual(1.5f, point.X, Tol);
            // straight 0.3 in, tighter quarter arc of radius 0.2, straight 0.3 out
            Assert.AreEqual(0.5f + 0.3f + (float)(Math.PI * 0.2 / 2) + 0.3f, p.Length, 2e-3f);
        }

        [Test]
        public void HeadStraightLeavesOtherCornersAlone()
        {
            Polyline plain = LineShape.Build(L(0, Direction.Up, 0, 0, 1, 0, 1, 1), 16);
            Polyline straight = LineShape.Build(L(0, Direction.Up, 0, 0, 1, 0, 1, 1), 16, 0.3f);
            Assert.AreEqual(plain.Points.Count, straight.Points.Count);
            for (int i = 0; i < plain.Points.Count; i++) Near(plain.Points[i], straight.Points[i]);
        }

        // Two turns in a row, a turn into the head cell and a lone head turn: each once left a point drawn twice.
        static Line[] Curvy() => new[]
        {
            L(0, Direction.Right, 0, 0, 1, 0, 1, 1, 2, 1),
            L(1, Direction.Up, 0, 0, 1, 0, 1, 1),
            L(2, Direction.Down, 0, 1, 1, 1),
            L(3, Direction.Up, 0, 0, 1, 0, 1, 1, 0, 1, 0, 2, 1, 2),
        };

        [TestCase(1)]
        [TestCase(2)]
        [TestCase(8)]
        [TestCase(12)]
        public void Build_NeverRepeatsAPoint(int segments)
        {
            foreach (float straight in new[] { 0f, 0.3f })
                foreach (Line line in Curvy())
                {
                    Polyline p = LineShape.Build(line, segments, straight);
                    for (int i = 1; i < p.Points.Count; i++)
                        Assert.GreaterOrEqual(Vec2.Distance(p.Points[i - 1], p.Points[i]), LineShape.MinGap,
                            "line " + line.Id + " point " + i + " with head straight " + straight);
                }
        }

        // Unity's LineRenderer flattens a run of short steps next to one about ten times longer, which draws as a pinch.
        [TestCase(1)]
        [TestCase(8)]
        [TestCase(12)]
        public void Build_NeighbouringStepsStayWithinAFactorOfEachOther(int segments)
        {
            foreach (float straight in new[] { 0f, 0.24f, 0.3f })
                foreach (Line line in Curvy())
                {
                    Polyline p = LineShape.Build(line, segments, straight);
                    for (int i = 2; i < p.Points.Count; i++)
                    {
                        float a = Vec2.Distance(p.Points[i - 2], p.Points[i - 1]);
                        float b = Vec2.Distance(p.Points[i - 1], p.Points[i]);
                        Assert.LessOrEqual(Math.Max(a, b) / Math.Min(a, b), LineShape.MaxStepRatio,
                            "line " + line.Id + " point " + i + " with head straight " + straight);
                    }
                }
        }

        [Test]
        public void HeadTurn_PassesThroughTheHeadCellsEdge()
        {
            Polyline p = LineShape.Build(L(0, Direction.Left, 1, 0, 1, 1, 1, 2), 8, 0.24f);
            Assert.IsTrue(Contains(p, new Vec2(1.5f, 2f)), "edge of the head cell");
            Assert.IsTrue(Contains(p, new Vec2(1.5f, 2.24f)), "start of the head arc");
        }

        static bool Contains(Polyline p, Vec2 point)
        {
            foreach (Vec2 q in p.Points)
                if (Vec2.Distance(q, point) < Tol) return true;
            return false;
        }

        [Test]
        public void SlideFrames_NeverLeaveASliverSegment()
        {
            foreach (Line line in Curvy())
            {
                var slide = new SlideOut(line, 4, 4, 8, 0.5f, 0.3f);
                var buffer = new Vec2[slide.MaxFramePoints];
                for (float s = 0; s <= slide.Travel; s += 0.0005f)
                {
                    int n = slide.Frame(s, buffer);
                    for (int i = 1; i < n; i++)
                        Assert.GreaterOrEqual(Vec2.Distance(buffer[i - 1], buffer[i]), Polyline.MinGap * 0.999f,
                            "line " + line.Id + " at " + s);
                    Assert.AreEqual(slide.BodyLength, new Polyline(slide.Frame(s)).Length, 2e-3f, "line " + line.Id + " at " + s);
                }
            }
        }

        [Test]
        public void Slice_EndOnACorner_ReplacesTheCorner()
        {
            var p = new Polyline(new[] { new Vec2(0, 0), new Vec2(2, 0), new Vec2(2, 2) });
            var slice = p.Slice(0, 2.0002f);
            Assert.AreEqual(2, slice.Count);
            Near(new Vec2(2, 0.0002f), slice[1]);
            Assert.AreEqual(2, p.Slice(1, 1).Count);
        }

        [Test]
        public void HeadStraightIsCappedInsideTheCell()
        {
            Assert.Throws<ArgumentException>(() => LineShape.Build(L(0, Direction.Down, 0, 1, 1, 1), 8, 0.5f));
            Assert.Throws<ArgumentException>(() => LineShape.Build(L(0, Direction.Down, 0, 1, 1, 1), 8, -0.1f));
        }

        [Test]
        public void SlideOutStartsFromTheHeadStraightShape()
        {
            Line line = L(0, Direction.Down, 0, 1, 1, 1);
            var slide = new SlideOut(line, 2, 2, 16, 0.5f, 0.3f);
            Assert.AreEqual(LineShape.Build(line, 16, 0.3f).Length, slide.BodyLength, Tol);
            var frame = slide.Frame(0f);
            Near(new Vec2(1.5f, 1.3f), new Polyline(frame).PointAt(slide.BodyLength - 0.3f));
        }

        [Test]
        public void ChevronArmsRunBackFromTheTipOnBothSides()
        {
            var pts = new Vec2[3];
            Chevron.Build(new Vec2(3f, 0.5f), Direction.Right, 0.24f, 0.18f, pts);
            Near(new Vec2(3f, 0.5f), pts[1]);
            Near(new Vec2(2.76f, 0.68f), pts[0]);
            Near(new Vec2(2.76f, 0.32f), pts[2]);
            Chevron.Build(new Vec2(1f, 1f), Direction.Down, 0.2f, 0.1f, pts);
            Assert.AreEqual(1.2f, pts[0].Y, Tol);
            Assert.AreEqual(1.2f, pts[2].Y, Tol);
            Assert.AreEqual(0.2f, Math.Abs(pts[0].X - pts[2].X), Tol);
            Assert.Throws<ArgumentException>(() => Chevron.Build(Vec2.CenterOf(new GridPos(0, 0)), Direction.Up, 0.2f, 0.1f, new Vec2[2]));
        }

        [Test]
        public void BodyEndsAgainstTheInsideOfTheArms()
        {
            // A 3-4-5 chevron: the arms' inner edges cross 5/3 half widths behind the tip and are one half width out 3 behind it.
            Chevron.BodyEnd(0.24f, 0.18f, 0.03f, out float point, out float shoulder);
            Assert.AreEqual(0.05f, point, Tol);
            Assert.AreEqual(0.09f, shoulder, Tol);
        }

        [Test]
        public void BodyEndStaysWithinTheChevron()
        {
            Chevron.BodyEnd(0.24f, 0.18f, 0.2f, out float point, out float shoulder);
            Assert.AreEqual(0.24f, shoulder, Tol);
            Assert.LessOrEqual(point, shoulder);
        }

        [Test]
        public void SliceAndPointAtFollowTheLength()
        {
            var p = new Polyline(new[] { new Vec2(0, 0), new Vec2(2, 0), new Vec2(2, 2) });
            Assert.AreEqual(4f, p.Length, Tol);
            Near(new Vec2(2, 1), p.PointAt(3));
            var slice = p.Slice(1, 3);
            Near(new Vec2(1, 0), slice[0]);
            Near(new Vec2(2, 0), slice[1]);
            Near(new Vec2(2, 1), slice[2]);
        }

        [Test]
        public void SlideOutEndsPastTheEdgeAndKeepsItsLength()
        {
            Line line = L(0, Direction.Right, 0, 0, 1, 0);
            var slide = new SlideOut(line, 4, 1, 8, 0.5f);
            Assert.AreEqual(1.5f, slide.BodyLength, Tol);
            // tip at x=2 travels 2 to the edge, then the 1.5 body, then the margin
            Assert.AreEqual(4f, slide.Travel, Tol);
            var start = slide.Frame(0);
            Near(new Vec2(0.5f, 0.5f), start[0]);
            var end = slide.Frame(slide.Travel);
            Assert.GreaterOrEqual(end[0].X, 4f + 0.5f - Tol);
            var mid = slide.Frame(1f);
            Assert.AreEqual(slide.BodyLength, new Polyline(mid).Length, Tol);
        }

        [Test]
        public void Slice_Buffer_MatchesAllocatingSlice()
        {
            var p = new Polyline(new[] { new Vec2(0, 0), new Vec2(2, 0), new Vec2(2, 2) });
            var expected = p.Slice(1, 3);
            var buffer = new Vec2[8];
            int count = p.Slice(1, 3, buffer);
            Assert.AreEqual(expected.Count, count);
            for (int i = 0; i < count; i++) Near(expected[i], buffer[i]);
        }

        [Test]
        public void Slice_Buffer_TooSmall_Throws()
        {
            var p = new Polyline(new[] { new Vec2(0, 0), new Vec2(2, 0), new Vec2(2, 2) });
            Assert.Throws<ArgumentException>(() => p.Slice(0, 4, new Vec2[2]));
        }

        [TestCase(0f)]
        [TestCase(1f)]
        [TestCase(-1f)]
        public void SlideOut_FrameBuffer_MatchesFrame(float at)
        {
            Line line = L(0, Direction.Up, 0, 0, 1, 0, 1, 1);
            var slide = new SlideOut(line, 3, 3, 8, 0.5f);
            float s = at < 0 ? slide.Travel : at == 0 ? 0 : slide.Travel / 2;
            var expected = slide.Frame(s);
            var buffer = new Vec2[slide.MaxFramePoints];
            int count = slide.Frame(s, buffer);
            Assert.AreEqual(expected.Count, count);
            for (int i = 0; i < count; i++) Near(expected[i], buffer[i]);
        }

        [Test]
        public void Frame_BufferTooSmall_Throws()
        {
            var slide = new SlideOut(L(0, Direction.Right, 0, 0, 1, 0), 4, 1, 8, 0.5f);
            Assert.Throws<ArgumentException>(() => slide.Frame(0, new Vec2[1]));
        }

        [Test]
        public void MaxFramePoints_BoundsEveryFrame()
        {
            Line line = L(0, Direction.Up, 0, 0, 1, 0, 1, 1, 2, 1, 2, 2);
            var slide = new SlideOut(line, 4, 4, 8, 0.5f);
            var buffer = new Vec2[slide.MaxFramePoints];
            for (float s = 0; s <= slide.Travel + 0.01f; s += 0.05f)
                Assert.LessOrEqual(slide.Frame(s, buffer), slide.MaxFramePoints);
        }

        [Test]
        public void TapInsideACellPicksItsLine()
        {
            Board board = B(3, 1, L(0, Direction.Up, 0, 0), L(1, Direction.Up, 1, 0, 2, 0));
            Assert.AreEqual(1, HitTest.Pick(board, new Vec2(1.9f, 0.5f), 0.6f, 8));
        }

        [Test]
        public void NearMissWithinRadiusStillCounts()
        {
            Board board = B(3, 3, L(0, Direction.Up, 1, 1));
            Assert.AreEqual(0, HitTest.Pick(board, new Vec2(1.5f, 2.5f), 0.6f, 8));
            Assert.AreEqual(Board.Empty, HitTest.Pick(board, new Vec2(1.5f, 2.7f), 0.6f, 8));
        }

        [Test]
        public void BoundaryTapGoesToTheCloserCentreline()
        {
            // touch on the shared edge of (0,0) and (1,0): line 0 runs up through x=0.5, line 1 runs along y=0.5
            Board board = B(3, 2, L(0, Direction.Up, 0, 0), L(1, Direction.Right, 1, 0, 2, 0));
            Assert.AreEqual(0, HitTest.Pick(board, new Vec2(1f, 0.9f), 0.6f, 8));
        }

        [Test]
        public void PerfectTieDoesNothing()
        {
            Board board = B(2, 2, L(0, Direction.Up, 0, 0, 0, 1), L(1, Direction.Up, 1, 0, 1, 1));
            Assert.AreEqual(Board.Empty, HitTest.Pick(board, new Vec2(1f, 1f), 0.6f, 8));
        }

        [Test]
        public void TapJustInsideACellIsNotStolenAcrossTheBorder()
        {
            Board board = B(5, 4, L(1, Direction.Up, 1, 2, 2, 2), L(2, Direction.Up, 3, 2, 4, 2));
            Assert.AreEqual(1, HitTest.Pick(board, new Vec2(2.99995f, 2.5f), 0.6f, 8));
        }

        [Test]
        public void SlideOutDownwardsClearsTheBottomEdge()
        {
            var slide = new SlideOut(L(0, Direction.Down, 0, 2, 0, 1), 1, 3, 8, 0.5f);
            Assert.AreEqual(1.5f, slide.BodyLength, Tol);
            Assert.AreEqual(1f + 1.5f + 0.5f, slide.Travel, Tol);
            Assert.LessOrEqual(slide.Frame(slide.Travel)[0].Y, -0.5f + Tol);
        }

        [Test]
        public void EmptyBoardIsAMiss()
        {
            Assert.AreEqual(Board.Empty, HitTest.Pick(B(2, 2), new Vec2(1, 1), 0.6f, 8));
        }
    }
}
