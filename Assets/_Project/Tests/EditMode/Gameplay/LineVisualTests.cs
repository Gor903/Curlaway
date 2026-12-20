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
    }
}
