using System.Collections;
using UnityEngine;
using System;
using System.Collections.Generic;
using Helper;

#region FrameInput

public struct FrameInput
{
    public bool JumpDown;
    public bool JumpHeld;
    public bool DashDown;
    public bool SwitchDown;
    public Vector2 Move;
}

#endregion

#region IPlayerController

public interface IInputController
{
    public event Action<bool, float> GroundedChanged;
    public event Action<ShapeType> ShapeChanged;
    public event Action Jumped;
    public event Action DashPerformed;
    public Vector2 FrameInput { get; }
}

#endregion

[Serializable]
public enum ShapeType
{
    Circle,
    Square,
    Triangle
}

namespace Character
{
    [RequireComponent(typeof(Rigidbody2D), typeof(Collider2D))]
    public class CharacterHandler : MonoBehaviour, IInputController
    {
        #region Interface

        public Vector2 FrameInput => frameInput.Move;
        public event Action<ShapeType> ShapeChanged;
        public event Action<bool, float> GroundedChanged;
        public event Action Jumped;
        public event Action DashPerformed;

        #endregion

        [Header("Health System")] [SerializeField]
        private int maxLives = 3;

        private int currentLives;

        [SerializeField] private GameEvent onCharacterDeath;

        // Public getter
        private int CurrentLives
        {
            get => currentLives;
            set
            {
                currentLives = value;
                if (currentLives <= 0)
                {
                    logger.Info(LogCategories.Gameplay, "Player Died");
                    onCharacterDeath.Raise();
                }
            }
        }


        [Header("Player Settings")] [SerializeField]
        private ScriptableCharacterStats stats;

        [SerializeField] private InputReader inputReader;
        [SerializeField] private BlackboardData blackboardData;
        [SerializeField] private CustomLogger logger;
        [SerializeField] private ShapeType currentShape = ShapeType.Circle;

        public Vector2 FrameVelocity
        {
            get => frameVelocity;
            set => frameVelocity = value;
        }

        public bool IsDashing { get; private set; }

        // Variable jump height toggle
        [SerializeField] private bool enableVariableJumpHeight = true;
        private bool shouldRotate = true;
        [SerializeField] private ShapeStats currentStats;

        //Rotation variables
        private float currentRotation;
        private float targetRotation;
        private int lastRotationDirection;

        //Colliders
        private PolygonCollider2D polygonCollider;
        private CircleCollider2D circleCollider;
        private BoxCollider2D boxCollider;


        private Rigidbody2D rb;
        private Vector2 frameVelocity;
        private FrameInput frameInput;

// Assuming you have a list of available shapes
        List<ShapeType> availableShapes = new List<ShapeType>
            { ShapeType.Circle, ShapeType.Square, ShapeType.Triangle };

        [SerializeField] private Transform objectToRotate;
        private float time;


        protected void Awake()
        {
            References.InitializeCharacterStats(ref stats);
            References.InitializeInputReader(ref inputReader);
            References.InitializeBlackboardData(ref blackboardData);
            References.InitializeCustomLogger(ref logger);

            rb = GetComponent<Rigidbody2D>();
            objectToRotate = transform;
            polygonCollider = GetComponent<PolygonCollider2D>();
            circleCollider = GetComponent<CircleCollider2D>();
            boxCollider = GetComponent<BoxCollider2D>();

            _remainingJumps = currentStats.maxJumps;
        }

        void Start()
        {
            currentRotation = objectToRotate.eulerAngles.z;
            targetRotation = currentRotation;
            lastRotationDirection = 0;

            CurrentLives = maxLives;
            frameInput = new FrameInput();
            HandleShapeChange(currentShape);
        }

        private void OnEnable()
        {
            inputReader.MoveEvent += OnMoveEvent;
            inputReader.JumpDownEvent += OnJumpDownEvent;
            inputReader.JumpHeldEvent += OnJumpHeldEvent;
            inputReader.DashEvent += OnDashEvent;
            inputReader.ShapeSwitchEvent += OnShapeSwitchEvent;
            inputReader.SelectShapeEvent += SelectShapeEvent;
        }

