#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using Helper;
using Levels;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

public class GameManagerEditor : EditorWindow
{
    private World_SO[] worlds;
    private GameEvent[] gameEvents;
    private BlackboardData[] blackboards;
    private Vector2 worldScrollPosition;
    private Vector2 eventScrollPosition;
    private Vector2 blackboardScrollPosition;
    private int selectedTab = 0; // 0 = World Editor, 1 = Event Trigger, 2 = Blackboard Data
    private BlackboardData selectedBlackboard;

    [MenuItem("Tools/Game Manager")]
    public static void ShowWindow()
    {
        GetWindow<GameManagerEditor>("Game Manager");
    }

    private void OnEnable()
    {
        // Load all World_SO and GameEvent objects
        worlds = AssetDatabase.FindAssets("t:World_SO")
            .Select(guid => AssetDatabase.LoadAssetAtPath<World_SO>(AssetDatabase.GUIDToAssetPath(guid)))
            .ToArray();

        gameEvents = AssetDatabase.FindAssets("t:GameEvent")
            .Select(guid => AssetDatabase.LoadAssetAtPath<GameEvent>(AssetDatabase.GUIDToAssetPath(guid)))
            .ToArray();

        blackboards = AssetDatabase.FindAssets("t:BlackboardData")
            .Select(guid => AssetDatabase.LoadAssetAtPath<BlackboardData>(AssetDatabase.GUIDToAssetPath(guid)))
            .ToArray();
        
    }

    private void OnGUI()
    {
        // Tabs for Worlds, Events, and Blackboard Data
        EditorGUILayout.Space();
        selectedTab = GUILayout.Toolbar(selectedTab, new[] { "World Editor", "Event Trigger", "Blackboard Data" });

        EditorGUILayout.Space();

        // Draw the selected tab's content
        switch (selectedTab)
        {
            case 0:
                DrawWorldEditor();
                break;
            case 1:
                DrawEventTrigger();
                break;
            case 2:
                DrawBlackboardData();
                break;
        }
    }

    private void DrawWorldEditor()
    {
        GUILayout.Space(10);
        EditorGUILayout.BeginHorizontal();
        // Flexible space before the button to center it
        GUILayout.FlexibleSpace();

        // Create a GUIStyle with center alignment
        GUIStyle centeredStyle = new GUIStyle(EditorStyles.boldLabel)
        {
            alignment = TextAnchor.MiddleCenter
        };

        // Center the label with GUILayout.Label and set the style
        EditorGUILayout.LabelField("World Editor", centeredStyle);

        // Flexible space after the button to ensure centering
        GUILayout.FlexibleSpace();
        EditorGUILayout.EndHorizontal();
        GUILayout.Space(20);
        EditorGUILayout.BeginHorizontal();

        // Flexible space before the button to center it
        GUILayout.FlexibleSpace();
        if (GUILayout.Button("Load HomeScreen", GUILayout.Width(130)))
        {
            LoadHomeScreen();
        }

        // Flexible space after the button to ensure centering
        GUILayout.FlexibleSpace();

        EditorGUILayout.EndHorizontal();
        if (worlds == null || worlds.Length == 0)
        {
            EditorGUILayout.HelpBox("No World_SO objects found in the project.", MessageType.Info);
            return;
        }

        worldScrollPosition = EditorGUILayout.BeginScrollView(worldScrollPosition);

        foreach (var world in worlds)
        {
            EditorGUILayout.BeginVertical("box");

            // Display "World Name: Actual Name" format
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField("World Name:", GUILayout.Width(147));
            if (GUILayout.Button(world.worldName, EditorStyles.linkLabel))
            {
                SelectAssetInProject(world);
            }

            EditorGUILayout.EndHorizontal();

            EditorGUILayout.LabelField("Description:", world.description);
            EditorGUILayout.LabelField("Order:", world.worldOrder.ToString());

            if (world.levels != null && world.levels.Length > 0)
            {
                EditorGUILayout.LabelField("Levels:", EditorStyles.boldLabel);

                for (int i = 0; i < world.levels.Length; i++)
                {
                    var level = world.levels[i];
                    EditorGUILayout.BeginHorizontal();

                    // Flexible space before the button to center it
                    GUILayout.FlexibleSpace();
                    if (GUILayout.Button($"Load {level.levelName}", GUILayout.Width(100)))
                    {
                        LoadSceneGroup(world, i);
                        LevelManager levelManager = FindObjectOfType<LevelManager>();
                        if (levelManager != null)
                        {
                            levelManager.CurrentLevelOrder = i ;
                            levelManager.CurrentWorldOrder = world.worldOrder;
                            levelManager.IsHomeScreenLoaded = false;
                        }
                    }

                    // Flexible space after the button to ensure centering
                    GUILayout.FlexibleSpace();

                    EditorGUILayout.EndHorizontal();
                }
            }
            else
            {
                EditorGUILayout.HelpBox("No levels found for this world.", MessageType.None);
            }

            EditorGUILayout.EndVertical();
            EditorGUILayout.Space();
        }

        EditorGUILayout.EndScrollView();

        if (GUILayout.Button("Refresh Worlds"))
        {
            OnEnable(); // Refresh the list
        }
    }

