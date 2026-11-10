using System;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using Mediapipe.Tasks.Vision.PoseLandmarker;

/// <summary>
/// Detects one raised straight arm from MediaPipe PoseLandmarkerResult.
/// Usage: detector.SubmitPoseResult(result) inside PoseLandmarkerRunner.
/// Uses poseWorldLandmarks for elbow angle and poseLandmarks for image-up direction.
/// Both containers expose .landmarks (same access as SpellCastSimple).
/// </summary>
public class ArmRaiseDetector : MonoBehaviour
{
    private const int LEFT_SHOULDER = 11, RIGHT_SHOULDER = 12;
    private const int LEFT_ELBOW = 13, RIGHT_ELBOW = 14;
    private const int LEFT_WRIST = 15, RIGHT_WRIST = 16;

    [Header("UI")]
    [SerializeField] private TMP_Text notificationText;

    [Header("Detection thresholds")]
    [Range(120f, 180f)] public float minElbowAngle = 160f;
    [Range(0f, 60f)] public float maxVerticalAngle = 20f;
    [Range(0.1f, 0.9f)] public float minHeightRatio = 0.45f;
    [Range(0f, 1f)] public float minVisibility = 0.5f;
    [Min(0f)] public float holdDuration = 0.2f;
    [Min(0.05f)] public float lostTrackingTimeout = 0.5f;
    [Tooltip("Width divided by height of the input image, e.g. 1.77778 for 1920x1080")]
    [Min(0.01f)] public float imageAspectRatio = 16f / 9f;

    [Header("Events")]
    public UnityEvent OnArmRaisedDetected;

    public bool IsArmRaised { get; private set; }

    private struct ArmPoints
    {
        public bool valid;
        public Vector2 shoulder2D, elbow2D, wrist2D;
        public Vector3 shoulder3D, elbow3D, wrist3D;
    }

    private struct FrameData
    {
        public ArmPoints left, right;
    }

    private readonly object _lock = new object();
    private FrameData _pending;
    private bool _hasPending;
    private float _lastFrameTime;
    private float _holdTimer;
    private bool _triggered;

    private void Start()
    {
        _lastFrameTime = Time.time;
        SetText("Hãy giơ một tay lên!");
    }

    // Compatible with the naming used in SpellCastSimple.
    // Safe to invoke from the MediaPipe background callback: copies numeric values only.
    public void SubmitPoseResult(PoseLandmarkerResult result)
    {
        FrameData frame = default;
        if (result.poseWorldLandmarks != null && result.poseWorldLandmarks.Count > 0 &&
            result.poseLandmarks != null && result.poseLandmarks.Count > 0)
        {
            // IMPORTANT: access through .landmarks, not [index] on NormalizedLandmarks.
            var world = result.poseWorldLandmarks[0].landmarks;
            var image = result.poseLandmarks[0].landmarks;
            if (world != null && image != null &&
                world.Count > RIGHT_WRIST && image.Count > RIGHT_WRIST)
            {
                frame.left = ReadArm(world, image, LEFT_SHOULDER, LEFT_ELBOW, LEFT_WRIST);
                frame.right = ReadArm(world, image, RIGHT_SHOULDER, RIGHT_ELBOW, RIGHT_WRIST);
            }
        }

        lock (_lock)
        {
            _pending = frame;
            _hasPending = true;
        }
    }

    // Alias for projects that used the previous script's method.
    public void ReceivePose(PoseLandmarkerResult result) => SubmitPoseResult(result);

    private ArmPoints ReadArm(
        System.Collections.Generic.IReadOnlyList<Mediapipe.Tasks.Components.Containers.Landmark> world,
        System.Collections.Generic.IReadOnlyList<Mediapipe.Tasks.Components.Containers.NormalizedLandmark> image,
        int shoulderIndex, int elbowIndex, int wristIndex)
    {
        var s = world[shoulderIndex];
        var e = world[elbowIndex];
        var w = world[wristIndex];
        var ns = image[shoulderIndex];
        var ne = image[elbowIndex];
        var nw = image[wristIndex];

        float vis = Mathf.Min(ns.visibility ?? 1f,
                    Mathf.Min(ne.visibility ?? 1f, nw.visibility ?? 1f));
        // Keep world visibility too, when available.
        vis = Mathf.Min(vis, Mathf.Min(s.visibility ?? 1f,
              Mathf.Min(e.visibility ?? 1f, w.visibility ?? 1f)));

        return new ArmPoints
        {
            valid = vis >= minVisibility,
            shoulder3D = new Vector3(s.x, s.y, s.z),
            elbow3D = new Vector3(e.x, e.y, e.z),
            wrist3D = new Vector3(w.x, w.y, w.z),
            shoulder2D = new Vector2(ns.x * imageAspectRatio, ns.y),
            elbow2D = new Vector2(ne.x * imageAspectRatio, ne.y),
            wrist2D = new Vector2(nw.x * imageAspectRatio, nw.y)
        };
    }

    private bool CheckArm(ArmPoints arm)
    {
        if (!arm.valid) return false;
        Vector3 upper3D = arm.shoulder3D - arm.elbow3D;
        Vector3 lower3D = arm.wrist3D - arm.elbow3D;
        if (upper3D.sqrMagnitude < 1e-8f || lower3D.sqrMagnitude < 1e-8f)
            return false;

        float elbowAngle = Vector3.Angle(upper3D, lower3D);
        Vector2 raisedDirection = arm.wrist2D - arm.shoulder2D;
        float armLength = Vector2.Distance(arm.shoulder2D, arm.elbow2D)
                        + Vector2.Distance(arm.elbow2D, arm.wrist2D);
        if (armLength < 0.0001f || raisedDirection.sqrMagnitude < 1e-8f)
            return false;

        float verticalAngle = Vector2.Angle(raisedDirection, Vector2.down);
        float heightAboveShoulder = arm.shoulder2D.y - arm.wrist2D.y;
        return elbowAngle >= minElbowAngle &&
               verticalAngle <= maxVerticalAngle &&
               heightAboveShoulder >= armLength * minHeightRatio;
    }

    private void Update()
    {
        FrameData frame = default;
        bool received = false;
        lock (_lock)
        {
            if (_hasPending)
            {
                frame = _pending;
                _hasPending = false;
                received = true;
            }
        }

        if (received)
        {
            _lastFrameTime = Time.time;
            IsArmRaised = CheckArm(frame.left) || CheckArm(frame.right);
        }
        else if (Time.time - _lastFrameTime > lostTrackingTimeout)
        {
            IsArmRaised = false;
        }

        if (IsArmRaised)
        {
            if (!_triggered)
            {
                _holdTimer += Time.deltaTime;
                if (_holdTimer >= holdDuration)
                {
                    _triggered = true;
                    SetText("ĐÃ NHẬN DIỆN GIƠ TAY!");
                    Debug.Log("Arm Raise Detected!");
                    OnArmRaisedDetected?.Invoke();
                }
            }
        }
        else
        {
            _holdTimer = 0f;
            _triggered = false;
            SetText("Hãy giơ một tay lên!");
        }
    }

    private void SetText(string message)
    {
        if (notificationText != null && notificationText.text != message)
            notificationText.text = message;
    }
}
