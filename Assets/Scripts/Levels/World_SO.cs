using System.Collections.Generic;
using UnityEngine;

namespace Levels
{
    [CreateAssetMenu (fileName = "World_SO", menuName = "Game/World_SO")]
    public class World_SO : ScriptableObject
    {
        public SerializableGuid WorldId { get; set; } = SerializableGuid.NewGuid();
        public string worldName;
        public string description;
        public int worldOrder;
        [SerializeField] private bool isUnlocked;

        public bool IsUnlocked
        {
            get => isUnlocked;
            set
            {
                isUnlocked = value;
                if (value != true) return;
                if (levels == null || levels.Length <= 0) return;
                LevelData level = levels[0];
                level.IsUnlocked = true;
                levels[0] = level;
            }
        }

        [SerializeField] private bool isCleared;

        public bool IsCleared
        {
            get => isCleared;
            set => isCleared = value;
        }

        public LevelData[] levels;

        public List<SceneGroup> FindSceneGroupWithType(SceneType type)
        {
            List<SceneGroup> groups = new List<SceneGroup>();
            foreach (LevelData levelData in levels)
            {
                if (levelData.sceneGroup.HasSceneDataByType(type))
                {
                    groups.Add(levelData.sceneGroup);
                }
            }

            return groups;
        }

        private void OnValidate()
        {
            if (levels == null || levels.Length <= 0) return;
            foreach (LevelData levelData in levels)
            {
                int index = System.Array.IndexOf(levels, levelData) + 1;
                levelData.levelName = "Level_" + worldOrder + index;
                levelData.sceneGroup.groupName = levelData.levelName;
                levelData.LevelId = SerializableGuid.NewGuid();
                levelData.WorldId = WorldId;
            }
        }
    }
}