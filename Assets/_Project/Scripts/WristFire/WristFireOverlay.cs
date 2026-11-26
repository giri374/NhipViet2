using Mediapipe.Unity;
using Mediapipe.Unity.CoordinateSystem;
using Mediapipe.Unity.Sample.PoseLandmarkDetection;
using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
public sealed class WristFireOverlay : MonoBehaviour
{
    [SerializeField] private PoseJointProvider pose;
    [SerializeField] private PoseLandmarkerResultAnnotationController annotations;
    [SerializeField] private RectTransform overlay;
    [SerializeField] private RawImage leftFlame;
    [SerializeField] private RawImage rightFlame;
    [SerializeField, Range(0f, 1f)] private float minConfidence = 0.55f;
    [SerializeField, Min(0.05f)] private float trackingTimeout = 0.3f;
    [SerializeField, Range(0.05f, 0.4f)] private float flameHeight = 0.22f;

    private PoseLandmarkerRunner runner;
    private PoseJointProvider activePose;
    private float lastPoseTime = float.NegativeInfinity;

    private void OnEnable()
    {
        if (annotations == null && overlay != null && overlay.parent != null)
            annotations = overlay.parent.GetComponentInChildren<PoseLandmarkerResultAnnotationController>(true);

        if (pose == null && annotations != null)
        {
            foreach (var root in gameObject.scene.GetRootGameObjects())
            {
                foreach (var candidate in root.GetComponentsInChildren<PoseLandmarkerRunner>(true))
                {
                    if (runner != null)
                    {
                        // The Pose field can select a specific source in a scene with multiple runners.
                        runner = null;
                        return;
                    }

                    runner = candidate;
                }
            }
        }

        BindPose(pose != null ? pose : runner?.JointProvider);
    }

    private void OnDisable()
    {
        BindPose(null);
        runner = null;
        if (leftFlame != null)
            leftFlame.enabled = false;
        if (rightFlame != null)
            rightFlame.enabled = false;
    }

    private void BindPose(PoseJointProvider source)
    {
        if (activePose == source)
            return;

        if (activePose != null)
            activePose.PoseUpdated -= OnPoseUpdated;

        activePose = source;
        lastPoseTime = float.NegativeInfinity;

        if (activePose != null)
            activePose.PoseUpdated += OnPoseUpdated;
    }

    private void OnPoseUpdated()
    {
        lastPoseTime = Time.unscaledTime;
    }

    private void LateUpdate()
    {
        if (overlay == null || overlay.parent == null || annotations == null)
            return;

        if (pose == null && runner != null)
            BindPose(runner.JointProvider);

        bool fresh = activePose != null && activePose.isActiveAndEnabled &&
                     Time.unscaledTime - lastPoseTime <= trackingTimeout;
        Rect rect = overlay.rect;
        float height = Mathf.Min(rect.width, rect.height) * flameHeight;
        Quaternion upright = Quaternion.Inverse(overlay.localRotation) *
                             Quaternion.Inverse(overlay.parent.localRotation);

        UpdateFlame(leftFlame, PoseJointProvider.Joint.LeftWrist, fresh, rect, height, upright);
        UpdateFlame(rightFlame, PoseJointProvider.Joint.RightWrist, fresh, rect, height, upright);
    }

    private void UpdateFlame(RawImage flame, PoseJointProvider.Joint wrist, bool fresh,
        Rect rect, float height, Quaternion upright)
    {
        if (!fresh || !activePose.TryGetImageJoint(wrist, out var point) ||
            (point.Visibility ?? 1f) < minConfidence || (point.Presence ?? 1f) < minConfidence ||
            !(point.Position.x >= 0f && point.Position.x <= 1f &&
              point.Position.y >= 0f && point.Position.y <= 1f))
        {
            flame.enabled = false;
            return;
        }

        var target = ImageCoordinate.ImageNormalizedToPoint(rect, point.Position.x, point.Position.y,
            annotations.rotationAngle, annotations.isMirrored);
        RectTransform flameRect = flame.rectTransform;
        flameRect.localPosition = flame.enabled
            ? Vector3.Lerp(flameRect.localPosition, target, 1f - Mathf.Exp(-45f * Time.unscaledDeltaTime))
            : target;
        flameRect.localRotation = upright;
        flameRect.sizeDelta = new Vector2(height * 0.8f, height);
        flame.enabled = true;
    }
}
