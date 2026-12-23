using System.Collections.Generic;
using UnityEngine;

public class InkProgressBar : MonoBehaviour
{
    [SerializeField] private RectTransform bar;
    [SerializeField] private RectTransform frame;
    [SerializeField] private RectTransform fill;
    [SerializeField] private RectTransform dividers;
    [SerializeField] private RectTransform divider;

    [Header("槽内宽度（不含边框）")]
    [SerializeField, Min(1)] private float stepWidth = 20f;
    [SerializeField, Min(1)] private float minWidth = 100f;
    [SerializeField, Min(1)] private float maxWidth = 360f;
    [SerializeField, Min(0)] private float sidePadding;

    private readonly List<RectTransform> lines = new List<RectTransform>();
    private int displayedTotal = -1;
    private float width;

    // 添加组件时按现有层级预填引用，运行时不依赖对象名称。
    private void Reset()
    {
        bar = transform.Find("Bar") as RectTransform;
        if (bar == null) return;
        frame = bar.Find("Frame") as RectTransform;
        fill = bar.Find("Fill") as RectTransform;
        dividers = bar.Find("Dividers") as RectTransform;
        divider = bar.Find("Dividers/Divider") as RectTransform;
    }

    public void Refresh(int currentSteps, int totalSteps)
    {
        if (bar == null || frame == null || fill == null || dividers == null || divider == null)
        {
            Debug.LogError("请检查颜料进度条的组件引用。", this);
            return;
        }

        if (displayedTotal != totalSteps)
        {
            displayedTotal = totalSteps;
            gameObject.SetActive(totalSteps > 0);
            if (totalSteps > 0) Layout(totalSteps);
        }
        if (totalSteps <= 0) return;

        float ratio = Mathf.Clamp01((float)currentSteps / totalSteps);
        fill.gameObject.SetActive(ratio > 0);
        fill.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, width * ratio);
    }

    private void Layout(int totalSteps)
    {
        width = Mathf.Clamp(stepWidth * totalSteps, minWidth, Mathf.Max(minWidth, maxWidth));
        bar.pivot = new Vector2(0, bar.pivot.y);
        bar.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, width + sidePadding * 2);

        // 边框自带底色，铺在填充和分割线下方。纵向尺寸交给设计稿控制。
        frame.SetAsFirstSibling();
        StretchHorizontal(frame, 0);
        StretchHorizontal(dividers, sidePadding);
        fill.anchorMin = new Vector2(0, fill.anchorMin.y);
        fill.anchorMax = new Vector2(0, fill.anchorMax.y);
        fill.pivot = new Vector2(0, fill.pivot.y);
        fill.anchoredPosition = new Vector2(sidePadding, fill.anchoredPosition.y);

        if (lines.Count == 0) lines.Add(divider);
        while (lines.Count < totalSteps - 1)
            lines.Add(Instantiate(divider, dividers, false));

        for (int i = 0; i < lines.Count; i++)
        {
            RectTransform line = lines[i];
            bool visible = i < totalSteps - 1;
            line.gameObject.SetActive(visible);
            if (!visible) continue;

            // 直接定位到每格边界，避免逐格取整产生累计误差。
            float x = (i + 1f) / totalSteps;
            line.anchorMin = new Vector2(x, line.anchorMin.y);
            line.anchorMax = new Vector2(x, line.anchorMax.y);
            line.pivot = new Vector2(0.5f, line.pivot.y);
            line.anchoredPosition = new Vector2(0, line.anchoredPosition.y);
        }
    }

    private static void StretchHorizontal(RectTransform rect, float padding)
    {
        rect.anchorMin = new Vector2(0, rect.anchorMin.y);
        rect.anchorMax = new Vector2(1, rect.anchorMax.y);
        rect.offsetMin = new Vector2(padding, rect.offsetMin.y);
        rect.offsetMax = new Vector2(-padding, rect.offsetMax.y);
    }
}
