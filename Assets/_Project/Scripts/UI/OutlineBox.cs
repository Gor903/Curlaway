using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Curlaway.UI
{
    // A rounded outline in the graphic's own colour, for quiet buttons and cards that should not compete with a filled pill.
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class OutlineBox : MaskableGraphic
    {
        const int CornerSegments = 24;

        // The default matches the filled pill's corners, which flatten into ellipses on a button lower than two radii.
        [SerializeField] float radius = 127f;
        [SerializeField] float lineWidth = 6f;

        readonly List<Vector2> points = new List<Vector2>();

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            Rect rect = GetPixelAdjustedRect();
            float half = lineWidth * 0.5f;
            rect.xMin += half;
            rect.xMax -= half;
            rect.yMin += half;
            rect.yMax -= half;
            if (rect.width <= 0f || rect.height <= 0f) return;
            RoundedRect.Trace(rect, new Vector2(radius, radius), CornerSegments, points);
            StripMesh.Add(vh, points, half, color);
        }
    }
}
