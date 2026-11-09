using System.Collections;
using UnityEngine;

// Ворог-переслідувач: стоїть на місці, помічає гравця, женеться за ним по землі.
// Коли гравець зникає з поля зору (заскочив на платформу вище, втік за стіну, надто далеко),
// ворог стоїть "Lose Sight Time" секунд, а потім іде назад на своє початкове місце.
//
// Налаштування об'єкта: спрайт + BoxCollider2D (не Trigger, Physics Material без тертя) +
// Rigidbody2D (Dynamic, Gravity Scale ~3) + цей скрипт + DamageDealer.
// Шар ворога НЕ Ground (інакше він сам собі перекриє зір). Ground Layer = Ground.
[RequireComponent(typeof(Rigidbody2D))]
public class ChaserEnemy : MonoBehaviour
{
    [Header("Рух")]
    public float chaseSpeed = 4f;          // швидкість погоні (менша за швидкість гравця 7, щоб можна було втекти)
    public float returnSpeed = 2.5f;       // швидкість повернення додому
    public float stopDistance = 0.3f;      // ближче цього до гравця по X не підходить (не штовхається)

    [Header("Зір")]
    public float detectRange = 8f;         // як далеко бачить по горизонталі
    public float verticalTolerance = 1.5f; // наскільки вище/нижче себе бачить гравця (платформа вище = втрата зору)
    public float sightGrace = 0.3f;        // короткий запас: стрибок гравця не рахується втратою зору
    public float loseSightTime = 2.5f;     // скільки стоїть після втрати зору, перш ніж піти додому
    public bool needLineOfSight = true;    // стіна між ворогом і гравцем блокує зір
    public float leashDistance = 15f;      // далі від дому ніж це не женеться (0 = без обмеження)
    public Vector2 eyeOffset = new Vector2(0f, 0.2f);
    public LayerMask groundLayer;          // земля й стіни

    [Header("Краї й стіни")]
    public bool stopAtLedges = true;       // не падає в прірву
    public float ledgeCheckDepth = 0.6f;
    public float wallCheckDistance = 0.1f;

    [Header("Візуал")]
    public SpriteRenderer sprite;          // спрайт малюємо повернутим вправо (порожньо = знайдеться сам)
    public GameObject alertIcon;           // необов'язково: значок "!" над головою, видно під час погоні

    [Header("Смерть (якщо в DamageDealer увімкнено Stompable)")]
    public GameObject deathParticlesPrefab;
    public AudioClip deathSound;

    private enum State { Idle, Chase, Lost, Return }

    private Rigidbody2D rb;
    private Collider2D col;
    private PlayerHealth player;
    private State state = State.Idle;
    private float homeX;
    private float lostTimer;
    private float lastSeenTime = -100f;
    private bool dead;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Dynamic;
        rb.freezeRotation = true;
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;

        foreach (Collider2D c in GetComponents<Collider2D>())
        {
            if (!c.isTrigger) { col = c; break; }
        }
        if (col == null) Debug.LogError("ChaserEnemy: потрібен звичайний (не Trigger) колайдер!");

