using System;
using UnityEngine;
using Joint = PoseJointProvider.Joint;

[DisallowMultipleComponent]
[RequireComponent(typeof(PoseJointProvider))]
public sealed class ClapGestureDetector : MonoBehaviour
{
    private const long ReleaseHoldMillisec = 180;
    private const long MaxSampleGapMillisec = 250;

    private static readonly Joint[] LeftFingers = { Joint.LeftIndex, Joint.LeftPinky, Joint.LeftThumb };
    private static readonly Joint[] RightFingers = { Joint.RightIndex, Joint.RightPinky, Joint.RightThumb };

    [SerializeField, Range(0f, 1f)] private float minLandmarkConfidence = 0.25f;
    [Tooltip("Count a clap when a pair of fingertips is this close, relative to shoulder width in the image.")]
    [SerializeField, Min(0.05f)] private float fingerContactRatio = 0.30f;
    [Tooltip("The nearest fingertips must remain this far apart briefly to count the next contact immediately.")]
    [SerializeField, Min(0.1f)] private float fingerReleaseRatio = 0.48f;
    [Tooltip("Seconds between claps while the fingertips remain close.")]
    [SerializeField, Min(0.05f)] private float repeatInterval = 0.5f;
    [Tooltip("Keep emitting claps while the hands stay together.")]
    [SerializeField] private bool repeatWhileHeld = true;

    private PoseJointProvider provider;
    private bool fingersTogether;
    private long lastPoseTimestamp = -1;
    private long releaseStartedAt = -1;
    private long repeatStartedAt = -1;

    public event Action Clapped;

    private void OnEnable()
    {
        provider = GetComponent<PoseJointProvider>();
        provider.PoseUpdated += OnPoseUpdated;
    }

    private void OnDisable()
    {
        if (provider != null)
            provider.PoseUpdated -= OnPoseUpdated;

        fingersTogether = false;
        lastPoseTimestamp = -1;
        ResetTiming();
    }

    private void OnValidate()
    {
        fingerReleaseRatio = Mathf.Max(fingerReleaseRatio, fingerContactRatio + 0.05f);
    }

    private void OnPoseUpdated()
    {
        long timestamp = provider.TimestampMillisec;
        if (timestamp < lastPoseTimestamp || timestamp - lastPoseTimestamp > MaxSampleGapMillisec)
            ResetTiming();

        if (timestamp == lastPoseTimestamp)
            return;

        lastPoseTimestamp = timestamp;
        if (timestamp < 0)
            return;

        float distance = GetClosestFingersDistance();
        if (!float.IsFinite(distance))
        {
            ResetTiming();
            return;
        }

        float distanceRatio = distance / GetReferenceWidth();
        if (fingersTogether && distanceRatio >= fingerReleaseRatio)
        {
            repeatStartedAt = -1;
            UpdateRelease(timestamp);
            return;
        }

        if (!fingersTogether && distanceRatio > fingerContactRatio)
            return;

        releaseStartedAt = -1;
        if (repeatStartedAt < 0)
            repeatStartedAt = timestamp;

        if (fingersTogether && (!repeatWhileHeld || timestamp - repeatStartedAt < repeatInterval * 1000f))
            return;

        fingersTogether = true;
        repeatStartedAt = timestamp;
        Clapped?.Invoke();
    }

    private void ResetTiming()
    {
        releaseStartedAt = -1;
        repeatStartedAt = -1;
    }

    private void UpdateRelease(long timestamp)
    {
        // One noisy frame of fingertip tracking must not re-arm the clap.
        if (releaseStartedAt < 0)
            releaseStartedAt = timestamp;

        if (timestamp - releaseStartedAt >= ReleaseHoldMillisec)
        {
            fingersTogether = false;
            releaseStartedAt = -1;
        }
    }

    private float GetClosestFingersDistance()
    {
        float closestSquared = float.PositiveInfinity;
        foreach (var left in LeftFingers)
        {
            if (!TryReadImageJoint(left, out var leftPosition))
                continue;

            foreach (var right in RightFingers)
            {
                if (TryReadImageJoint(right, out var rightPosition))
                    closestSquared = Mathf.Min(closestSquared, (leftPosition - rightPosition).sqrMagnitude);
            }
        }

        return Mathf.Sqrt(closestSquared);
    }

    private float GetReferenceWidth()
    {
        if (TryReadImageJoint(Joint.LeftShoulder, out var leftShoulder) &&
            TryReadImageJoint(Joint.RightShoulder, out var rightShoulder))
            return Mathf.Max(0.15f, Vector2.Distance(leftShoulder, rightShoulder));

        // Use an image-height reference when the player is cropped above the shoulders.
        return 0.30f;
    }

    private bool TryReadImageJoint(Joint joint, out Vector2 position)
    {
        position = default;
        if (!provider.TryGetImageJoint(joint, out var sample) ||
            !((sample.Visibility ?? 1f) >= minLandmarkConfidence &&
              (sample.Presence ?? 1f) >= minLandmarkConfidence))
            return false;

        position = new Vector2(sample.Position.x * provider.ImageAspectRatio, sample.Position.y);
        return float.IsFinite(position.x) && float.IsFinite(position.y);
    }
}
