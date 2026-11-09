using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

// Фініш, смерть і перезапуск
public partial class PlayerController
{
    // ---------- ФІНІШ ----------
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
        rb.linearVelocity = new Vector2(CurrentSpeed * 1.5f * moveDir, 0f);

        // 3. Чекаємо трохи, щоб гравець побачив вліт
        yield return new WaitForSeconds(1.5f);

        // 4. Повністю зупиняємо кубик і показуємо меню
        rb.linearVelocity = Vector2.zero;
        if (GameManager.instance != null) GameManager.instance.ShowLevelComplete();
    }

    // ---------- СМЕРТЬ ----------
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
        StopColorTrail();
        ClearWaveTrail();

        if (visualModel != null) visualModel.gameObject.SetActive(false);

        if (deathParticlesPrefab != null)
        {
            GameObject particles = Instantiate(deathParticlesPrefab, transform.position, Quaternion.identity);
            ParticleSystem ps = particles.GetComponent<ParticleSystem>();
            if (ps != null) ps.Play();
        }

        if (audioSource != null && deathSound != null)
        {
            audioSource.PlayOneShot(deathSound, GameAudio.SfxGain);
        }

        if (practiceActive) DiscardUnsafeAutoCheckpoint();   // захист від "смерті по колу" на поганому авточекпоінті
        yield return new WaitForSeconds(practiceActive ? practiceRespawnDelay : 1.0f);

        // перевіряємо ПІСЛЯ паузи: за цей час гравець міг видалити чекпоінти клавішею X
        bool toCheckpoint = practiceActive && checkpoints.Count > 0;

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
