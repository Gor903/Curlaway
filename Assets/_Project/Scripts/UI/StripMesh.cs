using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Curlaway.UI
{
    // Draws a centreline as one UI strip with mitred joins, so curves have no notch outside a bend and no overlap inside it.
    public static class StripMesh
    {
        // Longest a mitred corner may reach, in half widths: the chevron's point is the sharpest turn drawn and stays under it.
        const float MiterLimit = 2.2f;

        public static void Add(VertexHelper vh, List<Vector2> points, float half, Color32 color)
        {
            if (points.Count < 2) return;
            int start = vh.currentVertCount;
            for (int i = 0; i < points.Count; i++)
            {
                Vector2 before = i > 0 ? (points[i] - points[i - 1]).normalized : (points[1] - points[0]).normalized;
                Vector2 after = i + 1 < points.Count ? (points[i + 1] - points[i]).normalized : before;
                if (before == Vector2.zero) before = after;
                if (after == Vector2.zero) after = before;
                Vector2 n1 = new Vector2(-before.y, before.x), n2 = new Vector2(-after.y, after.x);
                Vector2 miter = (n1 + n2).normalized;
                if (miter == Vector2.zero) miter = n1;
                float cos = Vector2.Dot(miter, n1);
                float reach = half / Mathf.Max(cos, 1f / MiterLimit);
                vh.AddVert(points[i] - miter * reach, color, Vector2.zero);
                vh.AddVert(points[i] + miter * reach, color, Vector2.zero);
            }
            for (int i = 0; i + 1 < points.Count; i++)
            {
                int a = start + i * 2;
                vh.AddTriangle(a, a + 1, a + 3);
                vh.AddTriangle(a, a + 3, a + 2);
            }
        }
    }
}
