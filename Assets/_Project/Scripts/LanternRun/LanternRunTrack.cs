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
            public Transform Rock;
            public BoxCollider RockCollider { get; set; }
#if UNITY_EDITOR
            public bool HasRock { get; set; }
#endif
        }

        private const float FirstRow = 6f;
        private const float LanternReach = 0.74f;

        [SerializeField] private Transform[] roadTiles;
        [SerializeField] private Row[] rows;
        [SerializeField, Min(1f)] private float tileLength = 10f;
        [SerializeField, Min(2f)] private float rowSpacing = 5.2f;
        [SerializeField, Min(0.5f)] private float laneSpacing = 2.65f;
        [SerializeField, Min(0.1f)] private float drumReach = 0.68f;

#if UNITY_EDITOR
        [Header("Dev Testing")]
        [SerializeField, Tooltip("Bật hoặc tắt đá và va chạm trong Unity Editor.")]
        private bool enableObstacles = true;
        private bool appliedObstacleSetting;
#endif

        private int nextPattern;
        private int trailLane;

        public float LaneX(int lane) => lane * laneSpacing;

        public void ResetTrack()
        {
#if UNITY_EDITOR
            appliedObstacleSetting = enableObstacles;
#endif
            nextPattern = 0;
            trailLane = 0;
            for (int i = 0; i < roadTiles.Length; i++)
                roadTiles[i].localPosition = new Vector3(0f, 0f, (i - 1) * tileLength);

            for (int i = 0; i < rows.Length; i++)
            {
                rows[i].RockCollider ??= rows[i].Rock.GetComponent<BoxCollider>();
                PlaceRow(rows[i], FirstRow + i * rowSpacing);
            }
        }

        // Returns false on impact and counts all drums reached in this step.
        public bool Advance(float travel, float startX, float endX, float crossingZ,
            out float stepFraction, out int collected)
        {
#if UNITY_EDITOR
            ApplyObstacleSetting();
#endif
            collected = 0;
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

                if (previousZ > crossingZ && nextZ <= crossingZ)
                {
                    float crossingX = Mathf.Lerp(startX, endX, (previousZ - crossingZ) / travel);
                    if (Mathf.Abs(crossingX - row.Drum.localPosition.x) <= drumReach)
                    {
                        row.Drum.gameObject.SetActive(false);
                        collected++;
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
            bool hasRock = nextPattern >= 2 && nextPattern % 4 != 3;
            if (nextPattern == 2)
                trailLane = -1;
            else if (nextPattern > 3 && nextPattern % 2 == 0)
                trailLane = Mathf.Clamp(trailLane + (UnityEngine.Random.value < 0.5f ? -1 : 1), -1, 1);

            SetLane(row.Drum, trailLane);
            row.Drum.gameObject.SetActive(true);
            if (hasRock)
            {
                // With the opening rock in the middle, the drums demonstrate the safe lane.
                int rockLane = nextPattern == 2 ? 0 : (trailLane + UnityEngine.Random.Range(2, 4)) % 3 - 1;
                SetLane(row.Rock, rockLane);
            }
#if UNITY_EDITOR
            row.HasRock = hasRock;
            hasRock &= enableObstacles;
#endif
            row.Rock.gameObject.SetActive(hasRock);
            nextPattern++;
        }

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
