using System.Collections.Generic;
using System.Linq;
using Helper;
using Levels;
using Managers;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;


[CustomEditor(typeof(World_SO))]
public class World_SOEditor : Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();

        World_SO worldData = (World_SO)target;

        if (!EditorApplication.isPlaying)
        {
            if (worldData.levels != null)
            {
                if (GUILayout.Button("Load HomeScreen"))
                {
                    EditorSceneManager.OpenScene("Assets/Scenes/Bootstrapper.unity", OpenSceneMode.Single);
                    EditorSceneManager.OpenScene("Assets/Scenes/UI.unity", OpenSceneMode.Additive);
                    LevelManager levelManager = FindObjectOfType<LevelManager>();
                    if (levelManager != null)
                    {
                        levelManager.IsHomeScreenLoaded = true;
                    }

                }
                for (int i = 0; i < worldData.levels.Length; i++)
                {
                    SceneGroup group = worldData.levels[i].sceneGroup;
                    if (GUILayout.Button("Load " + (group.groupName ?? $"Scene Group {i + 1}")))
                    {
                        LoadSceneGroup(worldData, i);
                        LevelManager levelManager = FindObjectOfType<LevelManager>();
                        if (levelManager != null)
                        {
                            levelManager.CurrentLevelOrder = i ;
                            levelManager.CurrentWorldOrder = worldData.worldOrder;
                            levelManager.IsHomeScreenLoaded = false;
                        }
                    }
                }
            }
        }
    }

    static void LoadSceneGroup(World_SO worldData, int index)
    {
        // Create a set of scenes in the target group to be loaded
        var targetSceneNames = new HashSet<string>();
        foreach (var sceneData in worldData.levels[index].sceneGroup.scenes)
        {
            targetSceneNames.Add(sceneData.Name);
        }

        // Create a set to track names of currently loaded scenes
        var loadedSceneNames = new HashSet<string>();
        for (int i = 0; i < EditorSceneManager.sceneCount; i++)
        {
            var scene = EditorSceneManager.GetSceneAt(i);

            if (scene.isLoaded)
            {
                loadedSceneNames.Add(scene.name);

                // Close scenes that are not in the target group and aren't "Bootstrapper"
                if (!References.persistentScenes.Contains(scene.name) && !targetSceneNames.Contains(scene.name))
                {
                    // Debug.Log($"Closing scene: {scene.name}");
                    EditorSceneManager.CloseScene(scene, true);
                }
            }
        }

        // Open only the scenes in the specified scene group that aren�t already loaded
        foreach (var sceneData in worldData.levels[index].sceneGroup.scenes)
        {
            //if loaded scenes does not contain the Bootstrapper and UI scene, load them first
            if (!loadedSceneNames.Contains("Bootstrapper"))
            {
                //  Debug.Log("Loading Bootstrapper");
                EditorSceneManager.OpenScene("Assets/Scenes/Bootstrapper.unity", OpenSceneMode.Additive);
            }
            if (!loadedSceneNames.Contains("UI"))
            {
                //  Debug.Log("Loading UI");
                EditorSceneManager.OpenScene("Assets/Scenes/UI.unity", OpenSceneMode.Additive);
            }
            if (!loadedSceneNames.Contains(sceneData.Name))
            {
                //Debug.Log($"Loading scene: {sceneData.Name}");
                EditorSceneManager.OpenScene(sceneData.reference.Path, OpenSceneMode.Additive);
            }
            else
            {
                Debug.Log($"Scene {sceneData.Name} is already loaded; skipping.");
            }
        }

        Debug.Log($"Loaded Scene Group {index} from {worldData.name}");
    }
}
