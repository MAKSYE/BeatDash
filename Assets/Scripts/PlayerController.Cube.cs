using UnityEngine;

// Куб: фізика й перевірка землі
public partial class PlayerController
{
    private void FixedUpdateCube()
    {
        CheckGround();

        float vy = rb.linearVelocity.y;
        float orbVy;

        bool canGroundJump = Time.time - lastGroundedTime <= CoyoteTime;

        if (NextOrbIsReverse() && TryUseOrb(out orbVy))
        {
            vy = orbVy;   // орб розвороту має пріоритет навіть на землі
        }
        else if ((jumpHeld || jumpBufferTimer > 0f) && canGroundJump)
        {
            // Утримання або свіже натискання на землі (чи майже на землі) = стрибок
            vy = jumpForce * JumpScale * gravityDir;
            lastGroundedTime = -10f;   // щоб не стрибнути двічі в межах coyote time
            jumpBufferTimer = 0f;
        }
        else if (!isGrounded && TryUseOrb(out orbVy))
        {
            vy = orbVy;
        }

        rb.linearVelocity = new Vector2(CurrentSpeed * moveDir, vy);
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

        // налагоджувальний лог (можна видалити, коли не потрібен)
        if (hit && !isGrounded)
        {
            Debug.Log("[Ground] промінь бачить землю, але vy=" + rb.linearVelocity.y.ToString("F3"));
        }

        Debug.DrawRay(left,  dir * 0.08f, isGrounded ? Color.green : Color.red);
        Debug.DrawRay(right, dir * 0.08f, isGrounded ? Color.green : Color.red);
    }
}
