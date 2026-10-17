using UnityEngine;

// Тригер кольору, як у GD: коли гравець торкається, фон плавно змінює колір.
// Створи порожній об'єкт, повісь цей скрипт (BoxCollider2D додасться сам) і постав на потрібне місце рівня.
[RequireComponent(typeof(BoxCollider2D))]
public class ColorTrigger : MonoBehaviour
{
    [Header("Колір")]
    public Color targetColor = new Color(0.85f, 0.25f, 0.25f, 1f);
    public float fadeTime = 1.5f;                 // за скільки секунд колір змінюється
    public bool resumeRainbow = false;            // після зміни знову переливатися від нового кольору

    [Header("Поведінка")]
    public bool oneShot = true;                   // спрацьовує лише один раз за проходження
    public BackgroundCycle background;            // порожньо = знайдеться сам

    private bool fired;

    void Reset()
    {
        // стрічка на всю висоту, щоб гравець торкнувся її і на землі, і в повітрі
        BoxCollider2D box = GetComponent<BoxCollider2D>();
        box.isTrigger = true;
        box.size = new Vector2(1f, 40f);
    }

    void Start()
    {
        if (background == null) background = FindAnyObjectByType<BackgroundCycle>();
        if (background == null)
            Debug.LogWarning("ColorTrigger: у сцені немає BackgroundCycle, колір не змінюватиметься.");
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (oneShot && fired) return;
        if (!other.CompareTag("Player")) return;
        if (background == null) return;

        background.TransitionTo(targetColor, fadeTime, resumeRainbow);
        fired = true;
    }

    // У редакторі показує зону тригера кольором, у який він перефарбує фон
    void OnDrawGizmos()
    {
        Collider2D col = GetComponent<Collider2D>();
        if (col == null) return;

        Color c = targetColor;
        c.a = 0.3f;
        Gizmos.color = c;
        Gizmos.DrawCube(col.bounds.center, col.bounds.size);

        c.a = 1f;
        Gizmos.color = c;
        Gizmos.DrawWireCube(col.bounds.center, col.bounds.size);
    }
}