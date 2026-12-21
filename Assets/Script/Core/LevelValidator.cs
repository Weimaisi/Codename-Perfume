using System;
using System.Collections.Generic;

namespace Perfume.Core
{
    public static class LevelValidator
    {
        public static IReadOnlyList<string> Validate(LevelData level)
        {
            if (level == null) throw new ArgumentNullException(nameof(level));
            var errors = new List<string>();
            string prefix = $"关卡 [{level.Id ?? "未填写ID"}]";
            if (string.IsNullOrWhiteSpace(level.Id)) errors.Add($"{prefix}：Id 不能为空。");
            if (string.IsNullOrWhiteSpace(level.DisplayName)) errors.Add($"{prefix}：DisplayName 不能为空。");
            if (level.Rows <= 0 || level.Columns <= 0) errors.Add($"{prefix}：Rows/Columns 必须为正整数。");

            var occupied = new HashSet<GridPosition>();
            Action<GridPosition, string> claim = (position, field) =>
            {
                if (!level.Contains(position)) errors.Add($"{prefix}：{field} {position} 超出棋盘。");
                if (!occupied.Add(position)) errors.Add($"{prefix}：{field} {position} 与其他元素重叠或重复。");
            };
            claim(level.Start, "Start");
            foreach (GridPosition position in level.Voids) claim(position, "Voids");
            foreach (GridPosition position in level.Walls) claim(position, "Walls");
            if (level.Goals.Count == 0) errors.Add($"{prefix}：至少需要一个目标。");
            var goalIds = new HashSet<string>(StringComparer.Ordinal);
            foreach (GoalDefinition goal in level.Goals)
            {
                claim(goal.Position, "Goals");
                if (string.IsNullOrWhiteSpace(goal.Id) || !goalIds.Add(goal.Id))
                    errors.Add($"{prefix}：Goals {goal.Position} 的目标 Id 为空或重复。");
                if ((int)goal.Target < 0 || (int)goal.Target > (int)ColorMask.Brown)
                    errors.Add($"{prefix}：Goals {goal.Position} 的颜色无效。");
            }

            var bucketPositions = new HashSet<GridPosition>();
            var totals = new long[3];
            foreach (BucketDefinition bucket in level.Buckets)
            {
                // 起点允许放桶；其余位置沿用互斥规则，独立集合仍需防止起点重复桶。
                if (!bucketPositions.Add(bucket.Position))
                    errors.Add($"{prefix}：Buckets {bucket.Position} 重复。");
                if (bucket.Position != level.Start) claim(bucket.Position, "Buckets");
                int color = (int)bucket.Color;
                if (color < 0 || color >= totals.Length)
                    errors.Add($"{prefix}：Buckets {bucket.Position} 的原色无效。");
                if (bucket.PaintSteps <= 0)
                    errors.Add($"{prefix}：Buckets {bucket.Position} 的 PaintSteps 必须大于 0。");
                if (color >= 0 && color < totals.Length && bucket.PaintSteps > 0)
                {
                    totals[color] += (long)bucket.PaintSteps + 1;
                    // 预先排除累计加法溢出，避免走到桶格才破坏会话。
                    if (totals[color] > int.MaxValue)
                        errors.Add($"{prefix}：Buckets {bucket.Position} 的累计油漆量超出整数范围。");
                }
            }
            var blocked = new HashSet<GridPosition>(level.Voids);
            blocked.UnionWith(level.Walls);
            var starPositions = new HashSet<GridPosition>();
            foreach (GridPosition position in level.Stars)
            {
                if (!level.Contains(position)) errors.Add($"{prefix}：Stars {position} 超出棋盘。");
                if (!starPositions.Add(position)) errors.Add($"{prefix}：Stars {position} 重复。");
                if (blocked.Contains(position)) errors.Add($"{prefix}：Stars {position} 位于空洞或墙上。");
            }

            for (int i = 0; i < level.ReferenceRoute.Count; i++)
                if (!MoveRules.IsDirectionValid(level.ReferenceRoute[i]))
                    errors.Add($"{prefix}：ReferenceRoute 第 {i + 1} 步方向无效。");
            return errors.AsReadOnly();
        }

        /// <summary>可选参考路线必须实际通关；空路线表示尚未提供提示，不做无解推断。</summary>
        public static IReadOnlyList<string> ValidateReferenceRoute(LevelData level)
        {
            if (level == null) throw new ArgumentNullException(nameof(level));
            var errors = new List<string>();
            if (level.ReferenceRoute.Count == 0) return errors.AsReadOnly();
            LevelState state = LevelState.CreateInitial(level);
            for (int i = 0; i < level.ReferenceRoute.Count; i++)
            {
                MoveResult result = MoveRules.Move(state, level.ReferenceRoute[i]);
                if (!result.Succeeded || result.WrongGoal)
                {
                    errors.Add($"关卡 [{level.Id}]：ReferenceRoute 第 {i + 1} 步 {result.State.Position}，" +
                        $"移动错误 {result.Error}，错色目标 {result.WrongGoal}。");
                    return errors.AsReadOnly();
                }
                state = result.State;
            }
            if (!state.Won) errors.Add($"关卡 [{level.Id}]：ReferenceRoute 未完成全部目标。");
            return errors.AsReadOnly();
        }
    }
}
