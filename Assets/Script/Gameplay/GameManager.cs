using UnityEngine;

public class GameManager : MonoBehaviour
{
    [SerializeField] private Level[] levels;
    [SerializeField] private GameUIManager ui;
    [Header("棋盘自适应")]
    [SerializeField, Tooltip("留空时自动查找 $GameplayUI/BoardArea")]
    private RectTransform boardArea;
    [SerializeField, Min(0.01f)] private float maxScale = 0.75f;
    [SerializeField, Min(0f), Tooltip("棋盘四边的留白，单位为世界单位")]
    private float padding = 0.15f;

    private Camera boardCamera;
    private readonly Vector3[] corners = new Vector3[4];
    private Vector2 mapSize;
    private Vector2 mapCenter;
    private Rect lastArea;
    private float lastMaxScale, lastPadding;
    private bool warnedAboutSize;
    private int index;
    public Level Current { get; private set; }
    public bool Finished => Current != null && Current.Won && index == levels.Length - 1;

    private void Start()
    {
        if (levels == null || levels.Length == 0 || System.Array.Exists(levels, level => level == null))
        {
            Debug.LogError("请按顺序绑定关卡 Prefab。", this);
            enabled = false;
            return;
        }
        if (boardArea == null)
        {
            GameObject area = GameObject.Find("/$GameplayUI/BoardArea");
            if (area != null) boardArea = area.GetComponent<RectTransform>();
        }
        boardCamera = Camera.main;
        if (boardArea == null || boardCamera == null || !boardCamera.orthographic)
            Debug.LogWarning("棋盘自适应需要 BoardArea 和正交主相机，将保留关卡原始布局。", this);
        Load(0);
    }

    private void Load(int next)
    {
        if (Current != null)
        {
            Current.gameObject.SetActive(false);
            Destroy(Current.gameObject);
        }
        index = next;
        Current = Instantiate(levels[index], transform, false);
        PrepareBoard();
        Current.Initialize();
        Refresh();
    }

    private void PrepareBoard()
    {
        mapSize = Vector2.zero;
        if (boardArea == null || boardCamera == null || !boardCamera.orthographic) return;

        Transform art = Current.transform.Find("ArtRoot");
        SpriteRenderer map = art != null ? art.GetComponentInChildren<SpriteRenderer>() : null;
        if (map == null || map.sprite == null)
        {
            Debug.LogWarning($"{Current.name} 的 ArtRoot 下缺少地图 Sprite，保留原始布局。", Current);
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
        Transform layout = levels[index].transform;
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
        if (Input.GetKeyDown(KeyCode.Z)) Undo();
        else if (Input.GetKeyDown(KeyCode.R)) Restart();
        else if (Current.Won && Input.GetKeyDown(KeyCode.Space)) NextLevel();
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

            string message = Finished ? "后续关卡制作中" : "按空格进入下一关";
            Debug.Log($"{levels[index].name} 通关！{message}", Current);
        }
        Refresh();
    }

    public void Undo()
    {
        if (Current != null && Current.Undo()) Refresh();
    }

    public void Restart()
    {
        if (Current == null) return;
        Current.Restart();
        Refresh();
    }

    public void NextLevel()
    {
        if (Current != null && Current.Won && !Finished) Load(index + 1);
    }

    private void Refresh()
    {
        if (ui != null) ui.Refresh(index + 1, Current, Finished);
    }
}
