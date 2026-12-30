using System.Collections.Generic;
using UnityEngine;

public class Level : MonoBehaviour
{
    [SerializeField, Tooltip("本关所有格子共用的章节美术资源")]
    private CellVisualConfig visualConfig;
    [SerializeField, Tooltip("从起点依次移动，UDLR 对应上下左右")]
    private string hintRoute;
    public string HintRoute => hintRoute;

    private readonly Dictionary<Vector2Int, Cell> board = new Dictionary<Vector2Int, Cell>();
    private readonly Stack<Snapshot> history = new Stack<Snapshot>();
    private readonly List<Cell> targets = new List<Cell>();
    internal IReadOnlyList<Cell> Targets => targets;
    private Cell[] cells;
    private Cell start;
    private Cell npcCell;
    private bool exhaustedOnLastTarget;
    public Player Actor { get; private set; }
    public bool Won { get; private set; }
    public bool CanUndo => history.Count > 0;

    private struct Snapshot
    {
        public Player.State player;
        public InkColor?[] paint;
        public bool exhaustedOnLastTarget;
    }

    public void Initialize()
    {
        if (visualConfig == null)
            throw new System.InvalidOperationException($"{name} 未绑定 Visual Config。");
        Actor = GetComponentInChildren<Player>();
        cells = GetComponentsInChildren<Cell>();
        foreach (Cell cell in cells)
        {
            if (cell.IsStart && cell.IsWall)
                throw new System.InvalidOperationException($"{name} 的 {cell.name} 配置错误：墙体不能作为起点。");
            board.Add(cell.Position, cell);
            cell.Initialize(visualConfig);
            if (cell.Target != InkColor.None) targets.Add(cell);
            if (cell.IsStart) start = cell;
            if (!cell.HasNPC) continue;
            if (npcCell != null || cell.IsStart || cell.Target != InkColor.None)
                throw new System.InvalidOperationException($"{name} 的 {cell.name} 配置错误：每关最多一个 NPC，且不能占用起点或目标格。");
            npcCell = cell;
        }
        Restart();
    }

    public void Restart()
    {
        history.Clear();
        exhaustedOnLastTarget = false;
        foreach (Cell cell in cells) cell.SetPaint(null);
        Actor.Enter(start, Vector2Int.down, true);
        Won = CheckWin();
    }

    public bool Move(Vector2Int direction)
    {
        if (Won || Mathf.Abs(direction.x) + Mathf.Abs(direction.y) != 1) return false;
        Vector2Int position = Actor.Current.cell.Position + direction;
        if (!board.TryGetValue(position, out Cell next) || next.IsBlocked || next.Paint.HasValue) return false;

        // 只记录有效移动。每格的颜色同时决定是否走过、是否完成目标。
        var paint = new InkColor?[cells.Length];
        for (int i = 0; i < cells.Length; i++) paint[i] = cells[i].Paint;
        history.Push(new Snapshot
        {
            player = Actor.Current,
            paint = paint,
            exhaustedOnLastTarget = exhaustedOnLastTarget
        });
        Actor.Enter(next, direction);
        // 地块不可重复进入，通关时最后一次正确染色就是最后一个目标。
        // 之后走向 NPC 消耗的颜料不影响三星。
        if (next.Completed) exhaustedOnLastTarget = Actor.Current.Color == InkColor.None;
        Won = CheckWin();
        return true;
    }

    public bool Undo()
    {
        if (!CanUndo) return false;
        Snapshot previous = history.Pop();
        for (int i = 0; i < cells.Length; i++) cells[i].SetPaint(previous.paint[i]);
        Actor.Restore(previous.player);
        exhaustedOnLastTarget = previous.exhaustedOnLastTarget;
        Won = CheckWin();
        return true;
    }

    internal int GetStarCount(int minimumSteps)
    {
        if (!Won) return 0;
        if (exhaustedOnLastTarget) return 3;
        return history.Count <= minimumSteps ? 1 : 2;
    }

    private bool CheckWin()
    {
        // NPC 仅决定何时检查目标，不参与染色判定和评分。
        if (npcCell != null)
        {
            Vector2Int offset = Actor.Current.cell.Position - npcCell.Position;
            if (Mathf.Abs(offset.x) + Mathf.Abs(offset.y) != 1) return false;
        }
        foreach (Cell target in targets)
            if (!target.Completed) return false;
        return targets.Count > 0;
    }
}
