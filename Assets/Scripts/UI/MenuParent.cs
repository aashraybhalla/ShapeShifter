using Managers;
using UnityEngine;

namespace UI
{
    public class MenuParent : MonoBehaviour
    {
        [SerializeField] private GameObject mainMenu;
        [SerializeField] private GameObject levelSelect;
        [SerializeField] private GameObject options;
        [SerializeField] private GameObject pauseMenu;

        private void Awake()
        {
            mainMenu.SetActive(true);
            levelSelect.SetActive(true);
            options.SetActive(true);
            pauseMenu.SetActive(true);
        }

        private void OnEnable()
        {
            HandleUIStateChange(UIManager.Instance.CurrentUIState);
            UIManager.Instance.onUIStateChanged += HandleUIStateChange;
        }

        private void OnDisable()
        {
#if UNITY_EDITOR
            if (Application.isPlaying)
            {
                return;
            }
#endif
            UIManager.Instance.onUIStateChanged -= HandleUIStateChange;
        }

       public void OnGameComplete()
        {
            UIManager.Instance.CurrentUIState = UIState.MainMenu;
            SceneLoader.Instance.LoadMainMenu();
            
        }
        private void HandleUIStateChange(UIState state)
        {
            switch (state)
            {
                case UIState.MainMenu:
                    mainMenu.SetActive(true);
                    levelSelect.SetActive(false);
                    options.SetActive(false);
                    pauseMenu.SetActive(false);
                    break;
                case UIState.LevelSelect:
                    mainMenu.SetActive(false);
                    levelSelect.SetActive(true);
                    options.SetActive(false);
                    pauseMenu.SetActive(false);
                    break;
                case UIState.Settings:
                    mainMenu.SetActive(false);
                    levelSelect.SetActive(false);
                    options.SetActive(true);
                    pauseMenu.SetActive(false);
                    break;
                case UIState.Pause:
                    pauseMenu.SetActive(true);
                    mainMenu.SetActive(false);
                    levelSelect.SetActive(false);
                    options.SetActive(false);
                    break;
                case UIState.None:
                    mainMenu.SetActive(false);
                    levelSelect.SetActive(false);
                    options.SetActive(false);
                    pauseMenu.SetActive(false);
                    break;
            }
        }
    }
}