using UnityEngine;

// 数值与玩法示意中的颜色掩码一致。
public enum InkColor
{
    None = 0, Red = 1, Yellow = 2, Orange = 3,
    Blue = 4, Purple = 5, Green = 6, Brown = 7
}

public enum GroundType
{
    Normal, TopLeft, TopRight, BottomLeft, BottomRight
}

public enum CellType
{
    Normal, Ink, Target, Puzzle, NPC, Wall
}

[RequireComponent(typeof(CellVisual))]
public class Cell : MonoBehaviour
{
    [Header("坐标与起点")]
    [SerializeField] private int row;
    [SerializeField] private int column;
    [SerializeField] private bool isStart;

    [Header("地块类型与形状")]
    [SerializeField] private CellType cellType;
    [SerializeField] private GroundType groundType;

    [Header("仅 Ink 使用")]
    [SerializeField, Tooltip("选择 Red、Yellow 或 Blue")] private InkColor ink;
    [SerializeField, Min(0)] private int amount;

    [Header("仅 Target 使用")]
    [SerializeField, Tooltip("选择 Orange、Purple 或 Green")] private InkColor target;

    private CellVisual visual;
    public Vector2Int Position => new Vector2Int(column, row);
    public bool IsStart => isStart;
    public bool HasNPC => cellType == CellType.NPC;
    internal CellType Type => cellType;
    internal bool IsBlocked => HasNPC || cellType == CellType.Wall;
    public InkColor Ink => cellType == CellType.Ink ? ink : InkColor.None;
    public int Amount => cellType == CellType.Ink ? amount : 0;
    public InkColor Target => cellType == CellType.Target ? target : InkColor.None;

    // 走过的无色格也不可重复进入，只有 null 表示未经过。
    public InkColor? Paint { get; private set; }
    public bool Completed => Target != InkColor.None && Paint == Target;

    internal void Initialize(CellVisualConfig config,
        GameplayAnimationConfig.Growth growthSettings, GameplayEffectConfig.Cell cellEffects)
    {
        visual = GetComponent<CellVisual>();
        visual.Initialize(config, cellType, groundType, Ink, Target, growthSettings, cellEffects);
    }

    public void SetPaint(InkColor? color) => SetPaint(color, default);

    internal void SetPaint(InkColor? color, Vector2Int direction)
    {
        bool firstVisit = !Paint.HasValue && color.HasValue;
        Paint = color;
        visual.Refresh(color, firstVisit, Completed, direction);
    }
}
