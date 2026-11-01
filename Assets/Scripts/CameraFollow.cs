using UnityEngine;

public class CameraFollow : MonoBehaviour
{
    [Header("Target")]
    public Transform target;
    [Header("Offsets")]
    public float offsetX = 4f;   // на скільки камера попереду гравця (у бік руху)
    public float defaultY = 1.5f; // Базова висота над підлогою
    public bool stopFollowing = false;

    [Header("Vertical Tracking")]
    public float verticalSmoothSpeed = 4f;
    public float verticalThreshold = 1.8f; // На скільки гравець має піднятися, щоб камера пішла вгору

    [Header("Напрямок руху (орби розвороту)")]
    public float flipSmoothTime = 0.3f;   // за скільки секунд камера переходить на інший бік від гравця

    [Header("Blink")]
    public float lagSmoothTime = 0.12f;   // за скільки секунд камера наздоганяє гравця після телепорту

    private float currentTargetY;

    private PlayerController player;
    private float dirBlend = 1f;    // плавний напрямок: 1 = камера праворуч від гравця, -1 = ліворуч
    private float dirVel;
    private float lagX;             // тимчасове відставання камери по X після блінка
    private float lagVel;

    void Start()
    {
        currentTargetY = defaultY;

        if (target != null) player = target.GetComponent<PlayerController>();
        if (player != null) dirBlend = player.MoveDir;
    }

    // Миттєво ставить камеру з правильного боку (респаун, тестовий старт)
    public void SnapToDirection()
    {
        if (player == null && target != null) player = target.GetComponent<PlayerController>();

        dirBlend = player != null ? player.MoveDir : 1f;
        dirVel = 0f;
        lagX = 0f;
        lagVel = 0f;
    }

    // Після телепорту гравця на dx камера лишається позаду й плавно наздоганяє (викликає Blink)
    public void AddLag(float dx)
    {
        lagX -= dx;
    }

    void LateUpdate()
    {
        if (target == null || stopFollowing) return; // Зупиняємо скрипт, якщо рівень пройдено

        // 0. Плавні складові: напрямок руху й відставання після блінка
        float dir = player != null ? player.MoveDir : 1f;
        dirBlend = Mathf.SmoothDamp(dirBlend, dir, ref dirVel, Mathf.Max(0.01f, flipSmoothTime));
        lagX = Mathf.SmoothDamp(lagX, 0f, ref lagVel, Mathf.Max(0.01f, lagSmoothTime));

        // 1. По осі X — жорстка фіксація до гравця (нуль тремтіння), зсув уперед по ходу руху
        float targetX = target.position.x + offsetX * dirBlend + lagX;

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