using System;
using System.Collections.Generic;
using System.Linq;
using Helper;
using UnityEngine;
using UnityEngine.Serialization;

[Serializable]
public class GameData
{
    public string name;
    public LevelProgressData levelProgressData;

    public GameData(string name)
    {
        this.name = name;
        levelProgressData = new LevelProgressData();
    }
}

public interface ISaveable
{
    SerializableGuid Id { get; set; }
}

public interface IBind<in TData> where TData : ISaveable
{
    SerializableGuid DataId { get; set; }
    void Bind(TData levelProgressData);
}

namespace Save_Load
{
    public class SaveLoadSystem : PersistentSingleton<SaveLoadSystem>
    {
        [SerializeField] public GameData gameData;

        [Header("References")] [SerializeField]
        private BlackboardData blackboardData;

        [SerializeField] private CustomLogger logger;

        IDataService dataService;
        private const string saveFileName = "Game";

        protected override void Awake()
        {
            base.Awake();
            References.InitializeBlackboardData(ref blackboardData);
            References.InitializeCustomLogger(ref logger);

            dataService = new FileDataService(new JsonSerializer(), logger);
        }

        private void Start()
        {
#if UNITY_EDITOR
            LevelManager levelManager = FindObjectOfType<LevelManager>();
            if (!levelManager.IsHomeScreenLoaded)
            {
                return;
            }

#endif
            LoadGame(saveFileName);
            BindData();
        }

        private void OnEnable()
        {
            blackboardData.AddKeyListener("CurrentUIState", OnUIStateChanged);
        }

        private void OnDisable()
        {
            blackboardData.RemoveKeyListener("CurrentUIState", OnUIStateChanged);
        }

        private void OnUIStateChanged(object obj)
        {
            if (obj is UIState state)
            {
                switch (state)
                {
                    case UIState.MainMenu:
                        LoadGame(saveFileName);
                        break;
                    case UIState.Pause:
                        SaveGame();
                        break;
                }
            }
        }

        private void BindData()
        {
            Bind<LevelManager, LevelProgressData>(gameData.levelProgressData);
        }

        void Bind<T, TData>(TData data) where T : MonoBehaviour, IBind<TData> where TData : ISaveable, new()
        {
            var entity = FindObjectsByType<T>(FindObjectsSortMode.None).FirstOrDefault();
            if (entity != null)
            {
                data ??= new TData { Id = entity.DataId };

                entity.Bind(data);
            }
        }

        void Bind<T, TData>(List<TData> datas) where T : MonoBehaviour, IBind<TData> where TData : ISaveable, new()
        {
            var entities = FindObjectsByType<T>(FindObjectsSortMode.None);

            foreach (var entity in entities)
            {
                var data = datas.FirstOrDefault(d => d.Id == entity.DataId);
                if (data == null)
                {
                    data = new TData { Id = entity.DataId };
                    datas.Add(data);
                }

                entity.Bind(data);
            }
        }


        public void SaveGame()
        {
            // Debug.LogWarning("Saving game with data: " + JsonUtility.ToJson(gameData));
            dataService.Save(gameData);
            blackboardData.SetValue("SaveFileExist", true);
            logger.Log(LogCategories.SaveSystem, LogLevel.Verbose,
                "Saving game with data: " + JsonUtility.ToJson(gameData));
        }

        public void LoadGame(string saveFileName)
        {
            gameData = dataService.Load(saveFileName, out bool saveFileExists);
            blackboardData.SetValue("SaveFileExist", saveFileExists);
            if (gameData == null)
            {
                GameData newGameData = new GameData("Game");
                gameData = newGameData;
                logger.Log(LogCategories.SaveSystem, LogLevel.Info,
                    $"Game data is null so creating a new one with name {gameData.name}");
            }

            BindData();
        }


        public void ReloadGame() => LoadGame(gameData.name);

        public void DeleteGame(string saveFileName) => dataService.Delete(saveFileName);
        public void DeleteAllGames() => dataService.DeleteAll();

        public void NewGame()
        {
            DeleteGame(saveFileName);
            GameData newGameData = new GameData(saveFileName);
            gameData = newGameData;
            blackboardData.SetValue("IsGameComplete", false);
            BindData();
        }
#if UNITY_EDITOR
        private void OnValidate()
        {
            References.InitializeBlackboardData(ref blackboardData);
            References.InitializeCustomLogger(ref logger);
        }
#endif
    }
}