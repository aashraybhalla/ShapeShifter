using DG.Tweening;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

[System.Serializable]
public enum MovementType
{
    Linear,
    Smooth,
    EaseInOut,
    EaseIn,
    EaseOut,
    Custom
}
public static class GameUtilities
{
    public static (Vector2 lowestVertex1, Vector2 lowestVertex2, Vector2 highestVertex) GetTriangleVertices(PolygonCollider2D polygonCollider)
    {
        // Get the local-space vertices of the triangle's polygon collider
        Vector2[] vertices = polygonCollider.points;

        Vector2 lowestVertex1 = Vector2.positiveInfinity;
        Vector2 lowestVertex2 = Vector2.positiveInfinity;
        Vector2 highestVertex = Vector2.negativeInfinity;

        // Iterate through the vertices to find the two lowest and the highest (the top vertex)
        foreach (Vector2 vertex in vertices)
        {
            // Convert the local-space vertex position to world-space
            Vector2 worldVertex = polygonCollider.transform.TransformPoint(vertex);

            // Find the lowest vertices (these form the base on the ground)
            if (worldVertex.y < lowestVertex1.y)
            {
                lowestVertex2 = lowestVertex1;
                lowestVertex1 = worldVertex;
            }
            else if (worldVertex.y < lowestVertex2.y)
            {
                lowestVertex2 = worldVertex;
            }

            // Track the highest vertex
            if (worldVertex.y > highestVertex.y)
            {
                highestVertex = worldVertex;
            }
        }

        return (lowestVertex1, lowestVertex2, highestVertex);
    }
    public static void TakeDamageWithClamp(this IDamageable damageable, float damageAmount)
    {
        damageable.Health = Mathf.Max(0, damageable.Health - damageAmount);

        if (damageable.Health <= 0 && !damageable.IsDead)
        {
            damageable.Die();
        }
    }
    public static void ApplyStretchAndSquash(Transform transform, Vector3 originalScale, float squashFactor, float duration)
    {
        DOTween.Kill(transform);
        Sequence sequence = DOTween.Sequence();
        Transform transform1 = transform.parent;
        //Find z rotation of parent in angle
        float zRotation = Mathf.Abs(transform1.eulerAngles.z);
        // Normalize zRotation to be between 0 and 360 degrees
        float normalizedRotation = Mathf.Repeat(zRotation, 360f);
        const float epsilon = 0.1f; // Tolerance value for floating-point comparison
        if (Mathf.Abs(normalizedRotation - 90) < epsilon || Mathf.Abs(normalizedRotation - 270) < epsilon)
        {
            sequence.Append(transform.DOScaleY(originalScale.x * squashFactor, duration));
            sequence.Append(transform.DOScaleY(originalScale.x, duration));
        }
        if (Mathf.Abs(normalizedRotation - 0) < epsilon || Mathf.Abs(normalizedRotation - 180) < epsilon)
        {
            sequence.Append(transform.DOScaleX(originalScale.x * squashFactor, duration));
            sequence.Append(transform.DOScaleX(originalScale.x, duration));
        }

    }
    public static AnimationCurve MovementTypeToCurve(MovementType movementType)
    {

        AnimationCurve curve = new AnimationCurve();
        switch (movementType)
        {
            case MovementType.Linear:
                curve = AnimationCurve.Linear(0f, 0f, 1f, 1f);
                break;
            case MovementType.Smooth:
                curve = new AnimationCurve(
                     new Keyframe(0f, 0f, 1.5f, 0f),   // Gradual start
                     new Keyframe(1f, 1f, 0f, 1.5f)    // Gradual end
                );
                break;
            case MovementType.EaseInOut:
                curve = new AnimationCurve(
                      new Keyframe(0f, 0f, 0f, 2f),   // Starts slowly (flat in-tangent, sharp out-tangent)
                        new Keyframe(1f, 1f, 2f, 0f)    // Ends slowly (sharp in-tangent, flat out-tangent)
                );
                break;
            case MovementType.EaseIn:
                curve = new AnimationCurve(
                      new Keyframe(0f, 0f, 0f, 0f),   // Starts slow(flat tangent)
                      new Keyframe(1f, 1f, 4f, 4f)    // Ends fast (steep tangent)
                );
                break;
            case MovementType.EaseOut:
                curve = new AnimationCurve(
                       new Keyframe(0f, 0f, 4f, 4f),   // Starts fast (steep tangent)
                       new Keyframe(1f, 1f, 0f, 0f)    // Ends slow (flat tangent)
                );
                break;
        }
        return curve;
    }

}
