using UnityEngine;

// Рух гравця в режимі платформера: A/D або стрілки, стрибок Space/W/Стрілка вгору.
// Не вішай разом із PlayerController (це окремий гравець для окремої сцени).
// Їздить разом із MovingPlatform (бере її швидкість, коли стоїть на ній).
// Рухається повільніше на блоках зі SurfaceModifier (болото, липка підлога).
[RequireComponent(typeof(Rigidbody2D))]
public class PlatformerController : MonoBehaviour
{
    [Header("Рух")]
    public float moveSpeed = 7f;
    public float acceleration = 60f;      // розгін
    public float deceleration = 70f;      // гальмування
    [Range(0f, 1f)] public float airControl = 0.7f;   // наскільки добре керується в повітрі

    [Header("Стрибок")]
    public float jumpForce = 14f;
    public float coyoteTime = 0.1f;       // можна стрибнути одразу після сходу з краю
    public float jumpBufferTime = 0.1f;   // натискання трохи раніше приземлення теж спрацює
    [Range(0f, 1f)] public float jumpCutMultiplier = 0.5f;  // відпустив кнопку = нижчий стрибок
    public float maxFallSpeed = 20f;

    [Header("Земля")]
    public LayerMask groundLayer;
    public float groundCheckDistance = 0.08f;

    [Header("Візуал")]
    public SpriteRenderer sprite;         // для повороту вліво/вправо (якщо порожньо, знайдеться сам)

    [Header("Debug")]
    public bool showDebugInfo = false;    // показує на екрані, чому гравець може не рухатись

    // Інші скрипти (здоров'я, фініш) вимикають керування через це поле
    [HideInInspector] public bool canControl = true;

    private Rigidbody2D rb;
    private Collider2D col;

    private float inputX;
    private bool jumpHeld;
    private float jumpBufferCounter;
    private float coyoteCounter;
    private bool isGrounded;
    private bool isJumping;
    private float controlLockTimer;       // після удару керування блокується на мить
    private MovingPlatform currentPlatform;   // платформа під ногами (якщо є)
    private float surfaceSpeed = 1f;      // множник швидкості поверхні під ногами
    private float surfaceJump = 1f;       // множник стрибка поверхні під ногами

    public bool IsGrounded { get { return isGrounded; } }

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        rb.freezeRotation = true;

        foreach (Collider2D c in GetComponents<Collider2D>())
        {
            if (!c.isTrigger) { col = c; break; }
        }
        if (col == null) Debug.LogError("PlatformerController: потрібен звичайний (не Trigger) колайдер на гравці!");

        if (sprite == null) sprite = GetComponentInChildren<SpriteRenderer>();

