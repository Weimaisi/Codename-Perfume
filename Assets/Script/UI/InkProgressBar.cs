using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
#if UNITY_EDITOR
using UnityEditor;
#endif

#if UNITY_EDITOR
[ExecuteAlways]
#endif
public class InkProgressBar : MonoBehaviour
{
    [SerializeField] private RectTransform bar;
    [SerializeField] private RectTransform frame;
    [SerializeField] private RectTransform fill;
    [SerializeField] private RectTransform dividers;
    [SerializeField] private RectTransform divider;
    [SerializeField] private RectTransform icon;

    [Header("槽内宽度（不含边框）")]
    [SerializeField, Min(1)] private float stepWidth = 20f;
    [SerializeField, Min(1)] private float minWidth = 100f;
    [SerializeField, Min(1)] private float maxWidth = 360f;
    [Header("左右留白（包含右侧图标装饰）")]
    [SerializeField, Min(0)] private float leftPadding = 6f;
    [SerializeField, Min(0)] private float rightPadding = 125f;
    [Header("填充动画")]
    [SerializeField, Min(0f), Tooltip("消耗和撤回的过渡秒数，设为 0 立即更新")]
    private float transitionDuration = 0.15f;
    [Header("步数文字动画")]
    [SerializeField, Min(0f), Tooltip("数字放大再回落的总秒数，设为 0 关闭")]
    private float pulseDuration = 0.16f;
    [SerializeField, Min(1f)] private float pulseScale = 1.15f;

#if UNITY_EDITOR
    [Header("编辑器预览（仅编辑模式）")]
    [SerializeField] private bool enablePreview;
    [SerializeField, Range(1, 100)] private int previewTotal = 10;
    [SerializeField, Min(0)] private int previewCurrent = 6;

    private InkProgressBar preview;
    private CanvasRenderer[] originals;
    private float[] originalAlphas;
    private bool previewDirty;
    private bool rebuildingPreview;

    private void OnTransformChildrenChanged()
    {
        // 新增或替换 StepText 时重建副本，忽略预览自身挂入、移除引发的回调。
        if (!Application.isPlaying && enablePreview && !rebuildingPreview && isActiveAndEnabled)
            previewDirty = true;
    }

    private void OnValidate()
    {
        previewTotal = Mathf.Clamp(previewTotal, 1, 100);
        previewCurrent = Mathf.Clamp(previewCurrent, 0, previewTotal);
        // Inspector 序列化期间不能创建或销毁对象，交给编辑模式的下一帧处理。
        previewDirty = true;
    }

    private void OnEnable()
    {
        if (Application.isPlaying || !enablePreview || (gameObject.hideFlags & HideFlags.DontSaveInEditor) != 0) return;
        previewDirty = true;
    }

    private void Update()
    {
        if (Application.isPlaying || !previewDirty || EditorApplication.isPlayingOrWillChangePlaymode) return;
        previewDirty = false;
        rebuildingPreview = true;
        try
        {
            RebuildPreview();
        }
        finally
        {
            rebuildingPreview = false;
        }
    }

    private void RebuildPreview()
    {
        ClearPreview();
        if (!enablePreview || bar == null || frame == null ||
            dividers == null || divider == null || icon == null) return;

        // 只在临时副本上运行真实布局，避免改写场景的锚点、图标位置和分割线模板。
        originals = GetComponentsInChildren<CanvasRenderer>(true);
        originalAlphas = new float[originals.Length];
        for (int i = 0; i < originals.Length; i++)
            originalAlphas[i] = originals[i].GetAlpha();
        EditorApplication.playModeStateChanged += OnPlayModeChanged;
        if (previewCurrent > 0) CreatePreview();
        foreach (CanvasRenderer renderer in originals) renderer.SetAlpha(0f);
    }

    private void CreatePreview()
    {
        preview = Instantiate(this, transform.parent, false);
        preview.enabled = false;
        RectTransform rect = (RectTransform)preview.transform;
        rect.SetParent(transform, false);
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.sizeDelta = Vector2.zero;
        rect.anchoredPosition3D = Vector3.zero;
        rect.localRotation = Quaternion.identity;
        rect.localScale = Vector3.one;
        preview.Refresh(previewCurrent, previewTotal);
        foreach (Transform child in preview.GetComponentsInChildren<Transform>(true))
            child.gameObject.hideFlags = HideFlags.HideAndDontSave;
    }

