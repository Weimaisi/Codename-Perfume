using UnityEngine;

public class GameUIManager : MonoBehaviour
{
    [SerializeField, Tooltip("共享动画时长与倍率")] private GameplayAnimationConfig animationConfig;

    [Header("颜料进度条设置")]
    [SerializeField] private RectTransform inkPanel;
    [SerializeField] private InkProgressBar redBar;
    [SerializeField] private InkProgressBar yellowBar;
    [SerializeField] private InkProgressBar blueBar;

    [Header("节点环设置")]
    [SerializeField] private NodeRingPanel nodeRingPanel;

    [Header("结算面板")]
    [SerializeField] private CompletePanel completePanel;
    internal CompletePanel Settlement => completePanel;

    internal string InkConfigurationError()
    {
        if (animationConfig == null) return $"{name} 缺少 GameplayAnimation。";
        string error = redBar != null ? redBar.ConfigurationError() : null;
        if (error == null && yellowBar != null) error = yellowBar.ConfigurationError();
        return error == null && blueBar != null ? blueBar.ConfigurationError() : error;
    }

    private void Awake()
    {
        if (nodeRingPanel == null || !nodeRingPanel.HasReferences)
        {
            Debug.LogWarning("节点环缺少底图、配置或节点模板及其图片或共享布局、动画引用，已跳过节点环刷新。", this);
            if (nodeRingPanel != null) nodeRingPanel.gameObject.SetActive(false);
            nodeRingPanel = null;
        }
    }

    private RectTransform[] inkRows;
    private Vector2[] rowPositions;
    private readonly Vector2[] moveStarts = new Vector2[3];
    private readonly int[] slots = { -1, -1, -1 };
    private float moveElapsed;
    private bool moving;

    internal void AlignInkPanel(float centerX)
    {
        if (inkPanel == null) return;
        // HUD 铺满屏幕，横向锚点跟随棋盘，纵向留白由场景控制。
        inkPanel.anchorMin = new Vector2(centerX, inkPanel.anchorMin.y);
        inkPanel.anchorMax = new Vector2(centerX, inkPanel.anchorMax.y);
    }

    public void Refresh(int levelNumber, Level level, bool finished)
    {
        if (level == null || level.Actor == null) return;

        RefreshInk(level.Actor.Current);
        if (nodeRingPanel != null) nodeRingPanel.Refresh(level);

        // 第一项是教程；finished 仅表示末关通关。
        if (completePanel != null)
            completePanel.gameObject.SetActive(levelNumber > 1 && level.Won);
    }

    private void RefreshInk(Player.State state)
    {
        // 仅首次记录美术排好的行坐标，避免切关或撤回时把补位后的位置当作原始位置。
        if (inkRows == null)
        {
            inkRows = new[]
            {
                redBar != null ? redBar.transform as RectTransform : null,
                yellowBar != null ? yellowBar.transform as RectTransform : null,
                blueBar != null ? blueBar.transform as RectTransform : null
            };
            rowPositions = new Vector2[inkRows.Length];
            for (int i = 0; i < inkRows.Length; i++)
                if (inkRows[i] != null) rowPositions[i] = inkRows[i].anchoredPosition;
        }

        if (redBar != null) redBar.Refresh(state.red, state.redTotal);
        if (yellowBar != null) yellowBar.Refresh(state.yellow, state.yellowTotal);
        if (blueBar != null) blueBar.Refresh(state.blue, state.blueTotal);

        ArrangeRows(Application.isPlaying && isActiveAndEnabled);
    }

    private void ArrangeRows(bool animate)
    {
        // 仅显隐发生变化时重新排版，普通步数刷新不打断正在进行的换行。
        bool changed = false;
        for (int i = 0; i < inkRows.Length; i++)
        {
            bool visible = inkRows[i] != null && inkRows[i].gameObject.activeSelf;
            if (visible != (slots[i] >= 0)) changed = true;
        }
        if (!changed) return;

        moving = false;
        moveElapsed = 0f;
        int slot = inkRows.Length - 1;
        for (int i = inkRows.Length - 1; i >= 0; i--)
        {
            RectTransform row = inkRows[i];
            if (row == null || !row.gameObject.activeSelf)
            {
                slots[i] = -1;
                continue;
            }
            while (slot > i && inkRows[slot] == null) slot--;
            Vector2 target = rowPositions[slot];
            Vector2 start = slots[i] >= 0 ? row.anchoredPosition : target;
            // 新颜色占用旧行时，从下方随原有条一起上移，避免两条叠在同一位置。
            if (slots[i] < 0 && slot > 0)
            {
                for (int j = 0; j < i; j++)
                    if (slots[j] == slot && inkRows[j] != null && inkRows[j].gameObject.activeSelf)
                        start = inkRows[j].anchoredPosition + target - rowPositions[slot - 1];
            }
            slots[i] = slot--;
            moveStarts[i] = start;
            if (animate && animationConfig.ink.rowMoveDuration > 0f && start != target)
            {
                row.anchoredPosition = start;
                moving = true;
            }
            else row.anchoredPosition = target;
        }
    }

    private void LateUpdate()
    {
        if (moving) AdvanceRows(Time.deltaTime);
    }

    private void OnDisable()
    {
        if (moving) AdvanceRows(animationConfig.ink.rowMoveDuration);
    }

    private void AdvanceRows(float deltaTime)
    {
        moveElapsed += deltaTime;
        moving = moveElapsed < animationConfig.ink.rowMoveDuration;
        float t = moving ? Mathf.SmoothStep(0f, 1f, moveElapsed / animationConfig.ink.rowMoveDuration) : 1f;
        for (int i = 0; i < inkRows.Length; i++)
        {
            if (slots[i] < 0 || inkRows[i] == null) continue;
            inkRows[i].anchoredPosition = Vector2.Lerp(moveStarts[i], rowPositions[slots[i]], t);
        }
    }
}
