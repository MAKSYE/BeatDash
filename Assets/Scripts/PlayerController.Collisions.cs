using UnityEngine;

// Зіткнення (фізичний хітбокс: стіни, стеля, виступи) і тригери (шипи, орби, монети, фініш)
public partial class PlayerController
{
    // ---------- ЗІТКНЕННЯ ----------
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
            // Корабель, UFO й хвиля: підлога й стеля безпечні, виступи ковзають, вбиває лише справжня стіна
            if (mode == PlayerMode.Ship || mode == PlayerMode.UFO || mode == PlayerMode.Wave)
            {
                RecordShipContact(collision, contact);

                if (contact.normal.x * moveDir < -0.6f && !TrySlideShip(collision.collider, contact, me, ref lifted))
                {
                    Die(mode + ": стіна/глибокий виступ, об'єкт '" + collision.gameObject.name
                        + "', точка удару " + contact.point);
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

            // бічний удар (перешкода попереду по ходу руху: normal дивиться проти напрямку руху)
            if (contact.normal.x * moveDir < -0.6f)
            {
                float myFeet = gravityDir > 0 ? me.min.y : me.max.y;
                float allowed = isGrounded ? maxStepHeight : airStepHeight;

                float stepUp;
                if (TryGetStepUp(collision.collider, contact, myFeet, allowed, out stepUp))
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
                Die("бічний удар об '" + collision.gameObject.name + "': висота удару над ногами="
                    + stepUp.ToString("F3") + " > allowed=" + allowed.ToString("F2")
                    + " (grounded=" + isGrounded + "), точка удару " + contact.point);
                return;
            }
        }
    }

    // Чи можна переступити виступ у точці удару. Повертає true, якщо виступ не вищий за allowed.
    // Висота міряється ЛОКАЛЬНО біля точки удару, а не через collider.bounds: для Tilemap Collider
    // і Composite Collider bounds охоплює весь рівень, тому давав би висоту найвищого блока рівня.
    private bool TryGetStepUp(Collider2D col, ContactPoint2D contact, float myFeet, float allowed, out float stepUp)
    {
        // 1) точка удару вище допуску = справжня стіна
        float contactHeight = (contact.point.y - myFeet) * gravityDir;
        if (contactHeight > allowed + 0.02f)
        {
            stepUp = contactHeight;
            return false;
        }

        // 2) блок займає висоту трохи вище допуску = виступ вищий за допуск
        float x = contact.point.x + 0.05f * moveDir;   // усередині блока (він попереду по ходу руху)
        float probeY = myFeet + gravityDir * (allowed + 0.02f);

        if (col.OverlapPoint(new Vector2(x, probeY)))
        {
            stepUp = allowed + 0.02f;
            return false;
        }

        // 3) виступ невисокий: знаходимо його поверхню променем уздовж гравітації (потрібно для підсадки)
        RaycastHit2D hit = Physics2D.Raycast(new Vector2(x, probeY),
                                             Vector2.down * gravityDir, allowed + 0.5f, groundLayer);

        stepUp = hit.collider != null ? (hit.point.y - myFeet) * gravityDir : 0f;
        return true;
    }

    // ---------- МОНЕТИ ----------
    // Окремий метод, бо монети збирає і звичайний тригер, і телепорт Blink по дорозі
    private void CollectCoin(Collider2D coin)
    {
        // вимикаємо колайдер, щоб монета не додалася двічі
        if (!coin.enabled) return;
        coin.enabled = false;

        if (CoinManager.instance != null) CoinManager.instance.AddCoin();
        if (coinSound != null) UISound.Play(coinSound);   // звук монети (гучність множиться на налаштування ефектів)
        LevelStats.AddRunCoin();   // для збереженої статистики (рекорд монет рахується при проходженні)
        Destroy(coin.gameObject);
    }

    // ---------- ТРИГЕРИ ----------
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
            CollectCoin(other);
        }
        else if (other.CompareTag("Finish"))
        {
            CompleteLevel();
        }
        else if (other.CompareTag("Orb"))
        {
            if (!orbsInZone.Contains(other.gameObject))
                orbsInZone.Add(other.gameObject);

            // підказка в Console, якщо орб розвороту пронумеровано не за порядком
            ReverseOrb rev = other.GetComponent<ReverseOrb>();
            if (rev != null && !rev.IsNext(reverseCount) && logDeaths)
            {
                Debug.Log("[Orb] орб розвороту '" + rev.name + "' має Order=" + rev.order + ", а зараз очікується №"
                          + (reverseCount + 1) + ": він не спрацює.");
            }
        }
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (other.CompareTag("Orb"))
        {
            orbsInZone.Remove(other.gameObject);
        }
    }
}
