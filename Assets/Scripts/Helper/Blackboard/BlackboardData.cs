using System;
using System.Collections.Generic;
using Helper;
using UnityEngine;

[CreateAssetMenu(fileName = "BlackboardData", menuName = "Game/BlackboardData", order = 0)]
public class BlackboardData : ScriptableObject
{
    [Serializable]
    public class BlackboardEntry
    {
        public string key;
        public BlackboardValueType type;
        public string stringValue;
        public float floatValue;
        public int intValue;
        public bool boolValue;
        public Vector3 vector3Value;
        public int enumValue; // Store enum as int
        public string enumTypeName; // Store full type name of the enum

        // For change detection
        public object GetCurrentValue()
        {
            return type switch
            {
                BlackboardValueType.String => stringValue,
                BlackboardValueType.Float => floatValue,
                BlackboardValueType.Integer => intValue,
                BlackboardValueType.Boolean => boolValue,
                BlackboardValueType.Vector3 => vector3Value,
                BlackboardValueType.Enum => enumValue,
                _ => null
            };
        }
    }

    public enum BlackboardValueType
    {
        String,
        Float,
        Integer,
        Boolean,
        Vector3,
        Enum
    }

    public List<BlackboardEntry> entries = new List<BlackboardEntry>();
    public event Action<string, object> OnValueChanged;

    private Dictionary<string, object> previousValues = new Dictionary<string, object>();

    // Dictionary to hold key-specific change listeners
    private Dictionary<string, Action<object>> keySpecificListeners = new();
    [SerializeField] private bool suppressOnValidate = false;

    private CustomLogger logger;

    private void Awake()
    {
        References.InitializeCustomLogger(ref logger);
    }

    private void OnEnable()
    {
        // Initialize the previous values for change detection
        previousValues.Clear();
        foreach (var entry in entries)
        {
            previousValues[entry.key] = entry.GetCurrentValue();
        }
    }

#if UNITY_EDITOR
    private void OnValidate()
    {
        References.InitializeCustomLogger(ref logger);
        if (suppressOnValidate) return; // Skip if suppressed

        foreach (var entry in entries)
        {
            var currentValue = entry.GetCurrentValue();

            if (!previousValues.TryGetValue(entry.key, out var oldValue) || !Equals(oldValue, currentValue))
            {
                OnValueChanged?.Invoke(entry.key, currentValue);
                InvokeKeySpecificListeners(entry.key, currentValue);

                logger.Verbose(LogCategories.Blackboard,
                    $"Blackboard: {entry.key} changed to {currentValue} from inspector");


                previousValues[entry.key] = currentValue;
            }
        }
    }
#endif


    // Generic set method with enum support
    public void SetValue<T>(string key, T value)
    {
        suppressOnValidate = true; // Suppress OnValidate during this operation
        BlackboardEntry entry = entries.Find(e => e.key == key);

        if (entry == null)
        {
            logger.Error(LogCategories.Blackboard,
                $"Key '{key}' does not exist in the Blackboard. Operation aborted.");
            suppressOnValidate = false;
            return;
        }

        // Determine type and set value
        switch (value)
        {
            case string strVal:
                entry.type = BlackboardValueType.String;
                entry.stringValue = strVal;
                break;
            case float floatVal:
                entry.type = BlackboardValueType.Float;
                entry.floatValue = floatVal;
                break;
            case int intVal:
                entry.type = BlackboardValueType.Integer;
                entry.intValue = intVal;
                break;
            case bool boolVal:
                entry.type = BlackboardValueType.Boolean;
                entry.boolValue = boolVal;
                break;
            case Vector3 vector3Val:
                entry.type = BlackboardValueType.Vector3;
                entry.vector3Value = vector3Val;
                break;
            case Enum enumVal:
                entry.type = BlackboardValueType.Enum;
                entry.enumValue = Convert.ToInt32(enumVal);
                // Only set enumTypeName if it is different from the existing one
                var assemblyQualifiedName = enumVal.GetType().AssemblyQualifiedName;
                entry.enumTypeName = ExtractTypeName(assemblyQualifiedName);
                break;
            default:
                logger.Error(LogCategories.Blackboard,
                    $"Unsupported type for key {key}: {value.GetType()}");
                suppressOnValidate = false; // Ensure the flag is reset
                return;
        }

        // Trigger value changed event
        OnValueChanged?.Invoke(key, value);
        InvokeKeySpecificListeners(key, value);

        logger.Verbose(LogCategories.Blackboard,
            $"Blackboard: Set {key} = {value}");

        suppressOnValidate = false; // Reset suppression after operation
    }

