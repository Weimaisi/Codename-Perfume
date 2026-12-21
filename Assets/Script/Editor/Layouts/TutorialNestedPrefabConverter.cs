using System;
using System.Text.RegularExpressions;
using Perfume.Core;
using Perfume.Presentation;
using UnityEditor;
using UnityEngine;

namespace Perfume.Editor
{
    /// <summary>把已有教学关子对象转换为公共Prefab实例；不Apply到源资产，不重建关卡。</summary>
    public static class TutorialNestedPrefabConverter
    {
        public const string CellPrefabPath = "Assets/Prefab/Gameplay/Cell.prefab";
        public const string PlayerPrefabPath = "Assets/Prefab/Gameplay/Player.prefab";
        private const string LayoutPath = TutorialGrayboxBuilder.PrefabPath;

        [MenuItem("Perfume/Layouts/Use Shared Cell And Player In Tutorial")]
        public static void ConvertTutorial()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("请在EditMode转换关卡Prefab。");
            GameObject cellAsset = LoadPrefab<CellView>(CellPrefabPath);
            GameObject playerAsset = LoadPrefab<PlayerView>(PlayerPrefabPath);
            GameObject contents = PrefabUtility.LoadPrefabContents(LayoutPath);
            try
            {
                var layout = contents.GetComponent<LevelLayoutView>();
                if (layout == null || layout.Definition == null)
                    throw new InvalidOperationException("关卡缺少布局组件或配置引用。");
                LevelData level = layout.Definition.ToLevelData(validateReferenceRoute: false);
                if (layout.BoardRoot == null || layout.Player == null)
                    throw new InvalidOperationException("布局缺少BoardRoot或Player引用。");
                CellView[] cells = layout.BoardRoot.GetComponentsInChildren<CellView>(true);

                // 在修改任何内容前检查所有对象，遇到别的嵌套Prefab不擅自替换或解包。
                foreach (CellView cell in cells) CheckSource(cell.gameObject, CellPrefabPath);
                CheckSource(layout.Player.gameObject, PlayerPrefabPath);

                bool restoredCoordinates = false;
                foreach (CellView cell in cells)
                {
                    // 灰盒原有名称携带本关坐标。拆出公共Prefab后，实例可能意外继承其默认(0,0)。
                    // 仅在关卡实例恢复该明确坐标，不修改公共Prefab或根据美术Transform推算规则。
                    Match match = Regex.Match(cell.name, @"^Cell_(\d+)_(\d+)$");
                    if (!match.Success) continue;
                    var authored = new GridPosition(int.Parse(match.Groups[1].Value), int.Parse(match.Groups[2].Value));
                    if (!level.Contains(authored) || level.IsVoid(authored))
                        throw new InvalidOperationException($"{cell.name} 的名称坐标与配置不符，停止转换。");
                    if (cell.Position == authored) continue;
                    SetCoordinate(cell, authored);
                    restoredCoordinates = true;
                    Debug.LogWarning($"[Perfume Layout] Restored coordinate override on {cell.name}: {authored}; shared asset unchanged.");
                }
                ValidateLayout(layout, level);

                int converted = 0;
                foreach (CellView cell in cells)
                {
                    GameObject target = cell.gameObject;
                    GridPosition position = cell.Position;
                    if (ConvertObject(target, cellAsset)) converted++;
                    CellView convertedCell = target.GetComponent<CellView>();
                    SetCoordinate(convertedCell, position);
                }

                GameObject playerObject = layout.Player.gameObject;
                if (ConvertObject(playerObject, playerAsset)) converted++;
                var rootSerialized = new SerializedObject(layout);
                rootSerialized.FindProperty("player").objectReferenceValue = playerObject.GetComponent<PlayerView>();
                rootSerialized.ApplyModifiedPropertiesWithoutUndo();

                ValidateLayout(layout, level);
                foreach (CellView cell in layout.BoardRoot.GetComponentsInChildren<CellView>(true))
                    RequireSource(cell.gameObject, CellPrefabPath);
                RequireSource(layout.Player.gameObject, PlayerPrefabPath);
                if (converted == 0 && !restoredCoordinates)
                {
                    Debug.Log("[Perfume Layout] 已全部引用公共Cell/Player，无需再次保存。");
                    return;
                }
                GameObject saved = PrefabUtility.SaveAsPrefabAsset(contents, LayoutPath, out bool success);
                if (!success || saved == null) throw new InvalidOperationException("关卡Prefab保存失败。");
                Debug.Log($"[Perfume Layout] Converted {converted} objects: {cells.Length} shared Cell instances " +
                    $"and one shared Player in {LayoutPath}. Shared source prefabs were not modified.");
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(contents);
            }
        }

        private static GameObject LoadPrefab<T>(string path) where T : Component
        {
            GameObject asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (asset == null || asset.GetComponent<T>() == null)
                throw new InvalidOperationException($"{path} 必须在根对象配置 {typeof(T).Name}。");
            return asset;
        }

        private static void CheckSource(GameObject target, string expectedPath)
        {
            if (PrefabUtility.IsPartOfPrefabInstance(target)) RequireSource(target, expectedPath);
        }

        private static void RequireSource(GameObject target, string expectedPath)
        {
            if (!PrefabUtility.IsAnyPrefabInstanceRoot(target) ||
                PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(target) != expectedPath)
                throw new InvalidOperationException($"{target.name} 的嵌套来源不是 {expectedPath}，停止转换。");
        }

        private static bool ConvertObject(GameObject target, GameObject asset)
        {
            if (PrefabUtility.IsPartOfPrefabInstance(target)) return false;
            string name = target.name;
            Transform transform = target.transform;
            Vector3 position = transform.localPosition;
            Quaternion rotation = transform.localRotation;
            Vector3 scale = transform.localScale;
            var settings = new ConvertToPrefabInstanceSettings
            {
                objectMatchMode = ObjectMatchMode.ByName,
                componentsNotMatchedBecomesOverride = true,
                gameObjectsNotMatchedBecomesOverride = true,
                recordPropertyOverridesOfMatches = true,
                changeRootNameToAssetName = false,
                logInfo = false
            };
            // Unity按名称匹配原对象和组件，保留引用以及关卡手工差异，避免删除重建造成引用断开。
            PrefabUtility.ConvertToPrefabInstance(target, asset, settings, InteractionMode.AutomatedAction);
            target.name = name;
            transform.localPosition = position;
            transform.localRotation = rotation;
            transform.localScale = scale;
            PrefabUtility.RecordPrefabInstancePropertyModifications(transform);
            return true;
        }

        private static void ValidateLayout(LevelLayoutView layout, LevelData level)
        {
            var errors = LevelLayoutValidator.Validate(layout, level);
            if (errors.Count > 0) throw new InvalidOperationException(string.Join(Environment.NewLine, errors));
        }

        private static void SetCoordinate(CellView cell, GridPosition position)
        {
            var serialized = new SerializedObject(cell);
            serialized.FindProperty("row").intValue = position.Row;
            serialized.FindProperty("column").intValue = position.Column;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            if (PrefabUtility.IsPartOfPrefabInstance(cell)) PrefabUtility.RecordPrefabInstancePropertyModifications(cell);
        }
    }
}
