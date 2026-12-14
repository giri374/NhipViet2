using System;
using System.Collections;
using Mediapipe.Tasks.Core;
using Mediapipe.Tasks.Vision.Core;
using Mediapipe.Tasks.Vision.PoseLandmarker;
using Mediapipe.Unity.Experimental;
using TMPro;
using UnityEngine;

namespace NhipViet.UI
{
    public sealed class CameraCheckPopup : MonoBehaviour
    {
        private static readonly PoseJointProvider.Joint[] RequiredJoints =
        {
            PoseJointProvider.Joint.Nose,
            PoseJointProvider.Joint.LeftShoulder, PoseJointProvider.Joint.RightShoulder,
            PoseJointProvider.Joint.LeftHip, PoseJointProvider.Joint.RightHip
        };

        [SerializeField] private TextAsset poseModel;
        [SerializeField] private UnityEngine.UI.RawImage preview;
        [SerializeField] private UnityEngine.UI.AspectRatioFitter previewAspect;
        [SerializeField] private UnityEngine.UI.Image connectionTick;
        [SerializeField] private UnityEngine.UI.Image poseTick;
        [SerializeField] private UnityEngine.UI.Image lightTick;
        [SerializeField] private UnityEngine.UI.Image progress;
        [SerializeField] private TMP_Text status;
        [SerializeField] private UnityEngine.UI.Button continueButton;
        [SerializeField] private UnityEngine.UI.Button retryButton;

        private WebCamTexture webcam;
        private TextureFrame frame;
        private PoseLandmarker landmarker;
        private PoseLandmarkerResult poseResult;
        private Coroutine cameraCheck;

        public bool IsReady => isActiveAndEnabled && continueButton.interactable;

        private void OnEnable() => Retry();

        private void OnDisable() => StopCamera();

        public void Retry()
        {
            StopCamera();
            retryButton.gameObject.SetActive(false);
            continueButton.gameObject.SetActive(true);
            UpdateChecks(false, false, false, "Đang mở camera…");
            cameraCheck = StartCoroutine(CheckCamera());
        }

        public void ShowSceneUnavailable()
        {
            StopCamera();
            ShowError("Màn chơi chưa có trong danh sách scene của bản build.");
        }

        private IEnumerator CheckCamera()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            if (!UnityEngine.Android.Permission.HasUserAuthorizedPermission(UnityEngine.Android.Permission.Camera))
            {
                bool permissionResolved = false;
                var callbacks = new UnityEngine.Android.PermissionCallbacks();
                callbacks.PermissionGranted += _ => permissionResolved = true;
                callbacks.PermissionDenied += _ => permissionResolved = true;
                UnityEngine.Android.Permission.RequestUserPermission(UnityEngine.Android.Permission.Camera, callbacks);
                yield return new WaitUntil(() => permissionResolved);
            }

            if (!UnityEngine.Android.Permission.HasUserAuthorizedPermission(UnityEngine.Android.Permission.Camera))
#else
            if (!Application.HasUserAuthorization(UserAuthorization.WebCam))
                yield return Application.RequestUserAuthorization(UserAuthorization.WebCam);

            if (!Application.HasUserAuthorization(UserAuthorization.WebCam))
#endif
            {
                ShowError("Hãy cấp quyền camera rồi thử lại.");
                yield break;
            }

            var devices = WebCamTexture.devices;
            if (devices.Length == 0)
            {
                ShowError("Không tìm thấy camera. Hãy kết nối camera rồi thử lại.");
                yield break;
            }

            int frontCamera = Array.FindIndex(devices, device => device.isFrontFacing);
            var selectedDevice = devices[Mathf.Max(0, frontCamera)];
            webcam = new WebCamTexture(selectedDevice.name, 640, 480, 30);
            webcam.Play();

            float lastFrameAt = Time.realtimeSinceStartup;
            float nextCheckAt = lastFrameAt;
            bool receivedFrame = false;
            while (Time.realtimeSinceStartup - lastFrameAt < 8f)
            {
                yield return null;
                if (!webcam.didUpdateThisFrame || webcam.width <= 16 || webcam.height <= 16)
                {
                    if (receivedFrame && Time.realtimeSinceStartup - lastFrameAt > 1f)
                    {
                        receivedFrame = false;
                        preview.enabled = false;
                        UpdateChecks(false, false, false, "Đang chờ hình từ camera…");
                    }

                    continue;
                }

                lastFrameAt = Time.realtimeSinceStartup;
                receivedFrame = true;
                if (lastFrameAt < nextCheckAt)
                    continue;

                nextCheckAt = lastFrameAt + 0.2f;
                if (!CheckFrame(selectedDevice.isFrontFacing))
                    yield break;
            }

            ReleaseCamera();
            ShowError("Camera không gửi hình. Hãy kiểm tra kết nối rồi thử lại.");
        }

