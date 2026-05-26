using System;
using Managers;
using Save_Load;
using UnityEngine;
using UnityEngine.UI;

namespace UI
{
    public class MainMenu : MonoBehaviour
    {
        [Header("Buttons")] [SerializeField] private Button continueButton;
        [SerializeField] private Button newGameButton;
        [SerializeField] private Button levelSelectButton;
        [SerializeField] private Button settingsButton;
        [SerializeField] private Button quitButton;

        [Header("Events")] [SerializeField] private GameEvent continueGameEvent;
        [SerializeField] private GameEvent newGameEvent;

        [SerializeField] private BlackboardData blackboardData;

        private void OnEnable()
        {
            continueButton.onClick.AddListener(OnContinueButtonClicked);
            newGameButton.onClick.AddListener(OnNewGameButtonClicked);
            levelSelectButton.onClick.AddListener(OnLevelSelectButtonClicked);
            settingsButton.onClick.AddListener(OnSettingsButtonClicked);
            quitButton.onClick.AddListener(OnQuitButtonClicked);
        }

        private void Update()
        {
            if (blackboardData.GetValue<bool>("SaveFileExist") ^ blackboardData.GetValue<bool>("IsGameComplete"))
            {
                continueButton.gameObject.SetActive(true);
            }
            else
            {
                continueButton.gameObject.SetActive(false);
            }
        }

        private void OnDisable()
        {
            continueButton.onClick.RemoveListener(OnContinueButtonClicked);
            newGameButton.onClick.RemoveListener(OnNewGameButtonClicked);
            levelSelectButton.onClick.RemoveListener(OnLevelSelectButtonClicked);
            settingsButton.onClick.RemoveListener(OnSettingsButtonClicked);
            quitButton.onClick.RemoveListener(OnQuitButtonClicked);
        }


        private void OnContinueButtonClicked()
        {
            continueGameEvent.Raise();
        }

        private void OnNewGameButtonClicked()
        {
            newGameEvent.Raise();
        }

        private void OnLevelSelectButtonClicked()
        {
            UIManager.Instance.CurrentUIState = UIState.LevelSelect;
        }

        private void OnSettingsButtonClicked()
        {
            UIManager.Instance.CurrentUIState = UIState.Settings;
        }

        private void OnQuitButtonClicked()
        {
            Application.Quit();
        }
    }
}