        private void OnDisable()
        {
            if (inputReader == null) return;

            inputReader.MoveEvent -= OnMoveEvent;
            inputReader.JumpDownEvent -= OnJumpDownEvent;
            inputReader.JumpHeldEvent -= OnJumpHeldEvent;
            inputReader.DashEvent -= OnDashEvent;
            inputReader.ShapeSwitchEvent -= OnShapeSwitchEvent;
            inputReader.SelectShapeEvent -= SelectShapeEvent;
            rb.linearVelocity = Vector2.zero;
            frameVelocity = Vector2.zero;
        }

        private void OnMoveEvent(Vector2 obj)
        {
            frameInput.Move = obj;
            if (stats.SnapInput)
            {
                frameInput.Move.x = Mathf.Abs(frameInput.Move.x) < stats.HorizontalDeadZoneThreshold
                    ? 0
                    : Mathf.Sign(frameInput.Move.x);
                frameInput.Move.y = Mathf.Abs(frameInput.Move.y) < stats.VerticalDeadZoneThreshold
                    ? 0
                    : Mathf.Sign(frameInput.Move.y);
            }
        }

        private void OnJumpDownEvent(bool obj)
        {
            frameInput.JumpDown = obj;
            if (frameInput.JumpDown)
            {
                _timeJumpWasPressed = time;
                _jumpToConsume = true;
            }
        }

        private void OnJumpHeldEvent(bool obj)
        {
            frameInput.JumpHeld = obj;
        }

        private void OnDashEvent(bool obj)
        {
            frameInput.DashDown = obj;
            if (frameInput.DashDown)
            {
                TryDash();
            }
        }

        private void OnShapeSwitchEvent(int obj)
        {
            // Find the current index in the list
            int currentIndex = availableShapes.IndexOf(currentShape);

            // Calculate the new index based on the input `obj`
            int newIndex = (currentIndex + obj) % availableShapes.Count;

            // Handle negative indices to wrap around correctly
            if (newIndex < 0)
                newIndex += availableShapes.Count;

            // Update the current shape
            currentShape = availableShapes[newIndex];

            // Handle the shape change
            HandleShapeChange(currentShape);
        }


        private void SelectShapeEvent(ShapeType obj)
        {
            if (obj == currentShape)
            {
                return;
            }

            currentShape = obj;
            HandleShapeChange(currentShape);
        }

        void Update()
        {
            time += Time.deltaTime;
            float movementMagnitude = new Vector2(frameInput.Move.x, frameInput.Move.y).magnitude;
            TrackingCamera.Instance.SetZoomBasedOnMovement(movementMagnitude, 0.3f);
#if UNITY_EDITOR
            UpdateShapeChangesDuringRuntime(currentShape);
#endif
        }

        public void StopInputFor(float time)
        {
            StartCoroutine(StopInput(time));
        }

        private IEnumerator StopInput(float time)
        {
            inputReader.DisableInput();
            frameVelocity.x = 0f;
            yield return new WaitForSeconds(time);
            inputReader.EnableInput();
        }


        void FixedUpdate()
        {
            if (blackboardData.GetValue<GameState>("CurrentGameState") != GameState.Playing)
            {
                return;
            }

            CheckCollisions();

            HandleJump();
            HandleDirection();

            if (shouldRotate)
            {
                HandleRotation();
            }

            HandleGravity();

            ApplyMovement();
        }

        #region Check Collisions

        //Collision Check Vars
        private RaycastHit2D _groundHit;
        private RaycastHit2D _headHit;
        private float _frameLeftGrounded = float.MinValue;
        private bool _isGrounded;

        void CheckCollisions()
        {
            IsGrounded();
            CheckWallCollision();
        }


