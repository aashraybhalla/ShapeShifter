using UnityEngine;

namespace Helper
{
    public static class References
    {
        public static string[] persistentScenes = new string[]
        {
          "Bootstrapper",
          "UI"
        };
        public static void InitializeInputReader(
            ref InputReader inputReader)
        {
            inputReader ??= Resources.Load<InputReader>(nameof(InputReader));
        }

        public static void InitializeCharacterStats(ref ScriptableCharacterStats characterStats)
        {
            characterStats ??= Resources.Load<ScriptableCharacterStats>(nameof(characterStats));
        }

        public static void InitializeBlackboardData(ref BlackboardData blackboardData)
        {
            blackboardData ??= Resources.Load<BlackboardData>(nameof(blackboardData));
        }

        public static void InitializeCustomLogger(ref CustomLogger logger)
        {
            logger ??= Resources.Load<CustomLogger>(nameof(logger));
        }
    }
}