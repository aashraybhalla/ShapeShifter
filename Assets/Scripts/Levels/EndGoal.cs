using Helper;
using UnityEngine;

namespace Levels
{
    public class EndGoal : MonoBehaviour
    {
        [SerializeField] private BoxCollider2D boxCollider2D;
        [SerializeField] private SpriteRenderer spriteRenderer;
        [SerializeField] private GameEvent levelCompleteEvent;

        [SerializeField] private CustomLogger logger;
#if UNITY_EDITOR
        private void OnValidate()
        {
            References.InitializeCustomLogger(ref logger);
            boxCollider2D.size = spriteRenderer.size;
        }
#endif

        private void Awake()
        {
            References.InitializeCustomLogger(ref logger);
            boxCollider2D.size = spriteRenderer.size;
            boxCollider2D.enabled = true;
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (other.CompareTag("Player"))
            {
                levelCompleteEvent.Raise();
                logger.Info(LogCategories.Level, "Level complete");
                boxCollider2D.enabled = false;
            }
        }
    }
}