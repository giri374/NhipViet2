using System;
using Mediapipe.Unity.Sample;
using UnityEngine;
using Joint = PoseJointProvider.Joint;

namespace NhipViet.LanternRun
{
    [DisallowMultipleComponent]
    public sealed class LanternRunPoseInput : MonoBehaviour
    {
        private const float SignalDisplayDuration = 0.65f;

        [SerializeField] private PoseJointProvider pose;
        [SerializeField] private ClapGestureDetector clap;
        [SerializeField] private bool mirrorSteering = true;
        [SerializeField, Range(0.05f, 0.5f)] private float leanThreshold = 0.20f;
        [SerializeField, Range(0.04f, 0.4f)]
        [Tooltip("Độ nghiêng cần tăng thêm về cùng phía sau lần đổi làn đầu tiên.")]
        private float additionalLeanThreshold = 0.12f;
        [SerializeField, Range(0f, 1f)] private float minimumConfidence = 0.4f;

        private bool centered;
        private float secondLeanTarget;
        private float lastLean;
        private float previousSample = float.NegativeInfinity;
        private float lastSteerSignal = float.NegativeInfinity;
        private float lastClapSignal = float.NegativeInfinity;

        public bool SteerSignalActive => Time.unscaledTime - lastSteerSignal < SignalDisplayDuration;
        public bool ClapSignalActive => Time.unscaledTime - lastClapSignal < SignalDisplayDuration;
        private bool Tracking => Time.unscaledTime - previousSample < 0.45f;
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
            lastSteerSignal = float.NegativeInfinity;
            lastClapSignal = float.NegativeInfinity;
            centered = false;
            secondLeanTarget = 0f;
        }

        private void OnClapped()
        {
            lastClapSignal = Time.unscaledTime;
            Boosted?.Invoke();
        }

        private void ReadPose()
        {
            if (!Read(Joint.LeftShoulder, out var leftShoulder) ||
                !Read(Joint.RightShoulder, out var rightShoulder) ||
                !Read(Joint.LeftHip, out var leftHip) ||
                !Read(Joint.RightHip, out var rightHip))
                return;

            Vector2 torso = (leftShoulder + rightShoulder - leftHip - rightHip) * 0.5f;
            if (torso.y > -0.05f)
                return;

            // Skip unreliable samples and reset steering only after the tracking timeout.
            bool wasTracking = Tracking;
            previousSample = Time.unscaledTime;
            int direction = ReadLean(torso.x / -torso.y, wasTracking);
            if (direction == 0)
                return;

            // MediaPipe may already mirror the camera image before producing joints.
            bool imageMirrored = ImageSourceProvider.ImageSource?.GetTransformationOptions().flipHorizontally ?? false;
            lastSteerSignal = Time.unscaledTime;
            Steered?.Invoke(mirrorSteering != imageMirrored ? -direction : direction);
        }

        private int ReadLean(float lean, bool wasTracking)
        {
            if (!wasTracking)
            {
                centered = false;
                secondLeanTarget = 0f;
            }

            lastLean = wasTracking ? Mathf.Lerp(lastLean, lean, 0.5f) : lean;
            float strength = Mathf.Abs(lastLean);
            int direction = lastLean < 0f ? -1 : 1;

            if (strength <= leanThreshold * 0.55f)
            {
                centered = true;
                secondLeanTarget = 0f;
            }
            else if (centered && strength >= leanThreshold)
            {
                centered = false;
                // Include the raw sample so smoothing a held pose cannot trigger a second turn.
                float initialStrength = Mathf.Max(strength, lean * direction);
                secondLeanTarget = direction * (initialStrength + additionalLeanThreshold);
                return direction;
            }
            else if (secondLeanTarget != 0f && Mathf.Sign(secondLeanTarget) == direction &&
                strength >= Mathf.Abs(secondLeanTarget))
            {
                secondLeanTarget = 0f;
                return direction;
            }

            return 0;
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
