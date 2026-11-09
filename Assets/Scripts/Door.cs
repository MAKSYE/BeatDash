using UnityEngine;

// Двері-телепорт: гравець входить у ці двері й виходить із парних (Target).
// Потрібен Collider2D з Is Trigger. Для проходу в обидва боки призначте Target в обох дверях.
// Двері без Target нікуди не ведуть (можна зробити односторонній вихід).
public class Door : MonoBehaviour
{
    [Header("Куди веде")]
    public Door target;                    // парні двері
    public Transform arrivePoint;          // де з'являється гравець, коли виходить ІЗ цих дверей (порожньо = центр дверей)

    [Header("Вхід")]
    public bool autoEnter = false;         // true = досить торкнутись, false = натиснути кнопку
    public KeyCode interactKey = KeyCode.E;
    public float cooldown = 0.3f;          // захист від подвійного спрацювання

    [Header("Ефекти")]
    public GameObject hint;                // необов'язково: підказка "Натисни E", показується, поки гравець біля дверей
    public AudioClip enterSound;
    public bool snapCamera = true;         // камера миттєво перестрибує, а не їде через увесь рівень

    private bool playerInside;
    private bool blockUntilExit;           // щойно вийшли з цих дверей: не вхоплювати гравця одразу назад
    private PlayerHealth player;
    private Collider2D playerCol;
    private Collider2D myCol;
    private float nextUseTime;             // раніше це була static-змінна: переживала перезавантаження сцени й блокувала двері

    void Awake()
    {
        myCol = GetComponent<Collider2D>();
    }

    void OnEnable()
    {
        // чистий стан щоразу, коли двері вмикаються (старт сцени, рестарт)
        playerInside = false;
        blockUntilExit = false;
        player = null;
        playerCol = null;
        nextUseTime = 0f;
    }

    void Start()
    {
        if (hint != null) hint.SetActive(false);
    }

    void Update()
    {
        // запобіжник: якщо подію виходу з тригера пропущено, стан не має застрягти
        if (playerInside && (playerCol == null || myCol == null || !myCol.IsTouching(playerCol)))
        {
            playerInside = false;
            blockUntilExit = false;
        }

        bool canUse = playerInside && !blockUntilExit && target != null && player != null && !player.IsDead;

        if (hint != null) hint.SetActive(canUse && !autoEnter);

        // Time.timeScale замість PauseMenu.isPaused: застряглий static-прапорець паузи не блокуватиме двері
        if (canUse && !autoEnter && Time.timeScale > 0f && Input.GetKeyDown(interactKey))
            Use();
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        PlayerHealth h = other.GetComponentInParent<PlayerHealth>();
        if (h == null) return;

        player = h;
        playerCol = other;
        playerInside = true;

        if (autoEnter && !blockUntilExit && target != null && !h.IsDead) Use();
    }

    void OnTriggerExit2D(Collider2D other)
    {
        if (other.GetComponentInParent<PlayerHealth>() == null) return;

        playerInside = false;
        blockUntilExit = false;
    }

    private void Use()
    {
        if (Time.time < nextUseTime) return;
        nextUseTime = Time.time + cooldown;
        target.nextUseTime = Time.time + cooldown;

        Vector3 dest = target.arrivePoint != null ? target.arrivePoint.position : target.transform.position;

        Rigidbody2D rb = player.GetComponent<Rigidbody2D>();
        if (rb != null)
        {
            rb.position = dest;
            rb.linearVelocity = Vector2.zero;
        }
        player.transform.position = dest;

        // якщо гравець з'явився всередині тригера парних дверей, вони не повинні одразу повернути його назад
        Collider2D targetCol = target.GetComponent<Collider2D>();
        if (targetCol != null && targetCol.OverlapPoint(dest)) target.blockUntilExit = true;

        if (enterSound != null) AudioSource.PlayClipAtPoint(enterSound, transform.position, GameAudio.SfxGain);

        if (snapCamera) SnapCamera(dest);

        playerInside = false;
        if (hint != null) hint.SetActive(false);
    }

    private void SnapCamera(Vector3 dest)
    {
        PlatformerCamera cam = FindAnyObjectByType<PlatformerCamera>();
        if (cam == null) return;

        Vector3 p = new Vector3(dest.x + cam.offset.x, dest.y + cam.offset.y, -10f);
        if (cam.useBounds)
        {
            p.x = Mathf.Clamp(p.x, cam.minX, cam.maxX);
            p.y = Mathf.Clamp(p.y, cam.minY, cam.maxY);
        }
        cam.transform.position = p;
    }

    void OnDrawGizmos()
    {
        if (target == null) return;

        Gizmos.color = Color.magenta;
        Vector3 from = transform.position;
        Vector3 to = target.arrivePoint != null ? target.arrivePoint.position : target.transform.position;
        Gizmos.DrawLine(from, to);
        Gizmos.DrawWireSphere(to, 0.2f);
    }
}
