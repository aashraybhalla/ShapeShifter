using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using Character;
using Helper;

public class BreakableWall : MonoBehaviour, IDamageable
{
    [Header("References")]
    [SerializeField]private BlackboardData blackboardData;
    [SerializeField]private CustomLogger logger;
    
    [Header("Health Settings")]
    [SerializeField] private float maxHealth = 100f;
    [SerializeField] private ShapeType shapeType;
    private float currentHealth;
    public float Health
    {
        get => currentHealth;
        set => currentHealth = Mathf.Clamp(value, 0, maxHealth);
    }


    public bool IsDead { get;set; }

    private SpriteRenderer spriteRenderer;
    private void Awake()
    {
        References.InitializeBlackboardData(ref blackboardData);
        References.InitializeCustomLogger(ref logger);
        spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        transform.GetChild(0).gameObject.layer = LayerMask.NameToLayer("Obstacle");
        Health = maxHealth;
    }
    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision.CompareTag("Player"))
        {
            CharacterHandler player = collision.GetComponent<CharacterHandler>();
            if (blackboardData.GetValue<ShapeType>("CurrentShapeType") == shapeType && player.IsDashing)
            {
               // float fallingSpeed = Mathf.Abs(player.FrameVelocity.y);
              
                    float damage = maxHealth/2f;
                    damage = Mathf.Clamp(damage, maxHealth / 2f, maxHealth);
                    logger.Info(LogCategories.Gameplay, $"Player dealt {damage} damage to {this.gameObject.name}");
                    TakeDamage(damage);

            }
        }

    }
    public void TakeDamage(float damageAmount)
    {
        this.TakeDamageWithClamp(damageAmount);
    }

    public void Die()
    {
        if (!IsDead)
        {
            IsDead = true;
            spriteRenderer.color = Color.white;
            Destroy(transform.gameObject, 0.2f);
            logger.Info(LogCategories.Gameplay, $"{transform.gameObject} has died.");
        }
    }
#if UNITY_EDITOR
    private void OnValidate()
    {
        References.InitializeBlackboardData(ref blackboardData);
        References.InitializeCustomLogger(ref logger);
    }
#endif
}
