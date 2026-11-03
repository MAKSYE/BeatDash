using UnityEngine;

// Корабель: фізика й ковзання по виступах (TrySlideShip і блокування використовують також UFO)
public partial class PlayerController
{
    // Після ковзання по виступу рух у бік перешкоди на мить блокується (інакше тяга/падіння
    // одразу повертає корабель у той самий кут, і він "застрягає", поки тримаєш кнопку)
    private float shipSlideTimer;
    private int shipSlideDir;                       // +1: перешкода знизу (не падаємо), -1: зверху (не злітаємо)
    private const float ShipSlideLockTime = 0.12f;

    // Діагностика "застрягання": пише в Console, коли корабель/UFO майже не їде вперед
    private string lastShipContactName = "";
    private Vector2 lastShipContactNormal;
    private Vector2 lastShipContactPoint;
    private float stuckTimer;
    private bool stuckLogged;

    private void FixedUpdateShip()
    {
        CheckShipStuck();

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

        vy = ApplySlideLock(vy);
        vy = ClampToCeiling(vy);

        rb.linearVelocity = new Vector2(CurrentSpeed * moveDir, vy);
    }

    // Повертає true, якщо корабель/UFO може проковзнути виступ (виштовхуємо над/під перешкодою).
    // Повертає false, якщо перешкода заходить занадто глибоко: це стіна.
    // Геометрія міряється ЛОКАЛЬНО біля точки удару, бо collider.bounds для Tilemap/Composite Collider
    // охоплює весь рівень і не відображає форму конкретного блока.
    private bool TrySlideShip(Collider2D col, ContactPoint2D contact, Bounds me, ref bool adjusted)
    {
        float x = contact.point.x + 0.05f * moveDir;   // усередині перешкоди (вона попереду по ходу руху)
        float midY = me.center.y;

        // перешкода перекриває центр корабля: це стіна
        if (col.OverlapPoint(new Vector2(x, midY))) return false;

        bool below = contact.point.y < midY;   // перешкода знизу чи зверху
        Vector2 dir = below ? Vector2.down : Vector2.up;

        // шукаємо край перешкоди (верх, якщо вона знизу; низ, якщо зверху)
        RaycastHit2D hit = Physics2D.Raycast(new Vector2(x, midY), dir, me.size.y, groundLayer);
        if (hit.collider == null)
        {
            StartSlideLock(below);   // біля центру нічого немає: ковзаємо
            return true;
        }

        if (below)
        {
            float depth = hit.point.y - me.min.y;   // наскільки край заходить у корабель
            if (depth > shipSlideDepth) return false;

            if (depth > 0f && !adjusted)
            {
                rb.position += Vector2.up * (depth + 0.02f);
                rb.linearVelocity = new Vector2(rb.linearVelocity.x, Mathf.Max(rb.linearVelocity.y, 0f));
                adjusted = true;
            }

            StartSlideLock(true);
            return true;
        }
        else
        {
            float depth = me.max.y - hit.point.y;
            if (depth > shipSlideDepth) return false;

            if (depth > 0f && !adjusted)
            {
                rb.position -= Vector2.up * (depth + 0.02f);
                rb.linearVelocity = new Vector2(rb.linearVelocity.x, Mathf.Min(rb.linearVelocity.y, 0f));
                adjusted = true;
            }

            StartSlideLock(false);
            return true;
        }
    }

    private void StartSlideLock(bool obstacleBelow)
    {
        shipSlideTimer = ShipSlideLockTime;
        shipSlideDir = obstacleBelow ? 1 : -1;
    }

    // Поки діє блокування, вертикальна швидкість не веде корабель назад у перешкоду
    private float ApplySlideLock(float vy)
    {
        if (shipSlideTimer <= 0f) return vy;

        shipSlideTimer -= Time.fixedDeltaTime;
        return shipSlideDir > 0 ? Mathf.Max(vy, 0f) : Mathf.Min(vy, 0f);
    }

    // ---------- діагностика ----------
    private void RecordShipContact(Collision2D collision, ContactPoint2D contact)
    {
        lastShipContactName = collision.gameObject.name;
        lastShipContactNormal = contact.normal;
        lastShipContactPoint = contact.point;
    }

    private void CheckShipStuck()
    {
        if (!logDeaths) return;

        bool slow = Mathf.Abs(rb.linearVelocity.x) < CurrentSpeed * 0.5f;

        if (slow)
        {
            stuckTimer += Time.fixedDeltaTime;
            if (stuckTimer > 0.25f && !stuckLogged)
            {
                stuckLogged = true;
                Debug.Log("[Stuck] " + mode + " майже не їде вперед | pos=" + rb.position + " vel=" + rb.linearVelocity
                          + " jumpHeld=" + jumpHeld + " slideLock=" + shipSlideTimer.ToString("F2")
                          + " | остання перешкода '" + lastShipContactName + "' normal=" + lastShipContactNormal
                          + " point=" + lastShipContactPoint);
            }
        }
        else
        {
            stuckTimer = 0f;
            stuckLogged = false;
        }
    }
}
