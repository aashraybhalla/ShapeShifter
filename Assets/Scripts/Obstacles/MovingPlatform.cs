using UnityEngine;
using System.Collections.Generic;
using Helper;

public class MovingPlatform : MonoBehaviour
{
    [Header("References")] [SerializeField]
    private BlackboardData blackboardData;

    [SerializeField] private CustomLogger logger;

    [Header("Waypoints Settings")] [Tooltip("Parent object holding waypoints as children.")] [SerializeField]
    private Transform waypointsParent;

    [Tooltip("The object that will move between waypoints.")]
    private Transform objectToMove;

    private Transform[] waypoints; // Array of waypoints for platform movement
    private Rigidbody2D platformRb; // Rigidbody2D for the platform to handle physics-based movement

    [Header("Movement Settings")] [Tooltip("Speed of platform movement.")] [SerializeField]
    private float moveSpeed = 5f;

    [SerializeField] private float timeToReachNextWaypoint = 2f; // Time-based movement
    [SerializeField] private bool useTimeToReachWaypoint; // Toggle between speed and time

    [Tooltip("Time to wait at each waypoint before moving to the next.")] [SerializeField]
    private float waitTime = 1f;

    [Tooltip("Whether the platform movement loops continuously.")] [SerializeField]
    private bool cyclic = true;

    [Tooltip("Whether the platform should loop after reaching the last waypoint.")] [SerializeField]
    private bool loop = true;

    [Tooltip("Movement type for the platform.")] [SerializeField]
    private MovementType movementType = MovementType.Linear;

    [Tooltip("Custom movement curve for smooth acceleration and deceleration.")] [SerializeField]
    private AnimationCurve customMovementCurve = AnimationCurve.Linear(0, 0, 1, 1);

    [Header("Debug Visualization")]
    [Tooltip("Enable or disable debug gizmos for waypoints and paths.")]
    [SerializeField]
    private bool showGizmos = true;

    [Tooltip("Radius of waypoint markers in the editor.")] [SerializeField]
    private float waypointRadius = 0.3f;

    private readonly Color pathColor = Color.yellow;
    private readonly Color activeWaypointColor = Color.green;
    private readonly Color inactiveWaypointColor = Color.red;

    private int currentWaypointIndex; // Index of the current waypoint
    private int nextWaypointIndex = 1; // Index of the next waypoint
    private int direction = 1; // Direction of movement (forward or backward)
    private float journeyProgress; // Progress along the current path segment
    private float waitTimer; // Timer for waiting at waypoints
    private bool isWaiting; // Whether the platform is currently waiting
    private bool isMoving = true; // Whether the platform is currently moving

    private Vector3 platformVelocity; // Current velocity of the platform
    private List<Rigidbody2D> attachedPlayers = new List<Rigidbody2D>(); // List of players attached to the platform
    private Vector3 startPos; // Start position for the current movement segment
    private Vector3 endPos; // End position for the current movement segment
    private float distance; // Distance between start and end positions

    private void Awake()
    {
        References.InitializeBlackboardData(ref blackboardData);
        References.InitializeCustomLogger(ref logger);
        InitializeWaypoints();
        platformRb = GetComponent<Rigidbody2D>();
        SetupNewPath();
    }

    private void SetupNewPath()
    {
        startPos = waypoints[currentWaypointIndex].position;
        endPos = waypoints[nextWaypointIndex].position;
        distance = Vector3.Distance(startPos, endPos);
        journeyProgress = 0f;
        isWaiting = false;
    }

    private void FixedUpdate()
    {
        if (!isMoving || blackboardData.GetValue<GameState>("CurrentGameState") != GameState.Playing) return;

        if (useTimeToReachWaypoint)
        {
            // Calculate moveSpeed based on time if time-based movement is selected
            moveSpeed = distance / timeToReachNextWaypoint;
        }

        // Calculate the progress along the journey based on speed and distance
        journeyProgress += (moveSpeed / distance) * Time.fixedDeltaTime;

        if (journeyProgress >= 1f)
        {
            journeyProgress = 1f;
            isWaiting = true;
        }

        if (isWaiting)
        {
            waitTimer += Time.fixedDeltaTime;
            if (waitTimer >= waitTime)
            {
                isWaiting = false;
                waitTimer = 0f;

                if (!loop && ((cyclic && nextWaypointIndex == 0) ||
                              (!cyclic && (nextWaypointIndex >= waypoints.Length || nextWaypointIndex < 0))))
                {
                    isMoving = false;
                    platformRb.linearVelocity = Vector3.zero; // Stop movement when done
                    return;
                }

                MoveToNextWaypoint();
                SetupNewPath();
            }

            platformRb.linearVelocity = Vector3.zero; // Stop while waiting
        }
        else
        {
            // Calculate the position we want to reach this frame
            float curveValue = GetMovementCurveValue(journeyProgress);
            Vector2 targetPosition = Vector3.Lerp(startPos, endPos, curveValue);

            // Calculate the velocity required to reach the target position
            Vector3 requiredVelocity = (targetPosition - platformRb.position) / Time.fixedDeltaTime;
            platformRb.linearVelocity = requiredVelocity;
        }

        // Update attached players to follow the platform movement
        foreach (Rigidbody2D playerRb in attachedPlayers)
        {
            if (playerRb != null)
            {
                Vector2 velocityChange = platformRb.linearVelocity; // Relative velocity from the platform

                // Calculate the force to apply
                Vector2 requiredForce = playerRb.mass * velocityChange / Time.fixedDeltaTime;

                // Apply the force
                playerRb.AddForce(requiredForce, ForceMode2D.Force);

                logger.Verbose(LogCategories.Gameplay,
                    $"Applied force: {requiredForce}, playerRb.velocity: {playerRb.linearVelocity}, platformRb.velocity: {platformRb.linearVelocity}");
            }
        }
    }

