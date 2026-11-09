using UnityEngine;

// Робить предмет "живим": плавно гойдається вгору-вниз і злегка пульсує розміром.
// Вішається на кристал або монету (поряд із Pickup). Колайдер лишається на місці, рухається тільки візуал.
public class PickupBob : MonoBehaviour
{
    public Transform visual;               // що рухається (дочірній спрайт). Порожньо = сам об'єкт
    public float bobHeight = 0.15f;        // амплітуда гойдання
    public float bobSpeed = 2f;
    public float pulseAmount = 0.06f;      // наскільки збільшується/зменшується (0 = без пульсації)
    public float pulseSpeed = 3f;

    private Vector3 startLocalPos;
    private Vector3 startScale;
    private float phase;

    void Start()
    {
        if (visual == null) visual = transform;
        startLocalPos = visual.localPosition;
        startScale = visual.localScale;
        phase = Random.value * 10f;        // щоб кілька кристалів не гойдались синхронно
    }

    void Update()
    {
        float t = Time.time + phase;
        visual.localPosition = startLocalPos + Vector3.up * (Mathf.Sin(t * bobSpeed) * bobHeight);

        if (pulseAmount > 0f)
            visual.localScale = startScale * (1f + Mathf.Sin(t * pulseSpeed) * pulseAmount);
    }
}
