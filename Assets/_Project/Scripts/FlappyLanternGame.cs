using UnityEngine;
using UnityEngine.UI;

namespace NhipViet.Gameplay
{
    public sealed class FlappyLanternGame : MonoBehaviour
    {
        [SerializeField] private Camera gameCamera;
        [SerializeField] private Transform lantern;
        [SerializeField] private Transform[] gates;
        [SerializeField] private Text scoreLabel;
        [SerializeField] private Text message;
        [SerializeField] private float flapSpeed = 5.8f;
        [SerializeField] private float gravity = 15f;
        [SerializeField] private float scrollSpeed = 2.5f;
        [SerializeField] private RawImage panorama;
        [SerializeField, Range(0f, 0.99f), Tooltip("Background speed as a fraction of obstacle speed.")]
        private float backgroundSpeedMultiplier = 0.35f;
        [SerializeField] private float spacing = 4.5f;
        [SerializeField] private float radius = 0.36f;
        private const float LanternObstacleHalfWidth = 0.50f;
        private const float DrumObstacleHalfWidth = 0.70f;
        private const float GapHalfHeight = 2.45f;
        private float velocity;
        private int score;
        private bool playing;

        private void Start() => ResetRound();

        private void ResetRound()
        {
            float halfWidth = gameCamera.orthographicSize * gameCamera.aspect;
            lantern.position = new Vector3(-Mathf.Min(2.2f, halfWidth * 0.5f), 0, 0);
            lantern.rotation = Quaternion.identity;
            for (int i = 0; i < gates.Length; i++)
                PlaceGate(gates[i], lantern.position.x + 5 + i * spacing);
            score = 0;
            velocity = 0;
            scoreLabel.text = "0";
        }

        private static void PlaceGate(Transform gate, float x)
        {
            gate.position = new Vector3(x, Random.Range(-0.95f, 0.95f), 1);
        }

        private void Update()
        {
            bool flap = Input.GetKeyDown(KeyCode.Space) || Input.GetMouseButtonDown(0)
                || (Input.touchCount > 0 && Input.GetTouch(0).phase == TouchPhase.Began);
            if (flap)
            {
                if (!playing)
                {
                    ResetRound();
                    message.gameObject.SetActive(false);
                    playing = true;
                }
                velocity = flapSpeed;
            }
            if (!playing) return;

            float dt = Time.deltaTime;
            velocity -= gravity * dt;
            lantern.position += Vector3.up * (velocity * dt);
            lantern.rotation = Quaternion.Euler(0, 0, Mathf.Clamp(velocity * 3, -32, 18));
            Vector3 player = lantern.position;
            if (Mathf.Abs(player.y) + radius >= gameCamera.orthographicSize)
            {
                EndRound();
                return;
            }
            float travel = scrollSpeed * dt;
            ScrollBackground(travel);
            foreach (Transform gate in gates)
            {
                float previous = gate.position.x;
                gate.position += Vector3.left * travel;
                float dx = gate.position.x - player.x;
                float heightInGate = player.y - gate.position.y;
                float obstacleHalfWidth = heightInGate > 0 ? LanternObstacleHalfWidth : DrumObstacleHalfWidth;
                if (Mathf.Abs(dx) < obstacleHalfWidth + radius &&
                    Mathf.Abs(heightInGate) + radius >= GapHalfHeight)
                {
                    EndRound();
                    return;
                }
                if (previous + DrumObstacleHalfWidth + radius >= player.x &&
                    dx + DrumObstacleHalfWidth + radius < 0)
                    scoreLabel.text = (++score).ToString();
                if (gate.position.x < -gameCamera.orthographicSize * gameCamera.aspect - 1)
                    PlaceGate(gate, gate.position.x + gates.Length * spacing);
            }
        }

        private void ScrollBackground(float travel)
        {
            RectTransform image = panorama.rectTransform;
            float worldWidth = image.TransformVector(Vector3.right * image.rect.width).magnitude;
            if (worldWidth <= 0f) return;

            Rect uv = panorama.uvRect;
            uv.x = Mathf.Repeat(uv.x + travel * backgroundSpeedMultiplier * uv.width / worldWidth, 1f);
            panorama.uvRect = uv;
        }

        private void EndRound()
        {
            playing = false;
            message.text = "HẾT LƯỢT\nChạm hoặc nhấn Space để chơi lại";
            message.gameObject.SetActive(true);
        }
    }
}
