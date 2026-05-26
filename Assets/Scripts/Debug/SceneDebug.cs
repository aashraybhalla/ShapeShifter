using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class SceneDebug : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI debugText;
    [SerializeField] private CanvasScaler debugCanvas;

    private void Awake()
    {
     //   debugCanvas.referenceResolution = new Vector2(Screen.width, Screen.height);
        RectTransform rectTransform = debugCanvas.GetComponent<RectTransform>();
        //Change rect transform height to reference resolution height
        rectTransform.sizeDelta = new Vector2(debugCanvas.referenceResolution.y/4f, debugCanvas.referenceResolution.y);
    }

    private void SetDebugText(string text)
    {
        debugText.text = text;
    }

    //Print all the currently loaded scenes in a new line separated string
    private void PrintLoadedScenes()
    {
        string loadedScenes = "Loaded Scenes: ";
        for (int i = 0; i < SceneManager.sceneCount; i++)
        {
            loadedScenes += SceneManager.GetSceneAt(i).name + "\n";
        }

        SetDebugText(loadedScenes);
    }

    // Update is called once per frame
    void Update()
    {
        PrintLoadedScenes();
    }
}