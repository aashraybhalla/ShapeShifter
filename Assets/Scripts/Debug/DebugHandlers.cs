using System.Collections.Generic;
using UnityEngine;

public static class DebugHandlers
{
   
    public static void DrawJumpArc(Vector2 position,
                                   ShapeType currentShape,
                                   float moveSpeed,
                                   bool isFacingRight,
                                   ScriptableCharacterStats stats,
                                   ShapeStats shapeStats,
                                   CircleCollider2D circleCollider,
                                   BoxCollider2D boxCollider,
                                   PolygonCollider2D polygonCollider,
                                     Color arcColor = default)
    {
        // Determine the start position based on the shape type
        //Need to rework this to be accurate
        Vector2 startPosition;
        switch (currentShape)
        {
            case ShapeType.Circle:
                startPosition = new Vector2(position.x, position.y - circleCollider.radius);
                break;
            case ShapeType.Square:
                startPosition = new Vector2(position.x, position.y - boxCollider.size.y / 2);
                break;
            case ShapeType.Triangle:
                (Vector2 lowestVertex1, Vector2 lowestVertex2, _) = GameUtilities.GetTriangleVertices(polygonCollider);
                // Calculate the midpoint of the base (lowest two vertices)
                Vector2 midpointBase = (lowestVertex1 + lowestVertex2) / 2f;
                startPosition = new Vector2(midpointBase.x, midpointBase.y);
                break;
            default:
                startPosition = position;
                break;
        }

        if (arcColor == default)
            arcColor = Color.yellow;

        List<Vector2> jumpArcPoints = CalculateJumpArc(startPosition, shapeStats.jumpPower, shapeStats.maxFallSpeed, shapeStats.airGravity, moveSpeed, 2f, stats.arcResolution);

        // Draw jump arc
        Gizmos.color = arcColor;
        for (int i = 0; i < jumpArcPoints.Count - 1; i++)
        {
            Gizmos.DrawLine(jumpArcPoints[i], jumpArcPoints[i + 1]);
        }

        // Visualize jump buffer
        Gizmos.color = Color.blue;
        Gizmos.DrawWireSphere(startPosition, shapeStats.jumpBuffer);

        // Visualize coyote time
        Gizmos.color = Color.green;
        Vector2 coyoteEndPos = startPosition + Vector2.right * moveSpeed * shapeStats.coyoteTime;
        Gizmos.DrawLine(startPosition, coyoteEndPos);

        // Visualize max jumps
        Gizmos.color = Color.red;
        for (int i = 1; i <= shapeStats.maxJumps; i++)
        {
            Vector2 jumpPos = startPosition + Vector2.up * (i * 0.5f);
            Gizmos.DrawLine(jumpPos - Vector2.right * 0.25f, jumpPos + Vector2.right * 0.25f);
        }

        // Visualize max jump height
        Vector2 maxHeightPoint = jumpArcPoints[0];
        for (int i = 1; i < jumpArcPoints.Count; i++)
        {
            if (jumpArcPoints[i].y > maxHeightPoint.y)
                maxHeightPoint = jumpArcPoints[i];
        }
        Gizmos.color = Color.cyan;
        Gizmos.DrawLine(startPosition, new Vector2(startPosition.x, maxHeightPoint.y));
        Gizmos.DrawLine(new Vector2(startPosition.x, maxHeightPoint.y), maxHeightPoint);
    }
    private static List<Vector2> CalculateJumpArc(Vector2 startPos, float jumpPower, float maxFallSpeed, float airGravity, float moveSpeed, float simulationTime, int resolution)
    {
        List<Vector2> points = new List<Vector2>();
        Vector2 velocity = new Vector2(moveSpeed, jumpPower);

        for (int i = 0; i <= resolution; i++)
        {
            float simulatedTime = (float)i / resolution * simulationTime;
            Vector2 point = CalculatePositionAtTime(startPos, velocity, simulatedTime, maxFallSpeed, airGravity);
            points.Add(point);

            // Stop if we hit the ground
            if (point.y < startPos.y)
                break;
        }

        return points;
    }

