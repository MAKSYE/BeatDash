using UnityEngine;

// Камера трохи віддаляється в кораблі й UFO (щоб було видно перешкоди зверху й знизу)
// і плавно повертається в куб. Повісь на Main Camera поряд із CameraFollow.
[RequireComponent(typeof(Camera))]
public class CameraZoom : MonoBehaviour
{
    [Header("Множник розміру камери (Orthographic Size) для кожного режиму")]
    public float cubeZoom = 1f;
    public float shipZoom = 1.3f;    // більше 1 = камера далі, видно більше
    public float ufoZoom = 1.3f;

    [Header("Швидкість")]
    [Tooltip("На скільки камера віддаляється на кожен +1x швидкості (0.05 = на 4x вона на 15% далі). 0 = вимкнено")]
    public float speedZoom = 0.05f;

    [Header("Плавність")]
    public float smoothTime = 0.6f;  // за скільки секунд камера змінює масштаб

    [Header("Положення гравця на екрані")]
    public bool keepPlayerScreenPosition = true;   // Offset X камери масштабується, тож гравець лишається на тому ж місці екрана

    private Camera cam;
    private CameraFollow follow;
    private PlayerController player;
    private float baseSize;
    private float baseOffsetX;
    private float velocity;

    void Start()
    {
        cam = GetComponent<Camera>();
        follow = GetComponent<CameraFollow>();
        player = FindAnyObjectByType<PlayerController>();

        baseSize = cam.orthographicSize;   // початковий розмір, заданий у Inspector
        if (follow != null) baseOffsetX = follow.offsetX;
    }

    void LateUpdate()
    {
        if (player == null) return;

        float multiplier;
        switch (player.Mode)
        {
            case PlayerMode.Ship: multiplier = shipZoom; break;
            case PlayerMode.UFO:  multiplier = ufoZoom;  break;
            default:              multiplier = cubeZoom; break;
        }

        multiplier *= Mathf.Max(0.5f, 1f + (player.SpeedMultiplier - 1f) * speedZoom);

        float target = baseSize * multiplier;
        cam.orthographicSize = Mathf.SmoothDamp(cam.orthographicSize, target, ref velocity, smoothTime);

        if (follow != null && keepPlayerScreenPosition)
            follow.offsetX = baseOffsetX * (cam.orthographicSize / baseSize);
    }
}
