using System;
using System.Linq;
using Perfume.Gameplay;
using Perfume.Presentation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Perfume.Editor
{
    /// <summary>只在已有Gameplay场景增设教学入口；保留原相机、背景、角色与粒子对象。</summary>
    public static class TutorialGameplayInstaller
    {
        private const string ScenePath = "Assets/Scenes/Gameplay.unity";
        private const string EntryName = "TutorialGameplay";

        [MenuItem("Perfume/Gameplay/Install Tutorial In Gameplay Scene")]
        public static void Install()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("请退出PlayMode后安装。");
            Scene scene = SceneManager.GetActiveScene();
            if (scene.path != ScenePath) throw new InvalidOperationException("请先打开现有Gameplay场景，不自动切换或丢弃其他场景。");
            GameObject[] roots = scene.GetRootGameObjects();
            if (roots.Any(root => root.name == EntryName || root.GetComponent<TutorialGameController>() != null))
                throw new InvalidOperationException("场景已存在教学入口，拒绝重复创建或覆盖。");
            Camera camera = roots.Select(root => root.GetComponent<Camera>()).SingleOrDefault(component => component != null);
            if (camera == null) throw new InvalidOperationException("Gameplay需要一个明确的根Camera。");
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(TutorialGrayboxBuilder.PrefabPath);
            if (prefab == null || prefab.GetComponent<LevelLayoutView>() == null)
                throw new InvalidOperationException("第一关布局Prefab缺失或未配置LevelLayoutView。");

            // 在独立Prefab内容中预检；不保存预检显示状态，不Apply嵌套源资源。
            GameObject contents = PrefabUtility.LoadPrefabContents(TutorialGrayboxBuilder.PrefabPath);
            try { contents.GetComponent<LevelLayoutView>().Initialize(validateReferenceRoute: false); }
            finally { PrefabUtility.UnloadPrefabContents(contents); }

            var entry = new GameObject(EntryName);
            SceneManager.MoveGameObjectToScene(entry, scene);
            try
            {
                var levelRoot = new GameObject("LevelRoot");
                SceneManager.MoveGameObjectToScene(levelRoot, scene);
                levelRoot.transform.SetParent(entry.transform, false);
                var controller = entry.AddComponent<TutorialGameController>();
                var keyboard = entry.AddComponent<TutorialKeyboardInput>();
                var hud = entry.AddComponent<TutorialHud>();
                var serialized = new SerializedObject(controller);
                serialized.FindProperty("layoutPrefab").objectReferenceValue = prefab.GetComponent<LevelLayoutView>();
                serialized.FindProperty("levelRoot").objectReferenceValue = levelRoot.transform;
                serialized.FindProperty("gameplayCamera").objectReferenceValue = camera;
                GameObject[] legacy = roots.Where(root => root != camera.gameObject).ToArray();
                SerializedProperty legacyField = serialized.FindProperty("legacyPresentationRoots");
                legacyField.arraySize = legacy.Length;
                for (int i = 0; i < legacy.Length; i++) legacyField.GetArrayElementAtIndex(i).objectReferenceValue = legacy[i];
                serialized.ApplyModifiedPropertiesWithoutUndo();
                SetController(keyboard, controller);
                SetController(hud, controller);
                EditorSceneManager.MarkSceneDirty(scene);
                if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Gameplay保存失败。");
                Debug.Log("[Perfume Gameplay] Installed tutorial controller, keyboard and review HUD. " +
                    "Original presentation is preserved and only hidden during play; layout/config/shared prefabs unchanged.");
            }
            catch
            {
                UnityEngine.Object.DestroyImmediate(entry);
                throw;
            }
        }

        private static void SetController(Component component, TutorialGameController controller)
        {
            var serialized = new SerializedObject(component);
            serialized.FindProperty("controller").objectReferenceValue = controller;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
