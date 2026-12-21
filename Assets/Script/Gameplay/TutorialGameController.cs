using System;
using Perfume.Core;
using Perfume.Presentation;
using UnityEngine;

namespace Perfume.Gameplay
{
    /// <summary>教学关的场景入口：显式创建布局/会话，命令处理后整帧刷新视图。</summary>
    public sealed class TutorialGameController : MonoBehaviour
    {
        [SerializeField] private LevelLayoutView layoutPrefab = null;
        [SerializeField] private Transform levelRoot = null;
        [SerializeField] private Camera gameplayCamera = null;
        [SerializeField, Tooltip("仅在运行教学灰盒时隐藏，禁用入口后恢复原状态；不修改源资源。")]
        private GameObject[] legacyPresentationRoots = Array.Empty<GameObject>();

        private GameSession session;
        private LevelLayoutView layout;
        private bool[] legacyActiveStates;
        private bool presentationActive;
        private Vector3 cameraPosition;
        private Quaternion cameraRotation;
        private bool cameraOrthographic;
        private float cameraSize;
        private Color cameraBackground;
        private CameraClearFlags cameraClearFlags;
        private Bounds boardBounds;
        private int screenWidth;
        private int screenHeight;

        public event Action Changed;
        public bool IsInitialized => session != null;
        public bool CanInteract => IsInitialized && isActiveAndEnabled;
        public LevelState State => session?.State;
        public LevelLayoutView Layout => layout;
        public bool CanUndo => CanInteract && session.CanUndo;
        public int StepCount => State?.StepCount ?? 0;
        public int CollectedStarCount => State?.CollectedStarCount ?? 0;
        public bool Won => State != null && State.Won;
        public string Status { get; private set; } = "正在初始化教学关……";

        private void Start()
        {
            Initialize();
        }

        private void OnEnable()
        {
            if (Application.isPlaying && IsInitialized)
            {
                layout.gameObject.SetActive(true);
                ActivatePresentation();
            }
        }

        private void OnDisable()
        {
            if (layout != null) layout.gameObject.SetActive(false);
            RestorePresentation();
        }

        private void LateUpdate()
        {
            if (presentationActive && (screenWidth != Screen.width || screenHeight != Screen.height)) FitCamera();
        }

        public void Initialize()
        {
            if (IsInitialized) return;
            if (layoutPrefab == null || levelRoot == null || gameplayCamera == null)
            {
                FailInitialization("缺少布局Prefab、LevelRoot或Camera引用。");
                return;
            }
            try
            {
                layout = Instantiate(layoutPrefab, levelRoot, false);
                layout.name = layoutPrefab.name;
                // 参考路线是可选创作辅助，不属于实际通关条件。保留警告，玩法数据与布局仍完整校验。
                layout.Initialize(validateReferenceRoute: false);
                session = new GameSession(layout.Level);
                boardBounds = new Bounds(layout.GetCell(session.State.Position).transform.position, Vector3.one);
                foreach (SpriteRenderer renderer in layout.GetComponentsInChildren<SpriteRenderer>(true))
                    boardBounds.Encapsulate(renderer.bounds);
                ActivatePresentation();
                Status = "用方向键出发，收集颜料并以对应颜色到达目标。";
                Refresh();
            }
            catch (Exception error)
            {
                if (layout != null) Destroy(layout.gameObject);
                layout = null;
                session = null;
                RestorePresentation();
                FailInitialization(error.Message);
            }
        }

        public void Move(Direction direction)
        {
            if (!CanInteract) return;
            MoveResult result = session.Move(direction);
            if (!result.Succeeded) Status = ErrorText(result.Error);
            else if (State.Won) Status = "教学关完成！可按 Z 撤回，或按 R 重新开始。";
            else if (result.WrongGoal) Status = "目标颜色不匹配，按 Z 撤回后重新规划。";
            else if (result.CollectedStar.HasValue) Status = "拾取一颗星星，继续前往颜色目标。";
            else if (result.CollectedBucket.HasValue) Status = "已拾取颜料，留意各颜色还能染色的步数。";
            else Status = "继续规划路线；已经走过的格子不能重复进入。";
            if (result.Succeeded && session.IsStuck) Status = "前方无路可走，按 Z 撤回或按 R 重置。";
            Refresh();
        }

