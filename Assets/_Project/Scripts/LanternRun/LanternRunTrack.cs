using System;
using UnityEngine;

namespace NhipViet.LanternRun
{
    [DisallowMultipleComponent]
    public sealed class LanternRunTrack : MonoBehaviour
    {
        [Serializable]
        private sealed class Row
        {
            public Transform Root;
            public Transform Drum;
            public Transform Mooncake;
            public Transform Rock;
            public Transform ActivePickup { get; set; }
            public BoxCollider RockCollider { get; set; }
#if UNITY_EDITOR
            public bool HasRock { get; set; }
#endif
        }

        private const float FirstRow = 6f;
        private const float LanternReach = 0.74f;
        private const float EarlyLaneChangeChance = 0.15f;

        [SerializeField] private Transform[] roadTiles;
        [SerializeField] private Row[] rows;
        [SerializeField, Min(1f)] private float tileLength = 10f;
        [SerializeField, Min(2f)] private float rowSpacing = 5.2f;
        [SerializeField, Min(0.5f)] private float laneSpacing = 2.65f;
        [UnityEngine.Serialization.FormerlySerializedAs("drumReach")]
        [SerializeField, Min(0.1f)] private float pickupReach = 0.68f;

        [Header("Spawn Settings")]
        [SerializeField, Range(0f, 1f), Tooltip("Tỷ lệ trung bình của trống bỏi trong chuỗi vật phẩm.")]
        private float drumChance = 0.25f;
        [SerializeField, Range(0f, 1f), Tooltip("Tỷ lệ mỗi hàng có đá ở độ khó tối đa.")]
        private float obstacleChance = 0.3f;
        [SerializeField, Min(1), Tooltip("Số hàng đầu tiên không có vật cản.")]
        private int openingRowsWithoutObstacles = 4;
        [SerializeField, Min(1f), Tooltip("Độ dài đoạn đường tăng dần độ khó, tính từ hàng đầu tiên.")]
        private float difficultyRampDistance = 120f;
        [SerializeField, Range(EarlyLaneChangeChance, 1f)]
        [Tooltip("Tỷ lệ vật phẩm đổi sang làn liền kề ở độ khó tối đa, nếu có làn an toàn.")]
        private float fullDifficultyLaneChangeChance = 0.65f;

#if UNITY_EDITOR
        [Header("Dev Testing")]
        [SerializeField, Tooltip("Bật hoặc tắt đá và va chạm trong Unity Editor.")]
        private bool enableObstacles = true;
        private bool appliedObstacleSetting;
#endif

        private int nextRowIndex;
        private int trailLane;
        private int? previousRockLane;
        private bool previousRowChangedLane;
        private float drumCredit;
        private float drumThreshold;

        public float LaneX(int lane) => lane * laneSpacing;

        public void ResetTrack()
        {
#if UNITY_EDITOR
            appliedObstacleSetting = enableObstacles;
#endif
            nextRowIndex = 0;
            trailLane = 0;
            previousRockLane = null;
            previousRowChangedLane = false;
            drumCredit = 0.5f;
            drumThreshold = RandomDrumThreshold();
            for (int i = 0; i < roadTiles.Length; i++)
                roadTiles[i].localPosition = new Vector3(0f, 0f, (i - 1) * tileLength);

            for (int i = 0; i < rows.Length; i++)
            {
                rows[i].RockCollider ??= rows[i].Rock.GetComponent<BoxCollider>();
                PlaceRow(rows[i], FirstRow + i * rowSpacing);
            }
        }

        // Returns false on impact and reports total pickups and the drums among them.
        public bool Advance(float travel, float startX, float endX, float crossingZ,
            out float stepFraction, out int collected, out int collectedDrums)
        {
#if UNITY_EDITOR
            ApplyObstacleSetting();
#endif
            collected = 0;
            collectedDrums = 0;
            bool hit = SweepRocks(travel, startX, endX, crossingZ, out stepFraction);
            travel *= stepFraction;
            endX = Mathf.Lerp(startX, endX, stepFraction);

            foreach (var tile in roadTiles)
            {
                var position = tile.localPosition;
                position.z -= travel;
                if (position.z < -1.55f * tileLength)
                    position.z += tileLength * roadTiles.Length;
                tile.localPosition = position;
            }

            foreach (var row in rows)
            {
                float previousZ = row.Root.localPosition.z;
                float nextZ = previousZ - travel;
                row.Root.localPosition = new Vector3(0f, 0f, nextZ);

                var pickup = row.ActivePickup;
                if (pickup && pickup.gameObject.activeSelf && previousZ > crossingZ && nextZ <= crossingZ)
                {
                    float crossingX = Mathf.Lerp(startX, endX, (previousZ - crossingZ) / travel);
                    if (Mathf.Abs(crossingX - pickup.localPosition.x) <= pickupReach)
                    {
                        pickup.gameObject.SetActive(false);
                        collected++;
                        if (pickup == row.Drum)
                            collectedDrums++;
                    }
                }

                if (nextZ < -12f)
                    PlaceRow(row, nextZ + rowSpacing * rows.Length);
            }

            return !hit;
        }

