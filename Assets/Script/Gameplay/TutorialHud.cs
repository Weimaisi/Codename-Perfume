using Perfume.Core;
using UnityEngine;

namespace Perfume.Gameplay
{
    /// <summary>当前灰盒审核用最小HUD；固定区域IMGUI，不依赖新增字体资产或UI框架。</summary>
    public sealed class TutorialHud : MonoBehaviour
    {
        [SerializeField] private TutorialGameController controller = null;
        private GUIStyle label;
        private GUIStyle button;
        private Font ownedFont;
        private string stats = string.Empty;

        private void OnEnable()
        {
            if (controller != null) controller.Changed += Refresh;
            Refresh();
        }

        private void OnDisable()
        {
            if (controller != null) controller.Changed -= Refresh;
        }

        private void OnDestroy()
        {
            if (ownedFont != null) Destroy(ownedFont);
        }

        private void Refresh()
        {
            LevelState state = controller != null ? controller.State : null;
            stats = state == null ? "等待教学关初始化……" :
                $"{state.Level.DisplayName}\n步数：{state.StepCount}    目标：{state.ReachedGoalIds.Count}/{state.Level.Goals.Count}\n" +
                $"星星：{state.CollectedStarCount}/{state.Level.Stars.Count}    当前颜色：{ColorName(state.Ink.Mask)}\n" +
                $"可继续染色步数  红：{state.Ink.GetRemainingSteps(PigmentColor.Red)}  " +
                $"黄：{state.Ink.GetRemainingSteps(PigmentColor.Yellow)}  蓝：{state.Ink.GetRemainingSteps(PigmentColor.Blue)}";
        }

        private void OnGUI()
        {
            if (controller == null) return;
            if (label == null)
            {
                ownedFont = Font.CreateDynamicFontFromOSFont(new[] { "Microsoft YaHei", "Arial" }, 18);
                label = new GUIStyle(GUI.skin.label) { font = ownedFont, fontSize = 17, wordWrap = true };
                button = new GUIStyle(GUI.skin.button) { font = ownedFont, fontSize = 17 };
            }
            GUI.Box(new Rect(12, 12, 320, 270), GUIContent.none);
            GUI.Label(new Rect(24, 22, 296, 105), stats, label);
            GUI.Label(new Rect(24, 130, 296, 30), "方向键移动 · Z 撤回 · R 重置", label);
            GUI.Label(new Rect(24, 163, 296, 65), controller.Status, label);
            bool previousEnabled = GUI.enabled;
            GUI.enabled = controller.CanUndo;
            if (GUI.Button(new Rect(24, 237, 138, 32), "撤回  Z", button)) controller.Undo();
            GUI.enabled = controller.CanInteract;
            if (GUI.Button(new Rect(174, 237, 138, 32), "重置  R", button)) controller.ResetLevel();
            GUI.enabled = previousEnabled;
        }

        private static string ColorName(ColorMask color)
        {
            switch (color)
            {
                case ColorMask.Red: return "红";
                case ColorMask.Yellow: return "黄";
                case ColorMask.Blue: return "蓝";
                case ColorMask.Orange: return "橙";
                case ColorMask.Purple: return "紫";
                case ColorMask.Green: return "绿";
                case ColorMask.Brown: return "棕";
                default: return "无色";
            }
        }
    }
}
