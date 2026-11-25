using System;
using UnityEngine;
using Joint = PoseJointProvider.Joint;
using JointSample = PoseJointProvider.JointSample;

[DisallowMultipleComponent]
[RequireComponent(typeof(PoseJointProvider))]
public sealed class ArmRaiseCoordinator : MonoBehaviour
{
    private const float HeldHeightRatioMultiplier = 0.7f;

    [Flags]
    public enum RaisedArms
    {
        None = 0,
        Left = 1,
        Right = 2,
        Both = Left | Right
    }

    [Header("UI")]
    [SerializeField] private TMPro.TMP_Text statusText;
    [SerializeField] private HorizontalArmGestureDetector horizontalGestures;

    [Header("Detection thresholds")]
    [SerializeField, Range(0.1f, 0.9f)] private float minHeightRatio = 0.45f;
    [SerializeField, Range(0f, 1f)] private float minConfidence = 0.5f;
    [SerializeField, Min(0f)] private float holdDuration = 0.2f;
    [Tooltip("Seconds a raised arm can fall below the detection threshold before it is released.")]
    [SerializeField, Min(0f)] private float releaseDuration = 0.25f;
    [SerializeField, Min(0.05f)] private float trackingTimeout = 0.5f;
    [SerializeField, Min(0.01f)] private float imageAspectRatio = 16f / 9f;

    private PoseJointProvider provider;
    private ArmState left;
    private ArmState right;
    private long lastTimestamp = -1;
    private double lastSampleTime;

    private struct ArmState
    {
        public bool IsRaised;
        private long? raisedSince;
        private long? unmatchedSince;

        public void Evaluate(bool? matches, long timestamp, int holdMilliseconds, int releaseMilliseconds)
        {
            if (unmatchedSince.HasValue && timestamp - unmatchedSince.Value >= releaseMilliseconds)
                this = default;

            if (matches == true)
            {
                unmatchedSince = null;
                raisedSince ??= timestamp;
                IsRaised = timestamp - raisedSince.Value >= holdMilliseconds;
                return;
            }

            if (!raisedSince.HasValue)
                return;

            // A visible lowered arm cancels a pending raise. Briefly missing
            // landmarks can be bridged while confirming or holding a raise.
            if ((!IsRaised && matches == false) || releaseMilliseconds == 0)
                this = default;
            else
                unmatchedSince ??= timestamp;
        }
    }

    public RaisedArms Current { get; private set; }

    /// <summary>
    /// Reports previous and current arm flags and the pose timestamp in milliseconds.
    /// A timestamp of -1 indicates a reset without a valid pose sample.
    /// </summary>
    public event Action<RaisedArms, RaisedArms, long> StateChanged;

    private void OnEnable()
    {
        provider = GetComponent<PoseJointProvider>();
        provider.PoseUpdated += OnPoseUpdated;
        if (horizontalGestures != null)
            horizontalGestures.StateChanged += OnHorizontalGestureChanged;
        RefreshStatusText();
    }

    private void OnDisable()
    {
        if (provider != null)
            provider.PoseUpdated -= OnPoseUpdated;

        if (horizontalGestures != null)
            horizontalGestures.StateChanged -= OnHorizontalGestureChanged;

        ResetTracking(-1);
    }

    private void Update()
    {
        if (lastTimestamp >= 0 && (!provider || !provider.isActiveAndEnabled ||
            Time.realtimeSinceStartupAsDouble - lastSampleTime >= trackingTimeout))
        {
            ResetTracking(-1);
        }
    }

    internal void SetImageSize(int width, int height)
    {
        if (width > 0 && height > 0)
            imageAspectRatio = (float)width / height;

        if (horizontalGestures != null)
            horizontalGestures.SetImageSize(width, height);
    }

