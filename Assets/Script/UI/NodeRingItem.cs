using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
public class NodeRingItem : MonoBehaviour
{
    [SerializeField] private Image icon;
    [SerializeField] private Image rotateFrame;

    internal bool HasImages => icon != null && rotateFrame != null;

    [Header("动画设置")]
    [SerializeField, Min(0.01f)] private float entranceDuration = 0.65f;
    [UnityEngine.Serialization.FormerlySerializedAs("frameRotateDuration")]
    [SerializeField, Min(0.01f)] private float lightDuration = 0.45f;
    [SerializeField, Min(1f)] private float punchScale = 1.3f;

    // 沿用原动画的相对节奏，调时长时错峰、回弹和外框同步缩放。
    private const float EntranceStagger = 0.12f / 0.65f;
    private const float PunchPeak = 0.10f / 0.45f;
    private const float PunchEnd = 0.25f / 0.45f;
    private const float FrameScaleEnd = 0.35f / 0.45f;

    private RectTransform root;
    private RectTransform frame;
    private Vector2 radius;
    private float endAngle;
    private float entranceTime;
    private float lightTime;
    private bool completed;

    internal void Enter(NodeRingVisualConfig.NodeStyle style, Vector2 ringRadius, float angle, int sequence)
    {
        root = (RectTransform)transform;
        frame = rotateFrame.rectTransform;
        rotateFrame.sprite = style.frame;
        icon.sprite = style.dark;
        radius = ringRadius;
        endAngle = angle;
        entranceTime = -sequence * entranceDuration * EntranceStagger;
        // 素材已经是菱形，按节点直径统一不同颜色的外框尺寸。
        frame.sizeDelta = Vector2.one * Mathf.Min(root.rect.width, root.rect.height);
        ResetLight();
        root.anchoredPosition = Position(radius, 0f);
        enabled = true;
    }

    internal void SetCompleted(bool value, NodeRingVisualConfig.NodeStyle style)
    {
        if (completed == value) return;
        icon.sprite = value ? style.bright : style.dark;
        if (!value)
        {
            ResetLight();
            return;
        }

        completed = true;
        lightTime = 0f;
        frame.localScale = Vector3.zero;
        frame.gameObject.SetActive(true);
        enabled = true;
    }

    private void ResetLight()
    {
        completed = false;
        root.localScale = Vector3.one;
        frame.gameObject.SetActive(false);
        frame.localScale = Vector3.one;
        frame.localRotation = Quaternion.identity;
    }

    private static Vector2 Position(Vector2 radius, float degrees)
    {
        float angle = degrees * Mathf.Deg2Rad;
        return new Vector2(radius.x * Mathf.Cos(angle), radius.y * Mathf.Sin(angle));
    }

    private void Update()
    {
        // 出场与点亮分别计时，移动、撤回都不会重播出场。
        if (entranceTime < entranceDuration)
        {
            entranceTime += Time.deltaTime;
            if (entranceTime > 0f)
            {
                float remaining = 1f - Mathf.Clamp01(entranceTime / entranceDuration);
                float eased = 1f - remaining * remaining * remaining;
                root.anchoredPosition = Position(radius, endAngle * eased);
            }
        }

        if (completed)
        {
            lightTime += Time.deltaTime;
            float t = lightTime / lightDuration;
            float punch = t < PunchPeak
                ? Mathf.SmoothStep(0f, 1f, t / PunchPeak)
                : Mathf.SmoothStep(1f, 0f, (t - PunchPeak) / (PunchEnd - PunchPeak));
            root.localScale = Vector3.one * Mathf.Lerp(1f, punchScale, punch);
            frame.localScale = Vector3.one * Mathf.SmoothStep(0f, 1f, t / FrameScaleEnd);
            // 直接插值角度，避免四元数在 0° 与 360° 之间取最短路径。
            frame.localRotation = t < 1f
                ? Quaternion.Euler(0f, 0f, -360f * Mathf.SmoothStep(0f, 1f, t))
                : Quaternion.identity;
            if (t < 1f) return;
        }

        if (entranceTime >= entranceDuration) enabled = false;
    }
}
