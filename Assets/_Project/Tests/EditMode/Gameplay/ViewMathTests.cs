using Curlaway.Gameplay;
using NUnit.Framework;
using UnityEngine;

namespace Curlaway.Tests.Gameplay
{
    public class ViewMathTests
    {
        const float Tol = 1e-3f;
        static readonly Vector2 Px = new Vector2(1080, 1920);

        [Test]
        public void Fit_PortraitBoardFitsWithMargin_BelowTopBar()
        {
            const int w = 5, h = 8;
            const float margin = 0.5f, top = 0.1f, aspect = 1080f / 1920f;
            float size = ViewMath.FitSize(w, h, aspect, margin, top);
            Vector2 c = ViewMath.FitCenter(w, h, size, top);

            Vector2 bl = ViewMath.BoardToScreen(new Vector2(-margin, -margin), c, size, Px);
            Vector2 tr = ViewMath.BoardToScreen(new Vector2(w + margin, h + margin), c, size, Px);
            Assert.GreaterOrEqual(bl.x, -Tol);
            Assert.GreaterOrEqual(bl.y, -Tol);
            Assert.LessOrEqual(tr.x, Px.x + Tol);
            Assert.LessOrEqual(tr.y, Px.y * (1 - top) + Tol);
            // tight on at least one axis
            bool tightX = Mathf.Approximately(bl.x, 0) || Mathf.Abs(tr.x - Px.x) < Tol;
            bool tightY = Mathf.Abs(bl.y) < Tol || Mathf.Abs(tr.y - Px.y * (1 - top)) < Tol;
            Assert.IsTrue(tightX || tightY);
        }

        [Test]
        public void ScreenToBoard_RoundTripsBoardToScreen()
        {
            var c = new Vector2(2.5f, 4.1f);
            var board = new Vector2(1.7f, 6.2f);
            Vector2 screen = ViewMath.BoardToScreen(board, c, 5f, Px);
            Vector2 back = ViewMath.ScreenToBoard(screen, c, 5f, Px);
            Assert.AreEqual(board.x, back.x, Tol);
            Assert.AreEqual(board.y, back.y, Tol);
            Vector2 mid = ViewMath.ScreenToBoard(Px * 0.5f, c, 5f, Px);
            Assert.AreEqual(c.x, mid.x, Tol);
            Assert.AreEqual(c.y, mid.y, Tol);
        }

        [Test]
        public void ZoomAbout_KeepsPivotFixed()
        {
            var c = new Vector2(2.5f, 4f);
            var pivot = new Vector2(1f, 7f);
            Vector2 before = ViewMath.BoardToScreen(pivot, c, 6f, Px);
            Vector2 c2 = ViewMath.ZoomAbout(c, 6f, 3f, pivot);
            Vector2 after = ViewMath.BoardToScreen(pivot, c2, 3f, Px);
            Assert.AreEqual(before.x, after.x, Tol);
            Assert.AreEqual(before.y, after.y, Tol);
        }

        [Test]
        public void ClampCenter_AtFitSize_ReturnsFitCenter()
        {
            var fit = new Vector2(2.5f, 4.5f);
            Vector2 c = ViewMath.ClampCenter(new Vector2(9, -9), 6f, fit, 6f, 0.5625f);
            Assert.AreEqual(fit.x, c.x, Tol);
            Assert.AreEqual(fit.y, c.y, Tol);
        }

        [Test]
        public void ClampCenter_Zoomed_KeepsViewInsideFitRect()
        {
            var fit = new Vector2(2.5f, 4.5f);
            const float fitSize = 6f, size = 2f, aspect = 0.5f;
            Vector2 far = ViewMath.ClampCenter(new Vector2(99, 99), size, fit, fitSize, aspect);
            Assert.AreEqual(fit.x + fitSize * aspect - size * aspect, far.x, Tol);
            Assert.AreEqual(fit.y + fitSize - size, far.y, Tol);
            Vector2 inside = ViewMath.ClampCenter(new Vector2(2.6f, 4.4f), size, fit, fitSize, aspect);
            Assert.AreEqual(2.6f, inside.x, Tol);
            Assert.AreEqual(4.4f, inside.y, Tol);
        }

        [Test]
        public void OutlineApex_EqualSides_IsThicknessTimesRoot2()
        {
            Assert.AreEqual(0.06f * Mathf.Sqrt(2f), ViewMath.OutlineApex(0.5f, 0.5f, 0.06f), 1e-5f);
            Assert.AreEqual(0.06f, ViewMath.OutlineApex(0.5f, 0f, 0.06f), 1e-6f);
        }

        [Test]
        public void OutlineEdge_IsThicknessAwayFromHeadEdge()
        {
            const float L = 0.45f, h = 0.275f, t = 0.06f;
            float apex = ViewMath.OutlineApex(L, h, t);
            float baseHalf = ViewMath.OutlineBaseHalfWidth(L, h, t);
            // Outline edge runs from (-t, baseHalf) to (L + apex, 0); measure from the head's tip (L, 0) and its base corner (0, h).
            var a = new Vector2(-t, baseHalf);
            var b = new Vector2(L + apex, 0f);
            Vector2 edge = (b - a).normalized;
            float DistanceTo(Vector2 p) => Mathf.Abs(edge.x * (p.y - a.y) - edge.y * (p.x - a.x));
            Assert.AreEqual(t, DistanceTo(new Vector2(0f, h)), 1e-4f);
            Assert.AreEqual(t, DistanceTo(new Vector2(L, 0f)), 1e-4f);
        }

        [Test]
        public void TopReserved_FullSafeArea_EqualsFraction()
        {
            Assert.AreEqual(0.1f, ViewMath.TopReserved(0.1f, 1920f, 1920f, 1920f), 1e-6f);
        }

        [Test]
        public void TopReserved_Inset_AddsCutout()
        {
            // 100 px cutout on a 1920 px screen: the bar sits under it and is a fraction of the 1820 px that remain.
            float expected = 100f / 1920f + 0.1f * 1820f / 1920f;
            Assert.AreEqual(expected, ViewMath.TopReserved(0.1f, 1820f, 1820f, 1920f), 1e-6f);
        }
    }
}
