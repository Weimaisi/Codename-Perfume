using UnityEngine;

public class GameUIManager : MonoBehaviour
{
    [SerializeField] private InkProgressBar redBar;
    [SerializeField] private InkProgressBar yellowBar;
    [SerializeField] private InkProgressBar blueBar;

    public void Refresh(int levelNumber, Level level, bool finished)
    {
        if (level == null || level.Actor == null) return;

        Player.State state = level.Actor.Current;
        if (redBar != null) redBar.Refresh(state.red, state.redTotal);
        if (yellowBar != null) yellowBar.Refresh(state.yellow, state.yellowTotal);
        if (blueBar != null) blueBar.Refresh(state.blue, state.blueTotal);

        // TODO：读取 level.CanUndo 和 level.Won 更新按钮。
        // finished 表示第三关已完成；撤回或重置后应关闭结算界面。
    }
}
