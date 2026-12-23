using Curlaway.Core;
using Curlaway.Gameplay;
using Curlaway.Themes;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Curlaway.Tests.Gameplay
{
    public class LineVisualTests
    {
        // A line that turns in its head cell, in every shipped style: the body must hold its full width through the turn.
        [Test]
        public void ShippedStyles_RestingBodyKeepsItsWidthThroughAHeadTurn()
        {
            var config = AssetDatabase.LoadAssetAtPath<GameplayConfig>("Assets/_Project/Config/Gameplay.asset");
            var catalog = AssetDatabase.LoadAssetAtPath<StyleCatalog>("Assets/_Project/Config/Styles/StyleCatalog.asset");
            var line = new Line(0, new[] { new GridPos(1, 0), new GridPos(1, 1), new GridPos(1, 2) }, Direction.Left);
            var parent = new GameObject("LineVisualTests");
            var cameraObject = new GameObject("LineVisualTestsCamera");
            var camera = cameraObject.AddComponent<Camera>();
            camera.orthographic = true;
            camera.transform.position = new Vector3(0f, 0f, -10f);
            try
            {
                for (int s = 0; s < catalog.Count; s++)
                {
                    StyleAsset style = catalog[s];
                    var visual = new LineVisual(parent.transform, null, config);
                    visual.Bind(line, 4, 4, style);
                    var body = parent.transform.GetChild(parent.transform.childCount - 1).GetComponent<LineRenderer>();
                    body.numCapVertices = 0;
                    var mesh = new Mesh();
                    body.BakeMesh(mesh, camera, false);
                    Vector3[] v = mesh.vertices;
                    float width = config.ClampLineWidth(style.lineWidth);
                    for (int k = 1; k + 1 < body.positionCount; k++)
                    {
                        Vector3 p = body.GetPosition(k);
                        Vector3 tangent = ((p - body.GetPosition(k - 1)).normalized + (body.GetPosition(k + 1) - p).normalized).normalized;
                        var normal = new Vector3(-tangent.y, tangent.x, 0f);
                        float thickness = Mathf.Abs(Vector3.Dot(v[2 * k] - v[2 * k + 1], normal));
                        Assert.GreaterOrEqual(thickness, width * 0.95f, style.name + " point " + k);
                    }
                    Object.DestroyImmediate(mesh);
                }
            }
            finally
            {
                Object.DestroyImmediate(parent);
                Object.DestroyImmediate(cameraObject);
            }
        }

        // A faded line is see-through, so a body running on under the chevron would show through it. Checked at rest and at the hint's widest.
        [Test]
        public void ShippedStyles_BodyMeetsTheChevronWithoutRunningUnderIt()
        {
            var config = AssetDatabase.LoadAssetAtPath<GameplayConfig>("Assets/_Project/Config/Gameplay.asset");
            var catalog = AssetDatabase.LoadAssetAtPath<StyleCatalog>("Assets/_Project/Config/Styles/StyleCatalog.asset");
            var turning = new Line(0, new[] { new GridPos(1, 0), new GridPos(1, 1), new GridPos(1, 2) }, Direction.Left);
            var straight = new Line(0, new[] { new GridPos(3, 1), new GridPos(2, 1), new GridPos(1, 1) }, Direction.Left);
            var parent = new GameObject("LineVisualTests");
            var cameraObject = new GameObject("LineVisualTestsCamera");
            var camera = cameraObject.AddComponent<Camera>();
            camera.orthographic = true;
            camera.transform.position = new Vector3(0f, 0f, -10f);
            var bodyMesh = new Mesh();
            var headMesh = new Mesh();
            try
            {
                for (int s = 0; s < catalog.Count; s++)
                    foreach (Line line in new[] { turning, straight })
                        foreach (float scale in new[] { 1f, config.hintWidthScale })
                        {
                            StyleAsset style = catalog[s];
                            var visual = new LineVisual(parent.transform, null, config);
                            visual.Bind(line, 4, 4, style);
                            visual.SetWidthScale(scale);
                            Transform root = parent.transform.GetChild(parent.transform.childCount - 1);
                            root.GetComponent<LineRenderer>().BakeMesh(bodyMesh, camera, false);
                            root.Find("Head").GetComponent<LineRenderer>().BakeMesh(headMesh, camera, false);
                            float half = config.ClampLineWidth(style.lineWidth) * scale * 0.5f;
                            Vec2 tip = visual.Buffer[visual.Slide.Frame(0f, visual.Buffer) - 1];
                            AssertSideBySide(bodyMesh, headMesh, new Vector2(tip.X, tip.Y), Vector2.right, config.HeadStraight, half, style.name + " x" + scale);
                        }
            }
            finally
            {
                Object.DestroyImmediate(bodyMesh);
                Object.DestroyImmediate(headMesh);
                Object.DestroyImmediate(parent);
                Object.DestroyImmediate(cameraObject);
            }
        }

        // Samples the line's width from the tip back along the head's straight stretch.
        static void AssertSideBySide(Mesh body, Mesh head, Vector2 tip, Vector2 back, float length, float half, string label)
        {
            const int Steps = 40;
            var side = new Vector2(-back.y, back.x);
            for (int i = 1; i < Steps; i++)
                for (int j = -9; j <= 9; j++)
                {
                    Vector2 p = tip + back * (length * i / Steps) + side * (half * j / 10f);
                    string at = label + " at " + i + ", " + j;
                    Assert.IsTrue(Covers(body, p, half * 0.05f) || Covers(head, p, half * 0.05f), "gap: " + at);
                    Assert.IsFalse(Covers(body, p, -half * 0.05f) && Covers(head, p, -half * 0.05f), "overlap: " + at);
                }
        }

        // Whether any triangle holds the point; margin grows each triangle, or shrinks it when negative.
        static bool Covers(Mesh mesh, Vector2 p, float margin)
        {
            Vector3[] v = mesh.vertices;
            int[] t = mesh.triangles;
            for (int k = 0; k < t.Length; k += 3)
            {
                Vector2 a = v[t[k]], b = v[t[k + 1]], c = v[t[k + 2]];
                float area = Cross(b - a, c - a);
                if (Mathf.Abs(area) < 1e-9f) continue;
                float sign = Mathf.Sign(area);
                if (sign * Cross(b - a, p - a) >= -margin * (b - a).magnitude
                    && sign * Cross(c - b, p - b) >= -margin * (c - b).magnitude
                    && sign * Cross(a - c, p - c) >= -margin * (a - c).magnitude) return true;
            }
            return false;
        }

        static float Cross(Vector2 a, Vector2 b)
        {
            return a.x * b.y - a.y * b.x;
        }
    }
}
