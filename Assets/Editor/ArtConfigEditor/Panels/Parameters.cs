using System;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

public sealed partial class ArtConfigWindow
{
    private Foldout Group(string id, string title, VisualElement parent = null)
    {
        string key = TargetKey + "." + id;
        var group = new Foldout { text = title, value = EditorPrefs.GetBool(key, parent == null) };
        group.RegisterValueChangedCallback(evt =>
        {
            if (evt.target == group) EditorPrefs.SetBool(key, evt.newValue);
        });
        (parent ?? fields).Add(group);
        return group;
    }

    private void Commit()
    {
        data.ApplyModifiedProperties();
        error = null;
        sync?.Invoke();
        UpdateStatus();
    }

    // 只在用户输入时写入。Inspector、Undo 和百分比显示刷新均不回写。
    private VisualElement Field<T>(VisualElement parent, string key, string title, string unit, string hint,
        BaseField<T> input, Func<SerializedProperty, T> get, Action<SerializedProperty, T> set)
    {
        var row = new VisualElement();
        row.AddToClassList("line");
        row.tooltip = hint;
        var caption = new Label(title + "  ⓘ");
        caption.AddToClassList("caption");
        row.Add(caption);
        input.name = key;
        input.AddToClassList("expand");
        row.Add(input);
        if (unit != null)
        {
            var label = new Label(unit);
            label.AddToClassList("unit");
            row.Add(label);
        }
        parent.Add(row);
        var owner = data;
        sync += () => input.SetValueWithoutNotify(get(owner.FindProperty(key)));
        input.RegisterValueChangedCallback(evt =>
        {
            if (data != owner || !Editable) return;
            owner.UpdateIfRequiredOrScript();
            set(owner.FindProperty(key), evt.newValue);
            Commit();
        });
        return row;
    }

    private static float Limit(float value, float min, float max) =>
        float.IsNaN(value) || float.IsInfinity(value) ? min : Mathf.Clamp(value, min, max);

    private void Number(VisualElement group, string key, string label, string unit, string hint,
        float min = 0, float max = float.MaxValue)
    {
        float factor = unit == "%" ? 100f : 1f;
        Field(group, key, label, unit, hint, new FloatField(),
            p => p.floatValue * factor, (p, value) => p.floatValue = Limit(value, min, max) / factor);
    }

    private void Position(VisualElement group, string key, string title, string hint, string unit = "局部单位") =>
        Field(group, key, title, unit, hint, new Vector2Field(),
            p => p.vector2Value, (p, v) => p.vector2Value = v);

    private void Parameters()
    {
        if (page == 1)
        {
            var board = Group("board", "棋盘");
            Number(board, "board.maxScale", "最大缩放", "倍", "棋盘最多能放多大", .01f);
            Number(board, "board.padding", "棋盘留白", "世界单位", "棋盘四周留多少空白");
            var ink = Group("ink", "颜料条（三色共用）");
            Number(ink, "ink.stepWidth", "每步宽度", "UI 单位", "每一步颜料占多宽", 1);
            Number(ink, "ink.minWidth", "最小宽度", "UI 单位", "颜料条最短有多宽", 1);
            Number(ink, "ink.maxWidth", "最大宽度", "UI 单位", "颜料条最长有多宽", 1);
            var warning = new Label("最大宽度小于最小宽度，运行时将按最小宽度显示。");
            warning.AddToClassList("warning");
            ink.Add(warning);
            sync += () => warning.style.display = data.FindProperty("ink.minWidth").floatValue >
                data.FindProperty("ink.maxWidth").floatValue ? DisplayStyle.Flex : DisplayStyle.None;
            Number(ink, "ink.leftPadding", "左侧留白", "UI 单位", "颜料条左边留多少空白");
            Number(ink, "ink.rightPadding", "右侧留白", "UI 单位", "右边给图标留多少空间");
            var ring = Group("nodeRing", "节点环");
            Position(ring, "nodeRing.referencePosition", "参考位置", "移动整个节点环", "世界单位");
            Number(ring, "nodeRing.referenceScale", "参考缩放", "倍", "调整整个节点环的大小", .01f);
            Number(ring, "nodeRing.strokeWidth", "描边宽度", "UI 单位", "调整节点离环外缘的距离");
            Number(ring, "nodeRing.angleStep", "角度间隔", "度", "调整相邻节点的间距", 0, 90);
        }
        else if (page == 2)
        {
            var growth = Group("growth", "地块生长");
            Number(growth, "growth.growthDuration", "生长时长", "秒", "图案从出现到长大需要多久");
            Field(growth, "growth.growthCurve", "生长曲线", null, "调整图案长大的快慢变化",
                new CurveField(), p => p.animationCurveValue, (p, v) => p.animationCurveValue = v);
            var ink = Group("ink", "颜料条");
            Number(ink, "ink.transitionDuration", "填充过渡时长", "秒", "颜料增减时，色条变化需要多久");
            Number(ink, "ink.pulseDuration", "数字脉冲时长", "秒", "步数数字放大再缩回需要多久");
            Number(ink, "ink.pulseScale", "数字脉冲倍率", "倍", "步数数字跳动时放多大", 1);
            Number(ink, "ink.rowMoveDuration", "行移动时长", "秒", "颜料条换行需要多久");
            var ring = Group("nodeRing", "节点环");
            Number(ring, "nodeRing.entranceDuration", "节点入场时长", "秒", "节点滑入需要多久", .01f);
            Number(ring, "nodeRing.lightDuration", "节点点亮时长", "秒", "节点点亮动画持续多久", .01f);
            Number(ring, "nodeRing.punchScale", "弹跳倍率", "倍", "节点点亮时放多大", 1);
            var end = Group("complete", "结算（不受暂停影响）");
            Number(end, "complete.winDelay", "通关后延迟", "秒", "通关后等多久开始显示结算背景");
            Number(end, "complete.fadeDuration", "背景淡入时长", "秒", "结算背景逐渐显现需要多久", .01f);
            Number(end, "complete.contentDelay", "内容延迟", "秒", "背景开始出现后，等多久显示结算内容");
            Number(end, "complete.progressStart", "进度起点", "秒", "结算内容出现后，等多久开始填充进度");
            Number(end, "complete.riseDuration", "进度放大时长", "秒", "进度图案放大需要多久", .01f);
            Number(end, "complete.fallDuration", "进度回落时长", "秒", "进度图案缩回原大小需要多久", .01f);
            Number(end, "complete.peakScale", "进度峰值倍率", "倍", "进度图案最多放大多少倍", 1);
        }
        else
        {
            var end = Group("complete", "结算背景");
            Number(end, "complete.blurStrength", "模糊强度", "范围 0–3", "调整结算背景的模糊程度", 0, 3);
            Number(end, "complete.darkness", "背景暗度", "%", "调整结算背景有多暗", 0, 100);
            Number(Group("cell", "地块特效"), "cell.effectLifetime", "特效存活时间", "秒",
                "地块特效最多保留多久", .01f);
        }
    }
}
