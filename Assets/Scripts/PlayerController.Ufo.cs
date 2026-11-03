using UnityEngine;

// UFO: кожне НОВЕ натискання = підскок (у повітрі теж, скільки завгодно разів).
// Утримання кнопки нічого не повторює. Гравітація штатна (Rigidbody2D) з множником.
public partial class PlayerController
{
    private void FixedUpdateUfo()
    {
        CheckShipStuck();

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

        vy = ApplySlideLock(vy);
        vy = ClampToCeiling(vy);

        rb.linearVelocity = new Vector2(CurrentSpeed * moveDir, vy);
    }
}
