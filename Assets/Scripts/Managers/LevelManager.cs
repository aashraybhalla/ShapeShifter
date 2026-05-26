using UnityEngine;
using System;
using System.Collections.Generic;
using Helper;
using Levels;
using Save_Load;

[Serializable]
public class LevelData
{
    [field: SerializeField] public SerializableGuid LevelId { get; set; }
    public string levelName;
    [field: SerializeField] public SerializableGuid WorldId { get; set; } // Reference to parent world

    [SerializeField] private bool isUnlocked;

    public bool IsUnlocked
    {
        get => isUnlocked;
        set => isUnlocked = value;
    }

    [SerializeField] private bool isCleared;

    public bool IsCleared
    {
        get => isCleared;
        set => isCleared = value;
    }

    public SceneGroup sceneGroup;

    public LevelData(string name, SerializableGuid world)
    {
        levelName = name;
        WorldId = world;
        IsUnlocked = false;
        IsCleared = false;
    }
}

[Serializable]
public class WorldData
{
    [field: SerializeField] public SerializableGuid WorldId { get; set; }
    public string worldName;

    public string worldDescription;
    public int worldOrder;
    public LevelData[] levels;
    [SerializeField] private bool isUnlocked;

    public bool IsUnlocked
    {
        get => isUnlocked;
        set
        {
            isUnlocked = value;
            if (value != true) return;
            if (levels is not { Length: > 0 }) return;
            LevelData level = levels[0];
            level.IsUnlocked = true;
            levels[0] = level;
        }
    }

    [SerializeField] private bool isCleared;

    public bool IsCleared
    {
        get => isCleared;
        set => isCleared = value;
    }


    public WorldData(World_SO worldData)
    {
        WorldId = worldData.WorldId;
        worldName = worldData.worldName;
        worldOrder = worldData.worldOrder;
        worldDescription = worldData.description;
        levels = new LevelData[worldData.levels.Length];
        for (int i = 0; i < worldData.levels.Length; i++)
        {
            levels[i] = worldData.levels[i];
        }

        IsUnlocked = false;
        IsCleared = false;
    }
}

[Serializable]
public class LevelProgressData : ISaveable
{
    [field: SerializeField] public SerializableGuid Id { get; set; }
    public LevelData currentLevel;
}


public class LevelManager : MonoBehaviour, IBind<LevelProgressData>
{
    [SerializeField] //TODO: For testing and visualization purposes only
    private List<WorldData> worlds = new List<WorldData>();

    [SerializeField] public List<World_SO> worldsData;

    [Header("Events")] [SerializeField] private GameEvent onGameCompleted;

    [Header("References")] [SerializeField]
    private BlackboardData blackboardData;

    [SerializeField] private CustomLogger logger;

    public int CurrentLevelOrder
    {
        get => blackboardData.GetValue<int>("CurrentLevelOrder");
        set => blackboardData.SetValue("CurrentLevelOrder", value);
    }

    public int CurrentWorldOrder
    {
        get => blackboardData.GetValue<int>("CurrentWorldOrder");
        set => blackboardData.SetValue("CurrentWorldOrder", value);
    }

    [field: SerializeField] public SerializableGuid DataId { get; set; } = SerializableGuid.NewGuid();
    [SerializeField] LevelProgressData data;

    protected void Awake()
    {
        References.InitializeBlackboardData(ref blackboardData);
        References.InitializeCustomLogger(ref logger);
        InitializeWorlds();
    }
#if UNITY_EDITOR
    [field: SerializeField] public bool IsHomeScreenLoaded { get; set; }
    private InputReader inputReader;

    private void Start()
    {
        if (!IsHomeScreenLoaded)
        {
            blackboardData.SetValue("CurrentGameState", GameState.Playing);
            blackboardData.SetValue("CurrentUIState", UIState.None);

            References.InitializeInputReader(ref inputReader);
            inputReader.SetGameplay();
            LoadLevel();
        }
        else
        {
            blackboardData.SetValue("CurrentGameState", GameState.NotPlaying);
        }
    }

    private void OnValidate()
    {
        References.InitializeBlackboardData(ref blackboardData);
        References.InitializeCustomLogger(ref logger);
    }
#endif
    private void InitializeWorlds()
    {
        if (worlds.Count > 0)
        {
            logger.Warning(LogCategories.Level, "Worlds already initialized");
            return;
        }

        if (worldsData == null || worldsData.Count == 0)
        {
            logger.Error(LogCategories.Level, "No worlds found");
            return;
        }

        // Initialize worlds with their prerequisites
        foreach (var worldData in worldsData)
        {
            WorldData world = new WorldData(worldData);
            worlds.Add(world);
        }
    }

