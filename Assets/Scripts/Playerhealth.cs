using System;
using System.Collections;
using UnityEngine;

// Здоров'я гравця: отримання шкоди, невразливість, відкидання, падіння в прірву, смерть.
// Вішається на гравця платформера разом із PlatformerController.
public class PlayerHealth : MonoBehaviour
{
    [Header("Здоров'я")]
    public int maxHealth = 3;

    [Header("Шкода")]
    public float invulnerabilityTime = 1.2f;       // невразливість після удару
    public Vector2 knockback = new Vector2(6f, 8f); // відкидання від джерела шкоди
    public float knockbackLockTime = 0.25f;         // скільки не керується після удару

    [Header("Падіння в прірву")]
    public float killY = -15f;     // нижче цієї висоти гравець провалився
    public int fallDamage = 1;     // скільки здоров'я забирає падіння (потім респаун на чекпоінті)

    [Header("Ефекти")]
    public SpriteRenderer[] blinkRenderers;   // що блимає під час невразливості (порожньо = знайдеться само)
    public float blinkInterval = 0.1f;
    public GameObject deathParticlesPrefab;
    public AudioClip hurtSound;
    public AudioClip deathSound;
    public float gameOverDelay = 1f;          // пауза між смертю й екраном Game Over

    public int CurrentHealth { get; private set; }
    public bool IsDead { get; private set; }

    // (поточне, максимальне): на це підписується HealthUI
    public event Action<int, int> OnHealthChanged;

    private Rigidbody2D rb;
    private PlatformerController controller;
    private Vector3 respawnPoint;
    private float invulnerableUntil;
    private Coroutine blinkRoutine;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        controller = GetComponent<PlatformerController>();
        CurrentHealth = maxHealth;
        respawnPoint = transform.position;

        if (blinkRenderers == null || blinkRenderers.Length == 0)
            blinkRenderers = GetComponentsInChildren<SpriteRenderer>();
    }

    void Update()
    {
        if (!IsDead && transform.position.y < killY) FallInPit();
    }

    // Головний метод: сюди приходить уся шкода від ворогів, снарядів, шипів
    public void TakeDamage(int amount, Vector2 sourcePosition)
    {
        if (IsDead || amount <= 0) return;
        if (Time.time < invulnerableUntil) return;

        CurrentHealth = Mathf.Max(0, CurrentHealth - amount);
        Notify();

        if (CurrentHealth <= 0)
        {
            Die();
            return;
        }

        if (hurtSound != null) AudioSource.PlayClipAtPoint(hurtSound, transform.position, GameAudio.SfxGain);

        // відкидання від джерела шкоди
        if (controller != null)
        {
            float dir = transform.position.x >= sourcePosition.x ? 1f : -1f;
            controller.Knockback(new Vector2(dir * knockback.x, knockback.y), knockbackLockTime);
        }

        StartInvulnerability();
    }

    public void Heal(int amount)
    {
        if (IsDead || amount <= 0) return;

        CurrentHealth = Mathf.Min(maxHealth, CurrentHealth + amount);
        Notify();
    }

    // Миттєва смерть (для небезпек, що вбивають одразу)
    public void Kill()
    {
        if (IsDead) return;

        CurrentHealth = 0;
        Notify();
        Die();
    }

    // Викликається прапорцем чекпоінта
    public void SetCheckpoint(Vector3 position)
    {
        respawnPoint = position;
    }

    private void FallInPit()
    {
        CurrentHealth = Mathf.Max(0, CurrentHealth - fallDamage);
        Notify();

        if (CurrentHealth <= 0)
        {
            Die();
            return;
        }

        // респаун на останньому чекпоінті
        rb.position = respawnPoint;
        transform.position = respawnPoint;
        rb.linearVelocity = Vector2.zero;
        StartInvulnerability();
    }

    private void StartInvulnerability()
    {
        invulnerableUntil = Time.time + invulnerabilityTime;
        if (blinkRoutine != null) StopCoroutine(blinkRoutine);
        blinkRoutine = StartCoroutine(BlinkRoutine());
    }

    private IEnumerator BlinkRoutine()
    {
        bool visible = true;
        while (Time.time < invulnerableUntil && !IsDead)
        {
            visible = !visible;
            SetVisible(visible);
            yield return new WaitForSeconds(blinkInterval);
        }
        SetVisible(true);
        blinkRoutine = null;
    }

    private void SetVisible(bool visible)
    {
        foreach (SpriteRenderer r in blinkRenderers)
            if (r != null) r.enabled = visible;
    }

    private void Die()
    {
        if (IsDead) return;
        IsDead = true;

        if (blinkRoutine != null) StopCoroutine(blinkRoutine);
        if (controller != null) controller.Stop();
        rb.linearVelocity = Vector2.zero;
        rb.simulated = false;
        SetVisible(false);

        if (deathParticlesPrefab != null)
            Instantiate(deathParticlesPrefab, transform.position, Quaternion.identity);
        if (deathSound != null) AudioSource.PlayClipAtPoint(deathSound, transform.position, GameAudio.SfxGain);

        StartCoroutine(GameOverRoutine());
    }

    private IEnumerator GameOverRoutine()
    {
        yield return new WaitForSeconds(gameOverDelay);
        if (GameManager.instance != null) GameManager.instance.ShowGameOver();
    }

    private void Notify()
    {
        if (OnHealthChanged != null) OnHealthChanged(CurrentHealth, maxHealth);
    }
}