    private static Vector2 CalculatePositionAtTime(Vector2 startPos, Vector2 startVelocity, float time, float maxFallSpeed, float airGravity)
    {
        float x = startPos.x + startVelocity.x * time;
        float y = startPos.y + startVelocity.y * time - 0.5f * airGravity * time * time;

        // Apply max fall speed
        float verticalVelocity = startVelocity.y - airGravity * time;
        verticalVelocity = Mathf.Max(verticalVelocity, -maxFallSpeed);
        y = startPos.y + startVelocity.y * time + 0.5f * verticalVelocity * time;

        return new Vector2(x, y);
    }

    public static float CalculateMaxJumpHeight(ShapeStats currentStats, bool isVariableJumpHeightEnabled)
    {
        float gravity = currentStats.airGravity;
        float initialVelocity = currentStats.jumpPower;

        // Calculate height for a single jump
        // Use the equation: h = v^2 / (2 * g)
        float singleJumpHeight = (initialVelocity * initialVelocity) / (2 * gravity);

        // Calculate total height for all jumps
        float totalJumpHeight = singleJumpHeight * currentStats.maxJumps;

        // If variable jump height is enabled, the actual height might be less
        if (isVariableJumpHeightEnabled)
        {
            Debug.Log("Note: Variable jump height is enabled. Actual jump height may be less than the calculated maximum.");
        }

        return totalJumpHeight;
    }
    //Draws just the box at where it is currently hitting.
    public static void DrawBoxCastOnHit(Vector3 origin, Vector3 castSize, Quaternion orientation, Vector3 direction, float hitInfoDistance,bool isHit)
    {
        origin = CastCenterOnCollision(origin, direction, hitInfoDistance);
        Vector3 halfExtents = castSize / 2;
        Color rayColor = isHit ? Color.green : Color.red;
        DrawBox(origin, halfExtents, orientation, rayColor);
    }

    //Draws the full box from start of cast to its end distance. Can also pass in hitInfoDistance instead of full distance
    public static void DrawBoxCastBox(Vector3 origin, Vector3 castSize, Quaternion orientation, Vector3 direction, float distance,bool isHit)
    {
        direction.Normalize();
        Vector3 halfExtents = castSize / 2;
        Color color=isHit? Color.green : Color.red;
        Box bottomBox = new Box(origin, halfExtents, orientation);
        Box topBox = new Box(origin + (direction * distance), halfExtents, orientation);

        Debug.DrawLine(bottomBox.BackBottomLeft, topBox.BackBottomLeft, color);
        Debug.DrawLine(bottomBox.BackBottomRight, topBox.BackBottomRight, color);
        Debug.DrawLine(bottomBox.BackTopLeft, topBox.BackTopLeft, color);
        Debug.DrawLine(bottomBox.BackTopRight, topBox.BackTopRight, color);
        Debug.DrawLine(bottomBox.FrontTopLeft, topBox.FrontTopLeft, color);
        Debug.DrawLine(bottomBox.FrontTopRight, topBox.FrontTopRight, color);
        Debug.DrawLine(bottomBox.FrontBottomLeft, topBox.FrontBottomLeft, color);
        Debug.DrawLine(bottomBox.FrontBottomRight, topBox.FrontBottomRight, color);

        DrawBox(bottomBox, color);
        DrawBox(topBox, color);
    }

