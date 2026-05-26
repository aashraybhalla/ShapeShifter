using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public struct ShapeStats
{
    [Header("MOVEMENT")]
    [Tooltip("The top horizontal movement speed")]
    public float maxSpeed;//14f

    [Tooltip("The player's capacity to gain horizontal speed")]
    public float groundAcceleration;//120

    [Tooltip("The pace at which the player comes to a stop")]
    public float groundDeceleration;//60

    [Tooltip("Deceleration in air only after stopping input mid-air")]
    public float airDeceleration;//30

    [Header("Rotation")]
    [Tooltip("Multiplier to control overall rotation speed. Higher values increase the speed of rotation.")]
    public float rotationSpeedFactor;//1f

    [Tooltip("Minimum rotation speed when the object is moving at very low velocities.")]
    public float minRotationSpeed;// 45

    [Tooltip("Maximum rotation speed when the object is moving at full velocity.")]
    public float maxRotationSpeed;// 360

    [Tooltip("Threshold for velocity below which the object is considered stopped and will align to the nearest side.")]
    public float rotationStopThreshold;//0.1f

    [Header("JUMP")]
    [Tooltip("The immediate velocity applied when jumping")]
    public float jumpPower;//36

    [Tooltip("The maximum number of jumps allowed")]
    public int maxJumps;//1 or 2

    [Tooltip("The maximum vertical movement speed")]
    public float maxFallSpeed;//40

    [Tooltip("A constant downward force applied while grounded. Helps on slopes"), Range(0f, -10f)]
    public float groundGravity;//-1.5f

    [Tooltip("The player's capacity to gain fall speed. a.k.a. In Air Gravity")]
    public float airGravity;//110

    [Tooltip("The gravity multiplier added when jump is released early")]
    public float jumpEndEarlyGravityModifier;//3

    [Tooltip("The time before coyote jump becomes unusable. Coyote jump allows jump to execute even after leaving a ledge")]
    public float coyoteTime;//0.15f

    [Tooltip("The amount of time we buffer a jump. This allows jump input before actually hitting the ground")]
    public float jumpBuffer;//0.2f

    [Header("DASH")]
    [Tooltip("Is the Shape allowed to dash")]
    public bool isDashAllowed;
    [Tooltip("The immediate velocity applied when dashing")]
    public float dashPower;//25

    [Tooltip("The cooldown duration for dash")]
    public float dashCooldown;//1
}
[CreateAssetMenu (fileName = "CharacterStats", menuName = "Game/CharacterStats")]
public class ScriptableCharacterStats : ScriptableObject
{
    [Header("Character Stats")]
    public ShapeStats circleStats;
    public ShapeStats squareStats;
    public ShapeStats triangleStats;


    [Header("LAYERS")]
    [Tooltip("Set this to the layer your player is on")]
    public LayerMask groundLayer;
    public float GroundDetectionRayLength = 0.02f;
    public float HeadDetectionRayLength = 0.02f;
    [Range(0f, 1f)] public float HeadWidth = 0.75f;

    [Header("INPUT")]
    [Tooltip("Makes all Input snap to an integer. Prevents gamepads from walking slowly. Recommended value is true to ensure gamepad/keybaord parity.")]
    public bool SnapInput = true;

    [Tooltip("Minimum input required before you mount a ladder or climb a ledge. Avoids unwanted climbing using controllers"), Range(0.01f, 0.99f)]
    public float VerticalDeadZoneThreshold = 0.3f;

    [Tooltip("Minimum input required before a left or right is recognized. Avoids drifting with sticky controllers"), Range(0.01f, 0.99f)]
    public float HorizontalDeadZoneThreshold = 0.1f;


    [Header("Debug")]
    public bool debugShowIsGroundedBox;
    public bool debugShowHeadBumpBox;
    [SerializeField]
    private bool debugMaxJumpHeight = false;
    [Header("Jump Visualisation Tool")]
    public bool showWalkJumpArc = false;
    public bool stopOnCollision = false;
    [Range(5, 100)] public int arcResolution = 20;
    [Range(0, 500)] public int visualizationSteps = 90;

#if UNITY_EDITOR
    private void OnValidate()
    {
        if (debugMaxJumpHeight)
        {
            float circleMaxJumpHeight = DebugHandlers.CalculateMaxJumpHeight(circleStats, false);
            float squareMaxJumpHeight = DebugHandlers.CalculateMaxJumpHeight(squareStats, false);
            float triangleMaxJumpHeight = DebugHandlers.CalculateMaxJumpHeight(triangleStats, false);
            Debug.Log("Circle Max Jump Height: " + circleMaxJumpHeight);
            Debug.Log("Square Max Jump Height: " + squareMaxJumpHeight);
            Debug.Log("Triangle Max Jump Height: " + triangleMaxJumpHeight);
        }
    }
#endif
}

