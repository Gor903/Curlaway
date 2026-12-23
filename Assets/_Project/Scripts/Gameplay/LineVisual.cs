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
        // Full width, then down to a point where the body meets the chevron. One curve is moved about, so nothing allocates per frame.
        readonly AnimationCurve bodyWidth = new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(0.5f, 1f), new Keyframe(1f, 0f));
        int shownPoints;
        Vector2 shownOffset;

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
            shownPoints = 0;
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
            if (scale == widthScale) return;
            widthScale = scale;
            // A wider chevron reaches further back, so the body has to stop sooner.
            if (shownPoints > 0) Draw();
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

        void Show(int n, Vector2 offset)
        {
            shownPoints = n;
            shownOffset = offset;
            Draw();
        }

        // The body stops against the inside of the chevron, whose arms open back over its straight last stretch:
        // running on to the tip would show it through the head whenever the line fades.
        void Draw()
        {
            Vec2 tip = buffer[shownPoints - 1];
            Vec2 dir = Vec2.Of(Line.HeadDirection);
            float halfSpan = config.arrowSize * 0.5f;
            Chevron.BodyEnd(arrowLength, halfSpan, width * widthScale * 0.5f, out float point, out float shoulder);

            int kept = shownPoints - 1;
            while (kept > 1 && Vec2.Distance(buffer[kept - 1], tip) < shoulder + LineShape.MinGap) kept--;
            Vec2 last = buffer[kept - 1];
            float gap = Vec2.Distance(last, tip) - shoulder;
            float before = kept > 1 ? Vec2.Distance(buffer[kept - 2], last) : 0f;
            // A wide line's shoulder can land just past a turn; the long step into that turn is then split,
            // or Unity's LineRenderer flattens the short one after it and skews the body's end (see LineShape.MaxStepRatio).
            bool split = before > gap * LineShape.MaxStepRatio;
            int count = 0;
            body.positionCount = kept + (split ? 3 : 2);
            for (int k = 0; k < kept - 1; k++) body.SetPosition(count++, Place(buffer[k]));
            if (split) body.SetPosition(count++, Place(last + (buffer[kept - 2] - last) * (gap * LineShape.MaxStepRatio / before)));
            body.SetPosition(count++, Place(last));
            body.SetPosition(count++, Place(tip - dir * shoulder));
            body.SetPosition(count, Place(tip - dir * point));
            ShapeBodyWidth((shoulder - point) / (Slide.BodyLength - point));

            Chevron.Build(tip, Line.HeadDirection, arrowLength, halfSpan, chevron);
            for (int k = 0; k < 3; k++)
            {
                Vector3 p = Place(chevron[k]);
                head.SetPosition(k, p);
                outline.SetPosition(k, p);
            }
        }

        // taper is the part of the body's length, at its head end, that narrows.
        void ShapeBodyWidth(float taper)
        {
            taper = Mathf.Max(taper, 1e-5f);
            bodyWidth.MoveKey(1, new Keyframe(1f - taper, 1f, 0f, -1f / taper));
            bodyWidth.MoveKey(2, new Keyframe(1f, 0f, -1f / taper, 0f));
            body.widthCurve = bodyWidth;
        }

        Vector3 Place(Vec2 p)
        {
            return new Vector3(p.X + shownOffset.x, p.Y + shownOffset.y, 0f);
        }
    }
}
