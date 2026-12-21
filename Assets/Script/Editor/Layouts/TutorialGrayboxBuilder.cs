using System;
using System.Collections.Generic;
using System.Linq;
using Perfume.Core;
using Perfume.Data;
using Perfume.Presentation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Perfume.Editor
{
    /// <summary>只创建缺失的新灰盒资产，拒绝覆盖；临时对象全部放在独立预览场景中。</summary>
    public static class TutorialGrayboxBuilder
    {
        public const string DefinitionPath = "Assets/GameData/Levels/Chapter01/Level01.asset";
        public const string PrefabPath = "Assets/Prefab/Levels/Chapter01/Level01Layout.prefab";
        private const string ResourceFolder = "Assets/Prefab/Gameplay/Graybox";
        private const float CellSpacing = 1.2f;

        [MenuItem("Perfume/Layouts/Create Tutorial Graybox")]
        public static void CreateTutorialGraybox()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("请在EditMode创建灰盒。");
            if (AssetDatabase.LoadMainAssetAtPath(PrefabPath) != null || System.IO.File.Exists(PrefabPath))
                throw new InvalidOperationException("目标Prefab已存在；为保护手工摆放，本工具拒绝覆盖：" + PrefabPath);

            LevelDefinition definition = AssetDatabase.LoadAssetAtPath<LevelDefinition>(DefinitionPath);
            if (definition == null) throw new InvalidOperationException("未找到教学关配置：" + DefinitionPath);
            LevelData level = definition.ToLevelData(validateReferenceRoute: false);
            EnsureFolder("Assets/Prefab/Levels/Chapter01");
            EnsureFolder(ResourceFolder);
            Dictionary<string, Sprite> sprites = GetOrCreateSprites();
            Material material = GetOrCreateMaterial();
            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (font == null) throw new InvalidOperationException("灰盒标签缺少Unity内置字体。");

            Scene preview = EditorSceneManager.NewPreviewScene();
            try
            {
                var root = new GameObject("Level01Layout");
                SceneManager.MoveGameObjectToScene(root, preview);
                Child(root.transform, "BackgroundRoot");
                Transform board = Child(root.transform, "BoardRoot");
                Transform playerRoot = Child(root.transform, "PlayerRoot");
                Child(root.transform, "EffectsRoot");
                var layout = root.AddComponent<LevelLayoutView>();
                for (int row = 0; row < level.Rows; row++)
                    for (int column = 0; column < level.Columns; column++)
                    {
                        var position = new GridPosition(row, column);
                        if (!level.IsVoid(position)) BuildCell(board, position, level, sprites, material, font);
                    }
                Transform playerObject = Child(playerRoot, "Player");
                var player = playerObject.gameObject.AddComponent<PlayerView>();
                SpriteRenderer body = Image(playerObject, "Body", sprites["Arrow"], material,
                    Vector2.zero, new Vector2(.42f, .42f), 10);
                SetObject(player, "body", body);
                SetObject(layout, "definition", definition);
                SetObject(layout, "boardRoot", board);
                SetObject(layout, "player", player);
                layout.InitializeForPreview();
                GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath, out bool success);
                if (!success || prefab == null) throw new InvalidOperationException("Unity未能保存灰盒Prefab。");
                // 不调用SaveAssets/SaveScene，避免保存用户其他未提交的资产和当前脏场景。
                Debug.Log($"[Perfume Graybox] Created {PrefabPath}; level={level.Id}, " +
                    $"cells={layout.GetComponentsInChildren<CellView>(true).Length}, buckets={level.Buckets.Count}, " +
                    $"goals={level.Goals.Count}, stars={level.Stars.Count}. Current scene was not saved or edited.");
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(preview);
            }
        }

        private static void BuildCell(Transform board, GridPosition position, LevelData level,
            Dictionary<string, Sprite> sprites, Material material, Font font)
        {
            Transform root = Child(board, $"Cell_{position.Row}_{position.Column}");
            root.localPosition = new Vector3((position.Column - (level.Columns - 1) * .5f) * CellSpacing,
                ((level.Rows - 1) * .5f - position.Row) * CellSpacing, 0f);
            var cell = root.gameObject.AddComponent<CellView>();
            var serialized = new SerializedObject(cell);
            serialized.FindProperty("row").intValue = position.Row;
            serialized.FindProperty("column").intValue = position.Column;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            SetObject(cell, "playerAnchor", Child(root, "PlayerAnchor"));
            SetObject(cell, "ground", Image(root, "Ground", sprites["Square"], material, Vector2.zero, Vector2.one, 0));
            SetObject(cell, "paint", Image(root, "PaintOverlay", sprites["Square"], material, Vector2.zero, Vector2.one * .88f, 1));
            SetObject(cell, "bucket", Image(root, "Bucket", sprites["Square"], material, new Vector2(-.24f, 0f), Vector2.one * .25f, 5));
            SetObject(cell, "goal", Image(root, "Goal", sprites["Diamond"], material, Vector2.zero, Vector2.one * .7f, 3));
            SpriteRenderer star = Image(root, "Star", sprites["Star"], material,
                new Vector2(.28f, .13f), Vector2.one * .25f, 6);
            star.color = new Color(1f, .88f, .15f);
            SetObject(cell, "star", star);
            SetObject(cell, "coordinateLabel", Label(root, "CoordinateLabel", font, new Vector2(-.4f, .37f), TextAnchor.MiddleLeft));
            SetObject(cell, "bucketLabel", Label(root, "BucketLabel", font, new Vector2(0f, -.32f), TextAnchor.MiddleCenter));
            SetObject(cell, "goalLabel", Label(root, "GoalLabel", font, Vector2.zero, TextAnchor.MiddleCenter));
        }

        private static Transform Child(Transform parent, string name)
        {
            var child = new GameObject(name);
            // 先迁入同一个预览场景，再设父级，绝不在当前编辑场景遗留对象。
            SceneManager.MoveGameObjectToScene(child, parent.gameObject.scene);
            child.transform.SetParent(parent, false);
            return child.transform;
        }

        private static SpriteRenderer Image(Transform parent, string name, Sprite sprite, Material material,
            Vector2 position, Vector2 scale, int order)
        {
            Transform child = Child(parent, name);
            child.localPosition = position;
            child.localScale = new Vector3(scale.x, scale.y, 1f);
            var renderer = child.gameObject.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.sharedMaterial = material;
            renderer.sortingOrder = order;
            return renderer;
        }

        private static TextMesh Label(Transform parent, string name, Font font, Vector2 position, TextAnchor anchor)
        {
            Transform child = Child(parent, name);
            child.localPosition = position;
            var text = child.gameObject.AddComponent<TextMesh>();
            text.font = font;
            text.fontSize = 48;
            text.characterSize = .055f;
            text.anchor = anchor;
            text.color = Color.white;
            MeshRenderer renderer = child.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = font.material;
            renderer.sortingOrder = 7;
            return text;
        }

        private static void SetObject(UnityEngine.Object target, string property, UnityEngine.Object value)
        {
            var serialized = new SerializedObject(target);
            SerializedProperty field = serialized.FindProperty(property);
            if (field == null) throw new InvalidOperationException("字段不存在：" + property);
            field.objectReferenceValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            int separator = path.LastIndexOf('/');
            string parent = path.Substring(0, separator);
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, path.Substring(separator + 1));
        }

        private static Material GetOrCreateMaterial()
        {
            string path = ResourceFolder + "/GrayboxSprite.mat";
            Material existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing != null) return existing;
            if (System.IO.File.Exists(path)) throw new InvalidOperationException("资源路径已被其他类型占用：" + path);
            Shader shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
            if (shader == null) throw new InvalidOperationException("找不到当前URP2D的Sprite-Unlit Shader。");
            var material = new Material(shader) { name = "GrayboxSprite" };
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        private static Dictionary<string, Sprite> GetOrCreateSprites()
        {
            string path = ResourceFolder + "/GrayboxShapes.asset";
            if (System.IO.File.Exists(path))
            {
                var existing = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().ToDictionary(sprite => sprite.name);
                if (new[] { "Square", "Diamond", "Arrow", "Star" }.Any(name => !existing.ContainsKey(name)))
                    throw new InvalidOperationException("现有灰盒形状不完整，拒绝覆盖：" + path);
                return existing;
            }
            const int size = 32;
            var texture = new Texture2D(size * 4, size, TextureFormat.RGBA32, false)
            {
                name = "GrayboxShapes", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp
            };
            string[] names = { "Square", "Diamond", "Arrow", "Star" };
            for (int shape = 0; shape < names.Length; shape++)
                for (int y = 0; y < size; y++)
                    for (int x = 0; x < size; x++)
                    {
                        float px = (x + .5f) / size * 2f - 1f;
                        float py = (y + .5f) / size * 2f - 1f;
                        bool inside = shape == 0 || (shape == 1 && Mathf.Abs(px) + Mathf.Abs(py) < .95f) ||
                            (shape == 2 && ((py > 0f && Mathf.Abs(px) < 1f - py) || (py <= 0f && Mathf.Abs(px) < .28f))) ||
                            (shape == 3 && InsideStar(new Vector2(px, py)));
                        texture.SetPixel(shape * size + x, y, inside ? Color.white : Color.clear);
                    }
            texture.Apply();
            AssetDatabase.CreateAsset(texture, path);
            var result = new Dictionary<string, Sprite>();
            for (int i = 0; i < names.Length; i++)
            {
                Sprite sprite = Sprite.Create(texture, new Rect(i * size, 0, size, size), Vector2.one * .5f, size);
                sprite.name = names[i];
                AssetDatabase.AddObjectToAsset(sprite, texture);
                result.Add(names[i], sprite);
            }
            AssetDatabase.SaveAssetIfDirty(texture);
            return result;
        }

        private static bool InsideStar(Vector2 point)
        {
            bool inside = false;
            Vector2 previous = StarVertex(9);
            for (int i = 0; i < 10; i++)
            {
                Vector2 current = StarVertex(i);
                if ((current.y > point.y) != (previous.y > point.y) &&
                    point.x < (previous.x - current.x) * (point.y - current.y) / (previous.y - current.y) + current.x)
                    inside = !inside;
                previous = current;
            }
            return inside;
        }

        private static Vector2 StarVertex(int index)
        {
            float angle = (90f + index * 36f) * Mathf.Deg2Rad;
            float radius = index % 2 == 0 ? .95f : .42f;
            return new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;
        }
    }
}
