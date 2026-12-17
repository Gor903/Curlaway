using Curlaway.Core;
using UnityEngine;

namespace Curlaway.Gameplay
{
    // One line on screen: a body strip plus a two-point triangle for the arrowhead; pooled and re-bound per level.
    public sealed class LineVisual
    {
        readonly GameObject root;
        readonly LineRenderer body;
        readonly LineRenderer head;
        readonly GameplayConfig config;
        Vec2[] buffer = new Vec2[0];
        Color bodyColor;
        float arrowLength;

        public Line Line { get; private set; }
        public SlideOut Slide { get; private set; }
        public Vec2[] Buffer => buffer;

        public LineVisual(Transform parent, Material material, GameplayConfig config)
        {
            this.config = config;
            root = new GameObject("Line");
            root.transform.SetParent(parent, false);
            body = root.AddComponent<LineRenderer>();
            var headObject = new GameObject("Head");
            headObject.transform.SetParent(root.transform, false);
            head = headObject.AddComponent<LineRenderer>();
            Setup(body, material);
            Setup(head, material);
            head.widthCurve = AnimationCurve.Linear(0f, 1f, 1f, 0f);
            head.positionCount = 2;
            root.SetActive(false);
        }

        static void Setup(LineRenderer renderer, Material material)
        {
            renderer.sharedMaterial = material;
            renderer.useWorldSpace = true;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }

        // The only place the point buffer grows, so frames after this allocate nothing.
        public void Bind(Line line, int boardWidth, int boardHeight)
        {
            Line = line;
            Slide = new SlideOut(line, boardWidth, boardHeight, config.arcSegments, config.slideMargin);
            if (buffer.Length < Slide.MaxFramePoints) buffer = new Vec2[Slide.MaxFramePoints];
            bodyColor = config.accents.Length > 0 ? config.accents[line.Id % config.accents.Length] : config.arrow;
            arrowLength = Mathf.Min(config.arrowLength, Slide.BodyLength);

            body.numCapVertices = config.capVertices;
            body.numCornerVertices = config.capVertices;
            SetWidthScale(1f);
            Tint(0f, 1f);
            ShowResting(Vector2.zero);
            root.SetActive(true);
        }

        public void Unbind()
        {
            root.SetActive(false);
            Line = null;
            Slide = null;
        }

        public void ShowResting(Vector2 offset)
        {
            Show(Slide.Frame(0f, buffer), offset);
        }

        public void ShowSliding(float distance, Vector2 offset)
        {
            Show(Slide.Frame(distance, buffer), offset);
        }

        public void SetWidthScale(float scale)
        {
            body.widthMultiplier = config.LineWidth * scale;
            head.widthMultiplier = config.arrowSize * scale;
        }

        // Colours blend toward the flash colour by flash (0..1) and fade by alpha.
        public void Tint(float flash, float alpha)
        {
            Color b = Color.Lerp(bodyColor, config.flash, flash);
            Color a = Color.Lerp(config.arrow, config.flash, flash);
            b.a = alpha;
            a.a = alpha;
            body.startColor = b;
            body.endColor = b;
            head.startColor = a;
            head.endColor = a;
        }

        // The last arrowLength of the path is the triangle, the rest is the strip.
        void Show(int n, Vector2 offset)
        {
            float remaining = arrowLength;
            int i = n - 1;
            Vec2 split = buffer[0];
            while (i > 0)
            {
                float segment = Vec2.Distance(buffer[i - 1], buffer[i]);
                if (segment >= remaining)
                {
                    split = Vec2.Lerp(buffer[i], buffer[i - 1], segment <= 0f ? 0f : remaining / segment);
                    break;
                }
                remaining -= segment;
                i--;
            }

            int bodyCount = Mathf.Max(i + 1, 2);
            body.positionCount = bodyCount;
            for (int k = 0; k < bodyCount; k++)
            {
                Vec2 p = k < i ? buffer[k] : split;
                body.SetPosition(k, new Vector3(p.X + offset.x, p.Y + offset.y, 0f));
            }
            Vec2 tip = buffer[n - 1];
            head.SetPosition(0, new Vector3(split.X + offset.x, split.Y + offset.y, 0f));
            head.SetPosition(1, new Vector3(tip.X + offset.x, tip.Y + offset.y, 0f));
        }
    }
}
