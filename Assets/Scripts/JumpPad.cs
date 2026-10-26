using UnityEngine;

public class JumpPad : MonoBehaviour
{
    [Header("Налаштування імпульсу")]
    [Tooltip("Сила підкидання (Жовтий ~24, Рожевий ~16, Блакитний ~12)")]
    [SerializeField] private float bounceVelocity = 14f; 

    [Header("Режим гравітації")]
    [Tooltip("Увімкніть ТІЛЬКИ для Блакитного пада!")]
    [SerializeField] private bool flipsGravity = false; 

    // Прапорець створюється для КОЖНОГО пада окремо
    private bool hasTriggered = false; 

    private void OnTriggerEnter2D(Collider2D collision)
    {
        ActivatePad(collision);
    }

    private void ActivatePad(Collider2D collision)
    {
        // 1. Якщо ЦЕЙ конкретний пад уже спрацював від першого колайдера — другий колайдер куба ігнорується
        if (hasTriggered) return;

        PlayerController player = collision.GetComponentInParent<PlayerController>();
        if (player == null && !collision.CompareTag("Player")) return;

        Rigidbody2D rb = (player != null) ? player.GetComponent<Rigidbody2D>() : collision.GetComponentInParent<Rigidbody2D>();
        if (rb == null) return;

        // Блокуємо повторне спрацьовування ТІЛЬКИ цього пада
        hasTriggered = true;

        // 2. Змінюємо гравітацію
        if (flipsGravity && player != null)
        {
            player.FlipGravity();
        }

        // 3. Штовхаємо куб у напрямку нової гравітації
        float currentGravityDir = Mathf.Sign(rb.gravityScale != 0 ? rb.gravityScale : 1f);
        rb.linearVelocity = new Vector2(rb.linearVelocity.x, bounceVelocity * currentGravityDir);
    }

    private void OnTriggerExit2D(Collider2D collision)
    {
        // Коли куб злітає/з'їжджає з пада, скидаємо прапорець для наступного разу
        PlayerController player = collision.GetComponentInParent<PlayerController>();
        if (player != null || collision.CompareTag("Player"))
        {
            hasTriggered = false;
        }
    }
}