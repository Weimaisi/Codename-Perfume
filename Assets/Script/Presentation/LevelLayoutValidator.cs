using System;
using System.Collections.Generic;
using Perfume.Core;
using UnityEngine;

namespace Perfume.Presentation
{
    public static class LevelLayoutValidator
    {
        public static IReadOnlyList<string> Validate(LevelLayoutView layout, LevelData level)
        {
            if (layout == null) throw new ArgumentNullException(nameof(layout));
            if (level == null) throw new ArgumentNullException(nameof(level));
            var errors = new List<string>();
            if (layout.BoardRoot == null || !layout.BoardRoot.IsChildOf(layout.transform))
            {
                errors.Add($"[{level.Id}] 布局缺少本级BoardRoot。");
                return errors.AsReadOnly();
            }
            var positions = new HashSet<GridPosition>();
            foreach (CellView cell in layout.BoardRoot.GetComponentsInChildren<CellView>(true))
            {
                GridPosition position = cell.Position;
                if (!level.Contains(position)) errors.Add($"[{level.Id}] Cell {position} 越界。");
                if (level.IsVoid(position)) errors.Add($"[{level.Id}] 空洞 {position} 不应有CellView。");
                if (!positions.Add(position)) errors.Add($"[{level.Id}] Cell {position} 重复。");
                cell.ValidateReferences(level, errors);
            }
            for (int row = 0; row < level.Rows; row++)
                for (int column = 0; column < level.Columns; column++)
                {
                    var position = new GridPosition(row, column);
                    if (!level.IsVoid(position) && !positions.Contains(position))
                        errors.Add($"[{level.Id}] 缺少Cell {position}。");
                }
            if (layout.GetComponentsInChildren<CellView>(true).Length != positions.Count)
                errors.Add($"[{level.Id}] 有重复格或BoardRoot以外的CellView。");
            PlayerView[] players = layout.GetComponentsInChildren<PlayerView>(true);
            if (players.Length != 1 || layout.Player == null || players[0] != layout.Player || !layout.Player.HasBody)
                errors.Add($"[{level.Id}] 必须配置一个完整PlayerView。");
            if (layout.GetComponentsInChildren<Camera>(true).Length > 0 ||
                layout.GetComponentsInChildren<AudioListener>(true).Length > 0 ||
                layout.GetComponentsInChildren<Canvas>(true).Length > 0)
                errors.Add($"[{level.Id}] 关卡布局不应携带Camera、AudioListener或公共Canvas。");
            return errors.AsReadOnly();
        }
    }
}
