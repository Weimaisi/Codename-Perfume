using UnityEngine;

public class GameManager : MonoBehaviour
{
    [SerializeField, Tooltip("共享布局")] private GameplayLayoutConfig layoutConfig;
    [SerializeField, Tooltip("共享动画时长与倍率")] private GameplayAnimationConfig animationConfig;
    [SerializeField, Tooltip("共享视觉效果")] private GameplayEffectConfig effectConfig;

    [SerializeField] private Level tutorial;
    [SerializeField, Tooltip("按章节顺序添加已开放的章节，最多五章。")]
    private ChapterConfig[] chapters;
    [SerializeField] private GameUIManager ui;
    [Header("棋盘自适应")]
    [SerializeField, Tooltip("用于约束棋盘布局的 UI 区域")]
    private RectTransform boardArea;

    private Camera boardCamera;
    private readonly Vector3[] corners = new Vector3[4];
    private Vector2 mapSize;
    private Vector2 mapCenter;
    private Rect lastArea;
    private float lastMaxScale, lastPadding;
    private bool warnedAboutSize;
    private int chapterIndex;
    // 0 为教程，正式关从 1 开始。线性流程只需记录本次运行各章已完成的关数。
    private int index;
    private readonly int[] completed = new int[5];
    private ChapterConfig Chapter => chapters[chapterIndex];
    private Level CurrentPrefab => index == 0 ? tutorial : Chapter[index - 1].levelPrefab;
    public Level Current { get; private set; }
    public bool Finished => Current != null && Current.Won && index == Chapter.Count &&
        chapterIndex == chapters.Length - 1;

    private void Start()
    {
        string missing = layoutConfig == null ? "GameplayLayout" :
            animationConfig == null ? "GameplayAnimation" : effectConfig == null ? "GameplayEffect" : null;
        if (missing != null)
        {
            Debug.LogError($"{name} 缺少 {missing}。", this);
            enabled = false;
            return;
        }
        if (tutorial == null || chapters == null || chapters.Length == 0 || chapters.Length > completed.Length ||
            System.Array.Exists(chapters, chapter => chapter == null || !chapter.HasValidLevels))
        {
            Debug.LogError("请绑定教程和 1～5 个章节，每章至少配置一个关卡，关卡 Prefab 不能为空，最少步数必须为正。", this);
            enabled = false;
            return;
        }
        string error = ui == null || ui.Settlement == null
            ? "请绑定 GameUIManager 和结算面板。"
            : ui.InkConfigurationError() ?? ui.Settlement.ConfigurationError(chapters.Length);
        if (error != null)
        {
            Debug.LogError(error, this);
            enabled = false;
            return;
        }
        boardCamera = Camera.main;
        if (boardArea == null || boardCamera == null || !boardCamera.orthographic)
            Debug.LogWarning("棋盘自适应需要 BoardArea 和正交主相机，将保留关卡原始布局。", this);
        ui.Settlement.NextRequested += NextLevel;
        Load(0);
    }

    private void OnDestroy()
    {
        if (ui != null && ui.Settlement != null) ui.Settlement.NextRequested -= NextLevel;
    }

    private void Load(int next)
    {
        if (Current != null)
        {
            Current.gameObject.SetActive(false);
            Destroy(Current.gameObject);
        }
        index = next;
        Current = Instantiate(CurrentPrefab, transform, false);
        PrepareBoard();
        try
        {
            Current.Initialize(animationConfig.growth, effectConfig.cell);
        }
        catch (System.InvalidOperationException error)
        {
            // 无效关卡不能继续接收输入，否则后续每次移动都会触发次生错误。
            Debug.LogException(error, Current);
            Current.gameObject.SetActive(false);
            Destroy(Current.gameObject);
            Current = null;
            enabled = false;
            return;
        }
        Refresh();
    }

    private void PrepareBoard()
    {
        mapSize = Vector2.zero;
        if (boardArea == null || boardCamera == null || !boardCamera.orthographic) return;

        SpriteRenderer map = Current.Map;
        if (map == null || map.sprite == null)
        {
            Debug.LogWarning($"{Current.name} 未绑定地图渲染器或缺少地图 Sprite，保留原始布局。", Current);
            return;
        }

        // 缓存相对关卡根节点的原始尺寸，避免窗口变化时反复叠乘缩放。
        Transform root = Current.transform;
        Vector3 size = root.InverseTransformVector(map.bounds.size);
        mapSize = new Vector2(Mathf.Abs(size.x), Mathf.Abs(size.y));
        mapCenter = root.InverseTransformPoint(map.bounds.center);
        lastArea = default;
        FitBoard();
    }

    private void LateUpdate() => FitBoard();

