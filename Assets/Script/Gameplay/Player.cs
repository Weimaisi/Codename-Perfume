using UnityEngine;

public class Player : MonoBehaviour
{
    public struct State
    {
        public Cell cell;
        public Vector2Int facing;
        public int red, yellow, blue;
        // 最近一次拾取后的满格步数随快照恢复，避免撤回时沿用新桶的分格数。
        public int redTotal, yellowTotal, blueTotal;

        public InkColor Color =>
            (red > 0 ? InkColor.Red : InkColor.None) |
            (yellow > 0 ? InkColor.Yellow : InkColor.None) |
            (blue > 0 ? InkColor.Blue : InkColor.None);
    }

    public State Current { get; private set; }

    public void Enter(Cell cell, Vector2Int direction, bool starting = false)
    {
        State next = starting ? default : Current;
        next.cell = cell;
        next.facing = direction;

        // 先用进入格子时携带的颜色染色，最后一步颜料也能使用。
        cell.SetPaint(next.Color, direction);
        if (starting)
        {
            Restore(next);
            return;
        }
        next.red = Mathf.Max(0, next.red - 1);
        next.yellow = Mathf.Max(0, next.yellow - 1);
        next.blue = Mathf.Max(0, next.blue - 1);

        // 新颜料从下一格起生效，桶上数字就是可染色的步数。
        int gain = cell.Amount;
        switch (cell.Ink)
        {
            case InkColor.Red when gain > 0:
                next.red += gain;
                next.redTotal = next.red;
                break;
            case InkColor.Yellow when gain > 0:
                next.yellow += gain;
                next.yellowTotal = next.yellow;
                break;
            case InkColor.Blue when gain > 0:
                next.blue += gain;
                next.blueTotal = next.blue;
                break;
        }

        Restore(next);
    }

    public void Restore(State state)
    {
        Current = state;
        transform.position = state.cell.transform.position;
        // TODO：接入角色朝向和移动表现。
    }
}
