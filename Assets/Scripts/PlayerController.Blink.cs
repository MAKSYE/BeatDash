using UnityEngine;

// Режим Blink: стрибка немає, куб їде по землі. Клік = миттєвий телепорт уперед (у бік руху)
// на Blink Distance одиниць: крізь шипи, стіни й прірви. Місце приземлення шукається автоматично:
// воно не має бути всередині стіни чи шипа, а якщо на повну відстань місця нема, телепорт коротший.
// Налаштування лежать у PlayerController.cs (секція Blink).
public partial class PlayerController
{
    private float blinkCooldownTimer;
    private float blinkHoldTimer;   // після блінка гравець "чекає" стільки, скільки їхав би цю відстань (щоб музика не збивалась)

    // Викликається з FixedUpdate в будь-якому режимі
    private void TickBlinkTimers()
    {
        if (blinkCooldownTimer > 0f) blinkCooldownTimer -= Time.fixedDeltaTime;
        if (blinkHoldTimer > 0f) blinkHoldTimer -= Time.fixedDeltaTime;
    }

    private void FixedUpdateBlink()
    {
        CheckGround();

        float vy = rb.linearVelocity.y;
        float orbVy;

        if (NextOrbIsReverse() && TryUseOrb(out orbVy))
        {
            vy = orbVy;   // орб розвороту має пріоритет над блінком
        }
        else if (!isGrounded && TryUseOrb(out orbVy))
        {
            vy = orbVy;   // звичайні орби працюють у повітрі, як у кубі
        }
        else if (jumpBufferTimer > 0f && blinkCooldownTimer <= 0f && blinkHoldTimer <= 0f)
        {
            jumpBufferTimer = 0f;
            TryBlink();
        }

        if (isDead || isLevelComplete) return;   // блінк міг дійти до фінішу

        float vx = blinkHoldTimer > 0f ? 0f : CurrentSpeed * moveDir;
        rb.linearVelocity = new Vector2(vx, vy);
    }

    // true, якщо блінк відбувся
    private bool TryBlink()
    {
        Bounds sb = solidHitbox.bounds;
        Bounds tb = triggerHitbox != null ? triggerHitbox.bounds : sb;

        // трохи менші за справжні, щоб гравець, який стоїть упритул до землі, не вважався "всередині"
        Vector2 solidSize = new Vector2(Mathf.Max(0.05f, sb.size.x - 0.04f), Mathf.Max(0.05f, sb.size.y - 0.04f));
        Vector2 trigSize = new Vector2(Mathf.Max(0.05f, tb.size.x - 0.04f), Mathf.Max(0.05f, tb.size.y - 0.04f));

        // шукаємо місце приземлення: спершу на повну відстань (рівно, потім трохи вище, щоб потрапити на невисокий блок),
        // далі дедалі ближче, але не ближче за Blink Min Distance
        float[] lifts = { 0f, 0.5f, 1f };
        float minDist = Mathf.Min(blinkMinDistance, blinkDistance);

        Vector2 delta = Vector2.zero;
        bool found = false;

        for (float dist = blinkDistance; dist >= minDist - 0.001f && !found; dist -= 0.25f)
        {
            for (int i = 0; i < lifts.Length; i++)
            {
                Vector2 d = new Vector2(moveDir * dist, lifts[i] * gravityDir);
                if (IsBlinkSpotFree((Vector2)sb.center + d, solidSize, (Vector2)tb.center + d, trigSize))
                {
                    delta = d;
                    found = true;
                    break;
                }
            }
        }

        if (!found)
        {
            if (logDeaths) Debug.Log("[Blink] немає вільного місця для приземлення, блінк не спрацював. pos=" + rb.position);
            return false;
        }

        Vector2 from = rb.position;
        Vector2 to = from + delta;

        // по дорозі збираємо монети й перевіряємо фініш (телепорт не повинен їх "перестрибнути")
        if (SweepBlinkPath(tb, delta)) return true;

        SpawnBlinkGhosts(delta);

        rb.position = to;
        transform.position = new Vector3(to.x, to.y, transform.position.z);

        BreakColorTrail();   // слід не тягнеться лінією через телепорт

        blinkCooldownTimer = blinkCooldown;
        blinkHoldTimer = blinkKeepsSync ? Mathf.Abs(delta.x) / Mathf.Max(0.01f, CurrentSpeed) : 0f;

        if (blinkSound != null) UISound.Play(blinkSound);

        CameraFollow cf = Camera.main != null ? Camera.main.GetComponent<CameraFollow>() : null;
        if (cf != null) cf.AddLag(delta.x * blinkCameraLag);

        return true;
    }

    // Вільне місце: у ньому немає ні землі/блоків (за Ground Layer), ні шипів
    private bool IsBlinkSpotFree(Vector2 solidCenter, Vector2 solidSize, Vector2 trigCenter, Vector2 trigSize)
    {
        if (Physics2D.OverlapBox(solidCenter, solidSize, 0f, groundLayer) != null) return false;

        Collider2D[] hits = Physics2D.OverlapBoxAll(trigCenter, trigSize, 0f);
        for (int i = 0; i < hits.Length; i++)
        {
            if (hits[i] != null && hits[i].CompareTag("Spike")) return false;
        }
        return true;
    }

    // Проводить хітбокс уздовж шляху телепорту: монети збираються, фініш завершує рівень.
    // Повертає true, якщо рівень пройдено (тоді телепорт не виконується).
    private bool SweepBlinkPath(Bounds triggerBounds, Vector2 delta)
    {
        float dist = delta.magnitude;
        if (dist < 0.01f) return false;

        RaycastHit2D[] hits = Physics2D.BoxCastAll(triggerBounds.center, triggerBounds.size, 0f, delta.normalized, dist);
        for (int i = 0; i < hits.Length; i++)
        {
            Collider2D c = hits[i].collider;
            if (c == null || c.attachedRigidbody == rb) continue;

            if (c.CompareTag("Coin"))
            {
                CollectCoin(c);
            }
            else if (c.CompareTag("Finish"))
            {
                CompleteLevel();
                return true;
            }
        }
        return false;
    }

    private void SpawnBlinkGhosts(Vector2 delta)
    {
        if (blinkGhosts <= 0 || visualModel == null) return;

        SpriteRenderer src = visualModel.GetComponentInChildren<SpriteRenderer>();
        if (src == null) return;

        for (int i = 0; i < blinkGhosts; i++)
        {
            float t = (float)i / blinkGhosts;   // 0 = старе місце, ближче до 1 = ближче до нового
            Color c = blinkGhostColor;
            c.a *= 0.35f + 0.65f * t;
            BlinkGhost.Spawn(src, src.transform.position + (Vector3)(delta * t), c, blinkGhostFade);
        }
    }
}
