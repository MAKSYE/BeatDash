using UnityEngine;

public class JumpPad : MonoBehaviour
{
    [Header("Налаштування імпульсу")]
    [Tooltip("Сила підкидання (Жовтий ~24, Рожевий ~16, Блакитний ~12)")]
    [SerializeField] private float bounceVelocity = 14f; 

    [Header("Режим гравітації")]
    [Tooltip("Увімкніть ТІЛЬКИ для Блакитного пада!")]
    [SerializeField] private bool flipsGravity = false; 

    [Header("Захист від подвійного спрацьовування")]
    [Tooltip("Додаткова пауза після спрацювання в секундах. 0 = пад спрацьовує на кожен новий дотик (рекомендовано). " +
             "Від другого колайдера гравця в ТОМУ Ж фізичному кроці пад захищений завжди")]
    [SerializeField] private float cooldown = 0f;

    [Tooltip("Писати в Console, що відбувається (для налагодження)")]
    [SerializeField] private bool debugLog = false;

    private float lastTriggerTime = -10f;
    private float lastTriggerFixedTime = -10f;

    private void OnTriggerEnter2D(Collider2D collision)
    {
        ActivatePad(collision);
    }

    private void ActivatePad(Collider2D collision)
    {
        PlayerController player = collision.GetComponentInParent<PlayerController>();
        if (player == null && !collision.CompareTag("Player")) return;

        // Два колайдери гравця входять у пад в одному фізичному кроці: другий вхід ігноруємо.
        // Новий дотик у наступних кроках (гравець вилетів і повернувся) спрацьовує знову.
        if (Mathf.Approximately(Time.fixedTime, lastTriggerFixedTime))
        {
            if (debugLog) Debug.Log("[JumpPad] " + name + ": ігнор (той самий фізичний крок)", this);
            return;
        }

        if (cooldown > 0f && Time.time - lastTriggerTime < cooldown)
        {
            if (debugLog) Debug.Log("[JumpPad] " + name + ": ігнор (cooldown)", this);
            return;
        }

        Rigidbody2D rb = (player != null) ? player.GetComponent<Rigidbody2D>() : collision.GetComponentInParent<Rigidbody2D>();
        if (rb == null) return;

        lastTriggerTime = Time.time;
        lastTriggerFixedTime = Time.fixedTime;

        // Змінюємо гравітацію
        if (flipsGravity && player != null)
        {
            player.FlipGravity();
        }

        // Штовхаємо куб
        float currentGravityDir = Mathf.Sign(rb.gravityScale != 0 ? rb.gravityScale : 1f);

        // Блакитний пад: гравітація вже перевернулася, тож штовхаємо до НОВОЇ землі (проти старого напрямку)
        if (flipsGravity && player != null) currentGravityDir = -player.GravityDir;

        rb.linearVelocity = new Vector2(rb.linearVelocity.x, bounceVelocity * currentGravityDir);

        if (debugLog) Debug.Log("[JumpPad] " + name + ": спрацював, vy=" + rb.linearVelocity.y.ToString("F1")
                                + ", flips=" + flipsGravity, this);
    }
}
