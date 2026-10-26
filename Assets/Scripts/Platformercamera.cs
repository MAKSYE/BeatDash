using UnityEngine;

// Камера платформера: плавно слідує за гравцем по X і Y, з необов'язковими межами рівня.
// Використовується замість CameraFollow (той заточений під автобіг GD).
public class PlatformerCamera : MonoBehaviour
{
    public Transform target;
    public Vector2 offset = new Vector2(0f, 1f);
    public float smoothTime = 0.15f;

    [Header("Межі рівня (центр камери)")]
    public bool useBounds = false;
    public float minX = -100f;
    public float maxX = 100f;
    public float minY = -100f;
    public float maxY = 100f;

    private Vector3 velocity;

    void Start()
    {
        if (target == null)
        {
            PlayerHealth p = FindAnyObjectByType<PlayerHealth>();
            if (p != null) target = p.transform;
        }
    }

    void LateUpdate()
    {
        if (target == null) return;

        Vector3 desired = new Vector3(target.position.x + offset.x, target.position.y + offset.y, -10f);

        if (useBounds)
        {
            desired.x = Mathf.Clamp(desired.x, minX, maxX);
            desired.y = Mathf.Clamp(desired.y, minY, maxY);
        }

        transform.position = Vector3.SmoothDamp(transform.position, desired, ref velocity, smoothTime);
    }
}