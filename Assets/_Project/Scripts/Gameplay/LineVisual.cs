using Curlaway.Core;
using Curlaway.Themes;
using UnityEngine;

namespace Curlaway.Gameplay
{
    // One line on screen: a body strip, an arrowhead triangle and the outline triangle behind it; pooled and re-bound per level.
    public sealed class LineVisual
    {
        const int BodyOrder = 0;
        const int OutlineOrder = 1;
        const int HeadOrder = 2;
        // Below this the head has no direction, so the outline collapses onto the tip.
        const float MinHeadLength = 1e-5f;

        readonly GameObject root;
        readonly LineRenderer body;
        readonly LineRenderer outline;
        readonly LineRenderer head;
        readonly GameplayConfig config;
        Vec2[] buffer = new Vec2[0];
        Color bodyColor;
        Color headColor;
        Color outlineColor;
        float width;
        float alpha = 1f;
        float widthScale = 1f;
        float outlineWidth;
        bool pressed;
        float arrowLength;

        public Line Line { get; private set; }
        public SlideOut Slide { get; private set; }
        public AnimationCurve Easing { get; private set; }
        public Vec2[] Buffer => buffer;

        public LineVisual(Transform parent, Material material, GameplayConfig config)
        {
            this.config = config;
            root = new GameObject("Line");
            root.transform.SetParent(parent, false);
            body = root.AddComponent<LineRenderer>();
            outline = AddChild("HeadOutline");
            head = AddChild("Head");
            Setup(body, material, BodyOrder);
            Setup(outline, material, OutlineOrder);
            Setup(head, material, HeadOrder);
            outline.widthCurve = AnimationCurve.Linear(0f, 1f, 1f, 0f);
            head.widthCurve = AnimationCurve.Linear(0f, 1f, 1f, 0f);
            outline.positionCount = 2;
            head.positionCount = 2;
            root.SetActive(false);
        }

        LineRenderer AddChild(string name)
        {
            var child = new GameObject(name);
            child.transform.SetParent(root.transform, false);
            return child.AddComponent<LineRenderer>();
        }

        static void Setup(LineRenderer renderer, Material material, int order)
        {
            renderer.sharedMaterial = material;
            renderer.useWorldSpace = true;
            renderer.sortingOrder = order;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }

        // The only place the point buffer grows, so frames after this allocate nothing.
        public void Bind(Line line, int boardWidth, int boardHeight, StyleAsset style)
        {
            Line = line;
            Slide = new SlideOut(line, boardWidth, boardHeight, Mathf.Max(1, style.arcSegments), config.slideMargin, config.HeadStraight);
            if (buffer.Length < Slide.MaxFramePoints) buffer = new Vec2[Slide.MaxFramePoints];
            bodyColor = style.Accent(line.Id);
            headColor = style.Foreground;
            outlineColor = style.Outline;
            width = config.ClampLineWidth(style.lineWidth);
            Easing = style.slideEasing;
            arrowLength = Mathf.Min(config.HeadStraight, Slide.BodyLength);

            int vertices = style.cap == LineCap.Round ? config.capVertices : 0;
            body.numCapVertices = vertices;
            body.numCornerVertices = vertices;
            pressed = false;
            alpha = 1f;
            SetWidthScale(1f);
            ApplyColors();
            ShowResting(Vector2.zero);
            root.SetActive(true);
        }

        public void Unbind()
        {
            root.SetActive(false);
            Line = null;
            Slide = null;
            pressed = false;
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
            body.widthMultiplier = width * scale;
            head.widthMultiplier = config.arrowSize * scale;
            outline.widthMultiplier = outlineWidth * scale;
            widthScale = scale;
        }

        // The body takes the foreground colour while a finger is on the line.
        public void SetPressed(bool value)
        {
            pressed = value;
            ApplyColors();
        }

        public void Tint(float value)
        {
            alpha = value;
            ApplyColors();
        }

        void ApplyColors()
        {
            Apply(body, pressed ? headColor : bodyColor);
            Apply(outline, outlineColor);
            Apply(head, headColor);
        }

        void Apply(LineRenderer renderer, Color color)
        {
            color.a = alpha;
            renderer.startColor = color;
            renderer.endColor = color;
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
            var splitAt = new Vector3(split.X + offset.x, split.Y + offset.y, 0f);
            var tipAt = new Vector3(tip.X + offset.x, tip.Y + offset.y, 0f);
            head.SetPosition(0, splitAt);
            head.SetPosition(1, tipAt);
            ShowOutline(splitAt, tipAt);
        }

        // The outline triangle starts a little behind the head's base and ends a little past its tip, so it frames the head all round.
        void ShowOutline(Vector3 split, Vector3 tip)
        {
            float length = Vector3.Distance(split, tip);
            if (length < MinHeadLength)
            {
                outline.SetPosition(0, tip);
                outline.SetPosition(1, tip);
                return;
            }
            Vector3 dir = (tip - split) / length;
            float t = config.arrowOutlineWidth;
            float half = config.arrowSize * 0.5f;
            outlineWidth = 2f * ViewMath.OutlineBaseHalfWidth(length, half, t);
            outline.widthMultiplier = outlineWidth * widthScale;
            outline.SetPosition(0, split - dir * t);
            outline.SetPosition(1, tip + dir * ViewMath.OutlineApex(length, config.arrowSize * 0.5f, t));
        }
    }
}
