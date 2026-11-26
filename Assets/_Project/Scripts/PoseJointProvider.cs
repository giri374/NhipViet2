using System;
using Mediapipe.Tasks.Vision.PoseLandmarker;
using UnityEngine;

/// <summary>
/// Shares the first detected pose with gesture detectors on Unity's main thread.
/// Feed this component from the existing PoseLandmarkerRunner.
/// </summary>
public sealed class PoseJointProvider : MonoBehaviour
{
    public const int JointCount = 33;

    public enum Joint
    {
        Nose,
        LeftEyeInner, LeftEye, LeftEyeOuter,
        RightEyeInner, RightEye, RightEyeOuter,
        LeftEar, RightEar, LeftMouth, RightMouth,
        LeftShoulder, RightShoulder, LeftElbow, RightElbow, LeftWrist, RightWrist,
        LeftPinky, RightPinky, LeftIndex, RightIndex, LeftThumb, RightThumb,
        LeftHip, RightHip, LeftKnee, RightKnee, LeftAnkle, RightAnkle,
        LeftHeel, RightHeel, LeftFootIndex, RightFootIndex
    }

    public readonly struct JointSample
    {
        public Vector3 Position { get; }
        public float? Visibility { get; }
        public float? Presence { get; }

        internal JointSample(float x, float y, float z, float? visibility, float? presence)
        {
            Position = new Vector3(x, y, z);
            Visibility = visibility;
            Presence = presence;
        }
    }

    private sealed class PoseBuffer
    {
        public readonly JointSample[] Image = new JointSample[JointCount];
        public readonly JointSample[] World = new JointSample[JointCount];
        public bool HasImage;
        public bool HasWorld;
        public long TimestampMillisec;
    }

    private readonly object poseLock = new object();
    private PoseBuffer pending = new PoseBuffer();
    private PoseBuffer current = new PoseBuffer();
    private bool acceptingResults;
    private bool hasPending;

    /// <summary>
    /// Raised on the main thread for each published sample, including empty poses.
    /// Read the sample through TryGetImageJoint and TryGetWorldJoint.
    /// </summary>
    public event Action PoseUpdated;

    // These properties and the joint getters are for main-thread consumers.
    public bool HasPose => current.HasImage || current.HasWorld;
    public long TimestampMillisec { get; private set; } = -1;
    public float ImageAspectRatio { get; private set; } = 16f / 9f;

    internal void SetImageSize(int width, int height)
    {
        if (width > 0 && height > 0)
            ImageAspectRatio = (float)width / height;
    }

    private void OnEnable()
    {
        lock (poseLock)
        {
            acceptingResults = true;
        }
    }

    private void OnDisable()
    {
        lock (poseLock)
        {
            acceptingResults = false;
            hasPending = false;
        }

        current.HasImage = false;
        current.HasWorld = false;
        TimestampMillisec = -1;
    }

    /// <summary>
    /// May be called from a MediaPipe worker thread. Pass the image's timestamp
    /// from the runner, in milliseconds. Submit default when tracking finds no pose.
    /// </summary>
    public void SubmitPoseResult(PoseLandmarkerResult result, long timestampMillisec)
    {
        lock (poseLock)
        {
            if (!acceptingResults)
                return;

            // Copy now because PoseLandmarkerRunner can reuse the result's lists.
            var image = result.poseLandmarks;
            var world = result.poseWorldLandmarks;
            var imageJoints = image != null && image.Count > 0 ? image[0].landmarks : null;
            var worldJoints = world != null && world.Count > 0 ? world[0].landmarks : null;
            pending.HasImage = imageJoints != null && imageJoints.Count >= JointCount;
            pending.HasWorld = worldJoints != null && worldJoints.Count >= JointCount;

            if (pending.HasImage)
            {
                for (int i = 0; i < JointCount; i++)
                {
                    var joint = imageJoints[i];
                    pending.Image[i] = new JointSample(joint.x, joint.y, joint.z, joint.visibility, joint.presence);
                }
            }

            if (pending.HasWorld)
            {
                for (int i = 0; i < JointCount; i++)
                {
                    var joint = worldJoints[i];
                    pending.World[i] = new JointSample(joint.x, joint.y, joint.z, joint.visibility, joint.presence);
                }
            }

            pending.TimestampMillisec = timestampMillisec;
            hasPending = true;
        }
    }

    private void Update()
    {
        lock (poseLock)
        {
            if (!hasPending)
                return;

            // If results arrive faster than Update, publish the latest one.
            var previous = current;
            current = pending;
            pending = previous;
            hasPending = false;
        }

        TimestampMillisec = current.TimestampMillisec;
        PoseUpdated?.Invoke();
    }

    /// <summary>
    /// Raw MediaPipe image coordinates. X/Y are normalized by image width/height.
    /// The origin is at the top left of the image MediaPipe processed.
    /// </summary>
    public bool TryGetImageJoint(Joint joint, out JointSample sample)
    {
        return TryGetJoint(joint, current.HasImage, current.Image, out sample);
    }

    /// <summary>
    /// Raw MediaPipe 3D coordinates in meters, relative to the midpoint of the hips.
    /// Uses MediaPipe axes.
    /// </summary>
    public bool TryGetWorldJoint(Joint joint, out JointSample sample)
    {
        return TryGetJoint(joint, current.HasWorld, current.World, out sample);
    }

    private static bool TryGetJoint(Joint joint, bool hasData, JointSample[] samples, out JointSample sample)
    {
        int index = (int)joint;
        if (!hasData || index < 0 || index >= JointCount)
        {
            sample = default;
            return false;
        }

        sample = samples[index];
        return true;
    }
}