        private bool CheckFrame(bool mirror)
        {
            try
            {
                if (landmarker == null)
                {
                    var options = new PoseLandmarkerOptions(new BaseOptions(modelAssetBuffer: poseModel.bytes));
                    landmarker = PoseLandmarker.CreateFromOptions(options);
                    poseResult = PoseLandmarkerResult.Alloc(options.numPoses, options.outputSegmentationMasks);
                }

                if (frame == null || frame.width != webcam.width || frame.height != webcam.height)
                {
                    frame?.Dispose();
                    frame = new TextureFrame(webcam.width, webcam.height);
                }

                int rotation = webcam.videoRotationAngle;
                var uv = new Rect(0, webcam.videoVerticallyMirrored ? 1 : 0, 1, webcam.videoVerticallyMirrored ? -1 : 1);
                if (mirror)
                {
                    if (rotation % 180 == 0)
                    {
                        uv.x = 1;
                        uv.width = -1;
                    }
                    else
                    {
                        uv.y = 1 - uv.y;
                        uv.height = -uv.height;
                    }
                }

                previewAspect.aspectRatio = (float)webcam.width / webcam.height;
                var rect = preview.rectTransform;
                rect.localEulerAngles = new Vector3(0, 0, -rotation);
                float scale = 1f;
                if (rotation % 180 != 0)
                {
                    var viewport = (RectTransform)rect.parent;
                    scale = Mathf.Min(1f, viewport.rect.width / rect.rect.height, viewport.rect.height / rect.rect.width);
                }
                rect.localScale = Vector3.one * scale;
                preview.uvRect = uv;
                preview.texture = webcam;
                preview.enabled = true;

                frame.ReadTextureOnCPU(webcam, flipVertically: !webcam.videoVerticallyMirrored);
                bool enoughLight = HasEnoughLight((Texture2D)frame.texture);
                using var image = frame.BuildCPUImage();
                bool poseInFrame = landmarker.TryDetect(image, new ImageProcessingOptions(rotationDegrees: rotation), ref poseResult)
                    && HasVisibleTorso(poseResult);

                string message = !enoughLight ? "Tăng ánh sáng ở phía trước bạn."
                    : !poseInFrame ? "Đứng lùi lại để camera thấy đầu, vai và hông."
                    : "Đã sẵn sàng. Nhấn Tiếp tục để vào màn.";
                UpdateChecks(true, poseInFrame, enoughLight, message);
                return true;
            }
            catch (Exception exception)
            {
                Debug.LogException(exception, this);
                ReleaseCamera();
                ShowError("Không thể nhận diện qua camera. Hãy thử lại.");
                return false;
            }
        }

        private static bool HasVisibleTorso(PoseLandmarkerResult result)
        {
            if (result.poseLandmarks == null || result.poseLandmarks.Count == 0)
                return false;

            var joints = result.poseLandmarks[0].landmarks;
            if (joints == null || joints.Count < PoseJointProvider.JointCount)
                return false;

            foreach (var joint in RequiredJoints)
            {
                var point = joints[(int)joint];
                if (point.x <= 0.02f || point.x >= 0.98f || point.y <= 0.02f || point.y >= 0.98f
                    || point.visibility.GetValueOrDefault(1f) < 0.45f || point.presence.GetValueOrDefault(1f) < 0.45f)
                    return false;
            }

            return true;
        }

        private static bool HasEnoughLight(Texture2D texture)
        {
            var pixels = texture.GetRawTextureData<Color32>();
            const int samples = 96;
            float brightness = 0f;
            for (int i = 0; i < samples; i++)
            {
                var pixel = pixels[(int)((long)i * pixels.Length / samples)];
                brightness += 0.2126f * pixel.r + 0.7152f * pixel.g + 0.0722f * pixel.b;
            }

            return brightness / samples >= 38f;
        }

        private void UpdateChecks(bool connected, bool poseInFrame, bool enoughLight, string message)
        {
            connectionTick.enabled = connected;
            poseTick.enabled = poseInFrame;
            lightTick.enabled = enoughLight;
            progress.fillAmount = ((connected ? 1 : 0) + (poseInFrame ? 1 : 0) + (enoughLight ? 1 : 0)) / 3f;
            continueButton.interactable = connected && poseInFrame && enoughLight;
            status.text = message;
        }

        private void ShowError(string message)
        {
            UpdateChecks(false, false, false, message);
            continueButton.gameObject.SetActive(false);
            retryButton.gameObject.SetActive(true);
        }

        private void StopCamera()
        {
            if (cameraCheck != null)
            {
                StopCoroutine(cameraCheck);
                cameraCheck = null;
            }

            ReleaseCamera();
            continueButton.interactable = false;
        }

        private void ReleaseCamera()
        {
            preview.enabled = false;
            preview.texture = null;
            if (webcam != null)
            {
                webcam.Stop();
                Destroy(webcam);
                webcam = null;
            }

            frame?.Dispose();
            frame = null;
            ((IDisposable)landmarker)?.Dispose();
            landmarker = null;
        }
    }
}