        public void Undo()
        {
            if (!CanInteract) return;
            Status = session.TryUndo() ? "已撤回一步，颜料、目标与星星均已恢复。" : "已经在起点，没有可撤回的步骤。";
            Refresh();
        }

        public void ResetLevel()
        {
            if (!CanInteract) return;
            session.Reset();
            Status = "教学关已重置，重新规划路线吧。";
            Refresh();
        }

        private void Refresh()
        {
            if (IsInitialized) layout.ApplyState(State);
            Changed?.Invoke();
        }

        private void FailInitialization(string message)
        {
            Status = "教学关初始化失败：" + message;
            Debug.LogError(Status, this);
            Changed?.Invoke();
        }

        private void ActivatePresentation()
        {
            if (presentationActive) return;
            legacyActiveStates = new bool[legacyPresentationRoots.Length];
            for (int i = 0; i < legacyPresentationRoots.Length; i++)
            {
                GameObject root = legacyPresentationRoots[i];
                if (root == null) continue;
                legacyActiveStates[i] = root.activeSelf;
                root.SetActive(false);
            }
            cameraPosition = gameplayCamera.transform.position;
            cameraRotation = gameplayCamera.transform.rotation;
            cameraOrthographic = gameplayCamera.orthographic;
            cameraSize = gameplayCamera.orthographicSize;
            cameraBackground = gameplayCamera.backgroundColor;
            cameraClearFlags = gameplayCamera.clearFlags;
            gameplayCamera.orthographic = true;
            gameplayCamera.transform.rotation = Quaternion.identity;
            gameplayCamera.clearFlags = CameraClearFlags.SolidColor;
            gameplayCamera.backgroundColor = new Color(.075f, .09f, .11f);
            presentationActive = true;
            FitCamera();
        }

        private void RestorePresentation()
        {
            if (!presentationActive) return;
            for (int i = 0; i < legacyPresentationRoots.Length; i++)
                if (legacyPresentationRoots[i] != null) legacyPresentationRoots[i].SetActive(legacyActiveStates[i]);
            if (gameplayCamera != null)
            {
                gameplayCamera.transform.SetPositionAndRotation(cameraPosition, cameraRotation);
                gameplayCamera.orthographic = cameraOrthographic;
                gameplayCamera.orthographicSize = cameraSize;
                gameplayCamera.backgroundColor = cameraBackground;
                gameplayCamera.clearFlags = cameraClearFlags;
            }
            presentationActive = false;
        }

        private void FitCamera()
        {
            screenWidth = Screen.width;
            screenHeight = Screen.height;
            float aspect = Mathf.Max(.1f, gameplayCamera.aspect);
            float hudFraction = Mathf.Clamp(350f / Mathf.Max(1, screenWidth), .18f, .45f);
            float size = Mathf.Max(boardBounds.extents.y + .7f,
                (boardBounds.extents.x + .6f) / (aspect * (1f - hudFraction)));
            gameplayCamera.orthographicSize = size;
            gameplayCamera.transform.position = new Vector3(boardBounds.center.x - size * aspect * hudFraction,
                boardBounds.center.y, boardBounds.center.z - 10f);
        }

        private static string ErrorText(MoveError error)
        {
            switch (error)
            {
                case MoveError.OutOfBounds: return "已到棋盘边缘，请换个方向。";
                case MoveError.Void: return "这里没有格子，无法进入。";
                case MoveError.Wall: return "这里有障碍，无法进入。";
                case MoveError.AlreadyVisited: return "不能重复走格，可按 Z 撤回。";
                case MoveError.AlreadyWon: return "教学关已完成，可撤回或重置。";
                default: return "无法向该方向移动。";
            }
        }
    }
}
