using System;
using System.Collections;
using System.Collections.Generic;
using Character;
using Helper;
using UnityEngine;

namespace Managers
{
    public class GameplayManager : MonoBehaviour
    {
        [SerializeField] private GameObject player;

        [Header("References")] [SerializeField]
        private BlackboardData blackboardData;

        [SerializeField] private CustomLogger logger;

        [Header("Camera Settings")] [SerializeField]
        private GameObject cam;

        [Header("Respawn Settings")] [SerializeField]
        private float respawnDelay = 0.5f;

        private void Awake()
        {
            References.InitializeBlackboardData(ref blackboardData);
            References.InitializeCustomLogger(ref logger);
            if (player == null)
            {
                logger.Error(LogCategories.Gameplay, "Player GameObject is not assigned in the inspector.");
            }
            else
            {
                player.gameObject.SetActive(false);
            }
        }

        private void OnEnable()
        {
            blackboardData.AddKeyListener("CurrentGameState", OnGameStateChange);
        }

        private void OnGameStateChange(object obj)
        {
            if (obj is GameState state)
            {
                switch (state)
                {
                    case GameState.NotPlaying:
                        cam.SetActive(false);
                        break;
                    case GameState.Playing:
                        cam.SetActive(true);
                        break;
                    case GameState.Paused:
                        cam.SetActive(false);
                        break;
                }
            }
        }

        private void OnDisable()
        {
            blackboardData.RemoveKeyListener("CurrentGameState", OnGameStateChange);
        }


        public void OnLevelCompleted()
        {
            if (player != null)
            {
                player.SetActive(false);
            }
            else
            {
                logger.Error(LogCategories.Gameplay, "Player GameObject is not assigned in the inspector.");
            }
        }

        public void OnLevelLoaded()
        {
            StartCoroutine(Respawn(0.2f));
        }

        public void RespawnToCheckpoint()
        {
            StartCoroutine(Respawn(respawnDelay));
        }

        private IEnumerator Respawn(float time = 0f)
        {
            Transform playerT = player.transform.GetChild(0);
            playerT.parent.gameObject.SetActive(false);
         

            yield return new WaitForSeconds(time);
            Vector3 spawnPoint = blackboardData.GetValue<Vector3>("RespawnPosition");
            playerT.position = spawnPoint;
            playerT.rotation = Quaternion.identity;
            playerT.GetComponent<Rigidbody2D>().linearVelocity = Vector2.zero;
            playerT.parent.gameObject.SetActive(true);
            playerT.GetComponent<CharacterHandler>().ResetLives();
        }
#if UNITY_EDITOR
        private void OnValidate()
        {
            References.InitializeBlackboardData(ref blackboardData);
            References.InitializeCustomLogger(ref logger);
        }
#endif
    }
}