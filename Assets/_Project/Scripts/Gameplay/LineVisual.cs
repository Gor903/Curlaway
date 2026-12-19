using Curlaway.Core;
using Curlaway.Themes;
using UnityEngine;

namespace Curlaway.Gameplay
{
    // One line on screen: a body strip, an open chevron head over its tip and a wider outline chevron under everything; pooled and re-bound per level.
    public sealed class LineVisual
    {
        // The outline sits under the body too, so it only shows where the chevron's arms cross other lines.
        const int OutlineOrder = -1;
        const int BodyOrder = 0;
        const int HeadOrder = 1;

        readonly GameObject root;
        readonly LineRenderer body;
        readonly LineRenderer outline;
        readonly LineRenderer head;
        readonly GameplayConfig config;
        Vec2[] buffer = new Vec2[0];
        readonly Vec2[] chevron = new Vec2[3];
        Color bodyColor;
        Color headColor;
        Color outlineColor;
        float width;
        float alpha = 1f;
        float widthScale = 1f;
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
            outline.positionCount = 3;
            head.positionCount = 3;
            // The chevron is always round at its ends and its point, whatever the body's cap.
            outline.numCapVertices = outline.numCornerVertices = config.capVertices;
            head.numCapVertices = head.numCornerVertices = config.capVertices;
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

            body.numCapVertices = style.cap == LineCap.Round ? config.capVertices : 0;
            // Arcs are already round. Corner fans on arc steps shorter than the line is wide fold over and show as pinches
            // and bumps on tight turns, so the body joins its points without them.
            body.numCornerVertices = 0;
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
            head.widthMultiplier = width * scale;
            outline.widthMultiplier = (width + 2f * config.arrowOutlineWidth) * scale;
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

        // The body runs the whole path to the tip; the chevron's arms open back over its straight last stretch.
        void Show(int n, Vector2 offset)
        {
            body.positionCount = n;
            for (int k = 0; k < n; k++)
                body.SetPosition(k, new Vector3(buffer[k].X + offset.x, buffer[k].Y + offset.y, 0f));

            Chevron.Build(buffer[n - 1], Line.HeadDirection, arrowLength, config.arrowSize * 0.5f, chevron);
            for (int k = 0; k < 3; k++)
            {
                var p = new Vector3(chevron[k].X + offset.x, chevron[k].Y + offset.y, 0f);
                head.SetPosition(k, p);
                outline.SetPosition(k, p);
            }
        }
    }
}
