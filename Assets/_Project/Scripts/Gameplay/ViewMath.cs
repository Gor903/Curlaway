using UnityEngine;

namespace Curlaway.Gameplay
{
    // Camera maths for a board whose bottom-left is world (0,0); size is the orthographic half-height.
    public static class ViewMath
    {
        // Share of the screen height the top bar and the cutout above the safe area take together.
        public static float TopReserved(float topBarFraction, float safeTop, float safeHeight, float screenHeight)
        {
            return (screenHeight - safeTop) / screenHeight + topBarFraction * safeHeight / screenHeight;
        }

        // How far an outline triangle's apex sits beyond the tip so its edges stay a constant thickness from the head's.
        public static float OutlineApex(float headLength, float halfBase, float thickness)
        {
            if (halfBase <= 0f) return thickness;
            return thickness * Mathf.Sqrt(headLength * headLength + halfBase * halfBase) / halfBase;
        }

        // Half the outline's base width, so its slanted edges stay the same thickness from the head's as the apex does.
        public static float OutlineBaseHalfWidth(float headLength, float halfBase, float thickness)
        {
            if (headLength <= 0f) return halfBase + thickness;
            float slant = Mathf.Sqrt(headLength * headLength + halfBase * halfBase);
            return halfBase + thickness * (halfBase + slant) / headLength;
        }

        // Smallest size that shows the board plus margin below the top bar on both axes.
        public static float FitSize(int w, int h, float aspect, float margin, float topFrac)
        {
            float byHeight = (h + 2 * margin) / (2 * (1 - topFrac));
            float byWidth = (w + 2 * margin) / (2 * aspect);
            return Mathf.Max(byHeight, byWidth);
        }

        // Board centred in the area under the top bar.
        public static Vector2 FitCenter(int w, int h, float size, float topFrac)
        {
            return new Vector2(w * 0.5f, h * 0.5f + size * topFrac);
        }

        public static Vector2 ScreenToBoard(Vector2 screen, Vector2 center, float size, Vector2 px)
        {
            return center + (screen - px * 0.5f) * (2 * size / px.y);
        }

        public static Vector2 BoardToScreen(Vector2 board, Vector2 center, float size, Vector2 px)
        {
            return (board - center) * (px.y / (2 * size)) + px * 0.5f;
        }

        // New centre after resizing the view so the board point under the pivot does not move.
        public static Vector2 ZoomAbout(Vector2 center, float oldSize, float newSize, Vector2 pivotBoard)
        {
            return pivotBoard - (pivotBoard - center) * (newSize / oldSize);
        }

        // Keeps the view inside the fitted view; an axis the view fills completely stays on the fit centre.
        public static Vector2 ClampCenter(Vector2 c, float size, Vector2 fitC, float fitSize, float aspect)
        {
            return new Vector2(ClampAxis(c.x, size * aspect, fitC.x, fitSize * aspect), ClampAxis(c.y, size, fitC.y, fitSize));
        }

        static float ClampAxis(float c, float half, float fitC, float fitHalf)
        {
            float slack = fitHalf - half;
            return slack <= 0 ? fitC : Mathf.Clamp(c, fitC - slack, fitC + slack);
        }
    }
}
