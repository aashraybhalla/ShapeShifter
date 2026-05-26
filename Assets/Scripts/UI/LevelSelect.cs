using Managers;
using UnityEngine;
using UnityEngine.UI;

namespace UI
{
    public class LevelSelect : MonoBehaviour
    {
        [SerializeField] private Button backButton;
        [SerializeField] private Button level_1;
        [SerializeField] private Button level_2;
        private void OnEnable()
        {
            backButton.onClick.AddListener(OnBackButtonClicked);
            level_1.onClick.AddListener(OnLevel1ButtonClicked);
            level_2.onClick.AddListener(OnLevel2ButtonClicked);
        }
        private void OnDisable()
        {
            backButton.onClick.RemoveListener(OnBackButtonClicked);
            level_1.onClick.RemoveListener(OnLevel1ButtonClicked);
            level_2.onClick.RemoveListener(OnLevel2ButtonClicked);
        }
        private void OnLevel2ButtonClicked()
        {
          //  UIManager.Instance.LoadLevel(2);
        }

        private void OnLevel1ButtonClicked()
        {
            //UIManager.Instance.LoadLevel(1);
        }


        private void OnBackButtonClicked()
        {
            UIManager.Instance.CurrentUIState = UIState.MainMenu;
        }
    }
}
