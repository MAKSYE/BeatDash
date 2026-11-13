using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

// Орб розвороту: після натискання гравець біжить у протилежний бік, поки не натисне наступний такий самий орб.
// Налаштування: об'єкт із тегом Orb, колайдером Is Trigger і цим скриптом.
// ВАЖЛИВО: орби треба пронумерувати за порядком проходження (Order = 1, 2, 3...).
//   Гравець може використати лише наступний за номером орб, тож один орб не спрацює двічі,
//   а прогрес-бар точно знає, на якій ділянці шляху ми зараз.
public class ReverseOrb : MonoBehaviour
{
    [Tooltip("Номер за порядком проходження: 1 = перший орб розвороту на шляху, 2 = другий...")]
    public int order = 1;

    [Tooltip("Скільки підкидає гравця при натисканні (вгору відносно гравітації), крім зміни напрямку. 0 = без підкидання. Для порівняння: сила звичайного жовтого орба, зазвичай 20")]
    public float launchForce = 0f;

    public AudioClip useSound;

    [Header("Вигляд")]
    [Tooltip("Колір орба після використання (щоб було видно, що він уже спрацював)")]
    public Color usedColor = new Color(1f, 1f, 1f, 0.3f);
    public float pulseScale = 1.5f;
    public float pulseTime = 0.25f;

    private SpriteRenderer sr;
    private Color baseColor = Color.white;
    private Vector3 baseScale = Vector3.one;
    private float pulseTimer;
    private bool used;

    void Awake()
    {
        sr = GetComponentInChildren<SpriteRenderer>();
        if (sr != null) baseColor = sr.color;
        baseScale = transform.localScale;
    }

    // при додаванні компонента: тригер + тег Orb
    void Reset()
    {
        Collider2D c = GetComponent<Collider2D>();
        if (c != null) c.isTrigger = true;

        try { gameObject.tag = "Orb"; }
        catch (UnityException) { Debug.LogWarning("ReverseOrb: у проєкті немає тега Orb, постав його вручну."); }
    }

    // початковий колір орба (до зафарбовування після використання)
    public Color BaseColor { get { return baseColor; } }

    // чи це той орб, який гравець має використати наступним (count = скільки вже пройдено)
    public bool IsNext(int count)
    {
        return order == count + 1;
    }

    // викликає PlayerController у момент натискання
    public void OnUsed()
    {
        SetUsed(true);
        pulseTimer = pulseTime;
        if (useSound != null) UISound.Play(useSound);
    }

    public void SetUsed(bool value)
    {
        used = value;
        if (sr != null) sr.color = used ? usedColor : baseColor;
    }

    // після респауну на чекпоінті: орби з номером <= count лишаються "використаними", решта оживають
    public static void RefreshAll(int count)
    {
        ReverseOrb[] all = FindObjectsByType<ReverseOrb>();
        foreach (ReverseOrb r in all)
        {
            r.pulseTimer = 0f;
            r.transform.localScale = r.baseScale;
            r.SetUsed(r.order <= count);
        }
    }

    void Update()
    {
        if (pulseTimer <= 0f) return;

        pulseTimer -= Time.deltaTime;
        float k = Mathf.Clamp01(pulseTimer / Mathf.Max(0.01f, pulseTime));   // 1 -> 0
        transform.localScale = baseScale * (1f + (pulseScale - 1f) * k);

        if (pulseTimer <= 0f) transform.localScale = baseScale;
    }

#if UNITY_EDITOR
    // У Scene view: номер над орбом і лінія до наступного за порядком
    void OnDrawGizmos()
    {
        Gizmos.color = new Color(1f, 0.6f, 0f, 0.9f);
        Gizmos.DrawWireSphere(transform.position, 0.6f);
        Handles.Label(transform.position + Vector3.up * 1f, "<-> №" + order);

        ReverseOrb[] all = FindObjectsByType<ReverseOrb>();
        foreach (ReverseOrb r in all)
        {
            if (r.order == order + 1)
            {
                Gizmos.color = new Color(1f, 0.6f, 0f, 0.5f);
                Gizmos.DrawLine(transform.position, r.transform.position);
            }
        }
    }
#endif
}