    private void OnPlayModeChanged(PlayModeStateChange state)
    {
        if (state == PlayModeStateChange.ExitingEditMode) ClearPreview();
    }

    private void ClearPreview()
    {
        if (originals == null) return;
        EditorApplication.playModeStateChanged -= OnPlayModeChanged;
        for (int i = 0; i < originals.Length; i++)
            if (originals[i] != null) originals[i].SetAlpha(originalAlphas[i]);
        originals = null;
        originalAlphas = null;
        if (preview != null) DestroyImmediate(preview.gameObject);
        preview = null;
    }
#endif

    private readonly List<RectTransform> lines = new List<RectTransform>();
    private TextMeshProUGUI stepText;
    private Vector3 textBaseScale;
    private float pulseElapsed;
    private bool pulsing;
    private int displayedSteps = -1;
    private int displayedTotal = -1;
    private float width;
    private RectTransform fillMask;
    private float roundEndWidth;
    private float shownRatio;
    private float startRatio;
    private float targetRatio;
    private float elapsed;
    private bool animating;

    private void OnDisable()
    {
#if UNITY_EDITOR
        ClearPreview();
#endif
        animating = false;
        StopPulse();
    }

    // 添加组件时按现有层级预填引用。
    private void Reset()
    {
        bar = transform.Find("Bar") as RectTransform;
        if (bar == null) return;
        frame = bar.Find("Frame") as RectTransform;
        fill = (bar.Find("FillMask/Fill") ?? bar.Find("Fill")) as RectTransform;
        dividers = bar.Find("Dividers") as RectTransform;
        divider = bar.Find("Dividers/Divider") as RectTransform;
        icon = transform.Find("Icon") as RectTransform;
    }

    public void Refresh(int currentSteps, int totalSteps)
    {
        // 重新创建 Fill 后原引用可能丢失；仅在首次布局前解析遮罩层级。
        if (bar != null && displayedTotal < 0 && fillMask == null)
        {
            fillMask = bar.Find("FillMask") as RectTransform;
            if (fillMask != null) fill = fillMask.Find("Fill") as RectTransform;
        }
        if (bar == null || frame == null || fill == null || dividers == null || divider == null)
        {
            Debug.LogError("请检查颜料进度条的组件引用。", this);
            return;
        }

        // 数字直接反映当前步数，不跟随遮罩动画逐帧取整。旧场景可不配置文字。
        if (displayedSteps < 0)
        {
            Transform label = transform.Find("StepText");
            if (label != null) stepText = label.GetComponent<TextMeshProUGUI>();
        }
        bool stepsChanged = displayedSteps != currentSteps;
        bool firstRefresh = displayedSteps < 0;
        if (stepsChanged)
        {
            displayedSteps = currentSteps;
            if (stepText != null) stepText.SetText("{0}", currentSteps);
        }

        // 耗尽和撤回时总步数可能不变，显隐需要每次按剩余步数判断。
        bool visible = currentSteps > 0 && totalSteps > 0;
        if (gameObject.activeSelf != visible) gameObject.SetActive(visible);
        if (!visible)
        {
            animating = false;
            shownRatio = targetRatio = 0f;
            // 耗尽时保留原有分格供撤回恢复；重置或撤销拾取后不沿用旧动画。
            if (totalSteps <= 0) displayedTotal = -1;
            return;
        }

        bool layoutChanged = displayedTotal != totalSteps;
        if (layoutChanged)
        {
            displayedTotal = totalSteps;
            Layout(totalSteps);
        }

        float ratio = Mathf.Clamp01((float)currentSteps / totalSteps);
        SetTarget(ratio, Application.isPlaying && isActiveAndEnabled && !layoutChanged);
        if (stepsChanged && !firstRefresh && Application.isPlaying && isActiveAndEnabled)
            StartPulse();
    }

    private void StartPulse()
    {
        if (stepText == null || pulseDuration <= 0f || pulseScale <= 1f) return;
        // 连续输入时复用最初的缩放基准，避免文字越变越大。
        if (!pulsing) textBaseScale = stepText.rectTransform.localScale;
        // 利用正弦曲线的对称性，从当前大小继续放大，不跳回初始尺寸。
        pulseElapsed = pulsing ? Mathf.Max(0f, Mathf.Min(pulseElapsed, pulseDuration - pulseElapsed)) : 0f;
        pulsing = true;
    }

