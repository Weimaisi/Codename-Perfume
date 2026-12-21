using System;
using NUnit.Framework;
using Perfume.Core;
using Perfume.Presentation;
using UnityEditor;
using UnityEngine;

namespace Perfume.Tests
{
    /// <summary>加载独立Prefab编辑内容进行验证；从不保存测试修改或触碰当前场景。</summary>
    public sealed class LevelLayoutTests
    {
        private const string PrefabPath = "Assets/Prefab/Levels/Chapter01/Level01Layout.prefab";
        private GameObject contents;
        private LevelLayoutView layout;

        [SetUp]
        public void SetUp()
        {
            contents = PrefabUtility.LoadPrefabContents(PrefabPath);
            layout = contents.GetComponent<LevelLayoutView>();
            // 资产的参考路线尚未定稿，布局测试不以该路线可通关为前提；单独测试仍覆盖严格转换。
            layout.InitializeForPreview();
        }

        [TearDown]
        public void TearDown()
        {
            if (contents != null) PrefabUtility.UnloadPrefabContents(contents);
        }

        [Test]
        public void TutorialPrefabMatchesActualConfiguration()
        {
            Assert.That(layout.Level.Id, Is.EqualTo("c01_01"));
            Assert.That(layout.Level.Rows, Is.EqualTo(5));
            Assert.That(layout.Level.Columns, Is.EqualTo(3));
            Assert.That(layout.Level.Buckets.Count, Is.EqualTo(2));
            Assert.That(layout.Level.Goals.Count, Is.EqualTo(1));
            Assert.That(layout.Level.Stars.Count, Is.EqualTo(1));
            Assert.That(contents.GetComponentsInChildren<CellView>(true).Length, Is.EqualTo(11));
            Assert.That(LevelLayoutValidator.Validate(layout, layout.Level), Is.Empty);
            Assert.That(contents.GetComponentsInChildren<Camera>(true), Is.Empty);
        }

        [Test]
        public void TutorialUsesSharedCellAndPlayerAsNestedPrefabs()
        {
            foreach (CellView cell in layout.BoardRoot.GetComponentsInChildren<CellView>(true))
            {
                Assert.That(PrefabUtility.IsAnyPrefabInstanceRoot(cell.gameObject), Is.True, cell.name);
                Assert.That(PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(cell.gameObject),
                    Is.EqualTo("Assets/Prefab/Gameplay/Cell.prefab"));
            }
            Assert.That(PrefabUtility.IsAnyPrefabInstanceRoot(layout.Player.gameObject), Is.True);
            Assert.That(PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(layout.Player.gameObject),
                Is.EqualTo("Assets/Prefab/Gameplay/Player.prefab"));
        }

        [Test]
        public void MovingUndoAndResetUpdateViewsWithoutChangingCellPlacement()
        {
            var session = new GameSession(layout.Level);
            CellView start = layout.GetCell(session.State.Position);
            Vector3 authored = start.transform.localPosition;
            start.PlayerAnchor.localPosition = new Vector3(.12f, .08f, 0f);
            layout.ApplyState(session.State);
            Assert.That(layout.Player.transform.position, Is.EqualTo(start.PlayerAnchor.position));
            session.Move(Direction.Down);
            layout.ApplyState(session.State);
            CellView bucket = layout.GetCell(new GridPosition(1, 1));
            Assert.That(bucket.transform.Find("Bucket").GetComponent<SpriteRenderer>().enabled, Is.False);
            Assert.That(bucket.transform.Find("PaintOverlay").GetComponent<SpriteRenderer>().enabled, Is.True);
            session.TryUndo();
            layout.ApplyState(session.State);
            Assert.That(bucket.transform.Find("Bucket").GetComponent<SpriteRenderer>().enabled, Is.True);
            Assert.That(bucket.transform.Find("PaintOverlay").GetComponent<SpriteRenderer>().enabled, Is.False);
            session.Reset();
            layout.ApplyState(session.State);
            Assert.That(start.transform.localPosition, Is.EqualTo(authored));
            Assert.That(start.PlayerAnchor.localPosition, Is.EqualTo(new Vector3(.12f, .08f, 0f)));
        }

        [Test]
        public void DuplicateCoordinateAndMissingReferenceAreReported()
        {
            CellView cell = layout.GetCell(new GridPosition(1, 1));
            var serialized = new SerializedObject(cell);
            serialized.FindProperty("row").intValue = 0;
            serialized.FindProperty("playerAnchor").objectReferenceValue = null;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            string errors = string.Join("\n", LevelLayoutValidator.Validate(layout, layout.Level));
            Assert.That(errors, Does.Contain("重复").And.Contain("缺少Cell").And.Contain("PlayerAnchor"));
        }

        [Test]
        public void VoidCoordinateIsRejected()
        {
            var serialized = new SerializedObject(layout.GetCell(new GridPosition(1, 0)));
            serialized.FindProperty("row").intValue = 0;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            Assert.That(string.Join("\n", LevelLayoutValidator.Validate(layout, layout.Level)), Does.Contain("空洞"));
        }

        [Test]
        public void MissingStarSlotIsDetectedWhenConfigurationNeedsAStar()
        {
            var level = new LevelData(layout.Level.Id, layout.Level.DisplayName, layout.Level.Rows,
                layout.Level.Columns, layout.Level.Start, layout.Level.Buckets, layout.Level.Goals,
                layout.Level.Voids, layout.Level.Walls, stars: new[] { new GridPosition(1, 1) });
            var serialized = new SerializedObject(layout.GetCell(new GridPosition(1, 1)));
            serialized.FindProperty("star").objectReferenceValue = null;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            Assert.That(string.Join("\n", LevelLayoutValidator.Validate(layout, level)), Does.Contain("Star"));
        }

        [Test]
        public void StateFromAnotherSessionDefinitionIsRejected()
        {
            LevelData other = layout.Definition.ToLevelData(validateReferenceRoute: false);
            Assert.Throws<ArgumentException>(() => layout.ApplyState(new GameSession(other).State));
        }
    }
}
