using UnityEngine;

public class GameManager : MonoBehaviour
{
    [SerializeField] private Level[] levels;
    [SerializeField] private GameUIManager ui;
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
        Current.Initialize();
        Refresh();
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.Z)) Undo();
        else if (Input.GetKeyDown(KeyCode.R)) Restart();
        else if (Input.GetKeyDown(KeyCode.Return)) NextLevel();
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
        if (Current.Won) Debug.Log($"第 {index + 1} 关通关", Current);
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
