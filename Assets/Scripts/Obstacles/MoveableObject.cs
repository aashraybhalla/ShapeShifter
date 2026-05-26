using System;
using Character;
using Helper;
using UnityEngine;

public class MoveableObject : MonoBehaviour
{
    [Header("References")] [SerializeField]
    private BlackboardData blackboardData;

    [SerializeField] private CustomLogger logger;

    [Header("Moving Controls ")] [SerializeField]
    private float horizontalSpeed = 5f;

    [SerializeField] private float smoothTime = 0.1f;
    [SerializeField] private float customGravity = -9.8f;


    [Header("Debug Visualisation")] [SerializeField]
    private bool showGizmos = true;

    private float velocityX = 0f;
    private Rigidbody2D rb;
    private BoxCollider2D boxCol;
    private bool isPlayerPushing;
    private bool isMovingRight;
    private bool isBoxGrounded;
    private bool isWallOnLeft;
    private bool isWallOnRight;


    private void Awake()
    {
        References.InitializeBlackboardData(ref blackboardData);
        References.InitializeCustomLogger(ref logger);

        rb = GetComponent<Rigidbody2D>();
        boxCol = gameObject.GetComponentsInChildren<BoxCollider2D>()[1];
        rb.bodyType = RigidbodyType2D.Kinematic;
        rb.useFullKinematicContacts = true; // Enable kinematic collisions
        transform.GetChild(0).gameObject.layer = LayerMask.NameToLayer("Obstacle");
    }

    void FixedUpdate()
    {
        if (blackboardData.GetValue<GameState>("CurrentGameState") == GameState.Playing)
        {
            CheckGrounded();
            CheckWallCollision();
            ApplyCustomGravity();
            HandlePlayerMovement();
        }
    }

    private void CheckWallCollision()
    {
        float rayLength = 0.2f; // Length of the ray for wall detection
        Vector2 boxCastSize =
            new Vector2(rayLength, boxCol.bounds.size.y - 0.2f); // Slim box size, matches collider height
        Vector2 leftBoxCastOrigin = new Vector2(boxCol.bounds.min.x + boxCastSize.x + 0.1f, boxCol.bounds.center.y);
        Vector2 rightBoxCastOrigin = new Vector2(boxCol.bounds.max.x - boxCastSize.x - 0.1f, boxCol.bounds.center.y);

        isWallOnLeft = Physics2D.BoxCast(
            leftBoxCastOrigin,
            boxCastSize,
            0f,
            Vector2.left,
            rayLength,
            LayerMask.GetMask("Wall")
        );

        isWallOnRight = Physics2D.BoxCast(
            rightBoxCastOrigin,
            boxCastSize,
            0f,
            Vector2.right,
            rayLength,
            LayerMask.GetMask("Wall")
        );

        #region Debug Visualization

        if (showGizmos)
        {
            // Visualize left BoxCast
            DebugHandlers.DrawBoxCastBox(
                leftBoxCastOrigin,
                boxCastSize,
                Quaternion.identity,
                Vector2.left,
                rayLength,
                isWallOnLeft
            );

            // Visualize right BoxCast
            DebugHandlers.DrawBoxCastBox(
                rightBoxCastOrigin,
                boxCastSize,
                Quaternion.identity,
                Vector2.right,
                rayLength,
                isWallOnRight
            );
        }

        #endregion
    }

    void CheckGrounded()
    {
        float rayLength = 0.08f;
        Vector2 boxCastSize = new Vector2(boxCol.bounds.size.x - 0.3f, rayLength);
        Vector2 boxCastOrigin = new Vector2(boxCol.bounds.center.x, boxCol.bounds.min.y + boxCastSize.y);
        isBoxGrounded = Physics2D.BoxCast(boxCastOrigin, boxCastSize, 0f, Vector2.down, rayLength,
            LayerMask.GetMask("Ground"));

        #region Debug Visualisation

        if (showGizmos)
        {
            DebugHandlers.DrawBoxCastBox(
                boxCastOrigin, // Origin of the BoxCast
                boxCastSize, // Size of the BoxCast
                Quaternion.identity, // Rotation of the BoxCast
                Vector2.down, // Direction of the cast (can be Vector2.down or any other direction)
                rayLength, // Length of the ray
                isBoxGrounded // Boolean to determine the color
            );
        }

        #endregion
    }

    void ApplyCustomGravity()
    {
        if (isBoxGrounded)
        {
            // Stop vertical movement if grounded
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, 0);
        }
        else
        {
            // Apply custom gravity
            float newVelocityY = rb.linearVelocity.y + customGravity * Time.fixedDeltaTime;
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, newVelocityY);
        }
    }

    void HandlePlayerMovement()
    {
        if (!isPlayerPushing || blackboardData.GetValue<ShapeType>("CurrentShapeType") != ShapeType.Square ||
            (isMovingRight && isWallOnRight) || (!isMovingRight && isWallOnLeft))
        {
            rb.linearVelocity = new Vector2(0, rb.linearVelocity.y);
            return;
        }

        // Calculate target velocity
        float targetVelocityX = horizontalSpeed * (isMovingRight ? 1f : -1f);

        // Smoothly interpolate towards the target velocity
        velocityX = Mathf.Lerp(velocityX, targetVelocityX, smoothTime);

        // Apply movement
        rb.linearVelocity = new Vector2(velocityX, rb.linearVelocity.y);
        logger.Info(LogCategories.Gameplay,
            $"Player is pushing {gameObject.name} to the {(isMovingRight ? "right" : "left")}");
    }

    void OnTriggerEnter2D(Collider2D collider)
    {
        if (collider.CompareTag("Player"))
        {
            isPlayerPushing = true;
            isMovingRight = collider.transform.position.x < transform.position.x;
        }
    }

    void OnTriggerExit2D(Collider2D collider)
    {
        if (collider.CompareTag("Player"))
        {
            isPlayerPushing = false;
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