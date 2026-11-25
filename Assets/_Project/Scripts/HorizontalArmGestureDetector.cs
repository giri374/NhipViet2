using System;
using UnityEngine;
using Joint = PoseJointProvider.Joint;

[DisallowMultipleComponent]
[RequireComponent(typeof(PoseJointProvider))]
public sealed class HorizontalArmGestureDetector : MonoBehaviour
{
    [Flags]
    public enum Gesture
    {
        None = 0,
        LeftArmLeft = 1,
        LeftArmRight = 2,
        RightArmLeft = 4,
        RightArmRight = 8
    }

    private enum Direction { None, Left, Right }

    [SerializeField, Range(0f, 1f)] private float minConfidence = 0.5f;
    [SerializeField, Range(5f, 45f)] private float maxHorizontalAngle = 25f;
    [SerializeField, Min(0.05f)] private float minReachToTorsoRatio = 0.65f;
    [SerializeField, Min(0f)] private float holdDuration = 0.15f;
    [SerializeField, Min(0f)] private float releaseDuration = 0.12f;
    [SerializeField, Min(0.05f)] private float trackingTimeout = 0.5f;
    [SerializeField, Min(0.01f)] private float imageAspectRatio = 16f / 9f;
    [Tooltip("Enable if the preview is horizontally mirrored relative to the MediaPipe input.")]
    [SerializeField] private bool mirrorScreenDirection;

    private PoseJointProvider provider;
    private ArmState left;
    private ArmState right;
    private long lastTimestamp = -1;
    private double lastSampleTime;

    public Gesture Current { get; private set; }
    public event Action<Gesture, Gesture, long> StateChanged;

    private struct ArmState
    {
        public Direction Current;
        private Direction candidate;
        private long candidateSince;

        public void Evaluate(Direction direction, long timestamp, float holdMilliseconds, float releaseMilliseconds)
        {
            if (direction != candidate)
            {
                candidate = direction;
                candidateSince = timestamp;
            }

            float duration = direction == Direction.None ? releaseMilliseconds : holdMilliseconds;
            if (timestamp - candidateSince >= duration)
                Current = direction;
        }
    }

    private void OnEnable()
    {
        provider = GetComponent<PoseJointProvider>();
        provider.PoseUpdated += OnPoseUpdated;
    }

    private void OnDisable()
    {
        if (provider != null)
            provider.PoseUpdated -= OnPoseUpdated;

        ResetTracking();
    }

    private void Update()
    {
        if (lastTimestamp >= 0 && (!provider.isActiveAndEnabled ||
            Time.realtimeSinceStartupAsDouble - lastSampleTime >= trackingTimeout))
            ResetTracking();
    }

    internal void SetImageSize(int width, int height)
    {
        if (width > 0 && height > 0)
            imageAspectRatio = (float)width / height;
    }

    private void OnPoseUpdated()
    {
        long timestamp = provider.TimestampMillisec;
        if (timestamp < 0 || !provider.HasPose)
        {
            ResetTracking();
            return;
        }

        double now = Time.realtimeSinceStartupAsDouble;
        if (lastTimestamp >= 0 && (timestamp < lastTimestamp ||
            timestamp - lastTimestamp >= trackingTimeout * 1000f ||
            now - lastSampleTime >= trackingTimeout))
            ResetTracking();

        if (!isActiveAndEnabled || timestamp == lastTimestamp)
            return;

        lastTimestamp = timestamp;
        lastSampleTime = now;
        float scale = GetBodyScale();
        float holdMilliseconds = holdDuration * 1000f;
        float releaseMilliseconds = releaseDuration * 1000f;
        left.Evaluate(ReadArm(Joint.LeftShoulder, Joint.LeftWrist, scale),
            timestamp, holdMilliseconds, releaseMilliseconds);
        right.Evaluate(ReadArm(Joint.RightShoulder, Joint.RightWrist, scale),
            timestamp, holdMilliseconds, releaseMilliseconds);

        var leftGesture = left.Current switch
        {
            Direction.Left => Gesture.LeftArmLeft,
            Direction.Right => Gesture.LeftArmRight,
            _ => Gesture.None
        };
        var rightGesture = right.Current switch
        {
            Direction.Left => Gesture.RightArmLeft,
            Direction.Right => Gesture.RightArmRight,
            _ => Gesture.None
        };
        SetState(leftGesture | rightGesture, timestamp);
    }

