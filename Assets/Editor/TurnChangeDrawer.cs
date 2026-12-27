using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

/// <summary>
/// TurnChangeの種類に合わせて、Inspectorに出す項目を切り替える。
/// </summary>
[CustomPropertyDrawer(typeof(TurnChange))]
internal sealed class TurnChangeDrawer : PropertyDrawer
{
    private static readonly float Spacing = EditorGUIUtility.standardVerticalSpacing;

    public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
    {
        var line = new Rect(position.x, position.y, position.width, EditorGUIUtility.singleLineHeight);
        property.isExpanded = EditorGUI.Foldout(line, property.isExpanded, Summary(property), true);
        if (!property.isExpanded) return;

        EditorGUI.indentLevel++;
        line.y += line.height + Spacing;
        foreach (string name in VisibleFields(property))
        {
            SerializedProperty field = property.FindPropertyRelative(name);
            line.height = EditorGUI.GetPropertyHeight(field, true);
            EditorGUI.PropertyField(line, field, true);
            line.y += line.height + Spacing;
        }
        EditorGUI.indentLevel--;
    }

    public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
    {
        float height = EditorGUIUtility.singleLineHeight;
        if (!property.isExpanded) return height;

        foreach (string name in VisibleFields(property))
            height += EditorGUI.GetPropertyHeight(property.FindPropertyRelative(name), true) + Spacing;
        return height;
    }

    internal static IEnumerable<string> VisibleFields(SerializedProperty property)
    {
        yield return nameof(TurnChange.type);
        yield return nameof(TurnChange.firstTurn);

        if (TypeOf(property) == TurnChange.Type.Message)
        {
            yield return nameof(TurnChange.message);
            yield break;
        }

        yield return nameof(TurnChange.active);
        if (!property.FindPropertyRelative(nameof(TurnChange.active)).boolValue) yield break;

        yield return nameof(TurnChange.position);
        yield return nameof(TurnChange.sprite);
        yield return nameof(TurnChange.fireOnCollision);
    }

    // 開かなくても流れが読めるようにする
    internal static string Summary(SerializedProperty property)
    {
        string head = $"{property.FindPropertyRelative(nameof(TurnChange.firstTurn)).intValue}〜 {TypeOf(property)}: ";
        if (TypeOf(property) == TurnChange.Type.Message)
        {
            string message = property.FindPropertyRelative(nameof(TurnChange.message)).stringValue;
            return head + (string.IsNullOrEmpty(message) ? "（なし）" : message);
        }

        if (!property.FindPropertyRelative(nameof(TurnChange.active)).boolValue) return head + "非表示";
        Vector2 position = property.FindPropertyRelative(nameof(TurnChange.position)).vector2Value;
        return head + $"表示 ({position.x:0.##}, {position.y:0.##})";
    }

    private static TurnChange.Type TypeOf(SerializedProperty property)
    {
        return (TurnChange.Type)property.FindPropertyRelative(nameof(TurnChange.type)).enumValueIndex;
    }
}
