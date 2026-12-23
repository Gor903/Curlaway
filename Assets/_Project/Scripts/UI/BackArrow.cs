using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Curlaway.UI
{
    // The plain back arrow. It is drawn at text size, but the whole rect takes the tap, so the target stays finger-sized.
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class BackArrow : MaskableGraphic
    {
        const float Width = 54f;
        const float HeadReach = 22f;
        const float HalfLine = 3.5f;

        readonly List<Vector2> points = new List<Vector2>(3);

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            Vector2 centre = GetPixelAdjustedRect().center;
            Vector2 tip = centre + Vector2.left * (Width * 0.5f);
            points.Clear();
            points.Add(tip);
            points.Add(tip + Vector2.right * Width);
            StripMesh.Add(vh, points, HalfLine, color);
            points.Clear();
            points.Add(tip + new Vector2(HeadReach, HeadReach));
            points.Add(tip);
            points.Add(tip + new Vector2(HeadReach, -HeadReach));
            StripMesh.Add(vh, points, HalfLine, color);
        }
    }
}
