using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(menuName = "Perfume/Node Ring Visual Config", fileName = "Chapter")]
public class NodeRingVisualConfig : ScriptableObject
{
    [System.Serializable]
    internal class NodeStyle
    {
        public Sprite dark;
        public Sprite bright;
        public Sprite frame;
    }

    [System.Serializable]
    private class Ring
    {
        public Sprite ringSprite;
        [Tooltip("按从上到下的顺序填写颜色，每种颜色只填一次。同色目标各自生成节点。")]
        public InkColor[] nodeOrder = new InkColor[0];
    }

    [Header("节点素材")]
    [SerializeField] private NodeStyle orange;
    [SerializeField] private NodeStyle purple;
    [SerializeField] private NodeStyle green;
    [Header("底图与颜色组合")]
    [SerializeField] private Ring[] rings = new Ring[0];

    internal NodeStyle GetStyle(InkColor color)
    {
        switch (color)
        {
            case InkColor.Orange: return orange;
            case InkColor.Purple: return purple;
            case InkColor.Green: return green;
            default: return null;
        }
    }

    internal Sprite BindTargets(IReadOnlyList<Cell> targets, List<Cell> ordered)
    {
        ordered.Clear();
        if (targets.Count == 0) return null;

        // InkColor 的值本身是颜料掩码，这里用每个颜色各占一位来区分不同组合。
        int colors = 0;
        foreach (Cell target in targets) colors |= 1 << (int)target.Target;
        foreach (Ring ring in rings ?? System.Array.Empty<Ring>())
        {
            if (ring?.nodeOrder == null || ring.nodeOrder.Length == 0)
            {
                Debug.LogWarning($"{name} 存在空的节点环颜色组合。", this);
                continue;
            }
            int combination = 0;
            foreach (InkColor color in ring.nodeOrder)
            {
                int bit = 1 << (int)color;
                if (GetStyle(color) == null || (combination & bit) != 0)
                {
                    Debug.LogWarning($"{name} 节点环颜色重复或无效：{color}。", this);
                    combination = 0;
                    break;
                }
                combination |= bit;
            }
            if (combination != colors) continue;

            foreach (InkColor color in ring.nodeOrder)
            {
                int bit = 1 << (int)color;
                if ((colors & bit) == 0) continue;
                foreach (Cell target in targets)
                    if (target.Target == color) ordered.Add(target);
                colors &= ~bit;
            }
            return ring.ringSprite;
        }
        ordered.AddRange(targets);
        return null;
    }
}
