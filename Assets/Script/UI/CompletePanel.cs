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

    [SerializeField] private Button nextButton;
    [SerializeField] private Button exitButton;

    [Header("章节与奖励")]
    [SerializeField] private Image chapterFrame;
    [SerializeField, Tooltip("按点亮顺序绑定三颗爱心")]
    private GameObject[] starIcons = new GameObject[3];
    [SerializeField] private Image[] chapterFills;
    [SerializeField] private GameObject rewardGroup;
    [SerializeField] private Image rewardIcon;
    [SerializeField] private Image rewardName;

    [Header("背景效果")]
    [SerializeField, Range(0f, 3f), Tooltip("模糊强度，0 显示清晰原图，1 为默认效果")]
    private float blurStrength = 1f;
    [SerializeField, Range(0f, 1f), Tooltip("背景暗度，0 不压暗，1 为纯黑")]
    private float darkness = 0.45f;

    [Header("结算入场（秒）")]
    [SerializeField, Min(0f)] private float winDelay = 0.8f;
    [SerializeField, Min(0.01f)] private float fadeDuration = 0.3f;
    [SerializeField, Min(0f), Tooltip("从背景开始淡入到显示结算内容的间隔")]
    private float contentDelay = 0.2f;

    [Header("章节进度动画")]
    [SerializeField, Min(0f), Tooltip("相对入场动画起点的秒数")]
    private float progressStart = 3f;
    [SerializeField, Min(0.01f)] private float riseDuration = 0.1f;
    [SerializeField, Min(0.01f)] private float fallDuration = 0.15f;
    [SerializeField, Min(1f)] private float peakScale = 1.5f;

    private const int Downsample = 4;
    private const int BlurPasses = 3;

    private RectTransform canvasRect;
    private RectTransform backdropRect;
    private RenderTexture snapshot;
    private RenderTexture blurred;
    private Material blurMaterial;
    private float appliedStrength;
    private Animator animator;
    private Image currentFill;
    private float previousProgress;
    private float targetProgress;
    private bool skipRequested;

    internal event System.Action NextRequested;
    internal bool Ready => isActiveAndEnabled && nextButton.enabled;

    // 结算面板可能初始隐藏，关卡开始前也要检查，避免通关锁定后才发现缺少按钮。
    internal string ConfigurationError(int chapterCount)
    {
        if (!enabled || content == null || GetComponentInParent<Canvas>(true) == null)
            return "请检查结算面板是否启用，以及 Content 和父 Canvas。";
        if (backdrop == null || blurImage == null || darkMask == null || blurShader == null)
            return "请检查结算背景、模糊图、遮罩和 Shader。";
        if (nextButton == null || exitButton == null || nextButton == exitButton ||
            !nextButton.interactable || !exitButton.interactable)
            return "请绑定两个不同且可交互的下一关和退出按钮。";
        if (starIcons == null || starIcons.Length != 3 || System.Array.Exists(starIcons, star => star == null))
            return "结算面板需要绑定三颗爱心。";
        if (chapterFrame == null || chapterFills == null || chapterFills.Length < chapterCount ||
            System.Array.Exists(chapterFills, fill => fill == null))
            return $"请绑定章节外框及至少 {chapterCount} 个有效章节进度图。";
        if (rewardGroup == null || rewardIcon == null || rewardName == null)
            return "请检查奖励组、图标和名称引用。";
        Animator player = content.GetComponent<Animator>();
        if (player == null || !player.enabled || player.runtimeAnimatorController == null ||
            player.runtimeAnimatorController.animationClips.Length == 0 || player.speed <= 0f)
            return "结算内容需要可播放的 Animator 和动画控制器。";
        return null;
    }

    private void Awake()
    {
        string error = ConfigurationError(1);
        if (error != null)
        {
            Debug.LogError(error, this);
            enabled = false;
            return;
        }
        canvasRect = (RectTransform)GetComponentInParent<Canvas>().rootCanvas.transform;
        backdropRect = (RectTransform)backdrop.transform;
        animator = content.GetComponent<Animator>();
        // 结算与背景淡入使用同一时间源，暂停游戏时也能完成并解锁按钮。
        animator.updateMode = AnimatorUpdateMode.UnscaledTime;
        // 全局 Submit 绑定了空格，下一关按钮仅通过指针点击触发。
        nextButton.navigation = new Navigation { mode = Navigation.Mode.None };
        nextButton.onClick.AddListener(() => NextRequested?.Invoke());
        exitButton.onClick.AddListener(Exit);
    }

    internal void SetResult(int chapter, int previous, int completed, int total, RewardConfig reward, int stars)
    {
        for (int i = 0; i < starIcons.Length; i++)
            starIcons[i].SetActive(i < stars);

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
        float showAt = Time.unscaledTime + winDelay;
        while (!skipRequested && Time.unscaledTime < showAt)
            yield return null;
        // 等 Overlay HUD 绘制完成，截取不含结算内容的画面。
        yield return new WaitForEndOfFrame();
        snapshot = new RenderTexture(Screen.width, Screen.height, 0);
        snapshot.Create();
        ScreenCapture.CaptureScreenshotIntoRenderTexture(snapshot);
        UpdateBackground();
        float start = Time.unscaledTime;
        while (!skipRequested && (backdrop.alpha < 1f || !content.activeSelf))
        {
            float elapsed = Time.unscaledTime - start;
            backdrop.alpha = Mathf.SmoothStep(0f, 1f, elapsed / fadeDuration);
            if (!content.activeSelf && elapsed >= contentDelay) content.SetActive(true);
            yield return null;
        }

        bool checkedTiming = false;
        while (!skipRequested)
        {
            AnimatorStateInfo state = animator.GetCurrentAnimatorStateInfo(0);
            if (!checkedTiming && state.length > 0f)
            {
                checkedTiming = true;
                if (progressStart + riseDuration + fallDuration > state.length)
                    Debug.LogWarning("章节进度动画超出入场时长，请缩短起始延迟或回弹时间。", this);
            }
            if (state.normalizedTime >= 1f) break;
            UpdateProgress(state.normalizedTime * state.length);
            yield return null;
        }

        if (skipRequested)
        {
            backdrop.alpha = 1f;
            content.SetActive(true);
            // 延迟期间也允许跳过，先让刚启用的 Animator 进入默认状态。
            animator.Update(0f);
            animator.Play(animator.GetCurrentAnimatorStateInfo(0).fullPathHash, 0, 1f);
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
        if (currentFill == null || time < progressStart || previousProgress == targetProgress) return;
        float peak = progressStart + riseDuration;
        float end = peak + fallDuration;
        float progress = (time - progressStart) / (end - progressStart);
        currentFill.fillAmount = Mathf.SmoothStep(previousProgress, targetProgress, progress);
        float scale = time < peak
            ? Mathf.SmoothStep(1f, peakScale, (time - progressStart) / (peak - progressStart))
            : Mathf.SmoothStep(peakScale, 1f, (time - peak) / (end - peak));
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
        if (blurImage != null) blurImage.texture = null;
        Destroy(snapshot);
        Destroy(blurred);
        Destroy(blurMaterial);
        snapshot = null;
        blurred = null;
        blurMaterial = null;
    }
}