        // Якщо на сцені немає PauseMenu, прапорець паузи міг "застрягти" з іншої сцени або сеансу
        if (FindAnyObjectByType<PauseMenu>() == null)
        {
            PauseMenu.isPaused = false;
            Time.timeScale = 1f;
        }
    }

    void Update()
    {
        if (!canControl || PauseMenu.isPaused)
        {
            inputX = 0f;
            jumpHeld = false;
            return;
        }

        inputX = Input.GetAxisRaw("Horizontal");   // A/D і стрілки

        bool pressed = Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.W) || Input.GetKeyDown(KeyCode.UpArrow);
        jumpHeld = Input.GetKey(KeyCode.Space) || Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow);

        if (pressed) jumpBufferCounter = jumpBufferTime;
        else jumpBufferCounter -= Time.deltaTime;

        if (sprite != null)
        {
            if (inputX > 0.01f) sprite.flipX = false;
            else if (inputX < -0.01f) sprite.flipX = true;
        }
    }

    void FixedUpdate()
    {
        CheckGround();

        // швидкість платформи під ногами (нуль, якщо стоїмо на звичайній землі чи в повітрі)
        Vector2 platVel = (isGrounded && currentPlatform != null) ? currentPlatform.Velocity : Vector2.zero;

        float vx = rb.linearVelocity.x;
        float vy = rb.linearVelocity.y;

        if (controlLockTimer > 0f)
        {
            // після удару: лише фізика, без керування
            controlLockTimer -= Time.fixedDeltaTime;
            rb.linearVelocity = new Vector2(vx, Mathf.Max(vy, -maxFallSpeed));
            return;
        }

        // горизонталь: рахуємо швидкість відносно платформи, потім додаємо її рух
        vx -= platVel.x;

        float target = inputX * moveSpeed * surfaceSpeed;   // surfaceSpeed = 1, якщо ми не на особливій поверхні
        float rate = Mathf.Abs(target) > 0.01f ? acceleration : deceleration;
        if (!isGrounded) rate *= airControl;
        vx = Mathf.MoveTowards(vx, target, rate * Time.fixedDeltaTime);

        vx += platVel.x;

        // coyote time
        if (isGrounded) coyoteCounter = coyoteTime;
        else coyoteCounter -= Time.fixedDeltaTime;

        // на платформі, що їде вгору чи вниз, лишаємось притиснутими до неї
        if (isGrounded && !isJumping) vy = platVel.y;

        // стрибок
        if (jumpBufferCounter > 0f && coyoteCounter > 0f)
        {
            vy = jumpForce * surfaceJump + Mathf.Max(0f, platVel.y);
            jumpBufferCounter = 0f;
            coyoteCounter = 0f;
            isJumping = true;
        }

        // відпустили кнопку під час підйому: стрибок нижчий
        if (isJumping && !jumpHeld && vy > 0.1f)
        {
            vy *= jumpCutMultiplier;
            isJumping = false;
        }
        if (vy <= 0f) isJumping = false;

        vy = Mathf.Max(vy, -maxFallSpeed);
        rb.linearVelocity = new Vector2(vx, vy);
    }

    private void CheckGround()
    {
        currentPlatform = null;
        isGrounded = false;
        surfaceSpeed = 1f;
        surfaceJump = 1f;
        if (col == null) return;

        Bounds b = col.bounds;
        Vector2 size = new Vector2(b.size.x * 0.9f, groundCheckDistance);
        Vector2 center = new Vector2(b.center.x, b.min.y - groundCheckDistance * 0.5f);

        Collider2D[] hits = Physics2D.OverlapBoxAll(center, size, 0f, groundLayer);
        if (hits.Length == 0) return;

        foreach (Collider2D h in hits)
        {
            if (currentPlatform == null) currentPlatform = h.GetComponentInParent<MovingPlatform>();

            // особлива поверхня: беремо найповільнішу, якщо гравець стоїть на кількох відразу
            SurfaceModifier m = h.GetComponentInParent<SurfaceModifier>();
            if (m != null)
            {
                surfaceSpeed = Mathf.Min(surfaceSpeed, m.speedMultiplier);
                surfaceJump = Mathf.Min(surfaceJump, m.jumpMultiplier);
            }
        }

        // на землі лише коли не летимо вгору відносно опори
        // (щоб одразу після стрибка не скидався coyote time)
        float platVy = currentPlatform != null ? currentPlatform.Velocity.y : 0f;
        isGrounded = rb.linearVelocity.y - platVy <= 0.1f;

        // у повітрі множники не діють
        if (!isGrounded) { surfaceSpeed = 1f; surfaceJump = 1f; }
    }

    void OnGUI()
    {
        if (!showDebugInfo) return;

        GUI.Label(new Rect(10f, 40f, 700f, 60f),
            "canControl=" + canControl + " | paused=" + PauseMenu.isPaused + " | timeScale=" + Time.timeScale
            + "\ninputX=" + inputX + " | grounded=" + isGrounded + " | vel=" + rb.linearVelocity
            + " | simulated=" + rb.simulated + " | bodyType=" + rb.bodyType
            + " | platform=" + (currentPlatform != null ? currentPlatform.name : "-")
            + " | surface speed=" + surfaceSpeed + " jump=" + surfaceJump);
    }

    // Викликається PlayerHealth при ударі
    public void Knockback(Vector2 velocity, float lockTime)
    {
        rb.linearVelocity = velocity;
        controlLockTimer = lockTime;
        isJumping = false;
    }

    // Повна зупинка (смерть, фініш)
    public void Stop()
    {
        canControl = false;
        inputX = 0f;
        rb.linearVelocity = Vector2.zero;
    }
}
