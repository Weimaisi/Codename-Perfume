using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class NodeRingPanel : MonoBehaviour
{
    [SerializeField] private Image ring;
    [SerializeField] private NodeRingItem nodeTemplate;
    [SerializeField] private NodeRingVisualConfig visualConfig;

    [Header("节点环布局")]
    [SerializeField, Tooltip("原正交相机坐标下相对画面中心的位置")]
    private Vector2 referencePosition = new Vector2(2.89f, -2.2632f);
    [SerializeField, Min(0.01f)] private float referenceScale = 0.6123589f;
    [SerializeField, Min(0f), Tooltip("环的描边宽度，节点中心位于描边中线")]
    private float strokeWidth = 11f;
    [SerializeField, Range(0f, 90f)] private float angleStep = 41f;

    internal bool HasReferences => ring != null && visualConfig != null && nodeTemplate != null && nodeTemplate.HasImages;

    private Level boundLevel;
    private readonly List<Cell> orderedTargets = new List<Cell>();
    private readonly List<NodeRingItem> nodes = new List<NodeRingItem>();

    private void OnEnable() => OnRectTransformDimensionsChange();

    private void OnRectTransformDimensionsChange()
    {
        if (!(transform.parent is RectTransform hud) || hud.rect.height <= 0f) return;
        // 原场景正交相机可视高度为 10，按 HUD 高度保持环与少女的相对构图。
        float units = hud.rect.height / 10f;
        var panel = (RectTransform)transform;
        panel.anchoredPosition = referencePosition * units;
        panel.localScale = Vector3.one * (referenceScale * units / 100f);
    }

    internal void Refresh(Level level)
    {
        if (boundLevel != level)
        {
            boundLevel = level;
            ring.sprite = visualConfig.BindTargets(level.Targets, orderedTargets);
            ring.enabled = ring.sprite != null;
            if (!ring.enabled && orderedTargets.Count > 0)
                Debug.LogWarning($"关卡 {level.name} 缺少对应颜色组合的节点环底图。", visualConfig);
            Layout();
        }

        for (int i = 0; i < orderedTargets.Count; i++)
        {
            Cell target = orderedTargets[i];
            var style = visualConfig.GetStyle(target.Target);
            if (nodes[i].gameObject.activeSelf && style != null) nodes[i].SetCompleted(target.Completed, style);
        }
    }

    private void Layout()
    {
        int count = orderedTargets.Count;
        if (nodes.Count == 0) nodes.Add(nodeTemplate);
        while (nodes.Count < count)
        {
            var node = Instantiate(nodeTemplate, transform, false);
            node.name = $"Node_{nodes.Count + 1:00}";
            nodes.Add(node);
        }

        // 限制总角度以保持在左半环。
        Vector2 size = ring.rectTransform.rect.size;
        float diameter = Mathf.Min(size.x, size.y);
        if (strokeWidth >= diameter)
            Debug.LogWarning($"{name} 的描边宽度应小于环的短边，已限制节点半径。", this);
        Vector2 radius = (size - Vector2.one * Mathf.Min(strokeWidth, diameter)) * 0.5f;
        float step = count > 1 ? Mathf.Min(angleStep, 180f / (count - 1)) : 0f;
        for (int i = 0; i < nodes.Count; i++)
        {
            var style = i < count ? visualConfig.GetStyle(orderedTargets[i].Target) : null;
            bool valid = style != null && style.dark != null && style.bright != null && style.frame != null;
            nodes[i].gameObject.SetActive(valid);
            if (!valid)
            {
                if (i < count) Debug.LogWarning($"{name} 缺少 {orderedTargets[i].Target} 节点素材。", visualConfig);
                continue;
            }

            float angle = 180f - ((count - 1) * 0.5f - i) * step;
            // 下方节点路程较长，先出发，避免节点交叉。
            nodes[i].Enter(style, radius, angle, count - 1 - i);
        }
    }
}