    private Direction ReadArm(Joint shoulder, Joint wrist, float scale)
    {
        if (!TryReadImage(shoulder, out var shoulderPosition) ||
            !TryReadImage(wrist, out var wristPosition))
            return Direction.None;

        Vector2 reach = wristPosition - shoulderPosition;
        var direction = GetHorizontalDirection(reach);
        // With one shoulder out of frame, use a minimum reach in image-height units.
        float minReach = scale > 0f ? scale * minReachToTorsoRatio : 0.10f;
        return Mathf.Abs(reach.x) >= minReach ? direction : Direction.None;
    }

    private float GetBodyScale()
    {
        if (!TryReadImage(Joint.LeftShoulder, out var leftShoulder) ||
            !TryReadImage(Joint.RightShoulder, out var rightShoulder))
            return 0f;

        float scale = TryReadImage(Joint.LeftHip, out var leftHip) && TryReadImage(Joint.RightHip, out var rightHip)
            ? Vector2.Distance((leftShoulder + rightShoulder) * 0.5f, (leftHip + rightHip) * 0.5f)
            : Vector2.Distance(leftShoulder, rightShoulder) * 1.2f;

        return scale > 0.0001f ? scale : 0f;
    }

    private Direction GetHorizontalDirection(Vector2 offset)
    {
        if (Mathf.Abs(offset.x) <= 0.0001f ||
            Mathf.Abs(offset.y) > Mathf.Abs(offset.x) * Mathf.Tan(maxHorizontalAngle * Mathf.Deg2Rad))
            return Direction.None;

        return (offset.x > 0f) != mirrorScreenDirection ? Direction.Right : Direction.Left;
    }

    private bool TryReadImage(Joint joint, out Vector2 position)
    {
        position = default;
        if (!provider.TryGetImageJoint(joint, out var sample) || !IsConfident(sample))
            return false;

        position = new Vector2(sample.Position.x * imageAspectRatio, sample.Position.y);
        return true;
    }

    private bool IsConfident(PoseJointProvider.JointSample sample)
    {
        return (sample.Visibility ?? 1f) >= minConfidence && (sample.Presence ?? 1f) >= minConfidence;
    }

    public static string GetGestureLabel(Gesture gesture)
    {
        string leftLabel = (gesture & (Gesture.LeftArmLeft | Gesture.LeftArmRight)) switch
        {
            Gesture.LeftArmLeft => "Tay trái duỗi sang trái",
            Gesture.LeftArmRight => "Tay trái duỗi sang phải",
            _ => string.Empty
        };
        string rightLabel = (gesture & (Gesture.RightArmLeft | Gesture.RightArmRight)) switch
        {
            Gesture.RightArmLeft => "Tay phải duỗi sang trái",
            Gesture.RightArmRight => "Tay phải duỗi sang phải",
            _ => string.Empty
        };

        return leftLabel.Length > 0 && rightLabel.Length > 0
            ? leftLabel + "  |  " + rightLabel
            : leftLabel + rightLabel;
    }

    private void ResetTracking()
    {
        left = default;
        right = default;
        lastTimestamp = -1;
        SetState(Gesture.None, -1);
    }

    private void SetState(Gesture gesture, long timestamp)
    {
        if (Current == gesture)
            return;

        var previous = Current;
        Current = gesture;
        StateChanged?.Invoke(previous, gesture, timestamp);
    }
}
