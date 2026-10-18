using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;

// UFO додано в кінець, щоб збережені значення Target Mode у порталах не зламались
public enum PlayerMode { Cube, Ship, UFO }

public class PlayerController : MonoBehaviour
{
    [Header("Movement")]
    public float moveSpeed = 9f;
    public float jumpForce = 22f;
    public float rotationSpeed = 380f;

    [Header("Visual")]
    public Transform visualModel;

    [Header("Ground Check")]
    // Сюди додай і шар землі, і шар блоків
    public LayerMask groundLayer;

    [Header("Effects & Audio")]
    public GameObject deathParticlesPrefab;
    public AudioClip deathSound;

    [Header("Step")]
    public float maxStepHeight = 0.3f;  // виступ нижчий за це куб переступає на землі
    public float airStepHeight = 0.1f;  // допуск у повітрі та в кораблі

    [Header("Ship")]
    public float shipThrust = 50f;        // прискорення вгору, поки кнопка затиснута
    public float shipFall = 40f;          // прискорення вниз, коли кнопку відпущено
    public float shipMaxSpeed = 10f;      // обмеження вертикальної швидкості
    public float shipRotationLerp = 12f;  // наскільки швидко корабель повертається носом
    public float shipHitboxScale = 0.8f;  // запасний варіант, якщо нижче розмір = 0
    public float shipSlideDepth = 0.25f;  // наскільки виступ може заходити в корабель зверху/знизу, щоб той ковзав, а не вмирав

    [Header("Ship Hitboxes (0 = брати розмір куба × Ship Hitbox Scale)")]
    public Vector2 shipSolidSize = Vector2.zero;     // фізичний хітбокс (стіни, підлога)
    public Vector2 shipSolidOffset = Vector2.zero;   // додатковий зсув до базового Offset
    public Vector2 shipTriggerSize = Vector2.zero;   // тригер-хітбокс (шипи, орби, монети)
    public Vector2 shipTriggerOffset = Vector2.zero;

    [Header("UFO")]
    public float ufoJumpForce = 13f;          // сила одного "підскоку" (кожне НОВЕ натискання)
    public float ufoGravityMultiplier = 0.8f; // UFO падає трохи повільніше за куб (множник до базової гравітації)
    public float ufoMaxFallSpeed = 18f;       // обмеження швидкості падіння
    public float ufoHitboxScale = 0.8f;       // запасний варіант, якщо нижче розмір = 0

    [Header("UFO Hitboxes (0 = брати розмір куба × Ufo Hitbox Scale)")]
    public Vector2 ufoSolidSize = Vector2.zero;      // фізичний хітбокс (стіни, підлога)
    public Vector2 ufoSolidOffset = Vector2.zero;    // додатковий зсув до базового Offset
    public Vector2 ufoTriggerSize = Vector2.zero;    // тригер-хітбокс (шипи, орби, монети)
    public Vector2 ufoTriggerOffset = Vector2.zero;

    [Header("Level Bounds")]
    public bool useLevelBounds = true;
    public float ceilingY = 12f;          // вище цієї висоти: куб вмирає, корабель/UFO впираються в "стелю"
    public float killFloorY = -10f;       // нижче цієї висоти гравець вмирає (випав за рівень)

    [Header("Practice Mode")]
    public KeyCode togglePracticeKey = KeyCode.P;   // увімк/вимк практику (вимкнення перезапускає рівень)
    public KeyCode placeCheckpointKey = KeyCode.Z;  // поставити чекпоінт
    public KeyCode removeCheckpointKey = KeyCode.X; // видалити останній чекпоінт
    public float practiceRespawnDelay = 0.5f;       // пауза після смерті в практиці
    public Color checkpointColor = new Color(0.2f, 1f, 0.3f, 1f);
    public bool showPracticeHint = true;            // тимчасова підказка на екрані (OnGUI)

    [Header("Debug")]
    public bool logDeaths = true;         // пише в Console причину кожної смерті

    private Rigidbody2D rb;
    private AudioSource audioSource;

