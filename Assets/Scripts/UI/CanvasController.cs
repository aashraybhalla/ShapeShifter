
using UnityEngine;
using UnityEngine.UI;

namespace UI
{
    public class CanvasController : MonoBehaviour
    {
        [SerializeField] private CanvasScaler canvasScaler;

        private void Awake()
        {
            //canvasScaler.referenceResolution = new Vector2(Screen.width, Screen.height);
        }

    }
}