using System;
using System.Collections.Generic;
using Perfume.Core;
using UnityEngine;
using UnityEngine.Serialization;

namespace Perfume.Data
{
    /// <summary>Inspector 创作入口；会话只使用 ToLevelData 生成的独立副本。</summary>
    [CreateAssetMenu(fileName = "LevelDefinition", menuName = "Perfume/Level Definition")]
    public sealed class LevelDefinition : ScriptableObject
    {
        [SerializeField] private string levelId = string.Empty;
        [SerializeField] private string displayName = string.Empty;
        [SerializeField, Min(1)] private int rows = 3;
        [SerializeField, Min(1)] private int columns = 3;
        [SerializeField] private PositionSettings start = new PositionSettings();
        [SerializeField] private PositionSettings[] voids = Array.Empty<PositionSettings>();
        [SerializeField] private PositionSettings[] walls = Array.Empty<PositionSettings>();
        [SerializeField] private BucketSettings[] buckets = Array.Empty<BucketSettings>();
        [SerializeField] private GoalSettings[] goals = Array.Empty<GoalSettings>();
        [SerializeField] private Direction[] referenceRoute = Array.Empty<Direction>();
        [SerializeField, Tooltip("星星所在格的零基行列坐标；玩家经过时拾取，不影响通关。")]
        private PositionSettings[] stars = Array.Empty<PositionSettings>();

        public string LevelId => levelId;

        public LevelData ToLevelData(bool validateReferenceRoute = true)
        {
            if (start == null) throw new ArgumentException($"关卡 [{levelId}]：Start 不能为空。");
            var bucketData = new List<BucketDefinition>();
            foreach (BucketSettings bucket in buckets ?? Array.Empty<BucketSettings>())
            {
                if (bucket == null || bucket.position == null)
                    throw new ArgumentException($"关卡 [{levelId}]：Buckets 存在空元素或空位置。");
                bucketData.Add(new BucketDefinition(bucket.position.ToPosition(), bucket.color, bucket.paintSteps));
            }
            var goalData = new List<GoalDefinition>();
            foreach (GoalSettings goal in goals ?? Array.Empty<GoalSettings>())
            {
                if (goal == null || goal.position == null)
                    throw new ArgumentException($"关卡 [{levelId}]：Goals 存在空元素或空位置。");
                goalData.Add(new GoalDefinition(goal.id, goal.position.ToPosition(), goal.target));
            }

            var level = new LevelData(levelId, displayName, rows, columns, start.ToPosition(),
                bucketData, goalData, ConvertPositions(voids, "Voids"), ConvertPositions(walls, "Walls"),
                referenceRoute, ConvertPositions(stars, "Stars"));
            if (validateReferenceRoute)
            {
                IReadOnlyList<string> errors = LevelValidator.ValidateReferenceRoute(level);
                if (errors.Count > 0) throw new ArgumentException(string.Join(Environment.NewLine, errors));
            }
            return level;
        }

        private IEnumerable<GridPosition> ConvertPositions(PositionSettings[] positions, string fieldName)
        {
            foreach (PositionSettings position in positions ?? Array.Empty<PositionSettings>())
            {
                if (position == null) throw new ArgumentException($"关卡 [{levelId}]：{fieldName} 存在空位置。");
                yield return position.ToPosition();
            }
        }

        // 显式 Row/Column 避免 Vector2Int 的 x/y 与行列约定混淆；这些结构只用于序列化。
        [Serializable]
        private sealed class PositionSettings
        {
            [SerializeField, Min(0)] private int row = 0;
            [SerializeField, Min(0)] private int column = 0;
            public GridPosition ToPosition() => new GridPosition(row, column);
        }

        [Serializable]
        private sealed class BucketSettings
        {
            public PositionSettings position = new PositionSettings();
            public PigmentColor color = PigmentColor.Red;
            [FormerlySerializedAs("amount")]
            [Min(1), Tooltip("拾取后可继续染色的步数，不含桶所在格。无需手动加一。")]
            public int paintSteps = 1;
        }

        [Serializable]
        private sealed class GoalSettings
        {
            public string id = string.Empty;
            public PositionSettings position = new PositionSettings();
            public ColorMask target = ColorMask.Orange;
        }
    }
}
