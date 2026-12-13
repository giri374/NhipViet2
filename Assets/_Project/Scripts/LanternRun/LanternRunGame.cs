using UnityEngine;

namespace NhipViet.LanternRun
{
    [DisallowMultipleComponent]
    public sealed class LanternRunGame : MonoBehaviour
    {
        private enum RunState { Ready, Running, Paused, Crashed }

        private const float ReferenceBeamRange = 9.2f;
        private const float BoostedBeamRange = 16f;

        [SerializeField] private LanternRunPoseInput pose;
        [SerializeField] private LanternRunTrack track;
        [SerializeField] private LanternRunHud hud;
        [SerializeField] private Transform rider;
        [SerializeField] private Transform rotor;
        [SerializeField] private Transform chaseCamera;
        [SerializeField] private Light lanternGlow;
        [SerializeField] private Light roadBeam;
        [SerializeField, Min(1f)]
        [Tooltip("Tầm chiếu của đèn khi chạy thường, tính bằng mét. Vỗ tay sẽ tăng tầm chiếu này tạm thời.")]
        private float roadBeamRange = 13f;
        [SerializeField] private Vector2 speeds = new Vector2(4.4f, 11.5f);
        [SerializeField, Min(0.1f)] private float boostDuration = 4f;
        [SerializeField, Min(1f)] private float laneChangeSpeed = 11f;

        private RunState state;
        private Vector3 riderStartPosition;
        private Vector3 cameraStartPosition;
        private Quaternion rotorRotation;
        private float rotorAngle;
        private float crossingZ;
        private int lane;
        private int drums;
        private float distance;
        private float charge;
        private bool wasTracking;

        private void Awake()
        {
            riderStartPosition = rider.localPosition;
            cameraStartPosition = chaseCamera.localPosition;
            rotorRotation = rotor.localRotation;
            crossingZ = track.transform.InverseTransformPoint(rotor.position).z;
            track.ResetTrack();
            UpdateLighting();
            hud.SetRun(0, 0, 0f);
            hud.SetTracking(false);
            hud.ShowOverlay("Lái đèn cù", "Nghiêng người để đổi làn. Vỗ tay để thắp sáng đường và tăng tốc.",
                "Bắt đầu");
        }

        private void OnEnable()
        {
            pose.Steered += Steer;
            pose.Boosted += Boost;
        }

        private void OnDisable()
        {
            pose.Steered -= Steer;
            pose.Boosted -= Boost;
        }

        private void Update()
        {
            if (wasTracking != pose.Tracking)
            {
                wasTracking = pose.Tracking;
                hud.SetTracking(wasTracking);
            }

            if (Input.GetKeyDown(KeyCode.Escape))
                TogglePause();

            if (Input.GetKeyDown(KeyCode.Space))
                Boost();

            if (state != RunState.Running)
                return;

            if (Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.A))
                Steer(-1);
            if (Input.GetKeyDown(KeyCode.RightArrow) || Input.GetKeyDown(KeyCode.D))
                Steer(1);

            // Keep lane motion and crossings stable through a slow frame.
            float delta = Mathf.Min(Time.deltaTime, 0.05f);
            charge = Mathf.MoveTowards(charge, 0f, delta / boostDuration);
            float travel = Mathf.Lerp(speeds.x, speeds.y, charge) * delta;
            if (travel <= 0f)
                return;

            Vector3 position = rider.localPosition;
            float startX = position.x;
            position.x = Mathf.MoveTowards(startX, riderStartPosition.x + track.LaneX(lane), laneChangeSpeed * delta);
            rider.localPosition = position;
            var cameraPosition = chaseCamera.localPosition;
            float cameraTargetX = cameraStartPosition.x + (position.x - riderStartPosition.x) * 0.24f;
            cameraPosition.x = Mathf.Lerp(cameraPosition.x, cameraTargetX, 1f - Mathf.Exp(-6f * delta));
            chaseCamera.localPosition = cameraPosition;
            rotorAngle = Mathf.Repeat(rotorAngle + travel * 37f, 360f);
            rotor.localRotation = rotorRotation * Quaternion.AngleAxis(rotorAngle, Vector3.up);
            UpdateLighting();

            bool clear = track.Advance(travel, startX, position.x, crossingZ, out int collected);
            drums += collected;
            distance += travel;
            hud.SetRun(drums, Mathf.FloorToInt(distance), charge);
            if (!clear)
            {
                state = RunState.Crashed;
                hud.ShowOverlay("Đụng đá!", $"Bạn đi được {Mathf.FloorToInt(distance)} m và nhặt {drums} trống bỏi.",
                    "Chơi lại");
            }
        }

        public void PrimaryAction()
        {
            if (state == RunState.Paused)
            {
                state = RunState.Running;
                hud.ShowRun();
            }
            else if (state == RunState.Ready || state == RunState.Crashed)
            {
                lane = 0;
                drums = 0;
                distance = 0f;
                charge = 0f;
                rotorAngle = 0f;
                rotor.localRotation = rotorRotation;
                rider.localPosition = riderStartPosition;
                chaseCamera.localPosition = cameraStartPosition;
                track.ResetTrack();
                UpdateLighting();
                hud.SetRun(0, 0, 0f);
                state = RunState.Running;
                hud.ShowRun();
            }
        }

        public void TogglePause()
        {
            if (state == RunState.Running)
            {
                state = RunState.Paused;
                hud.ShowOverlay("Tạm dừng", "Sẵn sàng thì tiếp tục chạy.", "Tiếp tục");
            }
            else if (state == RunState.Paused)
                PrimaryAction();
        }

        private void Boost()
        {
            if (state == RunState.Ready || state == RunState.Crashed)
                PrimaryAction();

            if (state == RunState.Running)
                charge = 1f;
        }

        private void Steer(int direction)
        {
            if (state == RunState.Running)
                lane = Mathf.Clamp(lane + direction, -1, 1);
        }

        private void UpdateLighting()
        {
            lanternGlow.intensity = Mathf.Lerp(2.8f, 5f, charge);
            lanternGlow.range = Mathf.Lerp(5f, 8f, charge);
            float rangeScale = roadBeamRange / ReferenceBeamRange;
            roadBeam.intensity = Mathf.Lerp(8f, 20f, charge) * rangeScale;
            roadBeam.range = Mathf.Lerp(ReferenceBeamRange, BoostedBeamRange, charge) * rangeScale;
        }
    }
}
