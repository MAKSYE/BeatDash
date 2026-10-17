using UnityEngine;

public class CameraFollow : MonoBehaviour
{
    [Header("Target")]
    public Transform target;
    [Header("Offsets")]
    public float offsetX = 4f;
    public float defaultY = 1.5f; // Базова висота над підлогою
    public bool stopFollowing = false;

    [Header("Vertical Tracking")]
    public float verticalSmoothSpeed = 4f;
    public float verticalThreshold = 1.8f; // На скільки гравець має піднятися, щоб камера пішла вгору

    private float currentTargetY;

    void Start()
    {
        currentTargetY = defaultY;
    }

    void LateUpdate()
    {
        if (target == null || stopFollowing) return; // Зупиняємо скрипт, якщо рівень пройдено

        // 1. По осі X — жорстка фіксація (нуль тремтіння)
        float targetX = target.position.x + offsetX;

        // 2. По осі Y — камера рухається вгору ТІЛЬКИ якщо куб піднявся на сходи/платформи
        // При звичайному стрибку з підлоги висота куба менша за поріг, тому камера не смикається
        if (target.position.y > currentTargetY + verticalThreshold)
        {
            currentTargetY = target.position.y - verticalThreshold;
        }
        else if (target.position.y < currentTargetY)
        {
            // Якщо кубик спускається назад до підлоги
            currentTargetY = Mathf.Max(target.position.y, defaultY);
        }

        float smoothY = Mathf.Lerp(transform.position.y, currentTargetY, verticalSmoothSpeed * Time.deltaTime);

        // Застосовуємо позицію (-10 по Z обов'язково)
        transform.position = new Vector3(targetX, smoothY, -10f);
    }
}