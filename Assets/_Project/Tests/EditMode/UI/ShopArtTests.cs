using System.Collections.Generic;
using System.Reflection;
using Curlaway.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;

namespace Curlaway.Tests.UI
{
    // The shapes drawn in code: a slip here ships an invisible card or button, which no flow test would notice.
    public class ShopArtTests
    {
        [Test]
        public void RoundedRect_IsClosedStaysInsideAndNeverRepeatsAPoint()
        {
            var rect = new Rect(-300f, -40f, 600f, 80f);
            var points = new List<Vector2>();
            // A radius over half the height is the pill case: the corners meet.
            RoundedRect.Trace(rect, new Vector2(127f, 127f), 24, points);

            Assert.Less(Vector2.Distance(points[0], points[points.Count - 1]), 1e-3f);
            for (int i = 0; i < points.Count; i++)
            {
                Assert.LessOrEqual(Mathf.Abs(points[i].x), 300.01f);
                Assert.LessOrEqual(Mathf.Abs(points[i].y), 40.01f);
                if (i > 0) Assert.Greater(Vector2.Distance(points[i], points[i - 1]), 1e-4f, "Point " + i + " repeats.");
            }
        }

        [Test]
        public void OutlineBox_DrawsInsideItsRect() => AssertDrawsInside<OutlineBox>(new Vector2(600f, 150f));

        [Test]
        public void NoAdsIcon_DrawsInsideItsRect() => AssertDrawsInside<NoAdsIcon>(new Vector2(500f, 350f));

        [Test]
        public void BackArrow_DrawsInsideItsRect() => AssertDrawsInside<BackArrow>(new Vector2(144f, 144f));

        static void AssertDrawsInside<T>(Vector2 size) where T : MaskableGraphic
        {
            var go = new GameObject("Art", typeof(RectTransform), typeof(CanvasRenderer));
            try
            {
                ((RectTransform)go.transform).sizeDelta = size;
                var art = go.AddComponent<T>();
                using var vh = new VertexHelper();
                typeof(T).GetMethod("OnPopulateMesh", BindingFlags.Instance | BindingFlags.NonPublic, null, new[] { typeof(VertexHelper) }, null)
                    .Invoke(art, new object[] { vh });

                Assert.Greater(vh.currentVertCount, 0, "Nothing is drawn.");
                var vertex = new UIVertex();
                for (int i = 0; i < vh.currentVertCount; i++)
                {
                    vh.PopulateUIVertex(ref vertex, i);
                    Assert.LessOrEqual(Mathf.Abs(vertex.position.x), size.x * 0.5f + 0.5f);
                    Assert.LessOrEqual(Mathf.Abs(vertex.position.y), size.y * 0.5f + 0.5f);
                }
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }
    }
}
