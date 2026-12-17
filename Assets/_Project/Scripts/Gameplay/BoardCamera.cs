using UnityEngine;

namespace Curlaway.Gameplay
{
    // Orthographic camera that fits the board under the top bar and lets the player zoom and pan inside that fit.
    [RequireComponent(typeof(Camera))]
    public sealed class BoardCamera : MonoBehaviour
    {
        [SerializeField] GameplayConfig config;

        Camera cam;
        int boardWidth;
        int boardHeight;
        float fitSize;
        Vector2 fitCenter;
        float size;
        Vector2 center;
        Vector2 lastPixelSize;

        public Vector2 PixelSize
        {
            get
            {
                Cam();
                return new Vector2(Mathf.Max(cam.pixelWidth, 1), Mathf.Max(cam.pixelHeight, 1));
            }
        }

        public float Aspect => PixelSize.x / PixelSize.y;
        public float Size => size;
        public float FitSizeValue => fitSize;
        public Vector2 Center => center;

        // The top bar sits inside the safe area, so a cutout above it is reserved too.
        public float TopReserved
        {
            get
            {
                Rect safe = Screen.safeArea;
                if (Screen.height <= 0) return config.topBarFraction;
                return ViewMath.TopReserved(config.topBarFraction, safe.yMax, safe.height, Screen.height);
            }
        }

        Camera Cam()
        {
            if (cam == null) cam = GetComponent<Camera>();
            return cam;
        }

        public void Fit(int w, int h)
        {
            boardWidth = w;
            boardHeight = h;
            ResetView();
        }

        public void ResetView()
        {
            lastPixelSize = PixelSize;
            float reserved = TopReserved;
            fitSize = ViewMath.FitSize(boardWidth, boardHeight, Aspect, config.cameraMargin, reserved);
            fitCenter = ViewMath.FitCenter(boardWidth, boardHeight, fitSize, reserved);
            size = fitSize;
            center = fitCenter;
            Apply();
        }

        public void Zoom(float scale, Vector2 pivotPx)
        {
            if (scale <= 0f) return;
            Vector2 pivot = ScreenToBoard(pivotPx);
            float newSize = Mathf.Clamp(size / scale, fitSize / config.zoomMax, fitSize);
            center = ViewMath.ZoomAbout(center, size, newSize, pivot);
            size = newSize;
            Clamp();
            Apply();
        }

        public void Pan(Vector2 deltaPx)
        {
            center -= deltaPx * (2f * size / PixelSize.y);
            Clamp();
            Apply();
        }

        public Vector2 ScreenToBoard(Vector2 screenPx)
        {
            return ViewMath.ScreenToBoard(screenPx, center, size, PixelSize);
        }

        public Vector2 BoardToScreen(Vector2 board)
        {
            return ViewMath.BoardToScreen(board, center, size, PixelSize);
        }

        void Clamp()
        {
            center = ViewMath.ClampCenter(center, size, fitCenter, fitSize, Aspect);
        }

        void Apply()
        {
            Cam().orthographicSize = size;
            transform.position = new Vector3(center.x, center.y, transform.position.z);
        }

        // Rotation or a window resize changes the aspect, so the fit is redone.
        void LateUpdate()
        {
            if (boardWidth > 0 && PixelSize != lastPixelSize) ResetView();
        }
    }
}
