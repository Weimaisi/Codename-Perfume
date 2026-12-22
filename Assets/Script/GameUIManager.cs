using UnityEngine;

public class GameUIManager : MonoBehaviour
{
    public void Refresh(int levelNumber, Level level, bool finished)
    {
        // TODO：读取 level.Actor.Current、level.CanUndo 和 level.Won 更新界面。
        // finished 表示第三关已完成；撤回或重置后应关闭结算界面。
    }
}
