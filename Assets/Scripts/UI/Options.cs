using Managers;
using UnityEngine;
using UnityEngine.UI;

namespace UI
{
    public class Options : MonoBehaviour
    {
        [SerializeField] private Button backButton;

        private void OnEnable()
        {
            backButton.onClick.AddListener(OnBackButtonClicked);
        }

        private void OnDisable()
        {
            backButton.onClick.RemoveListener(OnBackButtonClicked);
        }

        private void OnBackButtonClicked()
        {
            if (UIManager.Instance.PreviousState == UIState.Pause)
            {
                UIManager.Instance.CurrentUIState = UIState.Pause;
            }
            else if (UIManager.Instance.PreviousState == UIState.MainMenu)
            {
                UIManager.Instance.CurrentUIState = UIState.MainMenu;
            }
        }
    }
}