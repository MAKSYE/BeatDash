using UnityEngine;

// Пульсація й кольоровий слід при АКТИВАЦІЇ об'єкта гравцем. Повісь на орб, джамп-пад чи портал.
//   Орби (Orb, ReverseOrb): пульсують лише коли гравець НАТИСНУВ кнопку на орбі (PlayerController сам викликає Activate).
//   Пади й портали: активуються самим дотиком, тож пульсують при дотику.
// Після активації гравець лишає кольоровий слід на кілька секунд (колір = колір спрайта об'єкта,
// або свій, якщо ввімкнено Custom Trail Color). Налаштування сліду (тривалість, ширина) у компоненті ColorTrail
// на гравці; якщо його немає, він додається сам зі стандартними значеннями.
//
// Порада: якщо спрайт лежить у дочірньому об'єкті (Visual), став його в Target: тоді колайдер
// не змінює розмір разом із пульсацією. Не вішай разом із ReverseOrb на один Transform для пульсації:
// у ReverseOrb уже є власна. У такому разі став у Target дочірній об'єкт зі спрайтом.
public class TriggerPulse : MonoBehaviour
{
    [Header("Коли пульсувати")]
    public string playerTag = "Player";
    [Tooltip("Пульсувати від самого дотику гравця. Для орбів вимикається автоматично: вони пульсують лише при натисканні")]
    public bool pulseOnTouch = true;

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

    [Header("Слід за гравцем")]
    public bool givesTrail = true;
    [Tooltip("Вимкнено = колір сліду береться зі спрайта цього об'єкта")]
    public bool customTrailColor = false;
    public Color trailColor = Color.cyan;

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

    // Колір сліду, який отримає гравець
    public Color TrailColor
    {
        get
        {
            Color c = customTrailColor ? trailColor : baseColor;
            c.a = 1f;
            return c;
        }
    }

    void Awake()
    {
        if (target == null) target = transform;
        baseScale = target.localScale;

        if (sprite == null) sprite = GetComponentInChildren<SpriteRenderer>();
        if (sprite != null) baseColor = sprite.color;

        // орби активуються натисканням, а не дотиком
        if (GetComponent<Orb>() != null || GetComponent<ReverseOrb>() != null) pulseOnTouch = false;
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        TryTouch(other);
    }

    void OnCollisionEnter2D(Collision2D collision)
    {
        TryTouch(collision.collider);
    }

    private void TryTouch(Collider2D other)
    {
        if (!pulseOnTouch) return;
        if (timer > 0f) return;   // у гравця два колайдери: другий дотик у ту саму мить ігноруємо

        PlayerController pc = other.GetComponentInParent<PlayerController>();
        bool isPlayer = pc != null || other.CompareTag(playerTag);
        if (!isPlayer) return;

        Activate(pc);
    }

    // Активація: пульсація + кольоровий слід гравця. Орби викликає PlayerController у момент натискання.
    public void Activate(PlayerController player)
    {
        Pulse();
        if (givesTrail && player != null) player.ActivateTrail(TrailColor);
    }

    // Лише пульсація (можна викликати й з інших скриптів)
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
