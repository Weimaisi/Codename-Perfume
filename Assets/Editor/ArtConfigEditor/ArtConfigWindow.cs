using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

public sealed partial class ArtConfigWindow : EditorWindow
{
    private const string Folder = "Assets/Editor/ArtConfigEditor/";
    private const string Data = "Assets/GameData/ArtConfig/";
    private static readonly string[] Pages = { "美术资源", "布局参数", "动画参数", "视觉效果" };
    private static readonly Type[] Types = { typeof(CellVisualConfig), typeof(NodeRingVisualConfig),
        typeof(GameplayLayoutConfig), typeof(GameplayAnimationConfig), typeof(GameplayEffectConfig) };

    private string prefix;
    private int page;
    private int Index => page == 0 ? kind.index : page + 1;
    private string TargetKey => prefix + Types[Index].Name;
    private DropdownField kind, asset;
    private Button save, locate;
    private Label path, notice, status, scope;
    private ScrollView fields;
    private SerializedObject data;
    private string error;
    private Action sync;
    private bool Editable => data != null && data.targetObject != null && !EditorApplication.isPlayingOrWillChangePlaymode;

    [MenuItem("Tools/美术配置编辑器")]
    private static void Open()
    {
        var window = GetWindow<ArtConfigWindow>("美术配置编辑器");
        window.minSize = new Vector2(580, 390);
        window.Show();
    }

    public void CreateGUI()
    {
        prefix = "Perfume.Art." + Application.dataPath + ".";
        var root = rootVisualElement;
        root.Clear();
        AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(Folder + "ArtConfigWindow.uxml").CloneTree(root);
        root.styleSheets.Add(AssetDatabase.LoadAssetAtPath<StyleSheet>(Folder + "ArtConfigWindow.uss"));
        kind = root.Q<DropdownField>("kind");
        asset = root.Q<DropdownField>("asset");
        path = root.Q<Label>("path");
        scope = root.Q<Label>("scope");
        notice = root.Q<Label>("notice");
        status = root.Q<Label>("status");
        fields = root.Q<ScrollView>("fields");
        locate = root.Q<Button>("locate");
        save = root.Q<Button>("save");
        locate.clicked += () => Ping(data.targetObject);
        save.clicked += Save;
        kind.choices = new List<string> { "地块", "节点环" };
        kind.index = Mathf.Clamp(EditorPrefs.GetInt(prefix + "Kind"), 0, 1);
        kind.RegisterValueChangedCallback(_ =>
        {
            EditorPrefs.SetInt(prefix + "Kind", kind.index);
            Reload();
        });
        asset.RegisterValueChangedCallback(evt => Bind(evt.newValue));
        for (int i = 0; i < Pages.Length; i++)
        {
            int index = i;
            root.Q("nav").Add(new Button(() => SelectPage(index)) { text = Pages[i] });
        }
        SelectPage(Mathf.Clamp(EditorPrefs.GetInt(prefix + "Page"), 0, Pages.Length - 1));
    }

    private void OnEnable()
    {
        EditorApplication.playModeStateChanged += ModeChanged;
        Undo.undoRedoPerformed += Sync;
    }

    private void OnDisable()
    {
        EditorApplication.playModeStateChanged -= ModeChanged;
        Undo.undoRedoPerformed -= Sync;
        Release();
    }

    private void ModeChanged(PlayModeStateChange state)
    {
        if (fields == null) return;
        if (state == PlayModeStateChange.EnteredEditMode) Reload();
        else UpdateStatus();
    }

    private void OnProjectChange()
    {
        if (fields != null && !EditorApplication.isPlayingOrWillChangePlaymode) Reload();
    }

    private void SelectPage(int index)
    {
        page = index;
        EditorPrefs.SetInt(prefix + "Page", page);
        var nav = rootVisualElement.Q("nav");
        for (int i = 0; i < Pages.Length; i++) nav[i].EnableInClassList("selected", page == i);
        kind.style.display = page == 0 ? DisplayStyle.Flex : DisplayStyle.None;
        scope.text = "影响范围    " + (page != 0 ? "所有章节共用" :
            Index == 0 ? "引用此配置的关卡" : "引用此配置的节点环");
        Reload();
    }

    private static int Choose(string[] guids, string previous) =>
        guids.Length == 1 ? 0 : Array.IndexOf(guids, previous);