        private void IsGrounded()
        {
            Vector2 boxCastOrigin = Vector2.zero, boxCastSize = Vector2.zero;
            float rayLengthOffset = 0f;
            switch (currentShape)
            {
                case ShapeType.Circle:
                    // Offset by the radius to position the origin at the bottom of the circle
                    boxCastOrigin = new Vector2(transform.position.x, transform.position.y - circleCollider.radius);
                    // Use the circle's diameter (radius * 2) for the width, and the GroundDetectionRayLength for height
                    boxCastSize = new Vector2(circleCollider.radius * 2f - 0.1f, stats.GroundDetectionRayLength);
                    break;

                case ShapeType.Square:
                    rayLengthOffset = 0.12f;

                    // Use the box's width, and the GroundDetectionRayLength for the vertical cast distance
                    boxCastSize = new Vector2(boxCollider.size.x - 0.1f,
                        stats.GroundDetectionRayLength + rayLengthOffset);
                    // Offset by half the height of the box to set the origin near the bottom edge
                    boxCastOrigin = new Vector2(transform.position.x,
                        (transform.position.y - boxCollider.size.y / 2f) - boxCastSize.y / 2);

                    break;

                case ShapeType.Triangle:
                    rayLengthOffset = 0.26f;
                    (Vector2 lowestVertex1, Vector2 lowestVertex2, Vector2 highestVertex) =
                        GameUtilities.GetTriangleVertices(polygonCollider);
                    // Calculate the midpoint of the base (lowest two vertices)
                    Vector2 midpointBase = (lowestVertex1 + lowestVertex2) / 2f;

                    // Use the polygon's bounding box size for the width, and ground detection for height
                    boxCastSize = new Vector2(polygonCollider.bounds.size.x - 0.1f,
                        stats.GroundDetectionRayLength + rayLengthOffset);
                    // Set the boxCastOrigin to the midpoint of the bottom edge
                    boxCastOrigin = new Vector2(midpointBase.x, midpointBase.y - boxCastSize.y / 2);


                    break;
            }

            bool _groundHit = Physics2D.BoxCast(boxCastOrigin, boxCastSize, 0f, Vector2.down,
                stats.GroundDetectionRayLength + rayLengthOffset, stats.groundLayer);
            BumpedHead();
            // Landed on the Ground
            if (!_isGrounded && _groundHit)
            {
                switch (currentShape)
                {
                    case ShapeType.Circle:
                        break;
                    case ShapeType.Square:
                        if (!_dashToConsume)
                        {
                            TrackingCamera.Instance.Shake(0.2f);
                        }

                        break;
                    case ShapeType.Triangle:
                        break;
                }

                _isGrounded = true;
                _coyoteUsable = true;
                _bufferedJumpUsable = true;
                _endedJumpEarly = false;
                _remainingJumps = currentStats.maxJumps; // Reset jumps when grounded
                GroundedChanged?.Invoke(true, Mathf.Abs(frameVelocity.y));
            }
            // Left the Ground
            else if (_isGrounded && !_groundHit)
            {
                _isGrounded = false;
                _frameLeftGrounded = time;
                GroundedChanged?.Invoke(false, 0);
            }

            #region Debug Visualisation

            if (stats.debugShowIsGroundedBox)
            {
                DebugHandlers.DrawBoxCastBox(
                    boxCastOrigin, // Origin of the BoxCast
                    boxCastSize, // Size of the BoxCast
                    Quaternion.identity, // Rotation of the BoxCast
                    Vector2.down, // Direction of the cast (can be Vector2.down or any other direction)
                    stats.GroundDetectionRayLength + rayLengthOffset, // Length of the ray
                    _isGrounded // Boolean to determine the color
                );
            }

            #endregion
        }