    public void CompleteLevel()
    {
        CompleteLevel(CurrentLevelOrder, CurrentWorldOrder);
    }

    private void CompleteLevel(int levelOrder, int worldOrder)
    {
        LevelData levelData = worldsData[worldOrder].levels[levelOrder];

        // Update level data
        levelData.IsCleared = true;
        data.currentLevel = levelData;
        // Check if level is last level of the world
        if (levelOrder == worldsData[worldOrder].levels.Length - 1)
        {
            // worlds[worldOrder].IsCleared = true;
            worldsData[worldOrder].IsCleared = true;
            // Check if world is last world
            if (worldOrder == worldsData.Count - 1)
            {
                //Unload all scenes except UI and Bootstrapper using SceneLoader
                blackboardData.SetValue("IsGameComplete", true);
                onGameCompleted.Raise();
                logger.Info(LogCategories.Level, "Game Completed");
                return;
            }

            var nextWorld = worldsData[worldOrder + 1];
            nextWorld.IsUnlocked = true;
            //worldsData[worldOrder + 1].IsUnlocked = true;
            CurrentWorldOrder = worldOrder + 1;
            CurrentLevelOrder = 0;
            UnlockNextLevel(0, worldOrder + 1);
        }
        else
        {
            UnlockNextLevel(levelOrder + 1, worldOrder);
        }

        SaveLoadSystem.Instance.SaveGame();
        LoadLevel();
    }

    private void UnlockNextLevel(int levelOrder, int worldOrder)
    {
        if (levelOrder >= worldsData[worldOrder].levels.Length) return;

        LevelData levelData = worldsData[worldOrder].levels[levelOrder];
        levelData.IsUnlocked = true;
        data.currentLevel = levelData;
        CurrentLevelOrder = levelOrder;
        CurrentWorldOrder = worldOrder;
    }


    private async void LoadLevel()
    {
        try
        {
            await SceneLoader.Instance.LoadSceneGroup(worlds[CurrentWorldOrder].levels[CurrentLevelOrder]);
        }
        catch (Exception e)
        {
            Debug.LogException(e);
        }
    }


    // Get all levels in a specific world
    public LevelData[] GetWorldLevels(int worldOrder)
    {
        if (worldOrder >= worlds.Count)
        {
            Debug.LogError("World order out of range");
            return null;
        }

        return worldsData[worldOrder].levels;
    }

    public void Bind(LevelProgressData levelProgressData)
    {
        data = levelProgressData;
        data.Id = DataId;
        data.currentLevel = levelProgressData.currentLevel;
        if (data.currentLevel != null && blackboardData.GetValue<bool>("SaveFileExist"))
        {
            //Find current current world in worldData by matching worldId
            foreach (var world in worldsData)
            {
                if (world.WorldId == data.currentLevel.WorldId)
                {
                    CurrentWorldOrder = world.worldOrder;
                    break;
                }
            }

            foreach (var level in worldsData[CurrentWorldOrder].levels)
            {
                if (level.LevelId == data.currentLevel.LevelId)
                {
                    CurrentLevelOrder = Array.IndexOf(worldsData[CurrentWorldOrder].levels, level);
                    break;
                }
                
            }
            bool isGameComplete = worldsData[CurrentWorldOrder].IsCleared;
            blackboardData.SetValue("IsGameComplete", isGameComplete);
        }
        else
        {
            CurrentWorldOrder = 0;
            CurrentLevelOrder = 0;
            blackboardData.SetValue("IsGameComplete", false);
        }
    }

    private WorldData GetWorldData(SerializableGuid worldId)
    {
        return worlds.Find(world => world.WorldId == worldId);
    }

    public void NewGame()
    {
        //Reset all levels and worlds and apply to world_SO data
        foreach (var world in worldsData)
        {
            world.IsUnlocked = false;
            world.IsCleared = false;
            foreach (var level in world.levels)
            {
                level.IsUnlocked = false;
                level.IsCleared = false;
            }
        }

        worldsData[0].IsUnlocked = true;
        CurrentWorldOrder = 0;
        CurrentLevelOrder = 0;
        data.currentLevel = worldsData[0].levels[0];
        blackboardData.SetValue("IsGameComplete", false);
        SaveLoadSystem.Instance.SaveGame();
        LoadLevel();
    }

    public void ContinueGame()
    {
        LoadLevel();
    }

    //For Testing
    public void OnGameCompleted()
    {
        CurrentWorldOrder = worldsData.Count - 1;
        CurrentLevelOrder = worldsData[CurrentWorldOrder].levels.Length - 1;
        data.currentLevel = worldsData[CurrentWorldOrder].levels[CurrentLevelOrder];
        data.currentLevel.IsCleared = true;
        blackboardData.SetValue("IsGameComplete", true);
    }
}