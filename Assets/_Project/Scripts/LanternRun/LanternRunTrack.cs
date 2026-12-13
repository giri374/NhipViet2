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
        }

        private const float FirstRow = 6f;

        [SerializeField] private Transform[] roadTiles;
        [SerializeField] private Row[] rows;
        [SerializeField, Min(1f)] private float tileLength = 10f;
        [SerializeField, Min(2f)] private float rowSpacing = 5.2f;
        [SerializeField, Min(0.5f)] private float laneSpacing = 2.65f;
        [SerializeField, Min(0.1f)] private float drumReach = 0.68f;
        [SerializeField, Min(0.1f)] private float rockReach = 0.78f;

        private int nextPattern;
        private int trailLane;

        public float LaneX(int lane) => lane * laneSpacing;

        public void ResetTrack()
        {
            nextPattern = 0;
            trailLane = 0;
            for (int i = 0; i < roadTiles.Length; i++)
                roadTiles[i].localPosition = new Vector3(0f, 0f, (i - 1) * tileLength);

            for (int i = 0; i < rows.Length; i++)
                PlaceRow(rows[i], FirstRow + i * rowSpacing);
        }

        // Returns false on impact and counts all drums reached in this step.
        public bool Advance(float travel, float startX, float endX, float crossingZ, out int collected)
        {
            collected = 0;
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
                    if (row.Rock.gameObject.activeSelf &&
                        Mathf.Abs(crossingX - row.Rock.localPosition.x) <= rockReach)
                        return false;

                    if (Mathf.Abs(crossingX - row.Drum.localPosition.x) <= drumReach)
                    {
                        row.Drum.gameObject.SetActive(false);
                        collected++;
                    }
                }

                if (nextZ < -12f)
                    PlaceRow(row, nextZ + rowSpacing * rows.Length);
            }

            return true;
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
            row.Rock.gameObject.SetActive(hasRock);
            nextPattern++;
        }

        private void SetLane(Transform target, int lane)
        {
            Vector3 position = target.localPosition;
            position.x = LaneX(lane);
            target.localPosition = position;
        }
    }
}
