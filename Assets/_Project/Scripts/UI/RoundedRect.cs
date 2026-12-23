using System.Collections.Generic;
using UnityEngine;

namespace Curlaway.UI
{
    public static class RoundedRect
    {
        // The outline as a closed path that starts and ends mid-way along the top edge, so its seam falls on a straight run.
        public static void Trace(Rect rect, Vector2 radius, int cornerSegments, List<Vector2> points)
        {
            points.Clear();
            float rx = Mathf.Min(radius.x, rect.width * 0.5f), ry = Mathf.Min(radius.y, rect.height * 0.5f);
            var start = new Vector2(rect.center.x, rect.yMax);
            points.Add(start);
            Corner(new Vector2(rect.xMax - rx, rect.yMax - ry), 90f);
            Corner(new Vector2(rect.xMax - rx, rect.yMin + ry), 0f);
            Corner(new Vector2(rect.xMin + rx, rect.yMin + ry), -90f);
            Corner(new Vector2(rect.xMin + rx, rect.yMax - ry), -180f);
            points.Add(start);

            void Corner(Vector2 centre, float fromDegrees)
            {
                for (int i = 0; i <= cornerSegments; i++)
                {
                    float angle = (fromDegrees - 90f * i / cornerSegments) * Mathf.Deg2Rad;
                    var p = centre + new Vector2(Mathf.Cos(angle) * rx, Mathf.Sin(angle) * ry);
                    // Corners that meet share a point, and a repeated point has no direction for the strip to follow.
                    if ((p - points[points.Count - 1]).sqrMagnitude > 1e-6f) points.Add(p);
                }
            }
        }
    }
}
