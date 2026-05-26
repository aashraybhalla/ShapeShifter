using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Helper;
using UnityEngine;
using UnityEngine.SceneManagement;


public class SceneGroupManager
{
    public event Action<string> OnSceneLoaded = delegate { };
    public event Action<string> OnSceneUnloaded = delegate { };
    public event Action<SceneGroup> OnSceneGroupLoaded = delegate { };

    private SceneGroup activeSceneGroup;

    public async Task LoadScenes(SceneGroup group, IProgress<float> progress, bool reloadDupScenes = false)
    {
        activeSceneGroup = group;
        List<string> loadedScenes = new List<string>();

        // Get list of currently loaded scenes before unloading
        int sceneCount = SceneManager.sceneCount;
        for (int i = 0; i < sceneCount; i++)
        {
            loadedScenes.Add(SceneManager.GetSceneAt(i).name);
        }

        // Unload only scenes that are not in the new group
        await UnloadScenes();

        // Prepare to load the new scenes
        int totalScenesToLoad = activeSceneGroup.scenes.Count;
        var operationGroup = new AsyncOperationGroup(totalScenesToLoad);

        for (int i = 0; i < totalScenesToLoad; i++)
        {
            var sceneData = group.scenes[i];
            if (!reloadDupScenes && loadedScenes.Contains(sceneData.Name) &&
                activeSceneGroup.scenes.Exists(s => s.Name == sceneData.Name))
            {
                continue; // Skip loading if already loaded
            }

            var operation = SceneManager.LoadSceneAsync(sceneData.reference.Path, LoadSceneMode.Additive);
            operationGroup.operations.Add(operation);
            OnSceneLoaded?.Invoke(sceneData.Name); // Trigger OnSceneLoaded for each loaded scene
        }

        // Monitor progress
        while (!operationGroup.IsDone)
        {
            progress?.Report(operationGroup.Progress);
            await Task.Delay(100);
        }

        // Set the active scene if valid
        Scene activeScene = SceneManager.GetSceneByName(activeSceneGroup.FindSceneNameByType(SceneType.ActiveScene));
        if (activeScene.IsValid())
        {
            SceneManager.SetActiveScene(activeScene);
        }

        OnSceneGroupLoaded?.Invoke(group); // Trigger OnSceneGroupLoaded event
    }

    private async Task UnloadScenes()
    {
        var scenesToUnload = new List<string>();
        var activeSceneName = SceneManager.GetActiveScene().name;

        int sceneCount = SceneManager.sceneCount;
        for (int i = 0; i < sceneCount; i++)
        {
            var sceneAt = SceneManager.GetSceneAt(i);
            if (!sceneAt.isLoaded) continue;

            var sceneName = sceneAt.name;
            if (sceneName.Equals(activeSceneName) || References.persistentScenes.Contains(sceneName) ||
                activeSceneGroup.scenes.Exists(s => s.Name == sceneName))
            {
                continue; // Skip unloading if it's the active scene, Bootstrapper,UI or part of the new group
            }

            scenesToUnload.Add(sceneName); // Add scenes to unload
        }

        var operationGroup = new AsyncOperationGroup(scenesToUnload.Count);
        foreach (var sceneName in scenesToUnload)
        {
            var operation = SceneManager.UnloadSceneAsync(sceneName);
            if (operation == null) continue;

            operationGroup.operations.Add(operation);
            OnSceneUnloaded?.Invoke(sceneName); // Trigger OnSceneUnloaded for each unloaded scene
        }

        // Wait until all scenes are unloaded
        while (!operationGroup.IsDone)
        {
            await Task.Delay(100);
        }

        // Optionally, unload unused assets from memory
        // await Resources.UnloadUnusedAssets();
    }

    public async Task UnloadNonPersistentScenes()
    {
        //Unload every scene except persistent scenes
        var scenesToUnload = new List<string>();

        var activeSceneName = SceneManager.GetActiveScene().name;
        int sceneCount = SceneManager.sceneCount;
        for (int i = 0; i < sceneCount; i++)
        {
            var sceneAt = SceneManager.GetSceneAt(i);
            if (!sceneAt.isLoaded) continue;

            var sceneName = sceneAt.name;
            if (sceneName.Equals(activeSceneName))
            {
                //Set the active scene to bootstrapper
                SceneManager.SetActiveScene(SceneManager.GetSceneByName("Bootstrapper"));
            }

            if (References.persistentScenes.Contains(sceneName))
            {
                continue; // Skip unloading if it's a persistent scene
            }

            scenesToUnload.Add(sceneName); // Add scenes to unload
        }

        var operationGroup = new AsyncOperationGroup(scenesToUnload.Count);
        foreach (var sceneName in scenesToUnload)
        {
            var operation = SceneManager.UnloadSceneAsync(sceneName);
            if (operation == null) continue;

            operationGroup.operations.Add(operation);
            OnSceneUnloaded?.Invoke(sceneName); // Trigger OnSceneUnloaded for each unloaded scene
        }

        // Wait until all scenes are unloaded
        while (!operationGroup.IsDone)
        {
            await Task.Delay(100);
        }

        // Optionally, unload unused assets from memory
        // await Resources.UnloadUnusedAssets();
    }
}

public readonly struct AsyncOperationGroup
{
    public readonly List<AsyncOperation> operations;

    public float Progress => operations.Count == 0 ? 0 : operations.Average(o => o.progress);
    public bool IsDone => operations.All(o => o.isDone);

    public AsyncOperationGroup(int initialCapacity)
    {
        operations = new List<AsyncOperation>(initialCapacity);
    }
}