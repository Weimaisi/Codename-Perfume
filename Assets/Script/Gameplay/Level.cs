using System.Collections.Generic;
using UnityEngine;

public class Level : MonoBehaviour
{
    [SerializeField, Tooltip("本关所有格子共用的章节美术资源")]
    private CellVisualConfig visualConfig;
    [SerializeField, Tooltip("用于计算棋盘尺寸和中心的地图精灵")]
    private SpriteRenderer map;
    internal SpriteRenderer Map => map;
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
        public bool exhaustedOnLastTarget;
    }

    public void Initialize(GameplayAnimationConfig.Growth growthSettings, GameplayEffectConfig.Cell cellEffects)
    {
        if (visualConfig == null)
            throw new System.InvalidOperationException($"{name} 未绑定 Visual Config。");
        if (cells != null)
            throw new System.InvalidOperationException($"{name} 已初始化，重开请调用 Restart。");
        Player[] players = GetComponentsInChildren<Player>();
        if (players.Length != 1)
            throw new System.InvalidOperationException($"{name} 需要唯一的 Player，实际有 {players.Length} 个。");
        Actor = players[0];
        cells = GetComponentsInChildren<Cell>();
        // 先检查整盘，再生成道具，避免配置错误时留下半初始化的表现。
        foreach (Cell cell in cells)
        {
            if (board.TryGetValue(cell.Position, out Cell other))
                throw new System.InvalidOperationException($"{name} 的 {cell.name} 与 {other.name} 坐标重复：{cell.Position}。");
            board.Add(cell.Position, cell);
            if (cell.IsStart)
            {
                if (cell.Type != CellType.Normal)
                    throw new System.InvalidOperationException($"{name} 的起点 {cell.name} 不能是 {cell.Type}。");
                if (start != null)
                    throw new System.InvalidOperationException($"{name} 的 {start.name} 和 {cell.name} 重复标为起点。");
                start = cell;
            }
            if (cell.Type == CellType.Target)
            {
                if (cell.Target != InkColor.Orange && cell.Target != InkColor.Purple && cell.Target != InkColor.Green)
                    throw new System.InvalidOperationException($"{name} 的 {cell.name} 目标颜色无效：{cell.Target}。");
                targets.Add(cell);
            }
            if (cell.Type == CellType.Ink && (cell.Amount <= 0 ||
                (cell.Ink != InkColor.Red && cell.Ink != InkColor.Yellow && cell.Ink != InkColor.Blue)))
                throw new System.InvalidOperationException($"{name} 的 {cell.name} 需要原色颜料和正数步数。");
            if (!cell.HasNPC) continue;
            if (npcCell != null)
                throw new System.InvalidOperationException($"{name} 的 {npcCell.name} 和 {cell.name} 重复配置 NPC。");
            npcCell = cell;
        }
        if (start == null || targets.Count == 0)
            throw new System.InvalidOperationException($"{name} 缺少{(start == null ? "起点" : "有效目标格")}。");
        foreach (Cell cell in cells) cell.Initialize(visualConfig, growthSettings, cellEffects);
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

        // 有效移动只会进入一个未走过的格子，撤回时清除该格即可。
        history.Push(new Snapshot
        {
            player = Actor.Current,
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
        Actor.Current.cell.SetPaint(null);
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
