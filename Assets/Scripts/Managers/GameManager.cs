using System;
using System.Collections.Generic;
using Helper;
using Save_Load;
using UnityEngine;

public enum GameState
{
    NotPlaying,
    Playing,
    Paused,
}

namespace Managers
{
    public class GameManager : PersistentSingleton<GameManager>
    {
        [Header("References")] [SerializeField]
        private BlackboardData blackboardData;

        [SerializeField] private CustomLogger logger;
        [SerializeField] private InputReader inputReader;

        [Header("Debug Settings")] [SerializeField]
        private float timeScale = 1f;

        public GameState CurrentGameState
        {
            get => blackboardData.GetValue<GameState>("CurrentGameState");
            set
            {
                switch (value)
                {
                    case GameState.Playing:
                        //  Time.timeScale = timeScale;
                        inputReader.SetGameplay();
                        break;
                    case GameState.Paused:
                        //Time.timeScale = 0f;
                        inputReader.SetUI();
                        break;
                    case GameState.NotPlaying:
                        //Time.timeScale = 0f;
                        inputReader.SetUI();
                        break;
                }

                blackboardData.SetValue("CurrentGameState", value);
                logger.Verbose(LogCategories.Gameplay, "Game State Changed to : " + value);
            }
        }


        protected override void Awake()
        {
            base.Awake();

            //Initialize blackboard data if not present
            Initialise();
        }

        private void Initialise()
        {
            
            References.InitializeBlackboardData(ref blackboardData);
            References.InitializeCustomLogger(ref logger);
            References.InitializeInputReader(ref inputReader);

            blackboardData.AddEntryIfNotPresent("CurrentGameState", GameState.NotPlaying);
            blackboardData.AddEntryIfNotPresent("CurrentUIState", UIState.MainMenu);
            blackboardData.AddEntryIfNotPresent("CurrentShapeType", ShapeType.Circle);
            blackboardData.AddEntryIfNotPresent("CurrentWorldOrder", 0);
            blackboardData.AddEntryIfNotPresent("CurrentLevelOrder", 0);
            blackboardData.AddEntryIfNotPresent("IsGameComplete", false);
            blackboardData.AddEntryIfNotPresent("SaveFileExist", false);
            blackboardData.AddEntryIfNotPresent("RespawnPosition", Vector3.zero);
        }

        private void Start()
        {
            inputReader.PauseEvent += () => { CurrentGameState = GameState.Paused; };
            inputReader.ResumeEvent += () => { CurrentGameState = GameState.Playing; };
            Time.timeScale = timeScale;
        }

        public void NewGame()
        {
            CurrentGameState = GameState.Playing;
        }

        public void ContinueGame()
        {
            CurrentGameState = GameState.Playing;
        }

        public void GameCompleted()
        {
            CurrentGameState = GameState.NotPlaying;
        }
#if UNITY_EDITOR
        private void OnValidate()
        {
            References.InitializeBlackboardData(ref blackboardData);
            References.InitializeCustomLogger(ref logger);
            References.InitializeInputReader(ref inputReader);
        }
#endif
    }
}