        private void BumpedHead()
        {
            Vector2 boxCastOrigin = Vector2.zero, boxCastSize = Vector2.zero;
            float originOffset = 0.06f;
            switch (currentShape)
            {
                case ShapeType.Circle:
                    // Origin: set at the top of the circle (bounds.max.y)
                    boxCastOrigin = new Vector2(transform.position.x, circleCollider.bounds.max.y + originOffset);
                    // Box size: width is proportional to the circle's radius, height is HeadDetectionRayLength
                    boxCastSize = new Vector2(circleCollider.radius * stats.HeadWidth, stats.HeadDetectionRayLength);
                    break;

                case ShapeType.Square:
                    // Origin: set at the top of the square (bounds.max.y)
                    boxCastOrigin = new Vector2(transform.position.x, boxCollider.bounds.max.y + originOffset);
                    // Box size: width is proportional to the square's width, height is HeadDetectionRayLength
                    boxCastSize = new Vector2(boxCollider.size.x * stats.HeadWidth, stats.HeadDetectionRayLength);
                    break;

                case ShapeType.Triangle:
                    (Vector2 lowestVertex1, Vector2 lowestVertex2, Vector2 highestVertex) =
                        GameUtilities.GetTriangleVertices(polygonCollider);
                    // Calculate the midpoint of the base (lowest two vertices)
                    Vector2 midpointBase = (lowestVertex1 + lowestVertex2) / 2f;

                    // Calculate the boxCastOrigin to be between the highest vertex and the midpoint of the base
                    boxCastOrigin = new Vector2((highestVertex.x + midpointBase.x) / 2f,
                        highestVertex.y + originOffset);

                    // Set the boxCastSize (proportional to the width of the triangle's bounding box and head detection ray length)
                    boxCastSize = new Vector2(polygonCollider.bounds.size.x * stats.HeadWidth,
                        stats.HeadDetectionRayLength);
                    break;
            }

            bool _headHit = Physics2D.BoxCast(boxCastOrigin, boxCastSize, 0f, Vector2.up, stats.HeadDetectionRayLength,
                stats.groundLayer);

            // Hit a Ceiling
            if (_headHit) frameVelocity.y = Mathf.Min(0, frameVelocity.y);

            #region Debug Visualisation

            if (stats.debugShowHeadBumpBox)
            {
                DebugHandlers.DrawBoxCastBox(
                    boxCastOrigin, // Origin of the BoxCast
                    boxCastSize, // Size of the BoxCast
                    Quaternion.identity, // Rotation of the BoxCast
                    Vector2.up, // Direction of the cast (can be Vector2.down or any other direction)
                    stats.HeadDetectionRayLength, // Length of the ray
                    _headHit // Boolean to determine the color
                );
            }

            #endregion
        }

        private void CheckWallCollision()
        {
            Vector2 leftBoxCastOrigin = Vector2.zero, rightBoxCastOrigin = Vector2.zero, boxCastSize = Vector2.zero;
            float rayLength = 0.1f;
            switch (currentShape)
            {
                case ShapeType.Circle:
                    boxCastSize = new Vector2(rayLength, circleCollider.bounds.size.y - 0.3f);
                    leftBoxCastOrigin = new Vector2(circleCollider.bounds.min.x + boxCastSize.x * 0.3f,
                        circleCollider.bounds.center.y);
                    rightBoxCastOrigin = new Vector2(circleCollider.bounds.max.x - boxCastSize.x * 0.3f,
                        circleCollider.bounds.center.y);
                    break;

                case ShapeType.Square:
                    boxCastSize = new Vector2(rayLength, boxCollider.bounds.size.y - 0.3f);
                    leftBoxCastOrigin = new Vector2(boxCollider.bounds.min.x + boxCastSize.x * 0.3f,
                        boxCollider.bounds.center.y);
                    rightBoxCastOrigin = new Vector2(boxCollider.bounds.max.x - boxCastSize.x * 0.3f,
                        boxCollider.bounds.center.y);

                    break;

                case ShapeType.Triangle:
                    boxCastSize = new Vector2(rayLength, polygonCollider.bounds.size.y - 0.3f);
                    leftBoxCastOrigin = new Vector2(polygonCollider.bounds.min.x + boxCastSize.x * 0.3f,
                        polygonCollider.bounds.center.y);
                    rightBoxCastOrigin = new Vector2(polygonCollider.bounds.max.x - boxCastSize.x * 0.3f,
                        polygonCollider.bounds.center.y);
                    break;
            }

            LayerMask wallLayerMask = ~LayerMask.GetMask("Ground", "Player"); // Exclude Player1 and Player2 layers
            bool _wallHitLeft =
                Physics2D.BoxCast(leftBoxCastOrigin, boxCastSize, 0f, Vector2.left, rayLength, wallLayerMask);
            bool _wallHitRight =
                Physics2D.BoxCast(rightBoxCastOrigin, boxCastSize, 0f, Vector2.right, rayLength, wallLayerMask);
            if (_wallHitLeft || _wallHitRight)
            {
                shouldRotate = false;
            }
            else
            {
                shouldRotate = true;
            }

            if (stats.debugShowIsGroundedBox)
            {
                DebugHandlers.DrawBoxCastBox(
                    leftBoxCastOrigin, // Origin of the BoxCast
                    boxCastSize, // Size of the BoxCast
                    Quaternion.identity, // Rotation of the BoxCast
                    Vector2.left, // Direction of the cast (can be Vector2.down or any other direction)
                    rayLength, // Length of the ray
                    _wallHitLeft // Boolean to determine the color
                );
                DebugHandlers.DrawBoxCastBox(
                    rightBoxCastOrigin, // Origin of the BoxCast
                    boxCastSize, // Size of the BoxCast
                    Quaternion.identity, // Rotation of the BoxCast
                    Vector2.right, // Direction of the cast (can be Vector2.down or any other direction)
                    rayLength, // Length of the ray
                    _wallHitRight // Boolean to determine the color
                );
            }
        }

