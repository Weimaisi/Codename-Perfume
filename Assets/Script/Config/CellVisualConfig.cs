using UnityEngine;

[CreateAssetMenu(menuName = "Perfume/Cell Visual Config", fileName = "Chapter")]
public class CellVisualConfig : ScriptableObject
{
    [System.Serializable]
    public class PaintData
    {
        public Sprite ground;
        public Sprite cornerGround;
        public Sprite growth;
        public GameObject growthPrefab;
        public GameObject paintEffect;
    }

    [System.Serializable]
    public class VisualData
    {
        public Sprite sprite;
        [Tooltip("配置后优先使用 Prefab")]
        public GameObject prefab;
        [Tooltip("拾取或达成目标时播放一次")]
        public GameObject effect;
        [Min(0.01f), Tooltip("相对 ItemVisual 原始大小的缩放倍数，1 保持原大小")]
        public float scale = 1f;
        [Tooltip("相对 ItemVisual 原始位置的局部偏移，X 向右，Y 向上")]
        public Vector2 offset = Vector2.zero;
    }

    [System.Serializable]
    public class InkGround
    {
        public Sprite solid;
        public InkTransition[] transitions;
    }

    [System.Serializable]
    public class InkTransition
    {
        public InkColor source;
        public Sprite fromLeft, fromRight, fromTop, fromBottom;
    }

    [Header("染色地块")]
    public PaintData red;
    public PaintData yellow;
    public PaintData blue;
    public PaintData orange;
    public PaintData purple;
    public PaintData green;
    public PaintData brown;

    [Header("颜料桶")]
    public VisualData redInk;
    public VisualData yellowInk;
    public VisualData blueInk;

    [Header("拾取后的桶地面（按玩家来源方向）")]
    public InkGround redGround;
    public InkGround yellowGround;
    public InkGround blueGround;

    [Header("目标（完成后保留）")]
    public VisualData orangeTarget;
    public VisualData purpleTarget;
    public VisualData greenTarget;

    [Header("特殊地块")]
    public VisualData puzzle;
    public VisualData npc;
    public VisualData wall;

    [Header("生长动效")]
    [Min(0)] public float growthDuration = 0.18f;
    public AnimationCurve growthCurve = AnimationCurve.EaseInOut(0, 0, 1, 1);
    [Min(0.01f), Tooltip("一次性特效的最长保留秒数")]
    public float effectLifetime = 3f;

    public PaintData GetPaint(InkColor color)
    {
        switch (color)
        {
            case InkColor.Red: return red;
            case InkColor.Yellow: return yellow;
            case InkColor.Blue: return blue;
            case InkColor.Orange: return orange;
            case InkColor.Purple: return purple;
            case InkColor.Green: return green;
            case InkColor.Brown: return brown;
            default: return null;
        }
    }

    public VisualData GetInk(InkColor color)
    {
        switch (color)
        {
            case InkColor.Red: return redInk;
            case InkColor.Yellow: return yellowInk;
            case InkColor.Blue: return blueInk;
            default: return null;
        }
    }

    internal Sprite GetInkGround(InkColor bucket, InkColor paint, Vector2Int direction)
    {
        InkGround ground = bucket == InkColor.Red ? redGround :
            bucket == InkColor.Yellow ? yellowGround : blueGround;
        // 去掉桶色后仅匹配单一原色，其余情况使用桶的纯色图。
        InkColor source = paint & ~bucket;
        foreach (var entry in ground.transitions)
        {
            if (entry.source != source) continue;
            if (direction.x > 0) return entry.fromLeft;
            if (direction.x < 0) return entry.fromRight;
            // 行号向下递增。
            if (direction.y > 0) return entry.fromTop;
            if (direction.y < 0) return entry.fromBottom;
        }
        return ground.solid;
    }

    public VisualData GetTarget(InkColor color)
    {
        switch (color)
        {
            case InkColor.Orange: return orangeTarget;
            case InkColor.Purple: return purpleTarget;
            case InkColor.Green: return greenTarget;
            default: return null;
        }
    }
}
