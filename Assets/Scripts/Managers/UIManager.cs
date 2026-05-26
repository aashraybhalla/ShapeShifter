using Helper;
using UnityEngine;

public enum UIState
{
    MainMenu,
    LevelSelect,
    Settings,
    Pause,
    None
}

namespace Managers
{
    public class UIManager : PersistentSingleton<UIManager>
    {
        [Header("Blackboard Data")] [SerializeField]
        private BlackboardData blackboardData;

        [SerializeField] private CustomLogger logger;

        [Header("UI Elements")] [SerializeField]
        private Camera uiCam;

        [SerializeField] private GameObject uiCanvas;

        public delegate void OnUIStateChanged(UIState state);

        public event OnUIStateChanged onUIStateChanged;

        public UIState PreviousState { get; private set; }

        private void OnEnable()
        {
            References.InitializeBlackboardData(ref blackboardData);
            References.InitializeCustomLogger(ref logger);

            blackboardData.AddKeyListener("CurrentGameState", OnGameStateChange);
            blackboardData.AddKeyListener("CurrentUIState", OnUISateChange);
            blackboardData.AddKeyListener("IsGameComplete", OnGameComplete);
        }

        private void OnDisable()
        {
            blackboardData.RemoveKeyListener("CurrentGameState", OnGameStateChange);
            blackboardData.RemoveKeyListener("CurrentUIState", OnUISateChange);
            blackboardData.RemoveKeyListener("IsGameComplete", OnGameComplete);
        }

        private void OnGameStateChange(object obj)
        {
            if (obj is GameState state)
            {
                switch (state)
                {
                    case GameState.NotPlaying:
                        CurrentUIState = UIState.MainMenu;
                        break;
                    case GameState.Playing:
                        CurrentUIState = UIState.None;
                        break;
                    case GameState.Paused:
                        CurrentUIState = UIState.Pause;
                        break;
                }
            }
        }

        private void OnUISateChange(object obj)
        {
            if (obj is UIState state)
            {
                onUIStateChanged?.Invoke(state);
                switch (state)
                {
                    case UIState.MainMenu:
                        EnableUICanvas();
                        break;
                    case UIState.LevelSelect:
                        break;
                    case UIState.Settings:
                        break;
                    case UIState.Pause:
                        EnableUICanvas();
                        break;
                    case UIState.None:
                        blackboardData.SetValue("CurrentGameState", GameState.Playing);
                        EnableUICanvas(false);
                        break;
                }
            }
        }

        private void EnableUICanvas(bool enable = true)
        {
            if (uiCam != null && uiCanvas != null)
            {
                uiCam.gameObject.SetActive(enable);
                uiCanvas.SetActive(enable);
            }
            else
            {
                logger.Error(LogCategories.UI, "UI Camera or Canvas not assigned in the inspector.");
            }
        }

        public UIState CurrentUIState
        {
            get => blackboardData.GetValue<UIState>("CurrentUIState");
            set
            {
                UIState currentState = CurrentUIState;
                if (value != currentState)
                {
                    PreviousState = currentState;
                    blackboardData.SetValue("CurrentUIState", value);
                    logger.Verbose(LogCategories.UI, $"UI State changed from {currentState} to {value}");
                }
            }
        }


        private void OnGameComplete(object obj)
        {
            if (obj is bool isGameComplete)
            {
                if (isGameComplete)
                {
                    CurrentUIState = UIState.MainMenu;
                }
            }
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