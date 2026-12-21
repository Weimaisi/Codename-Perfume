using System;
using System.Collections.Generic;
using Perfume.Core;
using Perfume.Data;
using UnityEngine;

namespace Perfume.Presentation
{
    /// <summary>绑定已摆好的格子，不生成规则、不处理输入，也不在Awake/OnValidate修改资产。</summary>
    public sealed class LevelLayoutView : MonoBehaviour
    {
        [SerializeField] private LevelDefinition definition = null;
        [SerializeField] private Transform boardRoot = null;
        [SerializeField] private PlayerView player = null;
        private Dictionary<GridPosition, CellView> cells;
        public LevelDefinition Definition => definition;
        public Transform BoardRoot => boardRoot;
        public PlayerView Player => player;
        public LevelData Level { get; private set; }

        /// <param name="validateReferenceRoute">正常玩法配置始终校验；可选参考答案可单独报告，不阻止自由游玩。</param>
        public void Initialize(bool validateReferenceRoute = true)
        {
            InitializeInternal(validateReferenceRoute);
        }

        /// <summary>仅供编辑布局：完整校验结构，但把未定稿参考路线的错误显式报告为警告。</summary>
        public void InitializeForPreview()
        {
            InitializeInternal(false);
        }

        private void InitializeInternal(bool validateReferenceRoute)
        {
            if (definition == null) throw new InvalidOperationException("布局缺少LevelDefinition引用。");
            LevelData level = definition.ToLevelData(validateReferenceRoute);
            if (!validateReferenceRoute)
                foreach (string error in LevelValidator.ValidateReferenceRoute(level)) Debug.LogWarning(error, this);
            IReadOnlyList<string> errors = LevelLayoutValidator.Validate(this, level);
            if (errors.Count > 0) throw new InvalidOperationException(string.Join(Environment.NewLine, errors));
            var lookup = new Dictionary<GridPosition, CellView>();
            foreach (CellView cell in boardRoot.GetComponentsInChildren<CellView>(true)) lookup.Add(cell.Position, cell);
            // 全部校验成功后再替换运行绑定，避免把部分初始化状态暴露给后续控制器。
            cells = lookup;
            Level = level;
            ApplyState(LevelState.CreateInitial(level));
        }

        public CellView GetCell(GridPosition position)
        {
            if (cells == null) throw new InvalidOperationException("请先Initialize布局。");
            if (!cells.TryGetValue(position, out CellView cell)) throw new ArgumentOutOfRangeException(nameof(position));
            return cell;
        }

        public void ApplyState(LevelState state)
        {
            if (cells == null) throw new InvalidOperationException("请先Initialize布局。");
            if (state == null || !ReferenceEquals(state.Level, Level))
                throw new ArgumentException("请使用当前布局Level创建的GameSession状态。", nameof(state));
            var pathColors = new Dictionary<GridPosition, ColorMask>();
            foreach (PathStep step in state.Path) pathColors.Add(step.Position, step.Color);
            foreach (KeyValuePair<GridPosition, CellView> pair in cells)
            {
                bool visited = pathColors.TryGetValue(pair.Key, out ColorMask color);
                pair.Value.Render(state, visited, color);
            }
            player.Render(GetCell(state.Position).PlayerAnchor, state.Heading, state.Ink.Mask);
        }
    }
}
