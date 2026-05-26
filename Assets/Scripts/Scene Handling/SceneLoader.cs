using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Helper;
using UnityEngine;

public class SceneLoader : PersistentSingleton<SceneLoader>
{
    [SerializeField] Canvas loadingCanvas;
    [SerializeField] Camera loadingCamera;

    [SerializeField] private SceneGroup currentLevelLoaded;

    [Header("Game Events")] [SerializeField]
    private GameEvent onLevelLoaded;

    [Header("References")] [SerializeField]
    private CustomLogger logger;

    float targetProgress;
    bool isLoading;
    public readonly SceneGroupManager manager = new SceneGroupManager();

    protected override void Awake()
    {
        base.Awake();
        References.InitializeCustomLogger(ref logger);
        manager.OnSceneLoaded += sceneName => logger.Info(LogCategories.SceneLoading, $"Scene loaded: {sceneName}");
        manager.OnSceneUnloaded += sceneName => logger.Info(LogCategories.SceneLoading, $"Scene unloaded: {sceneName}");
        manager.OnSceneGroupLoaded += sceneGroup =>
        {
            logger.Info(LogCategories.SceneLoading, $"SceneGroup loaded: {sceneGroup.groupName}");
            onLevelLoaded.Raise();
        };
    }


    public async void LoadMainMenu()
    {
        EnableLoadingCanvas(true);
        await manager.UnloadNonPersistentScenes();
        EnableLoadingCanvas(false);
    }


    public async Task LoadSceneGroup(LevelData levelData)
    {
        SceneGroup sceneGroup = levelData.sceneGroup;
        if (sceneGroup == null)
        {
            Debug.LogError("SceneGroup is null");
            return;
        }

        await LoadSceneGroupInternal(sceneGroup);
    }

    private async Task LoadSceneGroupInternal(SceneGroup sceneGroup)
    {
        targetProgress = 1f;
        LoadingProgress progress = new LoadingProgress();
        progress.Progressed += target => targetProgress = Mathf.Max(targetProgress, target);

        EnableLoadingCanvas(true);
        await manager.LoadScenes(sceneGroup, progress);
        EnableLoadingCanvas(false);
    }

    private void EnableLoadingCanvas(bool enable = true)
    {
        isLoading = enable;
        loadingCanvas.gameObject.SetActive(enable);
        loadingCamera.gameObject.SetActive(enable);
    }
#if UNITY_EDITOR
    private void OnValidate()
    {
        References.InitializeCustomLogger(ref logger);
    }
#endif
}

public class LoadingProgress : IProgress<float>
{
    public event Action<float> Progressed;

    const float ratio = 1f;

    public void Report(float value)
    {
        Progressed?.Invoke(value / ratio);
    }
}