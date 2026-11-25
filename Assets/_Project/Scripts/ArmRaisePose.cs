using UnityEngine;

internal struct ArmRaisePose
{
    public bool Valid;
    public Vector2 Shoulder2D, Elbow2D, Wrist2D;
    public Vector3 Shoulder3D, Elbow3D, Wrist3D;

    public bool IsRaised(float minElbowAngle, float maxVerticalAngle, float minHeightRatio)
    {
        if (!Valid)
            return false;

        Vector3 upper = Shoulder3D - Elbow3D;
        Vector3 lower = Wrist3D - Elbow3D;
        Vector2 direction = Wrist2D - Shoulder2D;
        float length = Vector2.Distance(Shoulder2D, Elbow2D) + Vector2.Distance(Elbow2D, Wrist2D);
        if (upper.sqrMagnitude < 1e-8f || lower.sqrMagnitude < 1e-8f ||
            length < 0.0001f || direction.sqrMagnitude < 1e-8f)
            return false;

        return Vector3.Angle(upper, lower) >= minElbowAngle &&
               Vector2.Angle(direction, Vector2.down) <= maxVerticalAngle &&
               -direction.y >= length * minHeightRatio;
    }
}
