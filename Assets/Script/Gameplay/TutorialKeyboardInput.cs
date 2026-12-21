using UnityEngine;

namespace Perfume.Gameplay
{
    public sealed class TutorialKeyboardInput : MonoBehaviour
    {
        [SerializeField] private TutorialGameController controller = null;

        private void Update()
        {
            if (controller == null || !controller.CanInteract || !Application.isFocused) return;
            if (Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl) ||
                Input.GetKey(KeyCode.LeftAlt) || Input.GetKey(KeyCode.RightAlt) ||
                Input.GetKey(KeyCode.LeftCommand) || Input.GetKey(KeyCode.RightCommand)) return;

            // GetKeyDown不接收长按连发；同帧多命令按重置、撤回、上、下、左、右顺序只处理一个。
            if (Input.GetKeyDown(KeyCode.R)) controller.ResetLevel();
            else if (Input.GetKeyDown(KeyCode.Z)) controller.Undo();
            else if (Input.GetKeyDown(KeyCode.UpArrow)) controller.Move(Core.Direction.Up);
            else if (Input.GetKeyDown(KeyCode.DownArrow)) controller.Move(Core.Direction.Down);
            else if (Input.GetKeyDown(KeyCode.LeftArrow)) controller.Move(Core.Direction.Left);
            else if (Input.GetKeyDown(KeyCode.RightArrow)) controller.Move(Core.Direction.Right);
        }
    }
}