    // Два наші хітбокси
    private Collider2D solidHitbox;   // фізичний (стіни, підлога, блоки)
    private Collider2D triggerHitbox; // тригер (шипи, орби, монети)
    private BoxCollider2D solidBox, triggerBox;
    private Vector2 solidBaseSize, triggerBaseSize;
    private Vector2 solidBaseOffset, triggerBaseOffset;
    private Vector3 visualBaseScale = Vector3.one;

    private PlayerMode mode = PlayerMode.Cube;
    public PlayerMode Mode { get { return mode; } }

    private bool isGrounded;

    private float lastGroundedTime = -10f;   // коли востаннє були на землі (для coyote time)
    private const float CoyoteTime = 0.05f;  // скільки після сходу з блока ще можна стрибнути й куб не крутиться
    private const float GroundVelTolerance = 0.5f;  // менша за це вертикальна швидкість вважається "стоїмо"
    private const float VisualGroundGrace = 0.03f; // для обертання: лише щоб не тремтіло між фізичними кроками
    private bool isLevelComplete = false;
    private bool isDead = false;

    // Гравітація: 1 = вниз, -1 = вгору
    private int gravityDir = 1;
    private float baseGravityScale;
    private float gravityFlipGrace;
    private const float GravityFlipGraceTime = 0.2f;

    // Ввід
    private bool jumpHeld;
    private float jumpBufferTimer;
    private const float JumpBufferTime = 0.1f;
    private bool holdConsumed;   // поточне затискання вже використане на орб

    // Орби, у зоні яких зараз знаходиться гравець
    private readonly List<GameObject> orbsInZone = new List<GameObject>();

    // ---------- ПРАКТИКА ----------
    // static, щоб режим переживав перезавантаження сцени (смерть без чекпоінтів)
    private static bool practiceActive = false;
    public static bool PracticeActive { get { return practiceActive; } }

    private class Checkpoint
    {
        public Vector2 pos;
        public float vy;
        public PlayerMode mode;
        public int gravityDir;
        public float musicTime;
        public GameObject marker;
    }