        private bool SweepRocks(float travel, float startX, float endX, float crossingZ, out float stepFraction)
        {
            Vector3 origin = transform.TransformPoint(new Vector3(startX, 0f, crossingZ));
            Vector3 step = transform.TransformVector(new Vector3(endX - startX, 0f, travel));
            float stepLength = step.magnitude;
            float nearest = stepLength;
            bool hit = false;
            var ray = new Ray(origin, step.normalized);

            foreach (var row in rows)
            {
                var rock = row.RockCollider;
                if (!rock || !rock.enabled || !row.Rock.gameObject.activeInHierarchy)
                    continue;

                // Rock roots stay aligned with the track as their model variants rotate under them.
                // Read the collider's current transform directly because the track moves outside FixedUpdate.
                Vector3 center = rock.transform.TransformPoint(rock.center);
                Vector3 size = Vector3.Scale(rock.size, rock.transform.lossyScale);
                var footprint = new Bounds(new Vector3(center.x, origin.y, center.z),
                    new Vector3(size.x + 2f * LanternReach, 1f, size.z + 2f * LanternReach));

                float contact = 0f;
                if (!footprint.Contains(origin) && !footprint.IntersectRay(ray, out contact))
                    continue;

                if (contact <= nearest)
                {
                    nearest = contact;
                    hit = true;
                }
            }

            stepFraction = nearest / stepLength;
            return hit;
        }

        private void PlaceRow(Row row, float z)
        {
            row.Root.localPosition = new Vector3(0f, 0f, z);
            float difficulty = Mathf.Clamp01(nextRowIndex * rowSpacing / difficultyRampDistance);
            int previousLane = trailLane;
            trailLane = ChoosePickupLane(difficulty);
            previousRowChangedLane = trailLane != previousLane;

            bool useDrum = !row.Mooncake || ShouldSpawnDrum();
            row.ActivePickup = useDrum ? row.Drum : row.Mooncake;
            SetLane(row.ActivePickup, trailLane);
            row.Drum.gameObject.SetActive(useDrum);
            if (row.Mooncake)
                row.Mooncake.gameObject.SetActive(!useDrum);

            bool hasRock = nextRowIndex >= openingRowsWithoutObstacles &&
                Roll(obstacleChance * Mathf.Lerp(0.5f, 1f, difficulty));
            previousRockLane = null;
            if (hasRock)
            {
                // A turn needs both the approach lane and the destination lane clear.
                int rockLane = previousRowChangedLane
                    ? -(trailLane + previousLane)
                    : (trailLane + UnityEngine.Random.Range(2, 4)) % 3 - 1;
                SetLane(row.Rock, rockLane);
                previousRockLane = rockLane;
            }
#if UNITY_EDITOR
            row.HasRock = hasRock;
            hasRock &= enableObstacles;
#endif
            row.Rock.gameObject.SetActive(hasRock);
            nextRowIndex++;
        }

        private int ChoosePickupLane(float difficulty)
        {
            // Start in the middle and allow time to return upright after each turn.
            if (nextRowIndex < 2 || previousRowChangedLane ||
                !Roll(Mathf.Lerp(EarlyLaneChangeChance, fullDifficultyLaneChangeChance, difficulty)))
                return trailLane;

            bool canTurnLeft = trailLane > -1 && previousRockLane != trailLane - 1;
            bool canTurnRight = trailLane < 1 && previousRockLane != trailLane + 1;
            if (canTurnLeft && canTurnRight)
                return trailLane + (Roll(0.5f) ? -1 : 1);
            if (canTurnLeft)
                return trailLane - 1;
            return canTurnRight ? trailLane + 1 : trailLane;
        }

        private bool ShouldSpawnDrum()
        {
            if (drumChance >= 1f)
                return true;
            if (drumChance <= 0f || nextRowIndex == 0)
                return false;

            // Carry the remainder forward so randomized spacing keeps the configured average.
            drumCredit += drumChance;
            if (drumCredit < drumThreshold)
                return false;

            drumCredit -= 1f;
            drumThreshold = RandomDrumThreshold();
            return true;
        }

        private static float RandomDrumThreshold() => UnityEngine.Random.Range(0.75f, 1.25f);

        private static bool Roll(float chance) => chance >= 1f || (chance > 0f && UnityEngine.Random.value < chance);

#if UNITY_EDITOR
        // Apply Inspector edits while the run is waiting or paused, too.
        private void LateUpdate() => ApplyObstacleSetting();

        private void ApplyObstacleSetting()
        {
            if (appliedObstacleSetting == enableObstacles)
                return;

            appliedObstacleSetting = enableObstacles;
            foreach (var row in rows)
                row.Rock.gameObject.SetActive(enableObstacles && row.HasRock);
        }
#endif

        private void SetLane(Transform target, int lane)
        {
            Vector3 position = target.localPosition;
            position.x = LaneX(lane);
            target.localPosition = position;
        }
    }
}
