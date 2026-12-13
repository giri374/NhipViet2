using System;
using Mediapipe.Unity.Sample;
using UnityEngine;
using Joint = PoseJointProvider.Joint;

namespace NhipViet.LanternRun
{
    [DisallowMultipleComponent]
    public sealed class LanternRunPoseInput : MonoBehaviour
    {
        [SerializeField] private PoseJointProvider pose;
        [SerializeField] private ClapGestureDetector clap;
        [SerializeField] private bool mirrorSteering = true;
        [SerializeField, Range(0.05f, 0.5f)] private float leanThreshold = 0.20f;
        [SerializeField, Range(0f, 1f)] private float minimumConfidence = 0.4f;

        private bool centered;
        private float lastLean;
        private float previousSample = float.NegativeInfinity;

        public bool Tracking => Time.unscaledTime - previousSample < 0.45f;
        public event Action<int> Steered;
        public event Action Boosted;

        private void OnEnable()
        {
            pose.PoseUpdated += ReadPose;
            clap.Clapped += OnClapped;
        }

        private void OnDisable()
        {
            pose.PoseUpdated -= ReadPose;
            clap.Clapped -= OnClapped;
            previousSample = float.NegativeInfinity;
            centered = false;
        }

        private void OnClapped() => Boosted?.Invoke();

        private void ReadPose()
        {
            if (!Read(Joint.LeftShoulder, out var leftShoulder) ||
                !Read(Joint.RightShoulder, out var rightShoulder) ||
                !Read(Joint.LeftHip, out var leftHip) ||
                !Read(Joint.RightHip, out var rightHip))
            {
                previousSample = float.NegativeInfinity;
                centered = false;
                return;
            }

            Vector2 torso = (leftShoulder + rightShoulder - leftHip - rightHip) * 0.5f;
            if (torso.y > -0.05f)
            {
                previousSample = float.NegativeInfinity;
                centered = false;
                return;
            }

            bool wasTracking = Tracking;
            if (!wasTracking)
                centered = false;
            previousSample = Time.unscaledTime;
            float lean = torso.x / -torso.y;
            lastLean = wasTracking ? Mathf.Lerp(lastLean, lean, 0.5f) : lean;

            // Returning upright arms the next lane change.
            if (Mathf.Abs(lastLean) <= leanThreshold * 0.55f)
                centered = true;
            else if (centered && Mathf.Abs(lastLean) >= leanThreshold)
            {
                centered = false;
                int direction = lastLean < 0f ? -1 : 1;
                // MediaPipe may already mirror the camera image before producing joints.
                bool imageMirrored = ImageSourceProvider.ImageSource?.GetTransformationOptions().flipHorizontally ?? false;
                Steered?.Invoke(mirrorSteering != imageMirrored ? -direction : direction);
            }
        }

        private bool Read(Joint joint, out Vector2 position)
        {
            position = default;
            if (!pose.TryGetImageJoint(joint, out var sample) ||
                (sample.Visibility ?? 1f) < minimumConfidence ||
                (sample.Presence ?? 1f) < minimumConfidence)
                return false;

            position = new Vector2(sample.Position.x * pose.ImageAspectRatio, sample.Position.y);
            return float.IsFinite(position.x) && float.IsFinite(position.y);
        }
    }
}
