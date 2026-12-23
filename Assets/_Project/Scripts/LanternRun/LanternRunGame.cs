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
        [SerializeField] private Transform wheel;
        [SerializeField, Min(0.01f)] private float wheelRadius = 0.12675f;
        [SerializeField] private Transform chaseCamera;
        [SerializeField] private Light lanternGlow;
        [SerializeField] private Light roadBeam;
        [SerializeField, Min(1f)]
        [Tooltip("Tầm chiếu của đèn khi chạy thường, tính bằng mét. Vỗ tay sẽ tăng tầm chiếu này tạm thời.")]
        private float roadBeamRange = 13f;
        [SerializeField] private Vector2 speeds = new Vector2(4.4f, 11.5f);
        [SerializeField, Min(0.1f)] private float boostDuration = 4f;
        [SerializeField, Min(1), Tooltip("Số điểm nhận được khi nhặt một bánh trung thu.")]
        private int mooncakePoints = 2;
        [SerializeField, Range(0f, 1f), Tooltip("Phần thanh ga được nạp khi nhặt một trống bỏi.")]
        private float fuelPerDrum = 0.35f;
        [SerializeField, Min(1f)] private float laneChangeSpeed = 11f;

        private RunState state;
        private Vector3 riderStartPosition;
        private Vector3 cameraStartPosition;
        private Vector3 wheelOffset;
        private Vector3 wheelTrackOrigin;
        private Quaternion riderStartRotation;
        private Quaternion rotorRotation;
        private Quaternion wheelStartRotation;
        private float rotorAngle;
        private float wheelAngle;
        private float laneOffset;
        private float lateralVelocity;
        private int lane;
        private int score;
        private float distance;
        private float fuel;
        private bool boosting;
        private bool wasSteerSignalActive;
        private bool wasClapSignalActive;

        private void Awake()
        {
            riderStartPosition = rider.localPosition;
            riderStartRotation = rider.localRotation;
            cameraStartPosition = chaseCamera.localPosition;
            rotorRotation = rotor.localRotation;
            wheelStartRotation = wheel.localRotation;
            wheelOffset = rider.parent.InverseTransformPoint(wheel.position) - riderStartPosition;
            wheelTrackOrigin = track.transform.InverseTransformPoint(wheel.position);
            track.ResetTrack();
            UpdateLighting();
            hud.SetRun(0, 0, 0f);
            hud.SetSignals(false, false);
            hud.ShowIntro();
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
            bool steerSignalActive = pose.SteerSignalActive;
            bool clapSignalActive = pose.ClapSignalActive;
            if (wasSteerSignalActive != steerSignalActive || wasClapSignalActive != clapSignalActive)
            {
                wasSteerSignalActive = steerSignalActive;
                wasClapSignalActive = clapSignalActive;
                hud.SetSignals(steerSignalActive, clapSignalActive);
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
            float speed = Mathf.Lerp(speeds.x, speeds.y, BoostStrength);
            float travel = speed * delta;
            if (travel <= 0f)
                return;

            float previousOffset = laneOffset;
            float previousVelocity = lateralVelocity;
            UpdateLaneOffset(speed, delta);

            bool clear = track.Advance(travel, wheelTrackOrigin.x + previousOffset,
                wheelTrackOrigin.x + laneOffset, wheelTrackOrigin.z, out float stepFraction,
                out int collected, out int collectedDrums);
            travel *= stepFraction;
            delta *= stepFraction;
            laneOffset = Mathf.Lerp(previousOffset, laneOffset, stepFraction);
            lateralVelocity = Mathf.Lerp(previousVelocity, lateralVelocity, stepFraction);
            ApplySteering(speed);

            float sideTravel = laneOffset - previousOffset;
            float wheelTravel = Mathf.Sqrt(travel * travel + sideTravel * sideTravel);
            wheelAngle = Mathf.Repeat(wheelAngle + wheelTravel / wheelRadius * Mathf.Rad2Deg, 360f);
            wheel.localRotation = wheelStartRotation * Quaternion.AngleAxis(wheelAngle, Vector3.up);

            var cameraPosition = chaseCamera.localPosition;
            float cameraTargetX = cameraStartPosition.x + laneOffset * 0.24f;
            cameraPosition.x = Mathf.Lerp(cameraPosition.x, cameraTargetX, 1f - Mathf.Exp(-6f * delta));
            chaseCamera.localPosition = cameraPosition;
            rotorAngle = Mathf.Repeat(rotorAngle + travel * 37f, 360f);
            rotor.localRotation = rotorRotation * Quaternion.AngleAxis(rotorAngle, Vector3.up);
            if (boosting)
            {
                fuel = Mathf.MoveTowards(fuel, 0f, delta / boostDuration);
                boosting = fuel > 0f;
            }
            fuel = Mathf.Clamp01(fuel + collectedDrums * fuelPerDrum);
            UpdateLighting();

            score += collectedDrums + (collected - collectedDrums) * mooncakePoints;
            distance += travel;
            hud.SetRun(score, Mathf.FloorToInt(distance), fuel);
            if (!clear)
            {
                state = RunState.Crashed;
                hud.ShowOverlay("Đụng đá!", $"Bạn ghi {score} điểm và đi được {Mathf.FloorToInt(distance)} m.",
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
                score = 0;
                distance = 0f;
                fuel = 0f;
                boosting = false;
                laneOffset = 0f;
                lateralVelocity = 0f;
                rotorAngle = 0f;
                wheelAngle = 0f;
                rotor.localRotation = rotorRotation;
                wheel.localRotation = wheelStartRotation;
                rider.localPosition = riderStartPosition;
                rider.localRotation = riderStartRotation;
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

            if (state == RunState.Running && fuel > 0f)
                boosting = true;
        }

        private void Steer(int direction)
        {
            if (state == RunState.Running)
                lane = Mathf.Clamp(lane + direction, -1, 1);
        }

        private void UpdateLaneOffset(float speed, float delta)
        {
            float targetOffset = track.LaneX(lane);
            laneOffset = Mathf.SmoothDamp(laneOffset, targetOffset, ref lateralVelocity,
                0.21f, Mathf.Min(laneChangeSpeed, speed), delta);
            if (Mathf.Abs(targetOffset - laneOffset) < 0.01f && Mathf.Abs(lateralVelocity) < 0.1f)
            {
                laneOffset = targetOffset;
                lateralVelocity = 0f;
            }
        }

        private void ApplySteering(float speed)
        {
            float heading = Mathf.Atan2(lateralVelocity, speed) * Mathf.Rad2Deg;
            Quaternion turn = Quaternion.AngleAxis(heading, Vector3.up);
            rider.localRotation = turn * riderStartRotation;
            // Hold the wheel on its path while the rod swings around it.
            rider.localPosition = riderStartPosition + Vector3.right * laneOffset + (wheelOffset - turn * wheelOffset);
        }

        private float BoostStrength => boosting ? fuel : 0f;

        private void UpdateLighting()
        {
            float charge = BoostStrength;
            lanternGlow.intensity = Mathf.Lerp(2.8f, 5f, charge);
            lanternGlow.range = Mathf.Lerp(5f, 8f, charge);
            float rangeScale = roadBeamRange / ReferenceBeamRange;
            roadBeam.intensity = Mathf.Lerp(8f, 20f, charge) * rangeScale;
            roadBeam.range = Mathf.Lerp(ReferenceBeamRange, BoostedBeamRange, charge) * rangeScale;
        }
    }
}
