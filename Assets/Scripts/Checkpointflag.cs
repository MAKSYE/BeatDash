using UnityEngine;

// Прапорець чекпоінта: після дотику гравець відроджується тут (після удару чи падіння).
// Чекпоінт завжди найдальший: якщо гравець повернувся й торкнувся ранішого прапорця, респаун НЕ відкотиться.
// Потрібен Collider2D з Is Trigger.
// Стан "який чекпоінт найдальший" тепер живе на PlayerHealth (а не в static-змінних),
// тому після перезавантаження сцени він завжди починається з нуля.
public class CheckpointFlag : MonoBehaviour
{
    public Vector2 respawnOffset = new Vector2(0f, 0.5f);   // де саме з'явиться гравець відносно прапорця
    public SpriteRenderer sprite;
    public Color inactiveColor = Color.gray;
    public Color activeColor = Color.green;

    [Header("Порядок")]
    [Tooltip("Номер прапорця на рівні (більший = далі). -1 = рахується автоматично зліва направо за позицією X. Для рівня вгору став вручну: 0, 1, 2...")]
    public int order = -1;

    private bool isActive;

    void Start()
    {
        if (sprite == null) sprite = GetComponentInChildren<SpriteRenderer>();
        SetColor(false);

        if (order < 0) order = AutoOrder();
    }

    // номер за позицією X серед усіх прапорців на сцені
    private int AutoOrder()
    {
        CheckpointFlag[] all = FindObjectsByType<CheckpointFlag>();
        int rank = 0;
        foreach (CheckpointFlag f in all)
        {
            if (f == this) continue;
            if (f.transform.position.x < transform.position.x) rank++;
        }
        return rank;
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (isActive) return;

        PlayerHealth health = other.GetComponentInParent<PlayerHealth>();
        if (health == null || health.IsDead) return;

        // гравець сам вирішує, чи цей прапорець далі за вже активований
        if (!health.TrySetCheckpoint(order, transform.position + (Vector3)respawnOffset)) return;

        // підсвічуємо лише цей прапорець, решту гасимо
        foreach (CheckpointFlag f in FindObjectsByType<CheckpointFlag>())
        {
            f.isActive = (f == this);
            f.SetColor(f.isActive);
        }
    }

    private void SetColor(bool active)
    {
        if (sprite != null) sprite.color = active ? activeColor : inactiveColor;
    }
}
