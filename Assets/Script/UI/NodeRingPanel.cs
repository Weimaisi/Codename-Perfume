using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class NodeRingPanel : MonoBehaviour
{
    [SerializeField] private Image ring;
    [SerializeField] private NodeRingItem nodeTemplate;
    [SerializeField] private NodeRingVisualConfig visualConfig;
    [SerializeField, Range(0f, 90f)] private float angleStep = 41f;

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
        panel.anchoredPosition = new Vector2(2.89f, -2.2632f) * units;
        panel.localScale = Vector3.one * (0.6123589f * units / 100f);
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
            if (style != null) nodes[i].SetCompleted(target.Completed, style);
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

        // 节点中心落在 11 像素描边的中线上，限制总角度以保持在左半环。
        Vector2 radius = (ring.rectTransform.rect.size - Vector2.one * 11f) * 0.5f;
        float step = count > 1 ? Mathf.Min(angleStep, 180f / (count - 1)) : 0f;
        for (int i = 0; i < nodes.Count; i++)
        {
            var style = i < count ? visualConfig.GetStyle(orderedTargets[i].Target) : null;
            nodes[i].gameObject.SetActive(style != null);
            if (style == null) continue;

            float angle = 180f - ((count - 1) * 0.5f - i) * step;
            // 下方节点路程较长，先出发，避免节点交叉。
            nodes[i].Enter(style, radius, angle, count - 1 - i);
        }
    }
}
