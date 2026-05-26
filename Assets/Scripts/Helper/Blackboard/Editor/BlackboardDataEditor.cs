using UnityEngine;
using UnityEditor;
using System;
using System.Linq;
using System.Reflection;
using System.Collections.Generic;

[CustomEditor(typeof(BlackboardData))]
public class BlackboardDataEditor : Editor
{
    private SerializedProperty entriesProperty;
    private SerializedProperty debugLoggingProperty;

    // Cache of enum types
    private static Dictionary<string, Type> enumTypeCache;

    private void OnEnable()
    {
        entriesProperty = serializedObject.FindProperty("entries");
        if (entriesProperty == null)
        {
            Debug.Log("Entries not found");
            return;
        }

        debugLoggingProperty = serializedObject.FindProperty("enableDebugLogging");

        // More robust enum type caching with extensive error handling
        if (enumTypeCache == null)
        {
            try
            {
                enumTypeCache = new Dictionary<string, Type>();

                foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
                {
                    try
                    {
                        var enumTypes = assembly.GetTypes()
                            .Where(type =>
                                type.IsEnum &&
                                type.IsPublic &&
                                !type.FullName.StartsWith("System.") &&
                                !type.IsNested);

                        foreach (var enumType in enumTypes)
                        {
                            if (!enumTypeCache.ContainsKey(enumType.FullName))
                            {
                                enumTypeCache[enumType.FullName] = enumType;
                            }
                        }
                    }
                    catch (Exception assemblyEx)
                    {
                        Debug.LogWarning(
                            $"Could not load types from assembly {assembly.FullName}: {assemblyEx.Message}");
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.LogError($"Error caching enum types: {ex.Message}");
                enumTypeCache = new Dictionary<string, Type>();
            }
        }
    }

    public override void OnInspectorGUI()
    {
        serializedObject.Update();

        // Debug logging toggle
        //EditorGUILayout.PropertyField(debugLoggingProperty, new GUIContent("Enable Debug Logging"));

        // Access and draw the private `suppressOnValidate` field
        SerializedProperty suppressOnValidateProperty = serializedObject.FindProperty("suppressOnValidate");
        if (suppressOnValidateProperty != null)
        {
            EditorGUILayout.PropertyField(suppressOnValidateProperty, new GUIContent("Suppress OnValidate"));
        }
        else
        {
            EditorGUILayout.HelpBox("Could not find 'suppressOnValidate' property. Ensure it is serialized.",
                MessageType.Warning);
        }

        EditorGUILayout.Space();

        // Entries list
        EditorGUILayout.LabelField("Blackboard Entries", EditorStyles.boldLabel);

        // Add entry button
        if (GUILayout.Button("Add New Entry"))
        {
            AddNewEntry();
        }

        EditorGUILayout.Space();


        // Draw existing entries
        for (int i = 0; i < entriesProperty.arraySize; i++)
        {
            SerializedProperty entryProperty = entriesProperty.GetArrayElementAtIndex(i);
            DrawEntry(entryProperty, i);
        }

        // Apply changes
        serializedObject.ApplyModifiedProperties();
    }

    private void AddNewEntry()
    {
        entriesProperty.arraySize++;
        SerializedProperty newEntryProperty = entriesProperty.GetArrayElementAtIndex(entriesProperty.arraySize - 1);

        // Reset new entry
        newEntryProperty.FindPropertyRelative("key").stringValue = "New Entry";
        newEntryProperty.FindPropertyRelative("type").enumValueIndex = 0;
    }

    private void DrawEntry(SerializedProperty entryProperty, int index)
    {
        EditorGUILayout.BeginVertical(EditorStyles.helpBox);

        EditorGUILayout.BeginHorizontal();

        // Key field
        SerializedProperty keyProperty = entryProperty.FindPropertyRelative("key");
        keyProperty.stringValue = EditorGUILayout.TextField("Key", keyProperty.stringValue);

        // Remove entry button
        if (GUILayout.Button("X", GUILayout.Width(30)))
        {
            entriesProperty.DeleteArrayElementAtIndex(index);
            return;
        }

        EditorGUILayout.EndHorizontal();

        // Type dropdown
        SerializedProperty typeProperty = entryProperty.FindPropertyRelative("type");
        typeProperty.enumValueIndex = EditorGUILayout.Popup("Type",
            typeProperty.enumValueIndex,
            typeProperty.enumDisplayNames);

        // Draw appropriate input field based on type
        switch ((BlackboardData.BlackboardValueType)typeProperty.enumValueIndex)
        {
            case BlackboardData.BlackboardValueType.String:
                DrawStringField(entryProperty);
                break;
            case BlackboardData.BlackboardValueType.Float:
                DrawFloatField(entryProperty);
                break;
            case BlackboardData.BlackboardValueType.Integer:
                DrawIntField(entryProperty);
                break;
            case BlackboardData.BlackboardValueType.Boolean:
                DrawBoolField(entryProperty);
                break;
            case BlackboardData.BlackboardValueType.Vector3:
                DrawVector3Field(entryProperty);
                break;
            case BlackboardData.BlackboardValueType.Enum:
                DrawEnumField(entryProperty);
                break;
        }

        EditorGUILayout.EndVertical();
        EditorGUILayout.Space();
    }

    private void DrawStringField(SerializedProperty entryProperty)
    {
        SerializedProperty valueProperty = entryProperty.FindPropertyRelative("stringValue");
        valueProperty.stringValue = EditorGUILayout.TextField("Value", valueProperty.stringValue);
    }

    private void DrawFloatField(SerializedProperty entryProperty)
    {
        SerializedProperty valueProperty = entryProperty.FindPropertyRelative("floatValue");
        valueProperty.floatValue = EditorGUILayout.FloatField("Value", valueProperty.floatValue);
    }

    private void DrawIntField(SerializedProperty entryProperty)
    {
        SerializedProperty valueProperty = entryProperty.FindPropertyRelative("intValue");
        valueProperty.intValue = EditorGUILayout.IntField("Value", valueProperty.intValue);
    }

    private void DrawBoolField(SerializedProperty entryProperty)
    {
        SerializedProperty valueProperty = entryProperty.FindPropertyRelative("boolValue");
        valueProperty.boolValue = EditorGUILayout.Toggle("Value", valueProperty.boolValue);
    }

    private void DrawVector3Field(SerializedProperty entryProperty)
    {
        SerializedProperty valueProperty = entryProperty.FindPropertyRelative("vector3Value");
        valueProperty.vector3Value = EditorGUILayout.Vector3Field("Value", valueProperty.vector3Value);
    }

    private static readonly Dictionary<string, Type> allowedEnumTypes = new Dictionary<string, Type>
    {
        { nameof(GameState), typeof(GameState) },
        { nameof(UIState), typeof(UIState) },
        { nameof(ShapeType), typeof(ShapeType) }
    };

   private void DrawEnumField(SerializedProperty entryProperty)
{
    SerializedProperty typeProperty = entryProperty.FindPropertyRelative("type");
    SerializedProperty typeNameProperty = entryProperty.FindPropertyRelative("enumTypeName");
    SerializedProperty valueProperty = entryProperty.FindPropertyRelative("enumValue");

    // Ensure the type is preserved as Enum
    typeProperty.enumValueIndex = (int)BlackboardData.BlackboardValueType.Enum;

    // Validate allowed enums
    if (allowedEnumTypes == null || allowedEnumTypes.Count == 0)
    {
        EditorGUILayout.HelpBox("No allowed enum types found.", MessageType.Warning);
        return;
    }

    // Extract just the type name, removing assembly information
    string currentTypeName = ExtractTypeName(typeNameProperty.stringValue);

    // Prepare enum type names for display
    string[] enumTypeNames = allowedEnumTypes.Keys.ToArray();

    // Find or default to the first enum type
    int currentTypeIndex = Array.IndexOf(enumTypeNames, currentTypeName);
    if (currentTypeIndex == -1) currentTypeIndex = 0;

    // Enum type selection
    EditorGUILayout.BeginHorizontal();
    EditorGUILayout.LabelField("Enum Type", GUILayout.Width(EditorGUIUtility.labelWidth));
    int newTypeIndex = EditorGUILayout.Popup(currentTypeIndex, enumTypeNames);
    EditorGUILayout.EndHorizontal();

    // Get the selected enum type name
    string selectedEnumTypeName = enumTypeNames[newTypeIndex];

    // Only update if a different type is selected
    if (selectedEnumTypeName != currentTypeName)
    {
        // Get the full assembly-qualified name
        Type enumType = allowedEnumTypes[selectedEnumTypeName];
        typeNameProperty.stringValue = enumType.AssemblyQualifiedName;

        // Reset value to first enum value of new type
        Array initialEnumValues = Enum.GetValues(enumType);
        valueProperty.intValue = Convert.ToInt32(initialEnumValues.GetValue(0));
    }

    // Get the current enum type
    Type currentEnumType = allowedEnumTypes[selectedEnumTypeName];

    // Retrieve enum names and current values
    string[] enumNames;
    Array currentEnumValues;
    try
    {
        enumNames = Enum.GetNames(currentEnumType);
        currentEnumValues = Enum.GetValues(currentEnumType);
    }
    catch
    {
        EditorGUILayout.HelpBox("Error retrieving enum names or values.", MessageType.Error);
        return;
    }

    // Find the current enum value index
    int currentEnumIndex = Array.IndexOf(currentEnumValues, Enum.ToObject(currentEnumType, valueProperty.intValue));
    if (currentEnumIndex == -1) currentEnumIndex = 0;

    // Enum value selection
    EditorGUILayout.BeginHorizontal();
    EditorGUILayout.LabelField("Value", GUILayout.Width(EditorGUIUtility.labelWidth));
    currentEnumIndex = EditorGUILayout.Popup(currentEnumIndex, enumNames);
    EditorGUILayout.EndHorizontal();

    // Update value property with the selected enum
    try
    {
        // Ensure the enum value is correctly set for the selected enum type
        valueProperty.intValue = Convert.ToInt32(currentEnumValues.GetValue(currentEnumIndex));
    }
    catch
    {
        EditorGUILayout.HelpBox("Error updating enum value.", MessageType.Error);
    }

    // Explicitly set and preserve the Enum type
    typeProperty.enumValueIndex = (int)BlackboardData.BlackboardValueType.Enum;
}

// Helper method to extract just the type name
private string ExtractTypeName(string assemblyQualifiedName)
{
    if (string.IsNullOrEmpty(assemblyQualifiedName))
        return string.Empty;

    // Split the assembly qualified name and return the first part (type name)
    return assemblyQualifiedName.Split(',')[0].Trim();
}
}