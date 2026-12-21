using System;
using Perfume.Core;

namespace Perfume.Tests
{
    /// <summary>当前 HTML 的回归样本，不是最终关卡资产；策划改图不会被这些测试配置写回工程。</summary>
    internal static class DemoLevelFixtures
    {
        internal static readonly string[] Routes =
        {
            "RDLLDR", "RDLLLDRRRDL", "LDDLUUURRUULDLULLLDRRDDDLL"
        };

        // 独立录入已复核的逐步结果，避免只用被测算法生成预期值。
        internal static readonly int[][] Red =
        {
            new[] { 0, 0, 0, 0, 3, 2, 1 },
            new[] { 12, 11, 10, 9, 8, 7, 6, 5, 4, 3, 2, 1 },
            new[] { 11, 10, 9, 8, 7, 6, 5, 4, 3, 2, 1, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 }
        };
        internal static readonly int[][] Yellow =
        {
            new[] { 7, 6, 5, 4, 3, 2, 1 },
            new[] { 0, 0, 0, 0, 0, 0, 6, 5, 4, 3, 2, 1 },
            new[] { 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 11, 10, 9, 8, 7, 6, 5, 4, 3, 2, 1 }
        };
        internal static readonly int[][] Blue =
        {
            new[] { 0, 0, 0, 0, 0, 0, 0 },
            new[] { 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 },
            new[] { 0, 0, 0, 24, 23, 22, 21, 20, 19, 18, 17, 16, 15, 14, 13, 12, 11, 10, 9, 8, 7, 6, 5, 4, 3, 2, 1 }
        };

        internal static LevelData Create(int index)
        {
            var route = Parse(Routes[index]);
            switch (index)
            {
                case 0:
                    return new LevelData("demo-01", "演示第一关", 3, 3, P(0, 1),
                        new[] { B(0, 1, PigmentColor.Yellow, 6), B(1, 0, PigmentColor.Red, 2) },
                        new[] { G("orange", 2, 1, ColorMask.Orange) }, referenceRoute: route);
                case 1:
                    return new LevelData("demo-02", "演示第二关", 4, 4, P(0, 2),
                        new[] { B(0, 2, PigmentColor.Red, 11), B(2, 0, PigmentColor.Yellow, 5) },
                        new[] { G("orange", 3, 2, ColorMask.Orange) },
                        new[] { P(0, 0), P(3, 0), P(3, 1) }, referenceRoute: route);
                case 2:
                    return new LevelData("demo-03", "演示第三关", 6, 6, P(3, 5),
                        new[] { B(3, 5, PigmentColor.Red, 10), B(5, 4, PigmentColor.Blue, 23), B(0, 2, PigmentColor.Yellow, 10) },
                        new[] { G("purple", 2, 4, ColorMask.Purple), G("green", 4, 0, ColorMask.Green) },
                        new[] { P(2, 0), P(2, 1), P(3, 0), P(5, 0), P(5, 2), P(5, 5) }, referenceRoute: route);
                default: throw new ArgumentOutOfRangeException(nameof(index));
            }
        }

        internal static Direction[] Parse(string route)
        {
            var result = new Direction[route.Length];
            for (int i = 0; i < route.Length; i++)
            {
                switch (route[i])
                {
                    case 'U': result[i] = Direction.Up; break;
                    case 'D': result[i] = Direction.Down; break;
                    case 'L': result[i] = Direction.Left; break;
                    case 'R': result[i] = Direction.Right; break;
                    default: throw new ArgumentException("测试路线包含未知方向。", nameof(route));
                }
            }
            return result;
        }

        internal static GridPosition P(int row, int column) => new GridPosition(row, column);
        internal static BucketDefinition B(int row, int column, PigmentColor color, int paintSteps) =>
            new BucketDefinition(P(row, column), color, paintSteps);
        internal static GoalDefinition G(string id, int row, int column, ColorMask color) =>
            new GoalDefinition(id, P(row, column), color);
    }
}
