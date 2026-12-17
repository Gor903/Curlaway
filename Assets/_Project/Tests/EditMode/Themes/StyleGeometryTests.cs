using System.Collections.Generic;
using System.Text;
using Curlaway.Core;
using Curlaway.Editor.Levels;
using Curlaway.Editor.Styles;
using Curlaway.Gameplay;
using Curlaway.Themes;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Curlaway.Tests.Themes
{
    // A style only changes how lines look: ids, cells, taps and the camera fit must be the same under every style.
    public class StyleGeometryTests
    {
        const string ConfigPath = "Assets/_Project/Config/Gameplay.asset";
        const string MaterialPath = "Assets/_Project/Art/Materials/Line.mat";
        const int ChapterIndex = 9;
        const float PickStep = 0.25f;

        readonly List<GameObject> made = new List<GameObject>();

        [TearDown]
        public void TearDown()
        {
            foreach (GameObject go in made) Object.DestroyImmediate(go);
            made.Clear();
        }

        [Test]
        public void SwitchingStyle_KeepsLineIdsCellsHitsAndCameraFit()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<StyleCatalog>(StyleBuilder.CatalogPath);
            var config = AssetDatabase.LoadAssetAtPath<GameplayConfig>(ConfigPath);
            var material = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
            Board board = LevelTool.LoadShipped().chapters[ChapterIndex].levels[0].ToBoard();

            var cameraObject = Make("Camera", typeof(Camera), typeof(BoardCamera));
            cameraObject.GetComponent<Camera>().orthographic = true;
            var boardCamera = cameraObject.GetComponent<BoardCamera>();
            Wire(boardCamera, "config", config);
            var viewObject = Make("View", typeof(BoardView));
            var view = viewObject.GetComponent<BoardView>();
            Wire(view, "config", config);
            Wire(view, "lineMaterial", material);

            string first = null;
            foreach (StyleAsset style in catalog.styles)
            {
                view.SetStyle(style);
                view.Build(board);
                boardCamera.Fit(board.Width, board.Height);
                string snapshot = Snapshot(board, view, boardCamera, config);
                if (first == null) first = snapshot;
                else Assert.AreEqual(first, snapshot, style.Name + " changed the geometry");
            }
        }

        [Test]
        public void StyleArcs_DoChangeDrawnPoints_SoTheGuardBites()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<StyleCatalog>(StyleBuilder.CatalogPath);
            var config = AssetDatabase.LoadAssetAtPath<GameplayConfig>(ConfigPath);
            Board board = LevelTool.LoadShipped().chapters[ChapterIndex].levels[0].ToBoard();

            bool someStyleDiffers = false;
            foreach (StyleAsset style in catalog.styles) someStyleDiffers |= style.arcSegments != config.arcSegments;
            Assert.IsTrue(someStyleDiffers, "No style uses its own arc count.");

            bool someLineDiffers = false;
            foreach (Line line in board.Lines)
                someLineDiffers |= LineShape.Build(line, 1).Points.Count != LineShape.Build(line, config.arcSegments).Points.Count;
            Assert.IsTrue(someLineDiffers, "No line on the sample board has a turn.");
        }

        static string Snapshot(Board board, BoardView view, BoardCamera boardCamera, GameplayConfig config)
        {
            var sb = new StringBuilder();
            foreach (Line line in board.Lines)
            {
                Assert.IsTrue(view.Shows(line.Id), "line " + line.Id + " is not shown");
                sb.Append(line.Id).Append(':');
                foreach (GridPos cell in line.Cells) sb.Append(cell.X).Append(',').Append(cell.Y).Append(' ');
                sb.Append('\n');
            }
            int hits = 0;
            for (float y = 0f; y <= board.Height; y += PickStep)
                for (float x = 0f; x <= board.Width; x += PickStep)
                {
                    int id = TapGeometry.Pick(board, new Vector2(x, y), config);
                    if (id != Board.Empty) hits++;
                    sb.Append(id).Append(' ');
                }
            Assert.Greater(hits, 0, "No tap point picks a line.");
            sb.Append("\nfit ").Append(boardCamera.FitSizeValue).Append(' ').Append(boardCamera.Center.x).Append(',').Append(boardCamera.Center.y);
            sb.Append("\nactive ").Append(view.ActiveCount);
            return sb.ToString();
        }

        GameObject Make(string name, params System.Type[] components)
        {
            var go = new GameObject(name, components);
            made.Add(go);
            return go;
        }

        static void Wire(Object target, string field, Object value)
        {
            var serialized = new SerializedObject(target);
            serialized.FindProperty(field).objectReferenceValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
