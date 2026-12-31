using System.Collections.Generic;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

public sealed partial class ArtConfigWindow
{
    private static readonly string[] Colors = { "无色", "红色", "黄色", "橙色", "蓝色", "紫色", "绿色", "棕色" };
    private readonly Dictionary<string, int> arraySizes = new Dictionary<string, int>();

    private static string ColorName(int color) =>
        color >= 0 && color < Colors.Length ? Colors[color] : "未知颜色";

    private void Reference(VisualElement parent, string key, string label, string hint, bool prefab = false)
    {
        var input = new ObjectField { objectType = prefab ? typeof(GameObject) : typeof(Sprite), allowSceneObjects = false };
        var row = Field(parent, key, label, null, hint,
            input, p => p.objectReferenceValue, (p, obj) =>
            {
                if (obj == null || (AssetDatabase.Contains(obj) && input.objectType.IsInstanceOfType(obj) &&
                    (!prefab || PrefabUtility.IsPartOfPrefabAsset(obj)))) p.objectReferenceValue = obj;
            });
        var ping = new Button(() => Ping(input.value)) { text = "定位" };
        ping.AddToClassList("unit");
        row.Add(ping);
        sync += () => ping.SetEnabled(input.value != null);
    }

    private void Item(VisualElement group, string key, string title, string effect)
    {
        var item = Group(key, title, group);
        Reference(item, key + ".sprite", "图片", "选择" + title + "显示的图片");
        Reference(item, key + ".effect", effect, effect == "完成特效" ? "完成目标时播放的特效" :
            effect == "拾取特效" ? "拾取时播放的特效" : "为这个地块指定特效", true);
        Number(item, key + ".scale", "缩放倍率", "倍", "调整图片大小", .01f);
        Position(item, key + ".offset", "位置偏移", "左右或上下移动图片");
    }

    private void Visuals()
    {
        if (Index == 1)
        {
            Nodes();
            return;
        }
        var paint = Group("paint", "染色地面");
        var buckets = Group("buckets", "颜料桶");
        var grounds = Group("grounds", "拾取后地面");
        var targets = Group("targets", "目标");
        foreach (var color in new[] { InkColor.Red, InkColor.Yellow, InkColor.Blue, InkColor.Orange,
                     InkColor.Purple, InkColor.Green, InkColor.Brown })
        {
            string key = color.ToString().ToLowerInvariant();
            string title = ColorName((int)color);
            var group = Group(key, title, paint);
            Reference(group, key + ".ground", "普通地面", "染色后的普通地面");
            Reference(group, key + ".cornerGround", "圆角地面", "染色后在拐角显示的地面图");
            Reference(group, key + ".growth", "生长图片", "地面染色后长出的图案");
            Reference(group, key + ".paintEffect", "染色特效", "地面染色时播放的特效", true);
            if (color == InkColor.Red || color == InkColor.Yellow || color == InkColor.Blue)
            {
                Item(buckets, key + "Ink", title + "颜料桶", "拾取特效");
                Ground(grounds, key + "Ground", title);
            }
            else if (color != InkColor.Brown)
                Item(targets, key + "Target", title + "目标", "完成特效");
        }
        var special = Group("special", "特殊地块");
        Item(special, "puzzle", "提示物", "拾取特效");
        Item(special, "npc", "NPC", "特效");
        Item(special, "wall", "墙体", "特效");
    }

    private void Ground(VisualElement parent, string key, string title)
    {
        var ground = Group(key, title + "颜料桶", parent);
        Reference(ground, key + ".solid", "固定地面", "没有过渡图时显示的地面图");
        var transitions = data.FindProperty(key + ".transitions");
        arraySizes[transitions.propertyPath] = transitions.arraySize;
        for (int i = 0; i < transitions.arraySize; i++)
        {
            var entry = transitions.GetArrayElementAtIndex(i);
            string path = entry.propertyPath;
            var group = Group(path, "", ground);
            sync += () => group.text = "来源 · " + ColorName(data.FindProperty(path + ".source").intValue);
            Reference(group, path + ".fromLeft", "从左进入", "从左侧进入时的地面图");
            Reference(group, path + ".fromRight", "从右进入", "从右侧进入时的地面图");
            Reference(group, path + ".fromTop", "从上进入", "从上方进入时的地面图");
            Reference(group, path + ".fromBottom", "从下进入", "从下方进入时的地面图");
        }
    }

    private void Nodes()
    {
        var styles = Group("styles", "节点素材");
        foreach (var color in new[] { InkColor.Orange, InkColor.Purple, InkColor.Green })
        {
            string key = color.ToString().ToLowerInvariant();
            var group = Group(key, ColorName((int)color), styles);
            Reference(group, key + ".dark", "暗心", "未点亮的节点");
            Reference(group, key + ".bright", "亮心", "达成目标后显示");
            Reference(group, key + ".frame", "旋转框", "点亮时旋转的外框");
        }
        var rings = data.FindProperty("rings");
        arraySizes[rings.propertyPath] = rings.arraySize;
        var parent = Group("rings", "环底图与排列");
        for (int i = 0; i < rings.arraySize; i++)
        {
            string key = rings.GetArrayElementAtIndex(i).propertyPath;
            var group = Group(key, "组合 " + (i + 1), parent);
            Reference(group, key + ".ringSprite", "环底图", "对应此颜色组合的节点环");
            Order(group, key + ".nodeOrder");
        }
    }

    private void Order(VisualElement group, string key)
    {
        arraySizes[key] = data.FindProperty(key).arraySize;
        var colors = new List<int>();
        var order = new ListView(colors, 26, () => new Label(),
            (item, i) => ((Label)item).text = "  ≡     " + ColorName(colors[i]))
        {
            name = key, reorderable = true, selectionType = SelectionType.Single,
            tooltip = "拖动调整节点的上下顺序"
        };
        group.Add(new Label("节点顺序 · 拖动调整上下位置"));
        group.Add(order);
        var owner = data;
        order.itemIndexChanged += (from, to) =>
        {
            if (owner != data || !Editable) return;
            owner.UpdateIfRequiredOrScript();
            var array = owner.FindProperty(key);
            if (array.arraySize == colors.Count) array.MoveArrayElement(from, to);
            Commit();
        };
        sync += () =>
        {
            var array = data.FindProperty(key);
            colors.Clear();
            for (int i = 0; i < array.arraySize; i++) colors.Add(array.GetArrayElementAtIndex(i).intValue);
            order.style.height = colors.Count * 26;
            order.RefreshItems();
        };
    }
}