    private void AdvancePulse(float deltaTime)
    {
        pulseElapsed += deltaTime;
        if (stepText == null || pulseElapsed >= pulseDuration)
        {
            StopPulse();
            return;
        }
        float weight = Mathf.Sin(Mathf.PI * pulseElapsed / pulseDuration);
        stepText.rectTransform.localScale = textBaseScale * Mathf.Lerp(1f, pulseScale, weight);
    }

    private void StopPulse()
    {
        if (pulsing && stepText != null) stepText.rectTransform.localScale = textBaseScale;
        pulsing = false;
    }

    private void SetTarget(float ratio, bool animate)
    {
        if (animate && transitionDuration > 0f && shownRatio != ratio)
        {
            if (animating && targetRatio == ratio) return;
            // 快速连走或反向撤回时，从屏幕上正在显示的进度接续。
            startRatio = shownRatio;
            targetRatio = ratio;
            elapsed = 0f;
            animating = true;
            ApplyFill(shownRatio);
            return;
        }

        animating = false;
        targetRatio = ratio;
        ApplyFill(ratio);
    }

    private void LateUpdate()
    {
        if (animating) AdvanceFill(Time.deltaTime);
        if (pulsing) AdvancePulse(Time.deltaTime);
    }

    private void AdvanceFill(float deltaTime)
    {
        elapsed += deltaTime;
        animating = elapsed < transitionDuration;
        ApplyFill(animating ? Mathf.SmoothStep(startRatio, targetRatio, elapsed / transitionDuration) : targetRatio);
    }

    private void ApplyFill(float ratio)
    {
        shownRatio = ratio;
        float visibleWidth = width * ratio;
        if (fillMask != null)
        {
            fillMask.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, visibleWidth);
            // 单格比圆头还窄时，将圆头向左延伸到遮罩之外，确保第一次消耗就出现直边。
            float imageWidth = ratio < 1f ? Mathf.Max(width, visibleWidth + roundEndWidth) : width;
            fill.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, imageWidth);
        }
        else
        {
            // 旧场景没有遮罩时仍按原有方式显示剩余量。
            fill.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, visibleWidth);
        }
    }

    private void Layout(int totalSteps)
    {
        if (lines.Count == 0) lines.Add(divider);

        width = Mathf.Clamp(stepWidth * totalSteps, minWidth, Mathf.Max(minWidth, maxWidth));
        float outerWidth = leftPadding + width + rightPadding;

        // 按实际步数居中，图标和数字是同级节点，需跟随边框右端一起移动。
        float right = outerWidth * 0.5f;
        float oldRight = bar.localPosition.x + frame.localPosition.x + frame.rect.xMax;
        Vector2 shift = Vector2.right * (right - oldRight);
        if (icon != null) icon.anchoredPosition += shift;
        if (stepText != null) stepText.rectTransform.anchoredPosition += shift;
        bar.pivot = new Vector2(1, bar.pivot.y);
        bar.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, outerWidth);
        bar.localPosition = new Vector3(right, bar.localPosition.y, bar.localPosition.z);

        // 边框自带底色，铺在填充和分割线下方。纵向尺寸交给设计稿控制。
        frame.SetAsFirstSibling();
        StretchHorizontal(frame, 0, 0);
        StretchHorizontal(dividers, leftPadding, rightPadding);
        if (fillMask != null)
        {
            AlignRight(fillMask, rightPadding);
            Image image = fill.GetComponent<Image>();
            if (image != null && image.sprite != null)
                roundEndWidth = image.sprite.border.x / (image.pixelsPerUnit * image.pixelsPerUnitMultiplier);
        }
        AlignRight(fill, fillMask != null ? 0f : rightPadding);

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

    private static void AlignRight(RectTransform rect, float inset)
    {
        rect.anchorMin = new Vector2(1, rect.anchorMin.y);
        rect.anchorMax = new Vector2(1, rect.anchorMax.y);
        rect.pivot = new Vector2(1, rect.pivot.y);
        rect.anchoredPosition = new Vector2(-inset, rect.anchoredPosition.y);
    }

    private static void StretchHorizontal(RectTransform rect, float left, float right)
    {
        rect.anchorMin = new Vector2(0, rect.anchorMin.y);
        rect.anchorMax = new Vector2(1, rect.anchorMax.y);
        rect.offsetMin = new Vector2(left, rect.offsetMin.y);
        rect.offsetMax = new Vector2(-right, rect.offsetMax.y);
    }
}