        if (sprite == null) sprite = GetComponentInChildren<SpriteRenderer>();
        if (alertIcon != null) alertIcon.SetActive(false);
    }

    void Start()
    {
        homeX = rb.position.x;
        player = FindAnyObjectByType<PlayerHealth>();
    }

    void FixedUpdate()
    {
        if (dead || col == null) return;

        bool sees = CanSeePlayer();
        if (sees) lastSeenTime = Time.time;

        // стани
        switch (state)
        {
            case State.Idle:
                if (sees) SetState(State.Chase);
                break;

            case State.Chase:
                if (!sees && Time.time - lastSeenTime > sightGrace)
                {
                    lostTimer = loseSightTime;
                    SetState(State.Lost);
                }
                break;

            case State.Lost:
                if (sees) SetState(State.Chase);
                else
                {
                    lostTimer -= Time.fixedDeltaTime;
                    if (lostTimer <= 0f) SetState(State.Return);
                }
                break;

            case State.Return:
                if (sees) SetState(State.Chase);
                else if (Mathf.Abs(rb.position.x - homeX) <= 0.1f) SetState(State.Idle);
                break;
        }

        // рух
        float dir = 0f;
        float speed = 0f;

        if (state == State.Chase && player != null)
        {
            float dx = player.transform.position.x - rb.position.x;
            if (Mathf.Abs(dx) > stopDistance) { dir = Mathf.Sign(dx); speed = chaseSpeed; }
        }
        else if (state == State.Return)
        {
            float dx = homeX - rb.position.x;
            dir = Mathf.Sign(dx);
            speed = returnSpeed;
        }

        if (dir != 0f && IsBlocked(dir)) dir = 0f;

        rb.linearVelocity = new Vector2(dir * speed, rb.linearVelocity.y);

        if (dir != 0f && sprite != null) sprite.flipX = dir < 0f;
    }

    private void SetState(State s)
    {
        state = s;
        if (alertIcon != null) alertIcon.SetActive(s == State.Chase);
    }

    private bool CanSeePlayer()
    {
        if (player == null || player.IsDead) return false;

        Vector2 p = player.transform.position;
        Vector2 pos = rb.position;

        if (Mathf.Abs(p.x - pos.x) > detectRange) return false;
        if (Mathf.Abs(p.y - pos.y) > verticalTolerance) return false;
        if (leashDistance > 0f && Mathf.Abs(p.x - homeX) > leashDistance) return false;

        if (needLineOfSight && Physics2D.Linecast(pos + eyeOffset, p, groundLayer)) return false;

        return true;
    }

    // стіна попереду або прірва попереду
    private bool IsBlocked(float dir)
    {
        Bounds b = col.bounds;

        if (Physics2D.Raycast(b.center, new Vector2(dir, 0f), b.extents.x + wallCheckDistance, groundLayer))
            return true;

        if (stopAtLedges)
        {
            Vector2 front = new Vector2(b.center.x + dir * (b.extents.x + 0.05f), b.min.y + 0.05f);
            if (!Physics2D.Raycast(front, Vector2.down, ledgeCheckDepth, groundLayer))
                return true;
        }

        return false;
    }

    // Викликається з DamageDealer, коли гравець стрибнув зверху (потрібен Stompable)
    public void OnStomped()
    {
        if (dead) return;
        dead = true;

        rb.linearVelocity = Vector2.zero;
        foreach (Collider2D c in GetComponents<Collider2D>()) c.enabled = false;
        rb.simulated = false;
        if (alertIcon != null) alertIcon.SetActive(false);

        if (deathParticlesPrefab != null)
            Instantiate(deathParticlesPrefab, transform.position, Quaternion.identity);
        if (deathSound != null) AudioSource.PlayClipAtPoint(deathSound, transform.position, GameAudio.SfxGain);

        StartCoroutine(SquishAndDestroy());
    }

    private IEnumerator SquishAndDestroy()
    {
        Vector3 start = transform.localScale;
        float t = 0f;
        while (t < 0.15f)
        {
            t += Time.deltaTime;
            float k = Mathf.Clamp01(t / 0.15f);
            transform.localScale = new Vector3(start.x * (1f + 0.3f * k), start.y * (1f - 0.8f * k), start.z);
            yield return null;
        }
        Destroy(gameObject);
    }

    // Зона зору й дім видно в Scene, коли об'єкт виділений
    void OnDrawGizmosSelected()
    {
        Vector3 pos = transform.position;

        Gizmos.color = new Color(1f, 0.6f, 0f, 0.8f);
        Gizmos.DrawWireCube(pos, new Vector3(detectRange * 2f, verticalTolerance * 2f, 0f));

        float hx = Application.isPlaying ? homeX : pos.x;
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(new Vector3(hx, pos.y, 0f), 0.2f);

        if (leashDistance > 0f)
        {
            Gizmos.color = new Color(1f, 0f, 0f, 0.5f);
            Gizmos.DrawLine(new Vector3(hx - leashDistance, pos.y - 1f, 0f), new Vector3(hx - leashDistance, pos.y + 1f, 0f));
            Gizmos.DrawLine(new Vector3(hx + leashDistance, pos.y - 1f, 0f), new Vector3(hx + leashDistance, pos.y + 1f, 0f));
        }
    }
}