    // Generic get method with enum support
    public T GetValue<T>(string key, T defaultValue = default)
    {
        BlackboardEntry entry = entries.Find(e => e.key == key);

        if (entry == null)
        {
            logger.Error(LogCategories.Blackboard,
                $"Key '{key}' does not exist in the Blackboard. Returning default value.");


            return defaultValue;
        }

        // Ensure the requested type matches the stored type
        object value = entry.type switch
        {
            BlackboardValueType.String => entry.stringValue,
            BlackboardValueType.Float => entry.floatValue,
            BlackboardValueType.Integer => entry.intValue,
            BlackboardValueType.Boolean => entry.boolValue,
            BlackboardValueType.Vector3 => entry.vector3Value,
            BlackboardValueType.Enum => GetEnumValue(entry),
            _ => throw new ArgumentException($"<color=cyan>Blackboard:</color> Unsupported type for key {key}")
        };

        // Validate type compatibility
        if (value is T typedValue)
        {
            return typedValue;
        }

        logger.Error(LogCategories.Blackboard,
            $"<color=cyan>Blackboard:</color> Type mismatch for key {key}. Expected {typeof(T)}, Got {value?.GetType()}");

        return defaultValue;
    }

// Helper method to get enum name from value
    public static string GetEnumName(string enumTypeName, int value)
    {
        Type enumType = Type.GetType(enumTypeName);
        if (enumType == null)
        {
            Debug.LogError($"Could not find enum type: {enumTypeName}");
            return value.ToString();
        }

        try
        {
            string trimName = Enum.GetName(enumType, value) ?? value.ToString();
            return trimName;
        }
        catch
        {
            Debug.LogError(
                $"<color=cyan>Blackboard:</color> Error converting value {value} to enum name for type {enumTypeName}");
            return value.ToString();
        }
    }

    // Helper method to extract just the type name
    private string ExtractTypeName(string assemblyQualifiedName)
    {
        if (string.IsNullOrEmpty(assemblyQualifiedName))
            return string.Empty;

        // Split the assembly qualified name and return the first part (type name)
        return assemblyQualifiedName.Split(',')[0].Trim();
    }

    // Helper method to convert stored enum value
    private object GetEnumValue(BlackboardEntry entry)
    {
        if (string.IsNullOrEmpty(entry.enumTypeName))
        {
            logger.Error(LogCategories.Blackboard,
                $"Enum type name is missing for key {entry.key}");
            return null;
        }

        logger.Verbose(LogCategories.Blackboard,
            $"Blackboard: Resolved enum type: {entry.enumTypeName}");


        // Get the Type from the type name
        Type enumType = Type.GetType(entry.enumTypeName);
        if (enumType == null || !enumType.IsEnum)
        {
            logger.Error(LogCategories.Blackboard,
                $"Invalid enum type for key {entry.key}: {entry.enumTypeName}");
            return null;
        }

        logger.Verbose(LogCategories.Blackboard,
            $"Blackboard: Enum value for key '{entry.key}' is: {entry.enumValue}");


        // Convert stored int value back to the enum
        try
        {
            var enumValue = Enum.ToObject(enumType, entry.enumValue);

            logger.Verbose(LogCategories.Blackboard,
                $"Blackboard: Enum value for key '{entry.key}' is: {enumValue}");

            return enumValue;
        }
        catch (Exception e)
        {
            logger.Error(LogCategories.Blackboard,
                $"Error converting enum value for key {entry.key}: {e.Message}");
            return null;
        }
    }


    // Check if key exists
    public bool HasKey(string key)
    {
        return entries.Exists(e => e.key == key);
    }