        #endregion

        #region Jump

        private bool _jumpToConsume;
        private bool _bufferedJumpUsable;
        private bool _endedJumpEarly;
        private bool _coyoteUsable;
        private float _timeJumpWasPressed;
        private int _remainingJumps;

        private bool HasBufferedJump => _bufferedJumpUsable && time < _timeJumpWasPressed + currentStats.jumpBuffer;

        private bool CanUseCoyote =>
            _coyoteUsable && !_isGrounded && time < _frameLeftGrounded + currentStats.coyoteTime;

        private void HandleJump()
        {
            if (enableVariableJumpHeight)
            {
                if (!_endedJumpEarly && !_isGrounded && !frameInput.JumpHeld && rb.linearVelocity.y > 0)
                    _endedJumpEarly = true;
            }

            if (!_jumpToConsume && !HasBufferedJump) return;

            if (_isGrounded || CanUseCoyote || _remainingJumps > 0)
            {
                ExecuteJump();
            }

            _jumpToConsume = false;
        }

        private void ExecuteJump()
        {
            _endedJumpEarly = false;
            _timeJumpWasPressed = 0;
            _bufferedJumpUsable = false;
            _coyoteUsable = false;
            frameVelocity.y = currentStats.jumpPower;
            _remainingJumps--; // Set the rotation on the Z-axis to 0
            Jumped?.Invoke();
        }

        #endregion

        #region Handle Horizontal Direction

        private void HandleDirection()
        {
            if (frameInput.Move.x == 0)
            {
                var deceleration = _isGrounded ? currentStats.groundDeceleration : currentStats.airDeceleration;
                frameVelocity.x = Mathf.MoveTowards(frameVelocity.x, 0, deceleration * Time.fixedDeltaTime);
            }
            else
            {
                frameVelocity.x = Mathf.MoveTowards(frameVelocity.x, frameInput.Move.x * currentStats.maxSpeed,
                    currentStats.groundAcceleration * Time.fixedDeltaTime);
            }
        }

        #endregion

        #region Rotation

