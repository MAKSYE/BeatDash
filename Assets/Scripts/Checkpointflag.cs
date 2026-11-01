using UnityEngine;

// Прапорець чекпоінта: після дотику гравець відроджується тут після падіння в прірву.
// Чекпоінт завжди найдальший: якщо гравець повернувся й торкнувся ранішого прапорця, респаун НЕ відкотиться.
// Потрібен Collider2D з Is Trigger.
public class CheckpointFlag : MonoBehaviour
{
    public Vector2 respawnOffset = new Vector2(0f, 0.5f);   // де саме з'явиться гравець відносно прапорця
    public SpriteRenderer sprite;
    public Color inactiveColor = Color.gray;
    public Color activeColor = Color.green;

    [Header("Порядок")]
    [Tooltip("Номер прапорця на рівні (більший = далі). -1 = рахується автоматично зліва направо за позицією X. Для рівня вгору ставь вручну: 0, 1, 2...")]
    public int order = -1;

    // стан на рівні (скидається при завантаженні сцени)
    private static CheckpointFlag current;
    private static int furthestOrder = -1;
    private static ulong lastSceneHandle = 0; // Змінено тип з int на ulong

    void Start()
    {
        // нова сцена (рестарт, перехід): забуваємо старий стан
        ulong handle = gameObject.scene.handle.GetRawData(); // Змінено тип на ulong
        if (handle != lastSceneHandle)
        {
            lastSceneHandle = handle;
            current = null;
            furthestOrder = -1;
        }

        if (sprite == null) sprite = GetComponentInChildren<SpriteRenderer>();
        SetColor(false);

        if (order < 0) order = AutoOrder();
    }

    // номер за позицією X серед усіх прапорців на сцені
    private int AutoOrder()
    {
        // Виправлено: замінено застарілий FindObjectsSortMode на FindObjectsInactive
        CheckpointFlag[] all = FindObjectsByType<CheckpointFlag>(FindObjectsInactive.Exclude);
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
        if (current == this) return;

        PlayerHealth health = other.GetComponentInParent<PlayerHealth>();
        if (health == null) return;

        // раніший прапорець, ніж уже активований: ігноруємо
        if (order < furthestOrder) return;

        health.SetCheckpoint(transform.position + (Vector3)respawnOffset);

        if (current != null) current.SetColor(false);
        current = this;
        furthestOrder = order;
        SetColor(true);
    }

    private void SetColor(bool active)
    {
        if (sprite != null) sprite.color = active ? activeColor : inactiveColor;
    }
}