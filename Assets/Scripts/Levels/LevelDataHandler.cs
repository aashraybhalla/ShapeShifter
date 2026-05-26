using System.Collections;
using System.Collections.Generic;
using Character;
using Managers;
using UnityEngine;

namespace Levels
{
    public class LevelDataHandler : MonoBehaviour
    {
        [SerializeField] private List<Checkpoint> checkpointList = new List<Checkpoint>();

        private Checkpoint LatestClearedCheckpoint
        {
            get
            {
                latestClearedCheckpoint = FindLatestClearedCheckpoint();
                return latestClearedCheckpoint;
            }
        }

        private Checkpoint latestClearedCheckpoint;
        
        private void OnEnable()
        {
            SceneLoader.Current().manager.OnSceneGroupLoaded += SubscribeEvents;
        }

        private void SubscribeEvents(SceneGroup currentSceneGroup)
        {
            Initialise();
        }

        private void OnDisable()
        {
            SceneLoader.Current().manager.OnSceneGroupLoaded -= SubscribeEvents;
        }
       
        private void Initialise()
        {
            //Dont add checkpoints if already added
            if (checkpointList.Count > 0) return;
            checkpointList.AddRange(FindObjectsOfType<Checkpoint>());
            //Sort the list by level order
            checkpointList.Sort((a, b) => a.levelOrder.CompareTo(b.levelOrder));
            checkpointList[0].IsCleared = true;
        }

        private Checkpoint FindLatestClearedCheckpoint()
        {
            //Check the list in reverse order to find the latest cleared checkpoint
            for (int i = checkpointList.Count - 1; i >= 0; i--)
            {
                if (checkpointList[i].IsCleared)
                {
                    return checkpointList[i];
                }
            }

            return null;
        }

    }
}