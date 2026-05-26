using UnityEngine;
using UnityEngine.SceneManagement;
#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
#endif

public class Bootstrapper : PersistentSingleton<Bootstrapper>
{
    static readonly int sceneIndex = 0;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Init()
    {
        CustomLogger logger = Resources.Load<CustomLogger>(nameof(Logger));
        if (logger == null)
        {
            Debug.LogError("Logger not found in the project");
        }

        //Find blackboard data SO in the project
        BlackboardData blackboardData = Resources.Load<BlackboardData>(nameof(BlackboardData));
        if (blackboardData == null)
        {
            logger.Critical(LogCategories.SceneLoading, "Blackboard data not found in the project");
        }
       
        InputReader inputReader = Resources.Load<InputReader>(nameof(InputReader));
        if (inputReader == null)
        {
            logger.Critical(LogCategories.Gameplay, "InputReader not found in the project");
        }
        ScriptableCharacterStats characterStats = Resources.Load<ScriptableCharacterStats>(nameof(characterStats));
        if (characterStats == null)
        {
            logger.Critical(LogCategories.Gameplay, "CharacterStats not found in the project");
        }
        logger.Info(LogCategories.SceneLoading, "Bootstrapper initialized");
#if UNITY_EDITOR
        // Set the bootstrapper scene to be the play mode start scene
        EditorSceneManager.playModeStartScene =
            AssetDatabase.LoadAssetAtPath<SceneAsset>(EditorBuildSettings.scenes[sceneIndex].path);
#endif
        //Load the scene named UI additively
        SceneManager.LoadScene("UI", LoadSceneMode.Additive);
    }
}