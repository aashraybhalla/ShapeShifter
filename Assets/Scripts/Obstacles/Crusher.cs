using System.Collections;
using Character;
using Helper;
using UnityEngine;

public class Crusher : MonoBehaviour
{
    [Header("Events")] [SerializeField] private GameEvent characterHitEvent;
    [SerializeField] private BlackboardData blackboardData;
    [SerializeField] private CustomLogger logger;

    [Header("Movement Settings")] [SerializeField]
    private MovementAxis axis = MovementAxis.Right;

    [SerializeField] private bool loop = true;
    [SerializeField] private float targetLength = 3f;
    [SerializeField] private float crushSpeed = 5f;
    [SerializeField] private float waitTimeAtStart = 1f;
    [SerializeField] private float returnSpeed = 3f;
    [SerializeField] private float waitTimeAtTarget = 1f;
    [SerializeField] private MovementType crushMovementType = MovementType.Linear;
    [SerializeField] private AnimationCurve customCrushMovementCurve = AnimationCurve.Linear(0, 0, 1, 1);
    [SerializeField] private MovementType returnMovementType = MovementType.Linear;
    [SerializeField] private AnimationCurve customReturnMovementCurve = AnimationCurve.Linear(0, 0, 1, 1);

    [Header("Crusher Settings")] [SerializeField]
    private bool shouldKill = true;

    [SerializeField] private float hitCooldown = 1f;
    private bool canHitPlayer = true;

    [Header("Debug Visualization")] [SerializeField]
    private bool showDebug = true;

    [SerializeField] private LayerMask playerLayer;
    [SerializeField] private float sphereRadius = 0.25f;
    private readonly Color pathColor = Color.yellow;
    private readonly Color startPointColor = Color.green;
    private readonly Color endPointColor = Color.red;

    private Vector3 startScale;
    private Vector3 targetScale;
    private bool isMovingToTarget = true;
    private float journeyProgress;
    private float waitTimer;
    private bool isWaiting;

    private enum MovementAxis
    {
        Up,
        Down,
        Left,
        Right
    }

    private void Awake()
    {
        References.InitializeBlackboardData(ref blackboardData);
        References.InitializeCustomLogger(ref logger);
        Initialize();
    }

    private void Initialize()
    {
        Transform child = transform.GetChild(0);
        startScale = transform.localScale;
        switch (axis)
        {
            case MovementAxis.Left:
                child.localPosition = new Vector3(-0.5f, 0, 0);
                child.gameObject.layer = LayerMask.NameToLayer("Obstacle");
                targetScale = new Vector3(targetLength, startScale.y, startScale.z);
                break;
            case MovementAxis.Right:
                child.localPosition = new Vector3(0.5f, 0, 0);
                child.gameObject.layer = LayerMask.NameToLayer("Obstacle");
                targetScale = new Vector3(targetLength, startScale.y, startScale.z);
                break;
            case MovementAxis.Up:
                child.localPosition = new Vector3(0, 0.5f, 0);
                child.gameObject.layer = LayerMask.NameToLayer("Default");
                targetScale = new Vector3(startScale.x, targetLength, startScale.z);
                break;

            case MovementAxis.Down:
                child.localPosition = new Vector3(0, -0.5f, 0);
                child.gameObject.layer = LayerMask.NameToLayer("Default");
                targetScale = new Vector3(startScale.x, targetLength, startScale.z);
                break;
        }
    }

    private void FixedUpdate()
    {
        if (blackboardData.GetValue<GameState>("CurrentGameState") == GameState.Playing)
        {
            CalculateMovement();
            DetectCollision();
        }
    }

    private void CalculateMovement()
    {
        if (!enabled || (!loop && journeyProgress >= 1f))
            return;

        if (isWaiting)
        {
            waitTimer += Time.fixedDeltaTime;
            if (waitTimer >= (isMovingToTarget ? waitTimeAtTarget : waitTimeAtStart))
            {
                isWaiting = false;
                waitTimer = 0f;
                isMovingToTarget = !isMovingToTarget;
                journeyProgress = 0f;
            }

            return;
        }

        Vector3 fromScale = isMovingToTarget ? startScale : targetScale;
        Vector3 toScale = isMovingToTarget ? targetScale : startScale;
        float moveSpeed = isMovingToTarget ? crushSpeed : returnSpeed;

        // Update journey progress
        journeyProgress += (moveSpeed / targetLength) * Time.fixedDeltaTime;
        journeyProgress = Mathf.Clamp01(journeyProgress);

        // Get the current value from the animation curve
        float curveValue = GetMovementCurveValue(isMovingToTarget, journeyProgress);

        // Lerp between the start and end scale using the curve value
        transform.localScale = Vector3.Lerp(fromScale, toScale, curveValue);
        Physics2D.SyncTransforms();
        // Check if we need to start waiting
        if (journeyProgress >= 1f)
        {
            isWaiting = true;
            waitTimer = 0f;
        }
    }

    private float GetMovementCurveValue(bool isMovingToTarget, float t)
    {
        if (isMovingToTarget)
        {
            if (crushMovementType == MovementType.Custom)
            {
                return customCrushMovementCurve.Evaluate(t);
            }

            return GameUtilities.MovementTypeToCurve(crushMovementType).Evaluate(t);
        }
        else
        {
            if (returnMovementType == MovementType.Custom)
            {
                return customReturnMovementCurve.Evaluate(t);
            }

            return GameUtilities.MovementTypeToCurve(returnMovementType).Evaluate(t);
        }
    }