        private void HandleRotation()
        {
            // Determine the rotation direction based on input: 
            // -1 for left, 1 for right, 0 if no input (Mathf.Approximately handles floating-point precision issues)
            int rotationDirection = Mathf.Approximately(frameInput.Move.x, 0f) ? 0 : (frameInput.Move.x > 0 ? -1 : 1);

            // Calculate the amount of rotation based on the object's horizontal velocity (slower or faster based on speed)
            float rotationAmount = CalculateRotationAmount(Mathf.Abs(rb.linearVelocity.x));

            // If the rotation direction changed, reset the target rotation to align with the nearest side
            if (rotationDirection != 0 && rotationDirection != lastRotationDirection)
            {
                ResetTargetRotation(rotationDirection);
            }

            // Store the last known rotation direction
            lastRotationDirection = rotationDirection;

            // If there is no input and the velocity is below the stop threshold, align the shape to the nearest side
            if (rotationDirection == 0 && Mathf.Abs(rb.linearVelocity.x) < currentStats.rotationStopThreshold)
            {
                AlignToNearestSide();
            }
            else
            {
                // Handle rotation based on the current shape type (Square, Triangle, Circle)
                switch (currentShape)
                {
                    case ShapeType.Square:
                        // Update the target rotation in 90-degree increments for squares
                        UpdateTargetRotation(90f, rotationDirection);
                        break;
                    case ShapeType.Triangle:
                        // Update the target rotation in 120-degree increments for triangles
                        UpdateTargetRotation(120f, rotationDirection);
                        break;
                    case ShapeType.Circle:
                        // Continuous rotation for circles (no snapping)
                        UpdateTargetRotation(90f, rotationDirection);
                        // currentRotation += rotationAmount * rotationDirection;
                        break;
                }

                currentRotation = Mathf.MoveTowardsAngle(currentRotation, targetRotation, rotationAmount);
            }

            // Ensure the rotation remains within 0 to 360 degrees
            currentRotation = Mathf.Repeat(currentRotation, 360f);
            // Apply the calculated rotation to the object
            rb.MoveRotation(currentRotation);
        }

        private void ResetTargetRotation(int newDirection)
        {
            // Determine angle increment based on shape (90� for Square, 120� for Triangle)
            float angleIncrement = currentShape == ShapeType.Square ? 90f : 120f;

            // Snap to the nearest valid angle (multiples of 90� or 120�)
            targetRotation = Mathf.Round(currentRotation / angleIncrement) * angleIncrement;

            // Adjust target rotation by one step in the direction of input (newDirection)
            targetRotation += angleIncrement * newDirection;
        }

        private void UpdateTargetRotation(float angleIncrement, int rotationDirection)
        {
            if (rotationDirection == 0) return; // No need to update if there's no rotation direction

            // Calculate the angle difference between the current rotation and the target rotation
            float angleDifference = Mathf.DeltaAngle(currentRotation, targetRotation);

            // If the angle difference is small or the rotation direction doesn't match the target, increment the target rotation
            if (Mathf.Abs(angleDifference) < 5f || !Mathf.Approximately(Mathf.Sign(angleDifference), rotationDirection))
            {
                targetRotation += angleIncrement * rotationDirection;
            }
        }

        private void AlignToNearestSide()
        {
            // Determine the angle increment based on shape (90� for Square, 120� for Triangle)
            float angleIncrement = (currentShape == ShapeType.Square | currentShape == ShapeType.Circle) ? 90f : 120f;

            // Snap the target rotation to the nearest valid side (0�, 90�, 180�, 270� for Square; 0�, 120�, 240� for Triangle)
            targetRotation = Mathf.Round(currentRotation / angleIncrement) * angleIncrement;

            // Smoothly rotate towards the target rotation
            currentRotation = Mathf.MoveTowardsAngle(currentRotation, targetRotation,
                currentStats.maxRotationSpeed * Time.fixedDeltaTime);
        }

        private float CalculateRotationAmount(float xVelocity)
        {
            // Normalize the velocity (0 to 1) based on the max speed of the object
            float normalizedVelocity = Mathf.Clamp01(xVelocity / currentStats.maxSpeed);

            // Lerp between the minimum and maximum rotation speeds based on normalized velocity
            float rotationSpeed = Mathf.Lerp(currentStats.minRotationSpeed, currentStats.maxRotationSpeed,
                normalizedVelocity);

            // Return the calculated rotation speed, factoring in rotationSpeedFactor to scale the rotation effect
            return rotationSpeed * currentStats.rotationSpeedFactor * Time.fixedDeltaTime;
        }

        #endregion

        #region Gravity

