using UnityEngine;

// Пульсація при дотику гравця: повісь на орб, джамп-пад, портал або будь-який інший об'єкт.
// Нічого в інших скриптах міняти не треба: скрипт сам ловить момент, коли гравець зайшов у тригер
// (або вдарився об колайдер) і ненадовго збільшує об'єкт та/або робить спалах кольору.
// Додатково може "дихати" постійно, щоб інтерактивні об'єкти вирізнялись на тлі.
//
// Порада: якщо спрайт лежить у дочірньому об'єкті (Visual), став його в Target: тоді колайдер
// не змінює розмір разом із пульсацією. Не вішай разом із ReverseOrb на один Transform:
// у ReverseOrb уже є власна пульсація при використанні.
public class TriggerPulse : MonoBehaviour
{
    [Header("Коли пульсувати")]
    public string playerTag = "Player";

    [Header("Пульсація розміру")]
    [Tooltip("Що масштабувати. Порожньо = цей об'єкт")]
    public Transform target;
    public float scaleMultiplier = 1.4f;   // у скільки разів об'єкт збільшується на піку
    public float duration = 0.25f;
    public AnimationCurve curve = new AnimationCurve(
        new Keyframe(0f, 0f), new Keyframe(0.3f, 1f), new Keyframe(1f, 0f));

    [Header("Спалах кольору")]
    public bool flash = true;
    [Tooltip("Порожньо = береться перший SpriteRenderer на об'єкті чи в дітях")]
    public SpriteRenderer sprite;
    public Color flashColor = Color.white;
    [Range(0f, 1f)] public float flashStrength = 0.8f;

    [Header("Звук (необов'язково)")]
    public AudioClip sound;

    [Header("Постійне дихання (необов'язково)")]
    public bool idleBreath = false;
    public float idleAmount = 0.06f;       // 0.06 = ±6% розміру
    public float idleSpeed = 2.5f;

    private Vector3 baseScale = Vector3.one;
    private Color baseColor = Color.white;
    private float timer;                   // скільки ще триває пульсація
    private bool needsReset;

    void Awake()
    {
        if (target == null) target = transform;
        baseScale = target.localScale;

        if (sprite == null) sprite = GetComponentInChildren<SpriteRenderer>();
        if (sprite != null) baseColor = sprite.color;
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        TryPulse(other);
    }

    void OnCollisionEnter2D(Collision2D collision)
    {
        TryPulse(collision.collider);
    }

    private void TryPulse(Collider2D other)
    {
        if (timer > 0f) return;   // у гравця два колайдери: другий дотик у ту саму мить ігноруємо

        bool isPlayer = other.CompareTag(playerTag)
            || (other.attachedRigidbody != null && other.attachedRigidbody.CompareTag(playerTag));
        if (!isPlayer) return;

        Pulse();
    }

    // Можна викликати й з інших скриптів: GetComponent<TriggerPulse>().Pulse();
    public void Pulse()
    {
        timer = Mathf.Max(0.05f, duration);
        if (sound != null) UISound.Play(sound);
    }

    void Update()
    {
        bool pulsing = timer > 0f;

        if (!pulsing && !idleBreath)
        {
            // повертаємо вихідний вигляд один раз і більше не чіпаємо Transform (щоб не заважати Animator)
            if (needsReset)
            {
                target.localScale = baseScale;
                if (sprite != null) sprite.color = baseColor;
                needsReset = false;
            }
            return;
        }

        float k = 0f;   // 0..1 сила пульсації
        if (pulsing)
        {
            timer -= Time.deltaTime;
            float progress = 1f - Mathf.Clamp01(timer / Mathf.Max(0.05f, duration));
            k = Mathf.Clamp01(curve.Evaluate(progress));
        }

        float scale = 1f + (scaleMultiplier - 1f) * k;
        if (idleBreath) scale *= 1f + Mathf.Sin(Time.time * idleSpeed) * idleAmount;

        target.localScale = baseScale * scale;

        if (flash && sprite != null)
            sprite.color = Color.Lerp(baseColor, flashColor, k * flashStrength);

        needsReset = true;
    }

    // при додаванні компонента беремо спрайт автоматично
    void Reset()
    {
        sprite = GetComponentInChildren<SpriteRenderer>();
    }
}