    private void DetectCollision()
    {
        if (!isMovingToTarget || isWaiting || !canHitPlayer) return;
        float castLength = 0.3f;
        Vector2 castSize = Vector2.zero;
        Vector2 castorigin = Vector2.zero;
        Vector2 direction = Vector2.zero;
        switch (axis)
        {
            case MovementAxis.Left:
                direction = Vector2.left;
                castSize = new Vector2(castLength, transform.lossyScale.y);
                castorigin = transform.position - new Vector3(transform.lossyScale.x - castSize.x, 0, 0);
                break;
            case MovementAxis.Right:
                direction = Vector2.right;
                castSize = new Vector2(castLength, transform.lossyScale.y);
                castorigin = transform.position + new Vector3(transform.lossyScale.x - castSize.x, 0, 0);
                break;
            case MovementAxis.Up:
                direction = Vector2.up;
                castSize = new Vector2(transform.lossyScale.x, castLength);
                castorigin = transform.position + new Vector3(0, transform.lossyScale.y - castSize.y * 0.5f, 0);
                break;
            case MovementAxis.Down:
                direction = Vector2.down;
                castSize = new Vector2(transform.lossyScale.x, castLength);
                castorigin = transform.position - new Vector3(0, transform.lossyScale.y - castSize.y * 0.5f, 0);
                break;
        }

        RaycastHit2D hit = Physics2D.BoxCast(castorigin, castSize, 0, direction, castLength, playerLayer);
        if (showDebug)
        {
            DebugHandlers.DrawBoxCastBox(castorigin, castSize, Quaternion.identity, direction, castLength, hit);
            //DebugHandlers.DrawBoxCastOnHit(castorigin, castSize, Quaternion.identity, direction, castLength, hit);
        }
        if (hit.collider != null && hit.collider.CompareTag("Player"))
        {
            //TODO: Apply recoil force to player correctly 
            logger.Info(LogCategories.Gameplay, "Player hit by crusher!");
            CharacterHandler character = hit.collider.GetComponent<CharacterHandler>();

            if (shouldKill)
            {
                characterHitEvent.Raise();
            }
            else
            {
                Rigidbody2D rb = hit.collider.GetComponent<Rigidbody2D>();
                character.StopInputFor(1f);
               StartCoroutine(ApplyForceAndRotationOverTime(rb,direction));
            }

            StartCoroutine(StartHitCooldown(canHitPlayer, hitCooldown));
        }
    }

    private IEnumerator StartHitCooldown(bool reset, float timer)
    {
        reset = false;
        yield return new WaitForSeconds(timer);
        reset = true;
    }

    private IEnumerator ApplyForceAndRotationOverTime(Rigidbody2D rb, Vector2 direction)
    {
        float duration = 0.3f; // Duration of the knock-back effect
        float elapsedTime = 0f; // Time elapsed since the start
        Vector2 totalForce = direction * 0.3f; // Total knock-back force
        Vector2 forcePerSecond = totalForce / duration; // Force per second (linear)

        while (elapsedTime < duration)
        {
            // Increment elapsed time
            elapsedTime += Time.deltaTime;

            // Calculate the linear force for this frame
            Vector2 frameForce = forcePerSecond * Time.deltaTime;

            // Apply linear knock-back force
            rb.AddForce(frameForce, ForceMode2D.Force);
            Physics2D.SyncTransforms();
            // Wait for the next frame
            yield return null;
        }
    }

    #region Debug Visualization

    private void OnDrawGizmos()
    {
        if (!showDebug) return;

        // Calculate start and target positions based on current transform position
        Vector3 currentPos = transform.position;
        Vector3 targetPos = currentPos;
        switch (axis)
        {
            case MovementAxis.Right:
                targetPos = currentPos + Vector3.right * targetLength;
                break;
            case MovementAxis.Up:
                targetPos = currentPos + Vector3.up * targetLength;
                break;
            case MovementAxis.Down:
                targetPos = currentPos + Vector3.down * targetLength;
                break;
            case MovementAxis.Left:
                targetPos = currentPos + Vector3.left * targetLength;
                break;
        }

        // Draw path
        Gizmos.color = pathColor;
        Gizmos.DrawLine(currentPos, targetPos);

        // Draw endpoints
        Gizmos.color = startPointColor;
        Gizmos.DrawWireSphere(currentPos, sphereRadius);
        Gizmos.color = endPointColor;
        Gizmos.color = (transform.localScale == targetScale) ? startPointColor : endPointColor;
        Gizmos.DrawWireSphere(targetPos, sphereRadius);
        Vector2 castSize = new Vector3(transform.lossyScale.x, 0.5f);
        Vector2 castorigin = transform.position - new Vector3(0, transform.lossyScale.y + castSize.y / 2, 0);
        //  Gizmos.DrawWireCube(castorigin,castSize );
    }

    #endregion


#if UNITY_EDITOR
    private void OnValidate()
    {
        References.InitializeBlackboardData(ref blackboardData);
        References.InitializeCustomLogger(ref logger);
        // Initialize();
        if (crushMovementType != MovementType.Custom)
        {
            customCrushMovementCurve = GameUtilities.MovementTypeToCurve(crushMovementType);
        }

        if (returnMovementType != MovementType.Custom)
        {
            customReturnMovementCurve = GameUtilities.MovementTypeToCurve(returnMovementType);
        }
    }
#endif
}