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

    private void Awake()
    {
        canvasRect = (RectTransform)GetComponentInParent<Canvas>().rootCanvas.transform;
        backdropRect = (RectTransform)backdrop.transform;
    }

    private void OnEnable()
    {
        content.SetActive(false);
        backdrop.alpha = 0f;
        StartCoroutine(Show());
    }

    private IEnumerator Show()
    {
        yield return new WaitForSecondsRealtime(WinDelay);
        // 等 Overlay HUD 绘制完成，截取不含结算内容的画面。
        yield return new WaitForEndOfFrame();
        snapshot = new RenderTexture(Screen.width, Screen.height, 0);
        snapshot.Create();
        ScreenCapture.CaptureScreenshotIntoRenderTexture(snapshot);
        UpdateBackground();
        float start = Time.unscaledTime;
        while (backdrop.alpha < 1f)
        {
            float elapsed = Time.unscaledTime - start;
            backdrop.alpha = Mathf.SmoothStep(0f, 1f, elapsed / FadeDuration);
            if (!content.activeSelf && elapsed >= ContentDelay) content.SetActive(true);
            yield return null;
        }
    }

    private void LateUpdate()
    {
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