        private void HandleGravity()
        {
            if (IsDashing)
            {
                return;
            }

            if (_isGrounded && frameVelocity.y <= 0f)
            {
                frameVelocity.y = currentStats.groundGravity;
            }
            else
            {
                var inAirGravity = currentStats.airGravity;
                if (enableVariableJumpHeight && _endedJumpEarly && frameVelocity.y > 0)
                    inAirGravity *= currentStats.jumpEndEarlyGravityModifier;
                frameVelocity.y = Mathf.MoveTowards(frameVelocity.y, -currentStats.maxFallSpeed,
                    inAirGravity * Time.fixedDeltaTime);
            }
        }

        #endregion

        #region External Forces

        private IEnumerator ApplyForceOverTime(Rigidbody2D rb, Vector2 direction)
        {
            IsDashing = true;
            float duration = 0.3f; // Duration of the knockback effect
            float elapsedTime = 0f; // Time elapsed since the start
            Vector2 totalForce = direction; // Total knockback force
            Vector2 forcePerSecond = totalForce / duration; // Force per second (linear)

            while (elapsedTime < duration)
            {
                // Increment elapsed time
                elapsedTime += Time.fixedDeltaTime;

                // Calculate the linear force for this frame
                Vector2 frameForce = forcePerSecond * Time.fixedDeltaTime;

                // Apply linear knockback force
                rb.AddForce(frameForce, ForceMode2D.Force);
                // Wait for the next frame
                yield return null;
            }

            IsDashing = false;
        }

        #endregion

        #region Dash

        //Change  it to private after testing
        private bool _dashToConsume = true;
        private float _lastDashTime;


        private void TryDash()
        {
            if (currentStats.isDashAllowed && _dashToConsume &&
                Time.time >= _lastDashTime + currentStats.dashCooldown)
            {
                Vector2 dashDirection = Vector2.zero;
                switch (currentShape)
                {
                    case ShapeType.Circle:
                        if (_isGrounded)
                        {
                            dashDirection = new Vector2(frameInput.Move.normalized.x, 0);
                            TrackingCamera.Instance.Shake(0.1f, -dashDirection);
                        }
                        else
                        {
                            float rayDistance = 0.8f;
                            RaycastHit2D hit = Physics2D.Raycast(
                                new Vector2(transform.position.x, transform.position.y - circleCollider.radius),
                                Vector2.down, rayDistance, stats.groundLayer);
                            Color color = hit ? Color.green : Color.red;
                            if (hit)
                            {
                                logger.Verbose(LogCategories.Gameplay, "Dashed in buffer");
                                dashDirection = new Vector2(frameInput.Move.normalized.x, 0);
                            }

                            Debug.DrawRay(
                                new Vector2(transform.position.x, transform.position.y - circleCollider.radius),
                                Vector2.down * rayDistance, color, 5f);
                        }

                        StartCoroutine(ApplyForceOverTime(rb, dashDirection * currentStats.dashPower));
                        //rb.AddForce(dashDirection * currentStats.dashPower, ForceMode2D.Force);
                        break;
                    case ShapeType.Square:
                        if (!_isGrounded)
                        {
                            dashDirection = Vector2.down * Mathf.Sign(transform.localScale.x);
                            StartCoroutine(ApplyForceOverTime(rb, dashDirection * currentStats.dashPower));
                        }

                        break;
                    case ShapeType.Triangle:
                        if (!_isGrounded)
                        {
                            dashDirection = new Vector2(frameInput.Move.normalized.x, 0);
                            TrackingCamera.Instance.Shake(0.08f, -dashDirection);
                            StartCoroutine(ApplyForceOverTime(rb, dashDirection * currentStats.dashPower));
                            rb.linearVelocity = Vector2.zero;
                            frameVelocity = Vector2.zero;
                        }

                        break;
                }

                // StartCoroutine(ApplyForceOverTime(rb, dashDirection * currentStats.dashPower));
                _dashToConsume = false;
                _lastDashTime = Time.time;
                DashPerformed?.Invoke();

                StartCoroutine(ResetDashAfterDelay(currentStats.dashCooldown));
            }
        }

