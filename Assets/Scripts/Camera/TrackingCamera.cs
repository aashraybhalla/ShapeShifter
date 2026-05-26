using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class TrackingCamera : MonoBehaviour
{
    #region Singleton
    public static TrackingCamera Instance { get; private set; }

    private void Awake()
    {
        if (Instance == null)
            Instance = this;
        else
            Destroy(gameObject);
    }
    #endregion

    #region Serialized Fields
    [Header("Target Settings")]
    [SerializeField] private Transform target;
    [SerializeField] private Vector3 offset = new Vector3(0, 0, -10);

    [Header("Movement Settings")]
    [SerializeField] private float smoothTime = 0.3f;
    [SerializeField] private float maxSpeed = 10f;

    [Header("Spring System")]
    [SerializeField] private AnimationCurve springStrengthCurve = AnimationCurve.Linear(0, 100, 10, 50);
    [SerializeField] private AnimationCurve dampingCurve = AnimationCurve.Linear(0, 5, 10, 15);
    [SerializeField] private float maxSpringDistance = 10f;
    [SerializeField] private float maxDampingVelocity = 10f;

    [Header("Zoom Settings")]
    [SerializeField] private float zoomedInSize = 5f;
    [SerializeField] private float zoomedOutSize = 8f;
    [SerializeField] private float zoomSpeed = 2f;

    [Header("Shake Settings")]
    [SerializeField] private float maxShakeAmount = 0.7f;
    [SerializeField] private float shakeDecayRate = 1.0f;
    #endregion

    #region Private Fields
    private Camera mainCamera;
    private Vector3 velocity = Vector3.zero;
    private Vector3 currentPosition;
    private float currentZoomTarget;
    private ShakeState shakeState;
    #endregion

    #region Initialization
    private void Start()
    {
        InitializeComponents();
        InitializePosition();
    }

    private void InitializeComponents()
    {
        mainCamera = GetComponent<Camera>();
        if (mainCamera == null)
            Debug.LogError("Camera component not found!");
        if (target == null)
            Debug.LogWarning("No target set for camera to follow!");

        shakeState = new ShakeState();
    }

    private void InitializePosition()
    {
        if (target != null)
        {
            currentPosition = target.position + offset;
            transform.position = currentPosition;
        }
        currentZoomTarget = zoomedInSize;
    }
    #endregion

    #region Update Logic
    private void LateUpdate()
    {
        if (!IsValid()) return;

        UpdateZoom();
        UpdatePosition();
        ApplyShake();
    }

    private bool IsValid() => target != null && mainCamera != null;

    private void UpdateZoom()
    {
        mainCamera.orthographicSize = Mathf.Lerp(
            mainCamera.orthographicSize,
            currentZoomTarget,
            zoomSpeed * Time.deltaTime
        );
    }

    private void UpdatePosition()
    {
        Vector3 desiredPosition = target.position + offset;
        Vector3 newPosition = CalculateSpringMotion(desiredPosition);
        Vector3 smoothedPosition = Vector3.SmoothDamp(
            transform.position,
            newPosition,
            ref velocity,
            smoothTime,
            maxSpeed
        );

        transform.position = smoothedPosition;
    }

    private Vector3 CalculateSpringMotion(Vector3 desiredPosition)
    {
        Vector3 displacement = desiredPosition - currentPosition;

        // Calculate spring force
        float distanceRatio = displacement.magnitude / maxSpringDistance;
        float springStrength = springStrengthCurve.Evaluate(distanceRatio);
        Vector3 springForce = displacement * springStrength;

        // Calculate damping force
        float velocityRatio = velocity.magnitude / maxDampingVelocity;
        float damping = dampingCurve.Evaluate(velocityRatio);
        Vector3 dampingForce = -velocity * damping;

        // Apply forces
        Vector3 acceleration = (springForce + dampingForce);
        velocity += acceleration * Time.deltaTime;
        velocity = Vector3.ClampMagnitude(velocity, maxSpeed);

        currentPosition += velocity * Time.deltaTime;
        return currentPosition;
    }

    private void ApplyShake()
    {
        shakeState.Update(Time.deltaTime, shakeDecayRate);
        Vector3 shakeOffset = CalculateShakeOffset();
        transform.position += shakeOffset;
    }

    private Vector3 CalculateShakeOffset()
    {
        Vector3 shakeOffset = Vector3.Scale(
            Random.insideUnitSphere,
            shakeState.Direction
        ) * shakeState.CurrentAmount;

        shakeOffset.z = 0; // Keep shake 2D
        return shakeOffset;
    }
    #endregion

    #region Public Methods
    public void SetZoomBasedOnMovement(float movementMagnitude, float threshold)
    {
        currentZoomTarget = movementMagnitude > threshold ? zoomedOutSize : zoomedInSize;
    }

    public void Shake(float intensity, Vector3 direction)
    {
        direction = direction.normalized;
        float newShakeAmount = Mathf.Min(shakeState.CurrentAmount + intensity, maxShakeAmount);
        shakeState.SetShake(newShakeAmount, direction);
    }

    // Overload for backward compatibility
    public void Shake(float intensity)
    {
        Shake(intensity, Vector3.one);
    }
    #endregion

    #region Helper Classes
    private class ShakeState
    {
        public float CurrentAmount { get; private set; }
        public Vector3 Direction { get; private set; }
        private float shakeVelocity;

        public ShakeState()
        {
            CurrentAmount = 0f;
            Direction = Vector3.one;
            shakeVelocity = 0f;
        }

        public void SetShake(float amount, Vector3 direction)
        {
            CurrentAmount = amount;
            Direction = direction;
        }

        public void Update(float deltaTime, float decayRate)
        {
            CurrentAmount = Mathf.SmoothDamp(
                CurrentAmount,
                0,
                ref shakeVelocity,
                decayRate
            );
        }
    }
    #endregion
}
