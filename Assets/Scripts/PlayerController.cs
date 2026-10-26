using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

// ============================================================================
//  PlayerController розбитий на кілька файлів (partial class), це ОДИН компонент:
//    PlayerController.cs              поля, Start, Update (ввід), FixedUpdate (розподіл по режимах)
//    PlayerController.Modes.cs        режими, гравітація, хітбокси, візуал (поворот і переворот)
//    PlayerController.Cube.cs         куб: фізика, перевірка землі
//    PlayerController.Ship.cs         корабель: фізика, ковзання по виступах
//    PlayerController.Ufo.cs          UFO: фізика
//    PlayerController.Orbs.cs         орби (спільна логіка)
//    PlayerController.Collisions.cs   зіткнення й тригери (шипи, монети, фініш)
//    PlayerController.LevelBounds.cs  межі рівня (стеля, підлога), гізмо
//    PlayerController.Practice.cs     практика й чекпоінти
//    PlayerController.Death.cs        фініш, смерть, перезапуск
//  Усі налаштування для Inspector лежать ТІЛЬКИ тут, щоб порядок полів не змінювався.
// ============================================================================

// UFO додано в кінець, щоб збережені значення Target Mode у порталах не зламались
public enum PlayerMode { Cube, Ship, UFO }

public partial class PlayerController : MonoBehaviour
{
    // ---------- НАЛАШТУВАННЯ (Inspector) ----------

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

    [Header("Practice: авточекпоінти")]
    public bool autoCheckpoints = true;             // СТАРТОВЕ значення; далі перемикається клавішею C і зберігається між перезапусками
    public float autoCheckpointInterval = 1f;       // як часто (секунди)
    public KeyCode toggleAutoCheckpointKey = KeyCode.C;  // увімк/вимк авточекпоінти під час гри
    public bool showAutoMarkers = false;            // малювати ромби й для авточекпоінтів (їх багато)
    public int maxAutoCheckpoints = 120;            // старі авточекпоінти понад цю кількість видаляються
    public float deathLoopWindow = 0.5f;            // смерть швидше за це після респауну = цей авточекпоінт небезпечний, відкидаємо

    [Header("Debug")]
    public bool logDeaths = true;         // пише в Console причину кожної смерті

    // ---------- СТАН (не видно в Inspector) ----------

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

    // ---------- СТАРТ ----------
    void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        audioSource = GetComponent<AudioSource>();
        rb.freezeRotation = true;
        baseGravityScale = rb.gravityScale;
        InitPracticeState();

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

    // ---------- ВВІД (тільки читаємо, фізику не чіпаємо) ----------
    void Update()
    {
        if (isLevelComplete || PauseMenu.isPaused) return;

        // практика: клавіші працюють і коли гравець мертвий (щоб видалити чекпоінт до респауну)
        HandlePracticeInput();

        if (isDead) return;

        bool overUI = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();

        jumpHeld = Input.GetKey(KeyCode.Space) || (Input.GetMouseButton(0) && !overUI);

        bool pressedNow = Input.GetKeyDown(KeyCode.Space) || (Input.GetMouseButtonDown(0) && !overUI);
        if (pressedNow) jumpBufferTimer = JumpBufferTime;
        else jumpBufferTimer -= Time.deltaTime;

        // нове натискання або відпускання кнопки скидає "використане затискання"
        if (pressedNow || !jumpHeld) holdConsumed = false;

        HandleVisualRotation();
    }

    // ---------- ФІЗИКА (розподіл по режимах) ----------
    void FixedUpdate()
    {
        if (isLevelComplete || isDead || PauseMenu.isPaused) return;

        gravityFlipGrace -= Time.fixedDeltaTime;

        CheckLevelBounds();
        if (isDead) return;

        UpdateAutoCheckpoint();

        switch (mode)
        {
            case PlayerMode.Ship: FixedUpdateShip(); break;
            case PlayerMode.UFO:  FixedUpdateUfo();  break;
            default:              FixedUpdateCube(); break;
        }
    }
}