using System;
using System.Collections;
using System.Collections.Generic;
using Managers;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;

public class PauseMenu : MonoBehaviour
{
    [Header("Buttons")] [SerializeField] private Button resumeButton;
    [SerializeField] private Button optionsButton;
    [SerializeField] private Button returnToMainMenuButton;
    [SerializeField] private Button quitButton;

    private void OnEnable()
    {
        resumeButton.onClick.AddListener(OnResumeButtonClicked);
        optionsButton.onClick.AddListener(OnOptionsButtonClicked);
        returnToMainMenuButton.onClick.AddListener(OnReturnToMainMenuButtonClicked);
        quitButton.onClick.AddListener(OnQuitButtonClicked);
    }

    private void OnDisable()
    {
        resumeButton.onClick.RemoveListener(OnResumeButtonClicked);
        optionsButton.onClick.RemoveListener(OnOptionsButtonClicked);
        returnToMainMenuButton.onClick.RemoveListener(OnReturnToMainMenuButtonClicked);
        quitButton.onClick.RemoveListener(OnQuitButtonClicked);
    }

    private void OnResumeButtonClicked()
    {
        UIManager.Instance.CurrentUIState = UIState.None;
        
    }

    private void OnOptionsButtonClicked()
    {
        UIManager.Instance.CurrentUIState = UIState.Settings;
    }

    private void OnReturnToMainMenuButtonClicked()
    {
        SceneLoader.Instance.LoadMainMenu();
        UIManager.Instance.CurrentUIState = UIState.MainMenu;
    }

    private void OnQuitButtonClicked()
    {
        Application.Quit();
    }
}