    private void Reload()
    {
        string folder = Data + (Index == 0 ? "CellVisual" : Index == 1 ? "NodeRingVisual" : "Global");
        Type type = Types[Index];
        string previous = EditorPrefs.GetString(TargetKey);
        string[] guids = AssetDatabase.IsValidFolder(folder)
            ? AssetDatabase.FindAssets("t:" + type.Name, new[] { folder })
                .Where(id => AssetDatabase.GetMainAssetTypeAtPath(AssetDatabase.GUIDToAssetPath(id)) == type)
                .OrderBy(AssetDatabase.GUIDToAssetPath).ToArray()
            : Array.Empty<string>();
        int selected = Choose(guids, previous);
        bool invalid = previous.Length > 0 && !guids.Contains(previous);
        if (invalid) EditorPrefs.DeleteKey(TargetKey);
        asset.choices = guids.Select(AssetDatabase.GUIDToAssetPath).ToList();
        asset.formatSelectedValueCallback = p => string.IsNullOrEmpty(p) ? "请选择配置" : Path.GetFileName(p);
        asset.SetValueWithoutNotify(selected < 0 ? null : asset.choices[selected]);
        asset.SetEnabled(guids.Length > 0);
        Bind(asset.value);
        if (invalid) Warn("上次配置已失效或类型不符。 " + notice.text);
    }

    private void Warn(string message)
    {
        notice.text = message;
        notice.style.display = string.IsNullOrEmpty(message) ? DisplayStyle.None : DisplayStyle.Flex;
    }

    private void Release()
    {
        // 先结束原控件的输入，再断开回调和序列化对象。
        (rootVisualElement.focusController?.focusedElement as VisualElement)?.Blur();
        sync = null;
        arraySizes.Clear();
        fields?.Clear();
        data?.Dispose();
        data = null;
    }

    private void Bind(string selected)
    {
        Release();
        error = null;
        var target = !string.IsNullOrEmpty(selected) && asset.choices.Contains(selected)
            ? AssetDatabase.LoadMainAssetAtPath(selected) : null;
        if (target == null || target.GetType() != Types[Index])
        {
            path.text = Types[Index].Name;
            Warn(asset.choices.Count == 0 ? "未找到此类型的配置，请检查配置目录。" : "请根据完整路径选择配置。");
        }
        else
        {
            Warn("");
            path.text = selected;
            EditorPrefs.SetString(TargetKey, AssetDatabase.AssetPathToGUID(selected));
            data = new SerializedObject(target);
            if (page == 0) Visuals();
            else Parameters();
            sync?.Invoke();
        }
        fields.scrollOffset = Vector2.zero;
        UpdateStatus();
    }

    private static void Ping(Object obj)
    {
        if (obj == null) return;
        Selection.activeObject = obj;
        EditorGUIUtility.PingObject(obj);
    }

    private void OnInspectorUpdate()
    {
        if (fields == null) return;
        if (data != null && data.targetObject == null) Reload();
        else if (data != null && data.UpdateIfRequiredOrScript()) RefreshFields();
        UpdateStatus();
    }

    private void Sync()
    {
        if (data == null || data.targetObject == null) return;
        data.Update();
        RefreshFields();
        UpdateStatus();
    }

    private void RefreshFields()
    {
        // Inspector 可增删组合。结构变化后，原数组下标对应的控件不再可靠。
        foreach (var entry in arraySizes)
        {
            if (data.FindProperty(entry.Key)?.arraySize == entry.Value) continue;
            Bind(path.text);
            return;
        }
        sync?.Invoke();
    }

    private void UpdateStatus()
    {
        bool valid = data != null && data.targetObject != null;
        bool dirty = valid && EditorUtility.IsDirty(data.targetObject);
        if (!dirty) error = null;
        locate.SetEnabled(valid);
        fields.SetEnabled(Editable);
        save.SetEnabled(Editable && dirty);
        status.text = EditorApplication.isPlayingOrWillChangePlaymode ? "运行模式 · 只读" :
            !valid ? "未选择配置" : error ?? (dirty ? "当前配置已修改" : "当前配置已保存");
    }

    private void Save()
    {
        if (!Editable) return;
        (rootVisualElement.focusController.focusedElement as VisualElement)?.Blur();
        var target = data.targetObject;
        try
        {
            AssetDatabase.SaveAssetIfDirty(target);
            error = EditorUtility.IsDirty(target) ? "保存失败，请检查文件权限。" : null;
        }
        catch (Exception ex)
        {
            EditorUtility.SetDirty(target);
            error = "保存失败 · " + ex.Message;
        }
        UpdateStatus();
    }
}
