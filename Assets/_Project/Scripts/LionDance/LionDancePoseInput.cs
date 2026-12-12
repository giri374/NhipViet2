using System;
using Mediapipe.Unity.Sample;
using UnityEngine;
using RaisedArms = ArmRaiseCoordinator.RaisedArms;
using HorizontalGesture = HorizontalArmGestureDetector.Gesture;

namespace NhipViet.LionDance
{
    public sealed class LionDancePoseInput : MonoBehaviour
    {
        [SerializeField] private PoseJointProvider pose;
        [SerializeField] private ArmRaiseCoordinator armRaise;
        [SerializeField] private HorizontalArmGestureDetector horizontal;

        // Confirmation holds in the scene are 200 ms (raise) and 150 ms (horizontal).
        [SerializeField, Range(0f, 0.4f)] private float raiseDelay = 0.20f;
        [SerializeField, Range(0f, 0.4f)] private float horizontalDelay = 0.15f;

        private double lastPoseAt = double.NegativeInfinity;

        public bool Tracking => pose.HasPose && Time.realtimeSinceStartupAsDouble - lastPoseAt < 0.5;
        public double MaxDelay => Math.Max(raiseDelay, horizontalDelay);
        public event Action<int, DanceDirection, double> GestureStarted;

        private void OnEnable()
        {
            pose.PoseUpdated += OnPose;
            armRaise.StateChanged += OnRaised;
            horizontal.StateChanged += OnHorizontal;
        }

        private void OnDisable()
        {
            pose.PoseUpdated -= OnPose;
            armRaise.StateChanged -= OnRaised;
            horizontal.StateChanged -= OnHorizontal;
            lastPoseAt = double.NegativeInfinity;
        }

        private void OnPose() => lastPoseAt = Time.realtimeSinceStartupAsDouble;

        private void OnRaised(RaisedArms previous, RaisedArms current, long timestamp)
        {
            if (timestamp < 0)
                return;
            var added = current & ~previous;
            if ((added & RaisedArms.Left) != 0)
                Emit(0, DanceDirection.Up, raiseDelay);
            if ((added & RaisedArms.Right) != 0)
                Emit(1, DanceDirection.Up, raiseDelay);
        }

        private void OnHorizontal(HorizontalGesture previous, HorizontalGesture current, long timestamp)
        {
            if (timestamp < 0)
                return;
            var added = current & ~previous;
            if ((added & HorizontalGesture.LeftArmLeft) != 0)
                Emit(0, DanceDirection.Left, horizontalDelay);
            if ((added & HorizontalGesture.LeftArmRight) != 0)
                Emit(0, DanceDirection.Right, horizontalDelay);
            if ((added & HorizontalGesture.RightArmLeft) != 0)
                Emit(1, DanceDirection.Left, horizontalDelay);
            if ((added & HorizontalGesture.RightArmRight) != 0)
                Emit(1, DanceDirection.Right, horizontalDelay);
        }

        private void Emit(int lane, DanceDirection direction, double delay)
        {
            // The existing pose runner can flip the model input, changing the model's hand labels.
            var source = ImageSourceProvider.ImageSource;
            if (source != null && source.GetTransformationOptions().flipHorizontally)
                lane = 1 - lane;

            GestureStarted?.Invoke(lane, direction, delay);
        }
    }
}
