using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public sealed class CompletePanel : MonoBehaviour
{
    [Header("组件引用")]
    [SerializeField] private GameObject content;
    [SerializeField] private CanvasGroup backdrop;
    [SerializeField] private RawImage blurImage;
    [SerializeField] private Image darkMask;
    [SerializeField] private Shader blurShader;

    [Header("章节与奖励")]
    [SerializeField] private Image[] chapterFills;
    [SerializeField] private GameObject rewardGroup;
    [SerializeField] private Image rewardIcon;
    [SerializeField] private Image rewardName;

    [Header("背景效果")]
    [SerializeField, Range(0f, 3f), Tooltip("模糊强度，0 显示清晰原图，1 为默认效果")]
    private float blurStrength = 1f;
    [SerializeField, Range(0f, 1f), Tooltip("背景暗度，0 不压暗，1 为纯黑")]
    private float darkness = 0.45f;

    private const float WinDelay = 0.8f;
    private const float FadeDuration = 0.3f;
    private const float ContentDelay = 0.2f;
    private const int Downsample = 4;
    private const int BlurPasses = 3;

    private RectTransform canvasRect;
    private RectTransform backdropRect;
    private RenderTexture snapshot;
    private RenderTexture blurred;
    private Material blurMaterial;
    private float appliedStrength;
    private Animator animator;
    private Button nextButton;
    private Button exitButton;
    private Image currentFill;
    private Image chapterFrame;
    private float previousProgress;
    private float targetProgress;
    private bool skipRequested;

    internal event System.Action NextRequested;
    internal bool Ready => isActiveAndEnabled && nextButton.enabled;

    private void Awake()
    {
        canvasRect = (RectTransform)GetComponentInParent<Canvas>().rootCanvas.transform;
        backdropRect = (RectTransform)backdrop.transform;
        animator = content.GetComponent<Animator>();
        chapterFrame = content.transform.Find("ChapterFrame").GetComponent<Image>();
        Transform buttons = content.transform.Find("ButtonGroup");
        nextButton = buttons.Find("NextButton").GetComponent<Button>();
        exitButton = buttons.Find("ExitButton").GetComponent<Button>();
        // 全局 Submit 绑定了空格，下一关按钮仅通过指针点击触发。
        nextButton.navigation = new Navigation { mode = Navigation.Mode.None };
        nextButton.onClick.AddListener(() => NextRequested?.Invoke());
        exitButton.onClick.AddListener(Exit);
    }

    internal void SetResult(int chapter, int previous, int completed, int total, RewardConfig reward, int stars)
    {
        // StarGroup 的子节点按点亮顺序排列，保留原动画的错峰入场和底槽。
        Transform starGroup = content.transform.Find("StarGroup");
        for (int i = 0; i < starGroup.childCount; i++)
            starGroup.GetChild(i).gameObject.SetActive(i < stars);

        previousProgress = (float)previous / total;
        targetProgress = (float)completed / total;
        currentFill = chapterFills[chapter];
        for (int i = 0; i < chapterFills.Length; i++)
        {
            Image fill = chapterFills[i];
            fill.fillAmount = i < chapter ? 1f : i == chapter ? previousProgress : 0f;
            // 抵消外框旋转，让填充从下往上涨时始终保持水平。
            fill.rectTransform.rotation = Quaternion.identity;
            fill.rectTransform.localScale = Vector3.one;
            fill.canvasRenderer.SetAlpha(0f);
        }

        rewardGroup.SetActive(reward != null);
        if (reward == null) return;
        rewardIcon.sprite = reward.Icon;
        rewardName.sprite = reward.NameSprite;
    }

    private void OnEnable()
    {
        skipRequested = false;
        content.SetActive(false);
        // 只禁用按钮组件，避免 interactable 的禁用色改变入场动画。
        nextButton.enabled = exitButton.enabled = false;
        backdrop.alpha = 0f;
        StartCoroutine(Show());
    }

    private void Update()
    {
        if (!Ready && Input.GetMouseButtonDown(0)) skipRequested = true;
    }

    private IEnumerator Show()
    {
        float showAt = Time.unscaledTime + WinDelay;
        while (!skipRequested && Time.unscaledTime < showAt)
            yield return null;
        // 等 Overlay HUD 绘制完成，截取不含结算内容的画面。
        yield return new WaitForEndOfFrame();
        snapshot = new RenderTexture(Screen.width, Screen.height, 0);
        snapshot.Create();
        ScreenCapture.CaptureScreenshotIntoRenderTexture(snapshot);
        UpdateBackground();
        float start = Time.unscaledTime;
        while (!skipRequested && backdrop.alpha < 1f)
        {
            float elapsed = Time.unscaledTime - start;
            backdrop.alpha = Mathf.SmoothStep(0f, 1f, elapsed / FadeDuration);
            if (!content.activeSelf && elapsed >= ContentDelay) content.SetActive(true);
            yield return null;
        }

        while (!skipRequested)
        {
            AnimatorStateInfo state = animator.GetCurrentAnimatorStateInfo(0);
            if (state.normalizedTime >= 1f) break;
            UpdateProgress(state.normalizedTime * state.length);
            yield return null;
        }

        if (skipRequested)
        {
            backdrop.alpha = 1f;
            content.SetActive(true);
            animator.Play("Complete_In", 0, 1f);
            animator.Update(0f);
        }

        // 章节进度由代码驱动，跳到动画尾帧时也要同步完成。
        if (currentFill != null)
        {
            currentFill.fillAmount = targetProgress;
            currentFill.rectTransform.localScale = Vector3.one;
        }
        foreach (Image fill in chapterFills) fill.canvasRenderer.SetAlpha(1f);

        // 消耗跳过动画的这次点击，避免松手时误触下一关或退出。
        while (Input.GetMouseButton(0)) yield return null;
        nextButton.enabled = exitButton.enabled = true;
    }

    private void UpdateProgress(float time)
    {
        // 跟随 Complete_In 原有的 3 秒起跳、3.1 秒峰值和 3.25 秒回落节奏。
        const float start = 3f, peak = 3.1f, end = 3.25f;
        if (currentFill == null || time < start || previousProgress == targetProgress) return;
        currentFill.fillAmount = Mathf.SmoothStep(previousProgress, targetProgress, (time - start) / (end - start));
        float scale = time < peak
            ? Mathf.SmoothStep(1f, 1.5f, (time - start) / (peak - start))
            : Mathf.SmoothStep(1.5f, 1f, (time - peak) / (end - peak));
        currentFill.rectTransform.localScale = Vector3.one * scale;
    }

    private static void Exit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    private void LateUpdate()
    {
        // Image 的透明度不会传给子图，已有进度需跟随章节框的入场淡入。
        if (content.activeSelf && !Ready)
        {
            float alpha = chapterFrame.color.a;
            foreach (Image fill in chapterFills) fill.canvasRenderer.SetAlpha(alpha);
        }

        // Popup 并非全屏，保持动画坐标不变，仅让背景跟随画布。
        Vector2 size = canvasRect.rect.size;
        if (backdropRect.sizeDelta != size) backdropRect.sizeDelta = size;
        if (snapshot != null) UpdateBackground();
    }

    private void UpdateBackground()
    {
        Color color = darkMask.color;
        if (color.a != darkness)
        {
            color.a = darkness;
            darkMask.color = color;
        }

        // 始终从同一张原图重算，避免反复拖动时叠加模糊或截入结算面板。
        if (blurImage.texture != null && appliedStrength == blurStrength) return;
        appliedStrength = blurStrength;
        bool flip = SystemInfo.graphicsUVStartsAtTop;
        if (blurStrength == 0f)
        {
            blurImage.uvRect = flip ? new Rect(0, 1, 1, -1) : new Rect(0, 0, 1, 1);
            blurImage.texture = snapshot;
            return;
        }

        blurImage.uvRect = new Rect(0, 0, 1, 1);
        int width = Mathf.Max(1, snapshot.width / Downsample);
        int height = Mathf.Max(1, snapshot.height / Downsample);
        if (blurred == null)
        {
            blurred = new RenderTexture(width, height, 0) { wrapMode = TextureWrapMode.Clamp };
            blurMaterial = new Material(blurShader);
        }
        var previous = RenderTexture.active;
        var temp = RenderTexture.GetTemporary(width, height);
        try
        {
            temp.wrapMode = TextureWrapMode.Clamp;
            temp.filterMode = FilterMode.Bilinear;
            var source = BlurPasses % 2 == 0 ? blurred : temp;
            // Direct3D 等平台的屏幕截图以左上角为原点，转为 UI 的纹理方向。
            if (flip)
                Graphics.Blit(snapshot, source, new Vector2(1f, -1f), Vector2.up);
            else
                Graphics.Blit(snapshot, source);
            for (int i = 0; i < BlurPasses; i++)
            {
                blurMaterial.SetFloat("_Offset", (i + 0.5f) * blurStrength);
                var target = source == temp ? blurred : temp;
                Graphics.Blit(source, target, blurMaterial);
                source = target;
            }
            blurImage.texture = blurred;
        }
        finally
        {
            RenderTexture.active = previous;
            RenderTexture.ReleaseTemporary(temp);
        }
    }

    private void OnDisable()
    {
        StopAllCoroutines();
        blurImage.texture = null;
        Destroy(snapshot);
        Destroy(blurred);
        Destroy(blurMaterial);
        snapshot = null;
        blurred = null;
        blurMaterial = null;
    }
}
