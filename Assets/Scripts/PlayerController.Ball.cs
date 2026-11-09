using UnityEngine;

// Куля (Ball), як у GD: котиться по землі або по стелі. Клік, поки торкаєшся поверхні,
// перекидає гравітацію, і куля летить до протилежної поверхні. У повітрі клік нічого не робить
// (але натискання за мить до приземлення запам'ятовується й спрацьовує на поверхні).
// Стеля для кулі безпечна. Звичайні орби лише штовхають (як у кубі), гравітацію перекидає тільки синій орб.
// Налаштування лежать у PlayerController.cs (секція Ball).
public partial class PlayerController
{
    private void FixedUpdateBall()
    {
        CheckGround();   // перевіряє поверхню в бік гравітації, тож працює і на землі, і на стелі

        float vy = rb.linearVelocity.y;
        float orbVy;

        bool onSurface = Time.time - lastGroundedTime <= CoyoteTime;

        if (NextOrbIsReverse() && TryUseOrb(out orbVy))
        {
            vy = orbVy;   // орб розвороту має пріоритет
        }
        else if (jumpBufferTimer > 0f && onSurface)
        {
            // перекидання гравітації: лише на НОВЕ натискання (утримання не повторює)
            SetGravity(-gravityDir);
            vy = -gravityDir * ballFlipImpulse;   // легкий поштовх до нової поверхні (gravityDir уже новий)
            lastGroundedTime = -10f;              // не перекидаємось двічі підряд
            jumpBufferTimer = 0f;
        }
        else if (!isGrounded && TryUseOrb(out orbVy))
        {
            vy = orbVy;
        }

        rb.linearVelocity = new Vector2(CurrentSpeed * moveDir, vy);
    }
}