    private void DrawEventTrigger()
    {
        GUILayout.Space(10);
        EditorGUILayout.BeginHorizontal();
        // Flexible space before the button to center it
        GUILayout.FlexibleSpace();

        // Create a GUIStyle with center alignment
        GUIStyle centeredStyle = new GUIStyle(EditorStyles.boldLabel)
        {
            alignment = TextAnchor.MiddleCenter
        };

        EditorGUILayout.LabelField("Event Trigger", centeredStyle);
        // Flexible space after the button to ensure centering
        GUILayout.FlexibleSpace();
        EditorGUILayout.EndHorizontal();
        GUILayout.Space(20);
        if (gameEvents == null || gameEvents.Length == 0)
        {
            EditorGUILayout.HelpBox("No GameEvent objects found in the project.", MessageType.Info);
            return;
        }


        eventScrollPosition = EditorGUILayout.BeginScrollView(eventScrollPosition);
        EditorGUILayout.BeginVertical("box");
        foreach (var gameEvent in gameEvents)
        {
            EditorGUILayout.Space(10);
            EditorGUILayout.BeginHorizontal();

            // Display event name as clickable link
            if (GUILayout.Button(gameEvent.name, EditorStyles.linkLabel, GUILayout.ExpandWidth(true)))
            {
                SelectAssetInProject(gameEvent);
            }

            // Fixed-size "Raise Event" button anchored to the right
            if (GUILayout.Button("Raise Event", GUILayout.Width(100)))
            {
                gameEvent.Raise();
                Debug.Log($"Event {gameEvent.name} raised.");
            }

            GUILayout.Space(10); // Adds 5 pixels after the button
            EditorGUILayout.EndHorizontal();
            EditorGUILayout.Space(10);
        }

        EditorGUILayout.EndVertical();
        EditorGUILayout.EndScrollView();

        if (GUILayout.Button("Refresh Events"))
        {
            OnEnable(); // Refresh the list
        }
    }

    private void DrawBlackboardData()
    {
        GUILayout.Space(10);

        // Centered title
        EditorGUILayout.BeginHorizontal();
        GUILayout.FlexibleSpace();
        GUIStyle centeredStyle = new GUIStyle(EditorStyles.boldLabel)
        {
            alignment = TextAnchor.MiddleCenter
        };
        EditorGUILayout.LabelField("Blackboard Data", centeredStyle);
        GUILayout.FlexibleSpace();
        EditorGUILayout.EndHorizontal();
        GUILayout.Space(20);

        if (blackboards == null || blackboards.Length == 0)
        {
            EditorGUILayout.HelpBox("No BlackboardData objects found in the project.", MessageType.Info);
            return;
        }
        blackboardScrollPosition = EditorGUILayout.BeginScrollView(blackboardScrollPosition);

        foreach (var blackboard in blackboards)
        {
            EditorGUILayout.BeginVertical("box");

            // Blackboard name as a clickable link
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField("Blackboard Name:", GUILayout.Width(120));
            if (GUILayout.Button(blackboard.name, EditorStyles.linkLabel))
            {
                SelectAssetInProject(blackboard);
                selectedBlackboard = blackboard;
            }

            EditorGUILayout.EndHorizontal();

            // Show entries if selected
            if (blackboard != null)
            {
                
                blackboard.OnValueChanged += (key, value) =>
                {
                    this.Repaint();
                    //Debug.Log($"Blackboard value changed: {key} = {value}");
                };
                EditorGUILayout.BeginHorizontal();
                DrawBlackboardValueField();
                EditorGUILayout.EndHorizontal();
            }

            EditorGUILayout.EndVertical();
            EditorGUILayout.Space();
        }

        EditorGUILayout.EndScrollView();

        if (GUILayout.Button("Refresh Blackboards"))
        {
            OnEnable(); // Refresh the list
        }
    }

