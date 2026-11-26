using System;
using UnityEngine;
using Joint = PoseJointProvider.Joint;

[DisallowMultipleComponent]
[RequireComponent(typeof(PoseJointProvider))]
public sealed class DrumStrikeDetector : MonoBehaviour
{
    public enum Hand { Left, Right }

    [SerializeField, Range(0f, 1f)] private float minConfidence = 0.5f;
    [SerializeField, Min(0.01f)] private float maxSampleGap = 0.25f;
    [Tooltip("Heights are measured above the shoulder in units of shoulder width.")]
    [SerializeField, Min(0.01f)] private float raiseHeight = 0.23f;
    [SerializeField] private float strikeHeight = 0.05f;
    [SerializeField, Min(0.01f)] private float minTravel = 0.23f;
    [Tooltip("Shoulder widths per second.")]
    [SerializeField, Min(0.01f)] private float minDownSpeed = 0.8f;
    [SerializeField, Min(0.01f)] private float swingWindow = 0.55f;
    [Tooltip("Minimum wrist rebound and downward travel for a following beat, in shoulder widths.")]
    [SerializeField, Min(0.01f)] private float repeatTravel = 0.12f;
    [SerializeField] private bool logStrikes = true;

    public event Action<Hand, long> StrikeDetected;

    private PoseJointProvider provider;
    private long lastTimestamp = -1;
    private ArmState left;
    private ArmState right;

    private struct ArmState
    {
        public bool HasSample;
        public bool Armed;
        public float PreviousHeight;
        public float PeakHeight;
        public long LastRaisedAt;
        public long LastStrikeAt;
        public bool FollowingStrike;
        public float LowHeight;
        public float RequiredTravel;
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

        lastTimestamp = -1;
        left = default;
        right = default;
    }

    private void OnValidate()
    {
        raiseHeight = Mathf.Max(raiseHeight, strikeHeight + 0.01f);
    }

    private void OnPoseUpdated()
    {
        long timestamp = provider.TimestampMillisec;
        if (timestamp < 0 || !TryRead(Joint.LeftShoulder, out Vector2 leftShoulder) ||
            !TryRead(Joint.RightShoulder, out Vector2 rightShoulder))
        {
            left = default;
            right = default;
            lastTimestamp = -1;
            return;
        }

        if (timestamp == lastTimestamp)
            return;

        float elapsed = (timestamp - lastTimestamp) * 0.001f;
        if (lastTimestamp < 0 || elapsed < 0f || elapsed > maxSampleGap)
        {
            left = default;
            right = default;
        }

        lastTimestamp = timestamp;
        float shoulderWidth = Vector2.Distance(leftShoulder, rightShoulder);
        if (shoulderWidth < 0.001f)
        {
            left = default;
            right = default;
            return;
        }

        bool leftStrike = Evaluate(ref left, Joint.LeftWrist, leftShoulder.y, shoulderWidth, timestamp, elapsed);
        bool rightStrike = Evaluate(ref right, Joint.RightWrist, rightShoulder.y, shoulderWidth, timestamp, elapsed);
        if (leftStrike)
            PublishStrike(Hand.Left, timestamp);
        if (rightStrike && isActiveAndEnabled)
            PublishStrike(Hand.Right, timestamp);
    }

    private bool Evaluate(ref ArmState arm, Joint wrist, float shoulderY, float shoulderWidth,
        long timestamp, float elapsed)
    {
        if (!TryRead(wrist, out Vector2 position))
        {
            arm = default;
            return false;
        }

        // Image Y increases downward.
        float height = (shoulderY - position.y) / shoulderWidth;
        return EvaluateHeight(ref arm, height, timestamp, elapsed);
    }

    private bool EvaluateHeight(ref ArmState arm, float height, long timestamp, float elapsed)
    {
        bool strike = false;
        if (arm.FollowingStrike && timestamp - arm.LastStrikeAt > swingWindow * 1000f)
            arm.FollowingStrike = false;

        if (arm.Armed && timestamp - arm.LastRaisedAt > swingWindow * 1000f)
            arm.Armed = false;

        if (!arm.Armed)
        {
            arm.LowHeight = arm.HasSample ? Mathf.Min(arm.LowHeight, height) : height;
            bool rebound = arm.FollowingStrike && height - arm.LowHeight >= repeatTravel;
            if (height >= raiseHeight || rebound)
            {
                arm.Armed = true;
                arm.RequiredTravel = rebound ? repeatTravel : minTravel;
                arm.PeakHeight = height;
                arm.LastRaisedAt = timestamp;
                arm.FollowingStrike = false;
            }
        }

        if (arm.Armed)
        {
            if (height >= arm.PeakHeight)
            {
                arm.PeakHeight = height;
                arm.LastRaisedAt = timestamp;
            }
            else if (height <= strikeHeight && height < arm.PreviousHeight)
            {
                float travel = arm.PeakHeight - height;
                float peakElapsed = (timestamp - arm.LastRaisedAt) * 0.001f;
                float downSpeed = Mathf.Max(travel / peakElapsed, (arm.PreviousHeight - height) / elapsed);
                strike = travel >= arm.RequiredTravel && downSpeed >= minDownSpeed;
                if (strike)
                {
                    arm.Armed = false;
                    arm.FollowingStrike = true;
                    arm.LastStrikeAt = timestamp;
                    arm.LowHeight = height;
                }
            }
        }
        arm.HasSample = true;
        arm.PreviousHeight = height;
        return strike;
    }

    private bool TryRead(Joint joint, out Vector2 position)
    {
        position = default;
        if (!provider.TryGetImageJoint(joint, out var sample) ||
            (sample.Visibility ?? 1f) < minConfidence || (sample.Presence ?? 1f) < minConfidence)
            return false;

        position = new Vector2(sample.Position.x * provider.ImageAspectRatio, sample.Position.y);
        return float.IsFinite(position.x) && float.IsFinite(position.y);
    }

    private void PublishStrike(Hand hand, long timestamp)
    {
        if (logStrikes)
            Debug.Log($"Drum strike: {hand} ({timestamp} ms)", this);

        StrikeDetected?.Invoke(hand, timestamp);
    }
}