    private void FitBoard()
    {
        if (mapSize.x <= 0f || mapSize.y <= 0f || boardArea == null || boardCamera == null) return;

        // Gameplay 使用 Screen Space - Overlay，矩形四角可直接作为屏幕像素坐标。
        boardArea.GetWorldCorners(corners);
        Transform root = Current.transform;
        float depth = boardCamera.WorldToScreenPoint(root.position).z;
        corners[0].z = corners[2].z = depth;
        Vector2 min = boardCamera.ScreenToWorldPoint(corners[0]);
        Vector2 max = boardCamera.ScreenToWorldPoint(corners[2]);
        Rect area = Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        float padding = layoutConfig.board.padding;
        float maxScale = layoutConfig.board.maxScale;
        if (area.width <= 2f * padding || area.height <= 2f * padding)
        {
            if (!warnedAboutSize)
                Debug.LogWarning("BoardArea 可用空间不足，请检查窗口尺寸、锚点边距和 Padding。", this);
            warnedAboutSize = true;
            return;
        }
        warnedAboutSize = false;
        if (area == lastArea && maxScale == lastMaxScale && padding == lastPadding) return;
        lastArea = area;
        lastMaxScale = maxScale;
        lastPadding = padding;

        // Prefab 根节点记录美术场景中的相机相对位置和比例。窗口变窄时先平移，放不下才缩小。
        Transform layout = CurrentPrefab.transform;
        float scale = Mathf.Min(Mathf.Min(maxScale, layout.localScale.x), Mathf.Min(
            (area.width - 2f * padding) / mapSize.x,
            (area.height - 2f * padding) / mapSize.y));
        root.localScale = new Vector3(scale, scale, root.localScale.z);
        Vector2 center = (Vector2)boardCamera.transform.position + (Vector2)layout.localPosition + mapCenter * scale;
        Vector2 margin = mapSize * (scale * 0.5f) + Vector2.one * padding;
        center.x = Mathf.Clamp(center.x, area.xMin + margin.x, area.xMax - margin.x);
        center.y = Mathf.Clamp(center.y, area.yMin + margin.y, area.yMax - margin.y);
        Vector2 position = center - mapCenter * scale;
        root.position = new Vector3(position.x, position.y, root.position.z);
        if (ui != null) ui.AlignInkPanel(boardCamera.WorldToViewportPoint(center).x);
    }

    private void Update()
    {
        if (Time.timeScale == 0f) return;
        if (Input.GetKeyDown(KeyCode.Z)) Undo();
        else if (Input.GetKeyDown(KeyCode.R)) Restart();
        // 与示意图保持一致，行号从上往下增加。
        else if (Pressed(KeyCode.W, KeyCode.UpArrow)) Move(Vector2Int.down);
        else if (Pressed(KeyCode.S, KeyCode.DownArrow)) Move(Vector2Int.up);
        else if (Pressed(KeyCode.A, KeyCode.LeftArrow)) Move(Vector2Int.left);
        else if (Pressed(KeyCode.D, KeyCode.RightArrow)) Move(Vector2Int.right);
    }

    private static bool Pressed(KeyCode key, KeyCode arrow) =>
        Input.GetKeyDown(key) || Input.GetKeyDown(arrow);

    private void Move(Vector2Int direction)
    {
        if (!Current.Move(direction)) return;
        if (Current.Won)
        {
            // 教程通关直接进入第一关，Load 会刷新新关卡的界面。
            if (index == 0 && !Finished)
            {
                NextLevel();
                return;
            }

            int previous = completed[chapterIndex];
            var entry = Chapter[index - 1];
            int stars = Current.GetStarCount(entry.minimumSteps);
            RewardConfig reward = index > previous ? entry.reward : null;
            completed[chapterIndex] = Mathf.Max(previous, index);
            if (ui != null && ui.Settlement != null)
                ui.Settlement.SetResult(chapterIndex, previous, completed[chapterIndex], Chapter.Count, reward, stars);
            string message = $"{Chapter.ChapterName} {CurrentPrefab.name} 通关！{stars} 星";
            if (reward != null) message += $"获得{reward.RewardName}";
            Debug.Log(message, Current);
        }
        Refresh();
    }

    public void Undo()
    {
        if (Current != null && !Current.Won && Current.Undo()) Refresh();
    }

    public void Restart()
    {
        if (Current == null || Current.Won) return;
        Current.Restart();
        Refresh();
    }

    public void NextLevel()
    {
        if (Current == null || !Current.Won) return;
        // 教程自动切关，正式关等待结算动画结束。
        if (index > 0 && ui != null && ui.Settlement != null && !ui.Settlement.Ready) return;
        if (Finished)
        {
            Debug.Log("下一章正在制作中", this);
            return;
        }
        if (index == Chapter.Count)
        {
            chapterIndex++;
            Load(1);
        }
        else Load(index + 1);
    }

    private void Refresh()
    {
        if (ui != null) ui.Refresh(index + 1, Current, Finished);
    }
}
