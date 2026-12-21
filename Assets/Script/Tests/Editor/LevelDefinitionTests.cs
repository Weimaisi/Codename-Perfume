using System;
using NUnit.Framework;
using Perfume.Core;
using Perfume.Data;
using UnityEditor;
using UnityEngine;

namespace Perfume.Tests
{
    /// <summary>需要 Unity Editor 的序列化与 ScriptableObject 原生运行环境。</summary>
    public sealed class LevelDefinitionTests
    {
        private LevelDefinition definition;

        [SetUp]
        public void SetUp()
        {
            definition = ScriptableObject.CreateInstance<LevelDefinition>();
        }

        [TearDown]
        public void TearDown()
        {
            UnityEngine.Object.DestroyImmediate(definition);
        }

        [Test]
        public void InspectorValuesProduceIndependentRuntimeDefinition()
        {
            var serialized = ConfigureDefinition();
            LevelData runtime = definition.ToLevelData();
            serialized.FindProperty("buckets").GetArrayElementAtIndex(0)
                .FindPropertyRelative("paintSteps").intValue = 8;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            Assert.That(runtime.Start, Is.EqualTo(new GridPosition(0, 0)));
            Assert.That(runtime.Buckets[0].PaintSteps, Is.EqualTo(1));
            Assert.That(LevelState.CreateInitial(runtime).Ink.Red, Is.EqualTo(2));
            Assert.That(definition.ToLevelData().Buckets[0].PaintSteps, Is.EqualTo(8));
        }

        [Test]
        public void InvalidInspectorDataIsRejectedBeforeSessionCreation()
        {
            var serialized = ConfigureDefinition();
            serialized.FindProperty("buckets").GetArrayElementAtIndex(0)
                .FindPropertyRelative("paintSteps").intValue = 0;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            Assert.Throws<ArgumentException>(() => definition.ToLevelData());
        }

        [Test]
        public void InvalidInspectorReferenceRouteIsRejected()
        {
            var serialized = ConfigureDefinition();
            var route = serialized.FindProperty("referenceRoute");
            route.arraySize = 1;
            route.GetArrayElementAtIndex(0).intValue = (int)Direction.Up;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            Assert.Throws<ArgumentException>(() => definition.ToLevelData());
            LevelData preview = definition.ToLevelData(validateReferenceRoute: false);
            Assert.That(LevelValidator.ValidateReferenceRoute(preview), Is.Not.Empty);
        }

        [Test]
        public void InspectorStarsAreCopiedAndCanBeCollectedThroughSession()
        {
            var serialized = ConfigureDefinition();
            var stars = serialized.FindProperty("stars");
            stars.arraySize = 1;
            SetPosition(stars.GetArrayElementAtIndex(0), 0, 1);
            serialized.ApplyModifiedPropertiesWithoutUndo();
            LevelData runtime = definition.ToLevelData();
            stars.arraySize = 0;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            Assert.That(runtime.Stars, Is.EqualTo(new[] { new GridPosition(0, 1) }));
            Assert.That(definition.ToLevelData().Stars, Is.Empty);
            var session = new GameSession(runtime);
            Assert.That(session.Move(Direction.Right).CollectedStar.HasValue, Is.True);
            Assert.That(session.State.CollectedStarCount, Is.EqualTo(1));
            Assert.That(session.State.Won, Is.True);
        }

        [Test]
        public void InvalidInspectorStarPositionIsRejected()
        {
            var serialized = ConfigureDefinition();
            var stars = serialized.FindProperty("stars");
            stars.arraySize = 1;
            SetPosition(stars.GetArrayElementAtIndex(0), 5, 0);
            serialized.ApplyModifiedPropertiesWithoutUndo();
            Assert.Throws<ArgumentException>(() => definition.ToLevelData());
        }

        private SerializedObject ConfigureDefinition()
        {
            var serialized = new SerializedObject(definition);
            serialized.FindProperty("levelId").stringValue = "adapter-test";
            serialized.FindProperty("displayName").stringValue = "序列化测试";
            serialized.FindProperty("rows").intValue = 1;
            serialized.FindProperty("columns").intValue = 2;
            SetPosition(serialized.FindProperty("start"), 0, 0);
            var buckets = serialized.FindProperty("buckets");
            buckets.arraySize = 1;
            var bucket = buckets.GetArrayElementAtIndex(0);
            SetPosition(bucket.FindPropertyRelative("position"), 0, 0);
            bucket.FindPropertyRelative("color").intValue = (int)PigmentColor.Red;
            bucket.FindPropertyRelative("paintSteps").intValue = 1;
            var goals = serialized.FindProperty("goals");
            goals.arraySize = 1;
            var goal = goals.GetArrayElementAtIndex(0);
            goal.FindPropertyRelative("id").stringValue = "red-goal";
            SetPosition(goal.FindPropertyRelative("position"), 0, 1);
            goal.FindPropertyRelative("target").intValue = (int)ColorMask.Red;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return serialized;
        }

        private static void SetPosition(SerializedProperty property, int row, int column)
        {
            property.FindPropertyRelative("row").intValue = row;
            property.FindPropertyRelative("column").intValue = column;
        }
    }
}