    private readonly List<Checkpoint> checkpoints = new List<Checkpoint>();
    private static Sprite checkpointSprite;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        practiceActive = false;   // на випадок вимкненого Domain Reload
        checkpointSprite = null;
    }

    void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        audioSource = GetComponent<AudioSource>();
        rb.freezeRotation = true;
        baseGravityScale = rb.gravityScale;

        if (visualModel == null && transform.childCount > 0)
        {
            visualModel = transform.GetChild(0);
        }
        if (visualModel != null) visualBaseScale = visualModel.localScale;

        // Автоматично розподіляємо хітбокси
        foreach (Collider2D c in GetComponents<Collider2D>())
        {
            if (c.isTrigger) triggerHitbox = c;
            else solidHitbox = c;
        }

        if (solidHitbox == null)
        {
            Debug.LogError("PlayerController: не знайдено звичайний (не Trigger) колайдер на гравці!");
            enabled = false;
            return;
        }

        solidBox = solidHitbox as BoxCollider2D;
        triggerBox = triggerHitbox as BoxCollider2D;
        if (solidBox != null) { solidBaseSize = solidBox.size; solidBaseOffset = solidBox.offset; }
        if (triggerBox != null) { triggerBaseSize = triggerBox.size; triggerBaseOffset = triggerBox.offset; }
    }

    // ---------- ПЕРЕМИКАННЯ РЕЖИМІВ ТА ГРАВІТАЦІЇ ----------

    // Масштаб gravityScale залежно від режиму (у кораблі гравітацію рахуємо самі)
    private void ApplyGravityScale()
    {
        switch (mode)
        {
            case PlayerMode.Ship:
                rb.gravityScale = 0f;
                break;
            case PlayerMode.UFO:
                rb.gravityScale = baseGravityScale * ufoGravityMultiplier * gravityDir;
                break;
            default:
                rb.gravityScale = baseGravityScale * gravityDir;
                break;
        }
    }

    private float GetHitboxScale()
    {
        switch (mode)
        {
            case PlayerMode.Ship: return shipHitboxScale;
            case PlayerMode.UFO: return ufoHitboxScale;
            default: return 1f;
        }
    }

    // Якщо власний розмір заданий (обидві осі > 0), беремо його, інакше запасний
    private static Vector2 PickSize(Vector2 custom, Vector2 fallback)
    {
        return (custom.x > 0f && custom.y > 0f) ? custom : fallback;
    }

    // Ставить розмір і зсув обох хітбоксів під поточний режим
    private void ApplyHitboxes()
    {
        float s = GetHitboxScale();
        Vector2 solidSize = solidBaseSize * s;
        Vector2 triggerSize = triggerBaseSize * s;
        Vector2 solidExtra = Vector2.zero;
        Vector2 triggerExtra = Vector2.zero;

        switch (mode)
        {
            case PlayerMode.Ship:
                solidSize = PickSize(shipSolidSize, solidSize);
                triggerSize = PickSize(shipTriggerSize, triggerSize);
                solidExtra = shipSolidOffset;
                triggerExtra = shipTriggerOffset;
                break;
            case PlayerMode.UFO:
                solidSize = PickSize(ufoSolidSize, solidSize);
                triggerSize = PickSize(ufoTriggerSize, triggerSize);
                solidExtra = ufoSolidOffset;
                triggerExtra = ufoTriggerOffset;
                break;
            default:
                solidSize = solidBaseSize;
                triggerSize = triggerBaseSize;
                break;
        }

        if (solidBox != null)
        {
            solidBox.size = solidSize;
            solidBox.offset = solidBaseOffset + solidExtra;
        }
        if (triggerBox != null)
        {
            triggerBox.size = triggerSize;
            triggerBox.offset = triggerBaseOffset + triggerExtra;
        }
    }

    // Викликається ModePortal
    public void SetMode(PlayerMode newMode)
    {
        if (newMode == mode) return;
        mode = newMode;
        isGrounded = false;

        ApplyHitboxes();
        ApplyGravityScale();

        if (visualModel != null) visualModel.localRotation = Quaternion.identity;
        UpdateVisualFlip();
    }

    // Викликається порталами гравітації та синім орбом
    public void SetGravity(int dir)
    {
        if (dir == gravityDir) return;   // повторний виклик нічого не робить

        gravityDir = dir;
        ApplyGravityScale();
        gravityFlipGrace = GravityFlipGraceTime;

        UpdateVisualFlip();

        // частково гасимо вертикальну швидкість, щоб розворот був м'якшим
        rb.linearVelocity = new Vector2(rb.linearVelocity.x, rb.linearVelocity.y * 0.5f);
    }

    private void UpdateVisualFlip()
    {
        if (visualModel == null) return;
        float flip = (mode == PlayerMode.Ship || mode == PlayerMode.UFO) ? gravityDir : 1f;
        visualModel.localScale = new Vector3(visualBaseScale.x, visualBaseScale.y * flip, visualBaseScale.z);
    }

    // ---------- ВВІД (тільки читаємо, фізику не чіпаємо) ----------
    void Update()
    {
        if (isLevelComplete || isDead || PauseMenu.isPaused) return;

        // практика: клавіші (кнопку в меню можна повісити на SetPractice)
        if (Input.GetKeyDown(togglePracticeKey)) SetPractice(!practiceActive);
        if (practiceActive)
        {
            if (Input.GetKeyDown(placeCheckpointKey)) PlaceCheckpoint();
            if (Input.GetKeyDown(removeCheckpointKey)) RemoveLastCheckpoint();
        }

        bool overUI = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();

        jumpHeld = Input.GetKey(KeyCode.Space) || (Input.GetMouseButton(0) && !overUI);

        bool pressedNow = Input.GetKeyDown(KeyCode.Space) || (Input.GetMouseButtonDown(0) && !overUI);
        if (pressedNow) jumpBufferTimer = JumpBufferTime;
        else jumpBufferTimer -= Time.deltaTime;

        // нове натискання або відпускання кнопки скидає "використане затискання"
        if (pressedNow || !jumpHeld) holdConsumed = false;

        HandleVisualRotation();
    }

    // ---------- ФІЗИКА ----------
    void FixedUpdate()
    {
        if (isLevelComplete || isDead || PauseMenu.isPaused) return;

        gravityFlipGrace -= Time.fixedDeltaTime;

        CheckLevelBounds();
        if (isDead) return;

        if (mode == PlayerMode.Ship)
        {
            FixedUpdateShip();
            return;
        }

        if (mode == PlayerMode.UFO)
        {
            FixedUpdateUfo();
            return;
        }

        CheckGround();

        float vy = rb.linearVelocity.y;
        float orbVy;

        bool canGroundJump = Time.time - lastGroundedTime <= CoyoteTime;

        if ((jumpHeld || jumpBufferTimer > 0f) && canGroundJump)
        {
            // Утримання або свіже натискання на землі (чи майже на землі) = стрибок
            vy = jumpForce * gravityDir;
            lastGroundedTime = -10f;   // щоб не стрибнути двічі в межах coyote time
            jumpBufferTimer = 0f;
        }
        else if (!isGrounded && TryUseOrb(out orbVy))
        {
            vy = orbVy;
        }

        rb.linearVelocity = new Vector2(moveSpeed, vy);
    }

    private void FixedUpdateShip()
    {
        float vy = rb.linearVelocity.y;
        float orbVy;

        if (TryUseOrb(out orbVy))
        {
            vy = orbVy;
        }
        else
        {
            // тяга вгору при затисканні, падіння без кнопки (з урахуванням гравітації)
            float accel = (jumpHeld ? shipThrust : -shipFall) * gravityDir;
            vy += accel * Time.fixedDeltaTime;
            vy = Mathf.Clamp(vy, -shipMaxSpeed, shipMaxSpeed);
        }

        vy = ClampToCeiling(vy);

        rb.linearVelocity = new Vector2(moveSpeed, vy);
    }

    // UFO: кожне НОВЕ натискання = підскок (у повітрі теж, скільки завгодно разів).
    // Утримання кнопки нічого не повторює. Гравітація штатна (Rigidbody2D) з множником.
    private void FixedUpdateUfo()
    {
        float vy = rb.linearVelocity.y;
        float orbVy;

        if (TryUseOrb(out orbVy))
        {
            vy = orbVy;
        }
        else if (jumpBufferTimer > 0f)
        {
            vy = ufoJumpForce * gravityDir;
            jumpBufferTimer = 0f;
        }

        // обмеження швидкості падіння (у бік гравітації)
        if (vy * gravityDir < -ufoMaxFallSpeed) vy = -ufoMaxFallSpeed * gravityDir;

        vy = ClampToCeiling(vy);

        rb.linearVelocity = new Vector2(moveSpeed, vy);
    }

    // Невидима стеля рівня для корабля й UFO: не вилітають угору за межі
    private float ClampToCeiling(float vy)
    {
        if (useLevelBounds)
        {
            float top = solidHitbox.bounds.max.y;
            if (top >= ceilingY)
            {
                vy = Mathf.Min(vy, 0f);
                rb.position -= Vector2.up * (top - ceilingY);
            }
        }
        return vy;
    }

    // Куб вмирає, якщо вилетів над стелею або випав під підлогу. Корабель і UFO вмирають лише внизу:
    // угору їх тримає стеля.
    private void CheckLevelBounds()
    {
        if (!useLevelBounds) return;

        float y = rb.position.y;
        bool tooHigh = mode == PlayerMode.Cube && y > ceilingY;
        bool tooLow = y < killFloorY;

        if (tooHigh) Die("вище Ceiling Y (y=" + y.ToString("F2") + ")");
        else if (tooLow) Die("нижче Kill Floor Y (y=" + y.ToString("F2") + ")");
    }

    void OnDrawGizmosSelected()
    {
        if (!useLevelBounds) return;

        float x = transform.position.x;
        Gizmos.color = Color.red;
        Gizmos.DrawLine(new Vector3(x - 15f, ceilingY, 0f), new Vector3(x + 15f, ceilingY, 0f));
        Gizmos.color = new Color(1f, 0.5f, 0f);
        Gizmos.DrawLine(new Vector3(x - 15f, killFloorY, 0f), new Vector3(x + 15f, killFloorY, 0f));
    }

    // Спільна логіка орбів для куба, корабля й UFO.
    // Затискання спрацьовує на ОДИН орб; для наступного треба відпустити й натиснути знову.
    private bool TryUseOrb(out float newVy)
    {
        newVy = 0f;

        orbsInZone.RemoveAll(o => o == null);
        if (orbsInZone.Count == 0) return false;
        if (!((jumpHeld && !holdConsumed) || jumpBufferTimer > 0f)) return false;

        GameObject orbObj = orbsInZone[0];
        Orb orb = orbObj.GetComponent<Orb>();

        if (orb != null && orb.flipsGravity)
        {
            // Синій орб: перевертаємо гравітацію і даємо поштовх у бік нової "землі"
            SetGravity(-gravityDir);
            newVy = -gravityDir * Mathf.Abs(orb.orbForce);
        }
        else
        {
            newVy = (orb != null ? orb.orbForce : jumpForce) * gravityDir;
        }

        orbsInZone.RemoveAt(0);
        jumpBufferTimer = 0f;
        holdConsumed = true;
        return true;
    }

    private void CheckGround()
    {
        Bounds b = solidHitbox.bounds;
        float y = gravityDir > 0 ? b.min.y + 0.02f : b.max.y - 0.02f;
        Vector2 dir = Vector2.down * gravityDir;

        Vector2 left  = new Vector2(b.min.x + 0.02f, y);
        Vector2 right = new Vector2(b.max.x - 0.02f, y);

        bool hit = Physics2D.Raycast(left,  dir, 0.08f, groundLayer).collider != null
                || Physics2D.Raycast(right, dir, 0.08f, groundLayer).collider != null;

        // не вважаємо землею, поки куб ще летить "угору" відносно гравітації
        isGrounded = hit && rb.linearVelocity.y * gravityDir <= GroundVelTolerance;

        if (isGrounded) lastGroundedTime = Time.time;
        if (hit && !isGrounded)
        Debug.Log("[Ground] промінь бачить землю, але vy=" + rb.linearVelocity.y.ToString("F3"));
        Debug.DrawRay(left,  dir * 0.08f, isGrounded ? Color.green : Color.red);
        Debug.DrawRay(right, dir * 0.08f, isGrounded ? Color.green : Color.red);
    }

    private void HandleVisualRotation()
    {
        if (visualModel == null) return;

        if (mode == PlayerMode.Ship)
        {
            // корабель повертається носом за напрямком руху
            float target = Mathf.Atan2(rb.linearVelocity.y, Mathf.Max(0.01f, moveSpeed)) * Mathf.Rad2Deg;
            float z = visualModel.localEulerAngles.z;
            float newZ = Mathf.LerpAngle(z, target, shipRotationLerp * Time.deltaTime);
            visualModel.localRotation = Quaternion.Euler(0f, 0f, newZ);
            return;
        }

        if (mode == PlayerMode.UFO)
        {
            // UFO не крутиться і не нахиляється
            visualModel.localRotation = Quaternion.identity;
            return;
        }

        bool onGround = Time.time - lastGroundedTime <= VisualGroundGrace;

        if (!onGround)
        {
            visualModel.Rotate(Vector3.forward, -rotationSpeed * gravityDir * Time.deltaTime);
        }
        else
        {
            // плавно докручуємо до найближчих 90 градусів
            float z = visualModel.localEulerAngles.z;
            float target = Mathf.Round(z / 90f) * 90f;
            float newZ = Mathf.MoveTowardsAngle(z, target, rotationSpeed * 2f * Time.deltaTime);
            visualModel.localRotation = Quaternion.Euler(0f, 0f, newZ);
        }
    }

    // ---------- ЗІТКНЕННЯ (фізичний хітбокс: стіни, стеля, виступи) ----------
    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (isDead || isLevelComplete) return;

        if (collision.gameObject.CompareTag("Finish"))
        {
            CompleteLevel();
            return;
        }

        HandleSideContact(collision);
    }

    private void OnCollisionStay2D(Collision2D collision)
    {
        if (isDead || isLevelComplete) return;
        HandleSideContact(collision);
    }

    private void HandleSideContact(Collision2D collision)
    {
        Bounds me = solidHitbox.bounds;
        bool lifted = false;

        foreach (ContactPoint2D contact in collision.contacts)
        {
            // Корабель і UFO: підлога й стеля безпечні, виступи ковзають, вбиває лише справжня стіна
            if (mode == PlayerMode.Ship || mode == PlayerMode.UFO)
            {
                if (contact.normal.x < -0.6f && !TrySlideShip(collision.collider.bounds, me, ref lifted))
                {
                    Die(mode + ": стіна/глибокий виступ, об'єкт '" + collision.gameObject.name + "'");
                    return;
                }
                continue;
            }

            // удар об "стелю" вбиває лише куб
            if (mode == PlayerMode.Cube && gravityFlipGrace <= 0f
                && contact.normal.y * gravityDir < -0.6f)
            {
                Die("удар об стелю, об'єкт '" + collision.gameObject.name + "'");
                return;
            }

            // бічний удар
            if (contact.normal.x < -0.6f)
            {
                Bounds other = collision.collider.bounds;

                float myFeet = gravityDir > 0 ? me.min.y : me.max.y;
                float blockSurface = gravityDir > 0 ? other.max.y : other.min.y;
                float stepUp = (blockSurface - myFeet) * gravityDir; // наскільки поверхня вища за ноги

                float allowed = isGrounded ? maxStepHeight : airStepHeight;

                if (stepUp <= allowed)
                {
                    // підсаджуємо тільки коли гравець не летить "угору"
                    if (rb.linearVelocity.y * gravityDir <= GroundVelTolerance)
                    {
                        float dropPerStep = Mathf.Abs(Physics2D.gravity.y * rb.gravityScale)
                                            * Time.fixedDeltaTime * Time.fixedDeltaTime;

                        float lift = stepUp + dropPerStep * 2f + 0.02f;
                        if (lift > 0f && !lifted)
                        {
                            rb.position += Vector2.up * lift * gravityDir;
                            rb.linearVelocity = new Vector2(rb.linearVelocity.x, 0f);
                            lifted = true;
                        }
                    }
                    continue;
                }

                // блок занадто високий: смерть
                Die("бічний удар об '" + collision.gameObject.name + "': stepUp=" + stepUp.ToString("F3")
                    + " > allowed=" + allowed.ToString("F2") + " (grounded=" + isGrounded + ")");
                return;
            }
        }
    }

    // Повертає true, якщо корабель/UFO може проковзнути виступ (виштовхуємо над/під перешкодою).
    // Повертає false, якщо перешкода заходить занадто глибоко: це стіна.
    private bool TrySlideShip(Bounds other, Bounds me, ref bool adjusted)
    {
        float midY = me.center.y;

        // перешкода знизу (її верх нижче центра)
        if (other.max.y <= midY)
        {
            float depth = other.max.y - me.min.y;   // наскільки край заходить у гравця
            if (depth > shipSlideDepth) return false;

            if (depth > 0f && !adjusted)
            {
                rb.position += Vector2.up * (depth + 0.02f);
                rb.linearVelocity = new Vector2(rb.linearVelocity.x, Mathf.Max(rb.linearVelocity.y, 0f));
                adjusted = true;
            }
            return true;
        }

        // перешкода зверху (її низ вище центра)
        if (other.min.y >= midY)
        {
            float depth = me.max.y - other.min.y;
            if (depth > shipSlideDepth) return false;

            if (depth > 0f && !adjusted)
            {
                rb.position -= Vector2.up * (depth + 0.02f);
                rb.linearVelocity = new Vector2(rb.linearVelocity.x, Mathf.Min(rb.linearVelocity.y, 0f));
                adjusted = true;
            }
            return true;
        }

        // перешкода перекриває центр: це стіна
        return false;
    }

    // ---------- ТРИГЕРИ (шипи, орби, монети, фініш) ----------
    private void OnTriggerEnter2D(Collider2D other)
    {
        if (isDead || isLevelComplete) return;

        // реагуємо лише тоді, коли об'єкт торкається великого хітбокса
        if (triggerHitbox != null && !other.IsTouching(triggerHitbox)) return;

        if (other.CompareTag("Spike"))
        {
            Die("шип '" + other.gameObject.name + "'");
        }
        else if (other.CompareTag("Coin"))
        {
            // вимикаємо колайдер, щоб монета не додалася двічі
            if (!other.enabled) return;
            other.enabled = false;

            if (CoinManager.instance != null) CoinManager.instance.AddCoin();
            Destroy(other.gameObject);
        }
        else if (other.CompareTag("Finish"))
        {
            CompleteLevel();
        }
        else if (other.CompareTag("Orb"))
        {
            if (!orbsInZone.Contains(other.gameObject))
                orbsInZone.Add(other.gameObject);
        }
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (other.CompareTag("Orb"))
        {
            orbsInZone.Remove(other.gameObject);
        }
    }

    // ---------- ПРАКТИКА: ЧЕКПОІНТИ ----------

    // Публічний: можна повісити на кнопку в PauseMenu
    public void SetPractice(bool on)
    {
        if (on == practiceActive) return;
        practiceActive = on;

        if (!on)
        {
            ClearCheckpoints();
            RestartGame();   // вихід із практики = рівень з початку, як у GD
        }
    }

    public void PlaceCheckpoint()
    {
        if (!practiceActive || isDead || isLevelComplete) return;

        Checkpoint cp = new Checkpoint();
        cp.pos = rb.position;
        cp.vy = rb.linearVelocity.y;
        cp.mode = mode;
        cp.gravityDir = gravityDir;
        cp.musicTime = GetMusicTime();
        cp.marker = CreateCheckpointMarker(cp.pos);
        checkpoints.Add(cp);
    }

    public void RemoveLastCheckpoint()
    {
        if (checkpoints.Count == 0) return;

        Checkpoint last = checkpoints[checkpoints.Count - 1];
        if (last.marker != null) Destroy(last.marker);
        checkpoints.RemoveAt(checkpoints.Count - 1);
    }

    private void ClearCheckpoints()
    {
        foreach (Checkpoint cp in checkpoints)
            if (cp.marker != null) Destroy(cp.marker);
        checkpoints.Clear();
    }

    // Зелений ромб на місці чекпоінта (спрайт створюється кодом)
    private GameObject CreateCheckpointMarker(Vector2 pos)
    {
        if (checkpointSprite == null)
        {
            Texture2D tex = new Texture2D(4, 4);
            Color[] px = new Color[16];
            for (int i = 0; i < px.Length; i++) px[i] = Color.white;
            tex.SetPixels(px);
            tex.filterMode = FilterMode.Point;
            tex.Apply();
            checkpointSprite = Sprite.Create(tex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4f); // 1 юніт
        }

        GameObject go = new GameObject("Checkpoint");
        go.transform.position = new Vector3(pos.x, pos.y, 0f);
        go.transform.rotation = Quaternion.Euler(0f, 0f, 45f);
        go.transform.localScale = new Vector3(0.5f, 0.5f, 1f);

        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = checkpointSprite;
        sr.color = checkpointColor;
        sr.sortingOrder = 0;
        return go;
    }

    private float GetMusicTime()
    {
        if (Camera.main == null) return 0f;
        AudioSource bg = Camera.main.GetComponent<AudioSource>();
        return bg != null ? bg.time : 0f;
    }

    // Відновлює гравця на останньому чекпоінті з тим самим режимом, гравітацією й швидкістю
    private void RespawnAtCheckpoint(Checkpoint cp)
    {
        isDead = false;
        rb.simulated = true;

        SetMode(cp.mode);
        SetGravity(cp.gravityDir);

        rb.position = cp.pos;
        transform.position = new Vector3(cp.pos.x, cp.pos.y, transform.position.z);
        rb.linearVelocity = new Vector2(moveSpeed, cp.vy);
        rb.angularVelocity = 0f;

        orbsInZone.Clear();
        jumpBufferTimer = 0f;
        holdConsumed = true;
        isGrounded = false;
        gravityFlipGrace = GravityFlipGraceTime;   // щоб стара "стеля" одразу не вбила

        if (visualModel != null)
        {
            visualModel.gameObject.SetActive(true);
            visualModel.localRotation = Quaternion.identity;
        }

        // музика з моменту чекпоінта
        if (Camera.main != null)
        {
            AudioSource bg = Camera.main.GetComponent<AudioSource>();
            if (bg != null)
            {
                bg.time = cp.musicTime;
                bg.Play();
            }
        }
    }

    void OnGUI()
    {
        if (!showPracticeHint || !practiceActive) return;

        GUI.Label(new Rect(10f, 10f, 520f, 24f),
            "PRACTICE | " + placeCheckpointKey + ": чекпоінт | " + removeCheckpointKey + ": видалити | "
            + togglePracticeKey + ": вийти | чекпоінтів: " + checkpoints.Count);
    }

    // ---------- ФІНІШ / СМЕРТЬ ----------
    private void CompleteLevel()
    {
        if (isLevelComplete) return;

        isLevelComplete = true;
        // Запускаємо анімацію вильоту за кадр
        StartCoroutine(FinishAnimationRoutine());
    }

    private IEnumerator FinishAnimationRoutine()
    {
        // 1. Зупиняємо камеру
        CameraFollow camScript = Camera.main.GetComponent<CameraFollow>();
        if (camScript != null) camScript.stopFollowing = true;

        // 2. Імітуємо вліт (відключаємо колізії з перешкодами і летимо прямо)
        rb.gravityScale = 0f;
        solidHitbox.enabled = false; // Вимикаємо фізичний хітбокс, щоб не впертися в стіни
        rb.linearVelocity = new Vector2(moveSpeed * 1.5f, 0f);

        // 3. Чекаємо трохи, щоб гравець побачив вліт
        yield return new WaitForSeconds(1.5f);

        // 4. Повністю зупиняємо кубик і показуємо меню
        rb.linearVelocity = Vector2.zero;
        if (GameManager.instance != null) GameManager.instance.ShowLevelComplete();
    }

    // reason необов'язковий: старі виклики Die() без аргументів працюють як раніше
    public void Die(string reason = "")
    {
        if (isDead) return;

        if (logDeaths)
        {
            Debug.Log("[Death] " + (string.IsNullOrEmpty(reason) ? "(причина не вказана)" : reason)
                + " | mode=" + mode + " grounded=" + isGrounded + " gravityDir=" + gravityDir
                + " pos=" + rb.position + " vel=" + rb.linearVelocity
                + " | dt=" + Time.deltaTime.ToString("F3") + " (" + (1f / Mathf.Max(Time.unscaledDeltaTime, 0.0001f)).ToString("F0") + " FPS)");
        }

        StartCoroutine(DeathRoutine());
    }

    private IEnumerator DeathRoutine()
    {
        isDead = true;

        if (Camera.main != null)
        {
            AudioSource bgMusic = Camera.main.GetComponent<AudioSource>();
            if (bgMusic != null) bgMusic.Stop();
        }

        rb.linearVelocity = Vector2.zero;
        rb.simulated = false;

        if (visualModel != null) visualModel.gameObject.SetActive(false);

        if (deathParticlesPrefab != null)
        {
            GameObject particles = Instantiate(deathParticlesPrefab, transform.position, Quaternion.identity);
            ParticleSystem ps = particles.GetComponent<ParticleSystem>();
            if (ps != null) ps.Play();
        }

        if (audioSource != null && deathSound != null)
        {
            audioSource.PlayOneShot(deathSound);
        }

        bool toCheckpoint = practiceActive && checkpoints.Count > 0;
        yield return new WaitForSeconds(practiceActive ? practiceRespawnDelay : 1.0f);

        if (toCheckpoint)
        {
            RespawnAtCheckpoint(checkpoints[checkpoints.Count - 1]);
        }
        else
        {
            RestartGame();
        }
    }

    public void RestartGame()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }
}