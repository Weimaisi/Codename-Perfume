using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine.UIElements;

[CustomEditor(typeof(CellVisualConfig)), CanEditMultipleObjects]
public sealed class CellVisualConfigEditor : Editor
{
    public override VisualElement CreateInspectorGUI()
    {
        var root = new VisualElement();
        InspectorElement.FillDefaultInspector(root, serializedObject, this);
        foreach (var child in root.Children())
        {
            if (child is PropertyField field && field.bindingPath == nameof(CellVisualConfig.puzzle))
            {
                field.label = "提示物";
                break;
            }
        }
        return root;
    }
}