    public static void DrawBox(Vector3 origin, Vector3 halfExtents, Quaternion orientation, Color color)
    {
        DrawBox(new Box(origin, halfExtents, orientation), color);
    }
    public static void DrawBox(Box box, Color color)
    {
        Debug.DrawLine(box.FrontTopLeft, box.FrontTopRight, color);
        Debug.DrawLine(box.FrontTopRight, box.FrontBottomRight, color);
        Debug.DrawLine(box.FrontBottomRight, box.FrontBottomLeft, color);
        Debug.DrawLine(box.FrontBottomLeft, box.FrontTopLeft, color);

        Debug.DrawLine(box.BackTopLeft, box.BackTopRight, color);
        Debug.DrawLine(box.BackTopRight, box.BackBottomRight, color);
        Debug.DrawLine(box.BackBottomRight, box.BackBottomLeft, color);
        Debug.DrawLine(box.BackBottomLeft, box.BackTopLeft, color);

        Debug.DrawLine(box.FrontTopLeft, box.BackTopLeft, color);
        Debug.DrawLine(box.FrontTopRight, box.BackTopRight, color);
        Debug.DrawLine(box.FrontBottomRight, box.BackBottomRight, color);
        Debug.DrawLine(box.FrontBottomLeft, box.BackBottomLeft, color);
    }

    public struct Box
    {
        public Vector3 LocalFrontTopLeft { get; private set; }
        public Vector3 LocalFrontTopRight { get; private set; }
        public Vector3 LocalFrontBottomLeft { get; private set; }
        public Vector3 LocalFrontBottomRight { get; private set; }
        public Vector3 LocalBackTopLeft { get { return -LocalFrontBottomRight; } }
        public Vector3 LocalBackTopRight { get { return -LocalFrontBottomLeft; } }
        public Vector3 LocalBackBottomLeft { get { return -LocalFrontTopRight; } }
        public Vector3 LocalBackBottomRight { get { return -LocalFrontTopLeft; } }

        public Vector3 FrontTopLeft { get { return LocalFrontTopLeft + Origin; } }
        public Vector3 FrontTopRight { get { return LocalFrontTopRight + Origin; } }
        public Vector3 FrontBottomLeft { get { return LocalFrontBottomLeft + Origin; } }
        public Vector3 FrontBottomRight { get { return LocalFrontBottomRight + Origin; } }
        public Vector3 BackTopLeft { get { return LocalBackTopLeft + Origin; } }
        public Vector3 BackTopRight { get { return LocalBackTopRight + Origin; } }
        public Vector3 BackBottomLeft { get { return LocalBackBottomLeft + Origin; } }
        public Vector3 BackBottomRight { get { return LocalBackBottomRight + Origin; } }

        public Vector3 Origin { get; private set; }

        public Box(Vector3 origin, Vector3 halfExtents, Quaternion orientation) : this(origin, halfExtents)
        {
            Rotate(orientation);
        }
        public Box(Vector3 origin, Vector3 halfExtents)
        {
            this.LocalFrontTopLeft = new Vector3(-halfExtents.x, halfExtents.y, -halfExtents.z);
            this.LocalFrontTopRight = new Vector3(halfExtents.x, halfExtents.y, -halfExtents.z);
            this.LocalFrontBottomLeft = new Vector3(-halfExtents.x, -halfExtents.y, -halfExtents.z);
            this.LocalFrontBottomRight = new Vector3(halfExtents.x, -halfExtents.y, -halfExtents.z);

            this.Origin = origin;
        }


        public void Rotate(Quaternion orientation)
        {
            LocalFrontTopLeft = RotatePointAroundPivot(LocalFrontTopLeft, Vector3.zero, orientation);
            LocalFrontTopRight = RotatePointAroundPivot(LocalFrontTopRight, Vector3.zero, orientation);
            LocalFrontBottomLeft = RotatePointAroundPivot(LocalFrontBottomLeft, Vector3.zero, orientation);
            LocalFrontBottomRight = RotatePointAroundPivot(LocalFrontBottomRight, Vector3.zero, orientation);
        }
    }

    //This should work for all cast types
    static Vector3 CastCenterOnCollision(Vector3 origin, Vector3 direction, float hitInfoDistance)
    {
        return origin + (direction.normalized * hitInfoDistance);
    }

    static Vector3 RotatePointAroundPivot(Vector3 point, Vector3 pivot, Quaternion rotation)
    {
        Vector3 direction = point - pivot;
        return pivot + rotation * direction;
    }
}