    // Remove a key
    public void RemoveKey(string key)
    {
        int removedCount = entries.RemoveAll(e => e.key == key);

        if (removedCount > 0)
        {
            OnValueChanged?.Invoke(key, null);
            logger.Verbose(LogCategories.Blackboard,
                $"Blackboard: Removed key '{key}'");
        }
        else
        {
            logger.Error(LogCategories.Blackboard,
                $"Key '{key}' does not exist in the Blackboard. Operation aborted.");
        }
    }

    // Clear all entries
    public void Clear()
    {
        entries.Clear();
        logger.Verbose(LogCategories.Blackboard,
            "Blackboard: Cleared all entries");
    }

    // Debugging method to print all current entries
    public void PrintAllEntries()
    {
        logger.Verbose(LogCategories.Blackboard,
            "Blackboard: All entries");
        foreach (var entry in entries)
        {
            string value = entry.type switch
            {
                BlackboardValueType.String => entry.stringValue,
                BlackboardValueType.Float => entry.floatValue.ToString(),
                BlackboardValueType.Integer => entry.intValue.ToString(),
                BlackboardValueType.Boolean => entry.boolValue.ToString(),
                BlackboardValueType.Vector3 => entry.vector3Value.ToString(),
                BlackboardValueType.Enum => GetEnumName(entry.enumTypeName, entry.enumValue),
                _ => "Unknown"
            };
            logger.Verbose(LogCategories.Blackboard,
                $"Key: {entry.key}, Type: {entry.type}, Value: {value}");
        }
    }

    // Add a key-specific listener
    public void AddKeyListener(string key, Action<object> listener)
    {
        if (!keySpecificListeners.ContainsKey(key))
        {
            keySpecificListeners[key] = listener;
        }
        else
        {
            keySpecificListeners[key] += listener;
        }
    }

    // Remove a key-specific listener
    public void RemoveKeyListener(string key, Action<object> listener)
    {
        if (keySpecificListeners.ContainsKey(key))
        {
            keySpecificListeners[key] -= listener;

            if (keySpecificListeners[key] == null)
            {
                keySpecificListeners.Remove(key);
            }
        }
    }

    private void InvokeKeySpecificListeners(string key, object value)
    {
        if (keySpecificListeners.TryGetValue(key, out var listener) && listener != null)
        {
            listener.Invoke(value);
        }
    }


    public void AddEntryIfNotPresent<T>(string key, T value)
    {
        BlackboardEntry entry = entries.Find(e => e.key == key);

        if (entry != null)
        {
            logger.Warning(LogCategories.Blackboard,
                $"Key '{key}' already exists in the Blackboard. Operation aborted.");
            return;
        }

        //Add new entry to the list
        BlackboardEntry newEntry = new BlackboardEntry
        {
            key = key
        };
        // Determine type and set value
        switch (value)
        {
            case string strVal:
                newEntry.type = BlackboardValueType.String;
                newEntry.stringValue = strVal;
                break;
            case float floatVal:
                newEntry.type = BlackboardValueType.Float;
                newEntry.floatValue = floatVal;
                break;
            case int intVal:
                newEntry.type = BlackboardValueType.Integer;
                newEntry.intValue = intVal;
                break;
            case bool boolVal:
                newEntry.type = BlackboardValueType.Boolean;
                newEntry.boolValue = boolVal;
                break;
            case Vector3 vector3Val:
                newEntry.type = BlackboardValueType.Vector3;
                newEntry.vector3Value = vector3Val;
                break;
            case Enum enumVal:
                newEntry.type = BlackboardValueType.Enum;
                newEntry.enumValue = Convert.ToInt32(enumVal);
                var assemblyQualifiedName = enumVal.GetType().AssemblyQualifiedName;
                newEntry.enumTypeName = ExtractTypeName(assemblyQualifiedName);
                break;
            default:
                logger.Error(LogCategories.Blackboard,
                    $"Unsupported type for key {key}: {value.GetType()}");
                return;
        }

        //Dont add a duplicate entry
        if (entries.Contains(newEntry))
        {
            logger.Warning(LogCategories.Blackboard,
                $"Key '{key}' already exists in the Blackboard. Operation aborted.");

            return;
        }

        entries.Add(newEntry);
        logger.Verbose(LogCategories.Blackboard,
            $"Blackboard: Added new key '{key}' with value {value}");
    }
}