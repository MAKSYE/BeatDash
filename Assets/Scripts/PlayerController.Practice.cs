using System.Collections.Generic;
using UnityEngine;

// Режим практики: чекпоінти (ручні й автоматичні) та респаун.
// Клавіші й налаштування лежать у PlayerController.cs (секції Practice Mode і Practice: авточекпоінти).
public partial class PlayerController
{
    // static, щоб режим переживав перезавантаження сцени (смерть без чекпоінтів)
    private static bool practiceActive = false;
    public static bool PracticeActive { get { return practiceActive || StartPosition.Active; } }   // тестовий старт теж не зараховується в статистику

    private class Checkpoint
    {
        public Vector2 pos;
        public float vy;
        public PlayerMode mode;
        public int gravityDir;
        public float musicTime;
        public int moveDir;          // напрямок руху (орби розвороту)
        public int reverseCount;     // скільки орбів розвороту вже пройдено
        public bool mini = false;
        public float speed = 1f;     // множник швидкості (портали швидкості)
        public bool auto;            // true = поставлений автоматично
        public GameObject marker;    // null, якщо маркер не малюється
    }

    private readonly List<Checkpoint> checkpoints = new List<Checkpoint>();
    private static Sprite checkpointSprite;

    private float autoCheckpointTimer;
    private float lastRespawnTime = -10f;

    // Стан авточекпоінтів теж static: інакше перезавантаження сцени (коли чекпоінтів немає)
    // повертало б значення з Inspector, і вимкнені авточекпоінти вмикались би самі.
    private static bool autoEnabled;
    private static bool autoInitialized;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        practiceActive = false;   // на випадок вимкненого Domain Reload
        checkpointSprite = null;
        autoInitialized = false;
    }

    // Викликається зі Start: перший раз бере стартове значення з Inspector
    private void InitPracticeState()
    {
        if (autoInitialized) return;
        autoEnabled = autoCheckpoints;
        autoInitialized = true;
    }

    // Клавіші практики (працюють і коли гравець мертвий)
    private void HandlePracticeInput()
    {
        if (Input.GetKeyDown(togglePracticeKey)) SetPractice(!practiceActive);
        if (!practiceActive) return;

        if (Input.GetKeyDown(placeCheckpointKey)) PlaceCheckpoint();
        if (Input.GetKeyDown(removeCheckpointKey)) RemoveLastCheckpoint();
        if (Input.GetKeyDown(toggleAutoCheckpointKey)) autoEnabled = !autoEnabled;
    }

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

    // Викликається з FixedUpdate: кожні autoCheckpointInterval секунд ставить авточекпоінт
    private void UpdateAutoCheckpoint()
    {
        if (!practiceActive || !autoEnabled) return;

        autoCheckpointTimer += Time.fixedDeltaTime;
        if (autoCheckpointTimer < autoCheckpointInterval) return;

        autoCheckpointTimer = 0f;
        PlaceCheckpoint(true);
    }

    public void PlaceCheckpoint(bool auto = false)
    {
        if (!practiceActive || isDead || isLevelComplete) return;

        Checkpoint cp = new Checkpoint();
        cp.pos = rb.position;
        cp.vy = rb.linearVelocity.y;
        cp.mode = mode;
        cp.gravityDir = gravityDir;
        cp.musicTime = GetMusicTime();
        cp.moveDir = moveDir;
        cp.reverseCount = reverseCount;
        cp.speed = speedMultiplier;
        cp.mini = isMini;
        cp.auto = auto;
        cp.marker = (!auto || showAutoMarkers) ? CreateCheckpointMarker(cp.pos) : null;
        checkpoints.Add(cp);

        if (auto) TrimAutoCheckpoints();
    }

    // Прибирає найстаріші авточекпоінти, якщо їх забагато
    private void TrimAutoCheckpoints()
    {
        int autoCount = 0;
        foreach (Checkpoint c in checkpoints)
            if (c.auto) autoCount++;

        while (autoCount > maxAutoCheckpoints)
        {
            for (int i = 0; i < checkpoints.Count; i++)
            {
                if (!checkpoints[i].auto) continue;

                if (checkpoints[i].marker != null) Destroy(checkpoints[i].marker);
                checkpoints.RemoveAt(i);
                autoCount--;
                break;
            }
        }
    }

    // Видаляє останній РУЧНИЙ чекпоінт; якщо ручних немає, останній будь-який
    public void RemoveLastCheckpoint()
    {
        if (checkpoints.Count == 0) return;

        int index = -1;
        for (int i = checkpoints.Count - 1; i >= 0; i--)
        {
            if (!checkpoints[i].auto) { index = i; break; }
        }
        if (index < 0) index = checkpoints.Count - 1;

        if (checkpoints[index].marker != null) Destroy(checkpoints[index].marker);
        checkpoints.RemoveAt(index);
    }

    // Якщо гравець загинув одразу після респауну на авточекпоінті, цей чекпоінт поганий
    // (наприклад, поставлений за мить до удару): відкидаємо його й повертаємось на попередній.
    private void DiscardUnsafeAutoCheckpoint()
    {
        if (checkpoints.Count == 0) return;
        if (Time.time - lastRespawnTime > deathLoopWindow) return;

        Checkpoint last = checkpoints[checkpoints.Count - 1];
        if (!last.auto) return;   // ручні чекпоінти не чіпаємо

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

        reverseCount = cp.reverseCount;
        speedMultiplier = cp.speed;
        SetMini(cp.mini);
        SetMoveDir(cp.moveDir, true);          // true = камера одразу стає з правильного боку
        ReverseOrb.RefreshAll(reverseCount);   // орби, використані після чекпоінта, знову доступні
        blinkCooldownTimer = 0f;
        blinkHoldTimer = 0f;
        StopColorTrail();
        ClearWaveTrail();

        rb.position = cp.pos;
        transform.position = new Vector3(cp.pos.x, cp.pos.y, transform.position.z);
        rb.linearVelocity = new Vector2(CurrentSpeed * moveDir, cp.vy);
        rb.angularVelocity = 0f;

        orbsInZone.Clear();
        jumpBufferTimer = 0f;
        holdConsumed = true;
        isGrounded = false;
        gravityFlipGrace = GravityFlipGraceTime;   // щоб стара "стеля" одразу не вбила

        lastRespawnTime = Time.time;               // для захисту від смерті по колу
        autoCheckpointTimer = 0f;                  // наступний авточекпоінт не одразу після респауну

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

    // Тимчасова підказка на екрані
    void OnGUI()
    {
        if (!showPracticeHint || !practiceActive) return;

        GUI.Label(new Rect(10f, 10f, 700f, 24f),
            "PRACTICE | " + placeCheckpointKey + ": чекпоінт | " + removeCheckpointKey + ": видалити | "
            + toggleAutoCheckpointKey + ": авто " + (autoEnabled ? "УВІМК" : "ВИМК") + " | "
            + togglePracticeKey + ": вийти | чекпоінтів: " + checkpoints.Count);
    }
}