    private void OnPoseUpdated()
    {
        long timestamp = provider.TimestampMillisec;
        if (timestamp < 0)
        {
            ResetTracking(timestamp);
            return;
        }

        double now = Time.realtimeSinceStartupAsDouble;
        if (lastTimestamp >= 0 && (timestamp < lastTimestamp ||
            timestamp - lastTimestamp >= trackingTimeout * 1000f ||
            now - lastSampleTime >= trackingTimeout))
            ResetTracking(-1);

        if (!isActiveAndEnabled || timestamp == lastTimestamp)
            return;

        lastSampleTime = now;
        lastTimestamp = timestamp;
        int holdMilliseconds = Mathf.RoundToInt(holdDuration * 1000f);
        int releaseMilliseconds = Mathf.RoundToInt(releaseDuration * 1000f);
        left.Evaluate(Matches(Joint.LeftShoulder, Joint.LeftElbow, Joint.LeftWrist, left.IsRaised),
            timestamp, holdMilliseconds, releaseMilliseconds);
        right.Evaluate(Matches(Joint.RightShoulder, Joint.RightElbow, Joint.RightWrist, right.IsRaised),
            timestamp, holdMilliseconds, releaseMilliseconds);

        var arms = (left.IsRaised ? RaisedArms.Left : RaisedArms.None) |
                   (right.IsRaised ? RaisedArms.Right : RaisedArms.None);
        SetState(arms, timestamp);
    }

    // Null represents an arm whose joints were not reliably tracked.
    private bool? Matches(Joint shoulder, Joint elbow, Joint wrist, bool wasRaised)
    {
        if (!TryReadJoint(shoulder, out var shoulderPosition) ||
            !TryReadJoint(elbow, out var elbowPosition) ||
            !TryReadJoint(wrist, out var wristPosition))
            return null;

        // MediaPipe image Y increases downwards. Normalize the lift to the
        // projected arm length, so a bent or outward raised arm can qualify.
        float armLength = Vector2.Distance(shoulderPosition, elbowPosition) +
                          Vector2.Distance(elbowPosition, wristPosition);
        float lift = shoulderPosition.y - wristPosition.y;
        float requiredRatio = wasRaised ? minHeightRatio * HeldHeightRatioMultiplier : minHeightRatio;
        return armLength > 0.0001f && lift >= armLength * requiredRatio;
    }

    private bool TryReadJoint(Joint joint, out Vector2 imagePosition)
    {
        imagePosition = default;
        if (!provider.TryGetImageJoint(joint, out var image) || !IsConfident(image))
            return false;

        imagePosition = new Vector2(image.Position.x * imageAspectRatio, image.Position.y);
        return true;
    }

    private bool IsConfident(JointSample sample)
    {
        return (sample.Visibility ?? 1f) >= minConfidence && (sample.Presence ?? 1f) >= minConfidence;
    }

    private void ResetTracking(long timestamp)
    {
        left = default;
        right = default;
        lastTimestamp = -1;
        SetState(RaisedArms.None, timestamp);
    }

    private void SetState(RaisedArms arms, long timestamp)
    {
        if (arms == Current)
            return;

        var previous = Current;
        Current = arms;
        RefreshStatusText();
        StateChanged?.Invoke(previous, arms, timestamp);
    }

    private void RefreshStatusText()
    {
        if (statusText == null)
            return;

        string raisedLabel = GetGestureLabel(Current);
        string horizontalLabel = horizontalGestures != null
            ? HorizontalArmGestureDetector.GetGestureLabel(horizontalGestures.Current)
            : string.Empty;

        if (horizontalLabel.Length == 0)
            statusText.text = raisedLabel;
        else if (Current == RaisedArms.None)
            statusText.text = horizontalLabel;
        else
            statusText.text = raisedLabel + "\n" + horizontalLabel;
    }

    private void OnHorizontalGestureChanged(HorizontalArmGestureDetector.Gesture previous,
        HorizontalArmGestureDetector.Gesture current, long timestamp) => RefreshStatusText();

    public static string GetGestureLabel(RaisedArms arms)
    {
        return arms switch
        {
            RaisedArms.Left => "Giơ tay trái",
            RaisedArms.Right => "Giơ tay phải",
            RaisedArms.Both => "Giơ cả hai tay",
            _ => "Đang chờ động tác"
        };
    }
}
