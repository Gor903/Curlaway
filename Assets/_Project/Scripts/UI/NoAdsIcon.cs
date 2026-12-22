using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Curlaway.UI
{
    // The Shop card's picture: a video ad struck through by one of the game's own arrows.
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class NoAdsIcon : MaskableGraphic
    {
        // All measures are fractions of the icon's side, from its centre.
        static readonly Rect Screen = new Rect(-0.32f, -0.22f, 0.64f, 0.44f);
        static readonly Vector2 ScreenRadius = new Vector2(0.1f, 0.1f);
        static readonly Vector2[] PlayMark = { new Vector2(-0.07f, 0f), new Vector2(-0.07f, 0.1f), new Vector2(0.11f, 0f), new Vector2(-0.07f, -0.1f), new Vector2(-0.07f, 0f) };
        static readonly Vector2 ArrowTail = new Vector2(-0.38f, -0.38f);
        static readonly Vector2 ArrowTip = new Vector2(0.38f, 0.38f);
        const float ArrowHead = 0.13f;
        const float HalfLine = 0.015f;
        // Lines stop this far from the arrow, so it reads as passing over them.
        const float Gap = 0.05f;
        const float Step = 0.01f;
        const int CornerSegments = 12;

        readonly List<Vector2> path = new List<Vector2>();
        readonly List<Vector2> run = new List<Vector2>();

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            Rect rect = GetPixelAdjustedRect();
            float side = Mathf.Min(rect.width, rect.height);
            if (side <= 0f) return;

            RoundedRect.Trace(Screen, ScreenRadius, CornerSegments, path);
            AddAroundArrow(vh, rect.center, side);
            path.Clear();
            path.AddRange(PlayMark);
            AddAroundArrow(vh, rect.center, side);

            AddStrip(vh, rect.center, side, ArrowTail, ArrowTip);
            AddStrip(vh, rect.center, side, ArrowTip + Vector2.left * ArrowHead, ArrowTip, ArrowTip + Vector2.down * ArrowHead);
        }

        // Walks the path in small steps and draws only the runs that keep clear of the arrow.
        void AddAroundArrow(VertexHelper vh, Vector2 centre, float side)
        {
            run.Clear();
            for (int i = 0; i + 1 < path.Count; i++)
            {
                int steps = Mathf.Max(1, Mathf.CeilToInt(Vector2.Distance(path[i], path[i + 1]) / Step));
                for (int k = 0; k < steps; k++) Visit(Vector2.Lerp(path[i], path[i + 1], (float)k / steps));
            }
            Visit(path[path.Count - 1]);
            Flush();

            void Visit(Vector2 p)
            {
                // The arrow lies on the diagonal, so this is the distance to it.
                if (Mathf.Abs(p.x - p.y) * 0.70710678f < Gap) Flush();
                else run.Add(centre + p * side);
            }

            void Flush()
            {
                StripMesh.Add(vh, run, HalfLine * side, color);
                run.Clear();
            }
        }

        void AddStrip(VertexHelper vh, Vector2 centre, float side, params Vector2[] points)
        {
            run.Clear();
            foreach (Vector2 p in points) run.Add(centre + p * side);
            StripMesh.Add(vh, run, HalfLine * side, color);
            run.Clear();
        }
    }
}