    private void DrawBlackboardValueField()
    {
        GUILayout.Space(10);

        if (blackboards == null || blackboards.Length == 0)
        {
            EditorGUILayout.HelpBox("No BlackboardData objects found in the project.", MessageType.Warning);
            return;
        }

        foreach (var blackboard in blackboards)
        {
            GUILayout.Space(10);
            EditorGUILayout.BeginVertical("box");
            // EditorGUILayout.LabelField($"Blackboard: {blackboard.name}", EditorStyles.boldLabel);

            if (blackboard.entries != null && blackboard.entries.Count > 0)
            {
                foreach (var entry in blackboard.entries)
                {
                    EditorGUILayout.BeginVertical("box");

                    EditorGUILayout.BeginHorizontal();
                    EditorGUILayout.LabelField("Key:", GUILayout.Width(200)); // Fixed label width
                    EditorGUILayout.LabelField(entry.key, GUILayout.ExpandWidth(true)); // Expand width for the value
                    EditorGUILayout.EndHorizontal();
                    GUILayout.Space(5);
                    EditorGUILayout.BeginHorizontal();
                    switch (entry.type)
                    {
                        case BlackboardData.BlackboardValueType.String:
                            EditorGUILayout.LabelField("Value (String):", GUILayout.Width(200));
                            EditorGUILayout.LabelField(entry.stringValue, GUILayout.ExpandWidth(true));
                            break;
                        case BlackboardData.BlackboardValueType.Float:
                            EditorGUILayout.LabelField("Value (Float):", GUILayout.Width(200));

                            EditorGUILayout.LabelField(entry.floatValue.ToString(), GUILayout.ExpandWidth(true));
                            break;
                        case BlackboardData.BlackboardValueType.Integer:
                            EditorGUILayout.LabelField("Value (Integer):", GUILayout.Width(200));
                            EditorGUILayout.LabelField(entry.intValue.ToString(), GUILayout.ExpandWidth(true));
                            break;
                        case BlackboardData.BlackboardValueType.Boolean:
                            EditorGUILayout.LabelField("Value (Boolean):", GUILayout.Width(200));
                            EditorGUILayout.LabelField(entry.boolValue.ToString(), GUILayout.ExpandWidth(true));
                            break;
                        case BlackboardData.BlackboardValueType.Vector3:
                            EditorGUILayout.LabelField("Value (Vector3):", GUILayout.Width(200));

                            EditorGUILayout.LabelField(entry.vector3Value.ToString(), GUILayout.ExpandWidth(true));
                            break;
                        case BlackboardData.BlackboardValueType.Enum:
                            EditorGUILayout.LabelField($"Value (Enum - {entry.enumTypeName}):", GUILayout.Width(200));
//                            Debug.Log(entry.enumTypeName);
                            EditorGUILayout.LabelField(BlackboardData.GetEnumName(entry.enumTypeName, entry.enumValue), GUILayout.ExpandWidth(true));
                            break;
                        default:
                            EditorGUILayout.LabelField("Value:", "Unknown type", GUILayout.Width(200));
                            break;
                    }

                    EditorGUILayout.EndHorizontal();
                    EditorGUILayout.EndVertical();
                }
            }
            else
            {
                EditorGUILayout.HelpBox("No entries found in this BlackboardData.", MessageType.Info);
            }

            GUILayout.Space(10);
            EditorGUILayout.EndVertical();
            EditorGUILayout.Space();
        }
    }
    private void LoadHomeScreen()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Bootstrapper.unity", OpenSceneMode.Single);
        EditorSceneManager.OpenScene("Assets/Scenes/UI.unity", OpenSceneMode.Additive);

        var levelManager = FindObjectOfType<LevelManager>();
        if (levelManager != null)
        {
            levelManager.IsHomeScreenLoaded = true;
        }

        Debug.Log("HomeScreen loaded successfully.");
    }

    private static void LoadSceneGroup(World_SO worldData, int index)
    {
        var targetSceneNames = new HashSet<string>();
        foreach (var sceneData in worldData.levels[index].sceneGroup.scenes)
        {
            targetSceneNames.Add(sceneData.Name);
        }

        var loadedSceneNames = new HashSet<string>();
        for (int i = 0; i < EditorSceneManager.sceneCount; i++)
        {
            var scene = EditorSceneManager.GetSceneAt(i);

            if (scene.isLoaded)
            {
                loadedSceneNames.Add(scene.name);

                if (!References.persistentScenes.Contains(scene.name) && !targetSceneNames.Contains(scene.name))
                {
                    EditorSceneManager.CloseScene(scene, true);
                }
            }
        }

        foreach (var sceneData in worldData.levels[index].sceneGroup.scenes)
        {
            if (!loadedSceneNames.Contains("Bootstrapper"))
            {
                EditorSceneManager.OpenScene("Assets/Scenes/Bootstrapper.unity", OpenSceneMode.Additive);
            }

            if (!loadedSceneNames.Contains("UI"))
            {
                EditorSceneManager.OpenScene("Assets/Scenes/UI.unity", OpenSceneMode.Additive);
            }

            if (!loadedSceneNames.Contains(sceneData.Name))
            {
                EditorSceneManager.OpenScene(sceneData.reference.Path, OpenSceneMode.Additive);
            }
        }

        Debug.Log($"Loaded Scene Group {index} from {worldData.name}");
    }

    private void SelectAssetInProject(Object asset)
    {
        Selection.activeObject = asset; // Select the object in the Inspector
        EditorGUIUtility.PingObject(asset); // Highlight the object in the Project window
    }
}
#endif