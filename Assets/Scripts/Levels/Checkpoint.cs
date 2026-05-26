using Helper;
using TMPro;
using UnityEngine;

namespace Levels
{
    public class Checkpoint : MonoBehaviour
    {
        [Header("Blackboard")] [SerializeField]
        private BlackboardData blackboardData;

        [SerializeField] private CustomLogger logger;

        [Header("Components")] [SerializeField]
        private SpriteRenderer spriteRenderer;

        [SerializeField] private BoxCollider2D boxCollider;

        [SerializeField] private TextMeshPro text;

        public int levelOrder;

        public bool IsCleared
        {
            get => isCleared;
            set
            {
                isCleared = value;
                if (isCleared)
                {
                    blackboardData.SetValue("RespawnPosition", spawnPoint.position);
                    logger.Info(LogCategories.Gameplay, $"Checkpoint {levelOrder} cleared");
                    spriteRenderer.color = Color.green;
                    boxCollider.enabled = false;
                }
            }
        }

        public Transform spawnPoint;
        private bool isCleared;

        private void Awake()
        {
            References.InitializeBlackboardData(ref blackboardData);
            References.InitializeCustomLogger(ref logger);
            transform.parent.name = "Checkpoint_" + levelOrder;
        }

        private void OnTriggerEnter2D(Collider2D collision)
        {
            IsCleared = true;
        }
#if UNITY_EDITOR
        private void OnValidate()
        {
            
            References.InitializeBlackboardData(ref blackboardData);
            References.InitializeCustomLogger(ref logger);
            
            //Change name of object to match level order
            transform.name = "Trigger_" + levelOrder;
            text.text = levelOrder.ToString();
        }
#endif
    }
}