        private IEnumerator ResetDashAfterDelay(float delay)
        {
            yield return new WaitForSeconds(delay);
            _lastDashTime = 0;
            _dashToConsume = true;
        }

        #endregion

        #region Apply Forces

        private void ApplyMovement()
        {
            // Target velocity
            Vector2 targetVelocity = frameVelocity;

            // Current velocity
            Vector2 currentVelocity = rb.linearVelocity;

            // Calculate the force required to reach the target velocity
            Vector2 requiredForce = rb.mass * (targetVelocity - currentVelocity) / Time.fixedDeltaTime;

            // Apply the force to the Rigidbody2D
            rb.AddForce(requiredForce, ForceMode2D.Force);
            //   rb.velocity = frameVelocity;
        }

        #endregion

        #region Handle Shape Change

        private void HandleShapeChange(ShapeType currentShape)
        {
            blackboardData.SetValue("CurrentShapeType", currentShape);
            ShapeChanged?.Invoke(currentShape);
            logger.Info(LogCategories.Gameplay, $"Shape Changed to {currentShape}");
            // Reset rotation and scale
            transform.rotation = Quaternion.identity;
            transform.localScale = Vector3.one;
            // Handle movement and rotation based on shape
            switch (currentShape)
            {
                case ShapeType.Circle:
                    ApplyCircleBehavior();
                    break;
                case ShapeType.Square:
                    ApplySquareBehavior();
                    break;
                case ShapeType.Triangle:
                    ApplyTriangleBehavior();
                    break;
            }
        }

        #endregion

        #region Shape Behaviors

        void ApplyCircleBehavior()
        {
            currentStats = stats.circleStats;
            polygonCollider.enabled = false;
            boxCollider.enabled = false;
            circleCollider.enabled = true;
        }

        void ApplySquareBehavior()
        {
            currentStats = stats.squareStats;
            polygonCollider.enabled = false;
            boxCollider.enabled = true;
            circleCollider.enabled = false;
        }

        void ApplyTriangleBehavior()
        {
            currentStats = stats.triangleStats;
            polygonCollider.enabled = true;
            circleCollider.enabled = false;
            boxCollider.enabled = false;
        }

        #endregion

        #region Handle Hit/Death

        public void OnHit()
        {
            CurrentLives -= 1;
        }

        public void ResetLives()
        {
            CurrentLives = maxLives;
        }

        #endregion

        #region Jump Arc Gizmos

        private void OnDrawGizmos()
        {
            if (stats.showWalkJumpArc)
            {
                PolygonCollider2D polygonCollider = GetComponent<PolygonCollider2D>();
                CircleCollider2D circleCollider = GetComponent<CircleCollider2D>();
                BoxCollider2D boxCollider = GetComponent<BoxCollider2D>();

                /* DebugHandlers.DrawJumpArc(
                     transform.position,
                     currentShape,
                     _currentStats.maxSpeed,
                     _isFacingRight,
                     _stats,
                     _currentStats,
                     circleCollider,
                     boxCollider,
                     polygonCollider,
                     Color.white
                 );*/
            }
        }

        #endregion

        #region OnValidate function for Editor

#if UNITY_EDITOR
        private void OnValidate()
        {
            References.InitializeInputReader(ref inputReader);
            References.InitializeBlackboardData(ref blackboardData);
            References.InitializeCustomLogger(ref logger);
            References.InitializeCharacterStats(ref stats);

            UpdateShapeChangesDuringRuntime(currentShape);
        }

        private void UpdateShapeChangesDuringRuntime(ShapeType currentShape)
        {
            transform.GetComponentInChildren<CharacterAnimator>().OnShapeChanged(currentShape);
            switch (currentShape)
            {
                case ShapeType.Circle:
                    currentStats = stats.circleStats;
                    break;
                case ShapeType.Square:
                    currentStats = stats.squareStats;
                    break;
                case ShapeType.Triangle:
                    currentStats = stats.triangleStats;
                    break;
            }
        }

#endif

        #endregion
    }
}