    // Method to restart platform movement if needed not on loop maybe on a trigger
    public void RestartMovement()
    {
        if (!isMoving)
        {
            isMoving = true;
            currentWaypointIndex = 0;
            nextWaypointIndex = 1;
            direction = 1;
            SetupNewPath();
        }
    }

    private void InitializeWaypoints()
    {
        BoxCollider2D boxCollider = GetComponent<BoxCollider2D>();
        Vector3 visualSize = transform.GetChild(0).localScale;
        boxCollider.size = new Vector2(visualSize.x, visualSize.y);

        List<Transform> waypointList = new List<Transform>();
        foreach (Transform child in waypointsParent)
        {
            waypointList.Add(child);
        }

        waypoints = waypointList.ToArray();

        if (waypoints.Length < 2)
        {
            logger.Error(LogCategories.Gameplay, $"Moving Platform {gameObject.name} needs at least 2 waypoints!");
            Debug.LogError("Moving Platform needs at least 2 waypoints!");
            enabled = false;
            return;
        }

        currentWaypointIndex = 0;
        nextWaypointIndex = 1;
        objectToMove = transform;
        objectToMove.position = waypoints[0].position;
    }

    private void MoveToNextWaypoint()
    {
        if (cyclic)
        {
            currentWaypointIndex = nextWaypointIndex;
            nextWaypointIndex++;

            if (nextWaypointIndex >= waypoints.Length)
            {
                currentWaypointIndex = waypoints.Length - 1;
                nextWaypointIndex = 0;
            }
        }
        else
        {
            currentWaypointIndex = nextWaypointIndex;
            nextWaypointIndex += direction;

            if (nextWaypointIndex >= waypoints.Length)
            {
                nextWaypointIndex = waypoints.Length - 2;
                currentWaypointIndex = waypoints.Length - 1;
                direction = -1;
            }
            else if (nextWaypointIndex < 0)
            {
                nextWaypointIndex = 1;
                currentWaypointIndex = 0;
                direction = 1;
            }
        }
    }

    private float GetMovementCurveValue(float t)
    {
        if (movementType == MovementType.Custom)
        {
            return customMovementCurve.Evaluate(t);
        }

        return GameUtilities.MovementTypeToCurve(movementType).Evaluate(t);
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (collision.gameObject.CompareTag("Player"))
        {
            Rigidbody2D playerRb = collision.gameObject.GetComponent<Rigidbody2D>();
            if (playerRb != null && !attachedPlayers.Contains(playerRb))
            {
                attachedPlayers.Add(playerRb);
            }
        }
    }

    private void OnCollisionExit2D(Collision2D collision)
    {
        if (collision.gameObject.CompareTag("Player"))
        {
            Rigidbody2D playerRb = collision.gameObject.GetComponent<Rigidbody2D>();
            if (playerRb != null)
            {
                attachedPlayers.Remove(playerRb);
            }
        }
    }

    #region Debug Visualization

    private void OnDrawGizmos()
    {
        if (!showGizmos || waypoints == null || waypoints.Length < 2) return;

        DrawWaypointConnections();
        DrawWaypointGizmos();
    }

    private void DrawWaypointConnections()
    {
        // Draw lines connecting waypoints
        Gizmos.color = pathColor;
        for (int i = 0; i < waypoints.Length - 1; i++)
        {
            if (waypoints[i] != null && waypoints[i + 1] != null)
            {
                Gizmos.DrawLine(waypoints[i].position, waypoints[i + 1].position);
            }
        }

        // If cyclic, connect last to first
        if (cyclic && waypoints.Length > 2)
        {
            if (waypoints[0] != null && waypoints[waypoints.Length - 1] != null)
            {
                Gizmos.DrawLine(waypoints[waypoints.Length - 1].position, waypoints[0].position);
            }
        }
    }

    private void DrawWaypointGizmos()
    {
        // Draw waypoint markers
        for (int i = 0; i < waypoints.Length; i++)
        {
            if (waypoints[i] != null)
            {
                // Current waypoint is green, others are red
                Gizmos.color = (i == currentWaypointIndex) ? activeWaypointColor : inactiveWaypointColor;
                Gizmos.DrawWireSphere(waypoints[i].position, waypointRadius);
            }
        }
    }

    #endregion

#if UNITY_EDITOR
    private void OnValidate()
    {
        References.InitializeBlackboardData(ref blackboardData);
        References.InitializeCustomLogger(ref logger);
        if (waypointsParent != null)
        {
            InitializeWaypoints();
            if (movementType != MovementType.Custom)
            {
                customMovementCurve = GameUtilities.MovementTypeToCurve(movementType);
            }
        }
    }
#endif
}