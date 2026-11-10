using UnityEngine;

public class IceProjectilePreview : MonoBehaviour
{
    [SerializeField] private float travelDistance = 5f;
    [SerializeField] private float speed = 3f;
    [SerializeField] private float spinSpeed = 180f;
    [SerializeField] private Vector3 travelAxis = Vector3.right;

    private Vector3 startPosition;
    private Vector3 normalizedAxis;

    private void OnEnable()
    {
        startPosition = transform.position;
        normalizedAxis = travelAxis.sqrMagnitude > 0.0001f ? travelAxis.normalized : Vector3.right;
    }

    private void Update()
    {
        float pingPong = Mathf.PingPong(Time.time * speed, travelDistance);
        transform.position = startPosition + normalizedAxis * pingPong;
        transform.Rotate(Vector3.forward, spinSpeed * Time.deltaTime, Space.Self);
    }
}
