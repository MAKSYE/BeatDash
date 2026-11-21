using UnityEngine;

// Режими (куб/корабель/UFO), гравітація, хітбокси й візуал (поворот, переворот)
public partial class PlayerController
{
    // Масштаб gravityScale залежно від режиму (у кораблі гравітацію рахуємо самі)
    private void ApplyGravityScale()
    {
        switch (mode)
        {
            case PlayerMode.Ship:
                rb.gravityScale = 0f;
                break;
            case PlayerMode.UFO:
                rb.gravityScale = baseGravityScale * ufoGravityMultiplier * gravityDir;
                break;
            case PlayerMode.Ball:
                rb.gravityScale = baseGravityScale * ballGravityMultiplier * gravityDir;
                break;
            case PlayerMode.Wave:
                rb.gravityScale = 0f;   // швидкість по вертикалі задаємо самі
                break;
            default:
                rb.gravityScale = baseGravityScale * gravityDir;
                break;
        }
    }

    private float GetHitboxScale()
    {
        switch (mode)
        {
            case PlayerMode.Ship: return shipHitboxScale;
            case PlayerMode.UFO: return ufoHitboxScale;
            case PlayerMode.Ball: return ballHitboxScale;
            case PlayerMode.Wave: return waveHitboxScale;
            default: return 1f;
        }
    }

    // Якщо власний розмір заданий (обидві осі > 0), беремо його, інакше запасний
    private static Vector2 PickSize(Vector2 custom, Vector2 fallback)
    {
        return (custom.x > 0f && custom.y > 0f) ? custom : fallback;
    }

    // Ставить розмір і зсув обох хітбоксів під поточний режим
    private void ApplyHitboxes()
    {
        float s = GetHitboxScale();
        Vector2 solidSize = solidBaseSize * s;
        Vector2 triggerSize = triggerBaseSize * s;
        Vector2 solidExtra = Vector2.zero;
        Vector2 triggerExtra = Vector2.zero;

        switch (mode)
        {
            case PlayerMode.Ship:
                solidSize = PickSize(shipSolidSize, solidSize);
                triggerSize = PickSize(shipTriggerSize, triggerSize);
                solidExtra = shipSolidOffset;
                triggerExtra = shipTriggerOffset;
                break;
            case PlayerMode.UFO:
                solidSize = PickSize(ufoSolidSize, solidSize);
                triggerSize = PickSize(ufoTriggerSize, triggerSize);
                solidExtra = ufoSolidOffset;
                triggerExtra = ufoTriggerOffset;
                break;
            case PlayerMode.Ball:
                solidSize = PickSize(ballSolidSize, solidSize);
                triggerSize = PickSize(ballTriggerSize, triggerSize);
                solidExtra = ballSolidOffset;
                triggerExtra = ballTriggerOffset;
                break;
            case PlayerMode.Wave:
                solidSize = PickSize(waveSolidSize, solidSize);
                triggerSize = PickSize(waveTriggerSize, triggerSize);
                solidExtra = waveSolidOffset;
                triggerExtra = waveTriggerOffset;
                break;
            default:
                solidSize = solidBaseSize;
                triggerSize = triggerBaseSize;
                break;
        }

        // при русі вліво зсув по X дзеркалиться разом із гравцем
        Vector2 so = solidBaseOffset + solidExtra;
        Vector2 to = triggerBaseOffset + triggerExtra;

        // міні-режим: зменшуємо розмір і зсув хітбоксів
        float mk = SizeScale;
        solidSize *= mk;
        triggerSize *= mk;
        so *= mk;
        to *= mk;

        if (solidBox != null)
        {
            solidBox.size = solidSize;
            solidBox.offset = new Vector2(so.x * moveDir, so.y * gravityDir);
        }
        if (triggerBox != null)
        {
            triggerBox.size = triggerSize;
            triggerBox.offset = new Vector2(to.x * moveDir, to.y * gravityDir);
        }
    }

    // Викликається ModePortal
    public void SetMode(PlayerMode newMode)
    {
        if (newMode == mode) return;
        mode = newMode;
        isGrounded = false;

        ApplyHitboxes();
        ApplyGravityScale();

        if (visualModel != null) visualModel.localRotation = Quaternion.identity;
        UpdateVisualFlip();
        SetWaveTrail(mode == PlayerMode.Wave);   // слід-зигзаг лише в режимі Wave
    }

    // Змінює напрямок руху (1 = вправо, -1 = вліво). Викликається орбом розвороту, респауном і тестовим стартом.
    public void SetMoveDir(int dir, bool snapCamera = false)
    {
        moveDir = dir >= 0 ? 1 : -1;

        ApplyHitboxes();
        UpdateVisualFlip();
        if (rb != null) rb.linearVelocity = new Vector2(CurrentSpeed * moveDir, rb.linearVelocity.y);

        if (snapCamera && Camera.main != null)
        {
            CameraFollow cf = Camera.main.GetComponent<CameraFollow>();
            if (cf != null) cf.SnapToDirection();
        }
    }

    // Перевертає гравітацію на протилежну (для JumpPad та інших старих скриптів, що викликають FlipGravity)
    public void FlipGravity()
    {
        SetGravity(-gravityDir);
    }

    [Header("Переворот гравітації")]
    [Tooltip("Мінімальна швидкість до нової землі одразу після перевороту (портал, синій орб). Більше = різкіший переворот, менше = плавніший (у GD приблизно 8–12)")]
    public float gravityFlipImpulse = 10f;

    // Викликається порталами гравітації та синім орбом
    public void SetGravity(int dir)
    {
        if (dir == gravityDir) return;   // повторний виклик нічого не робить

        gravityDir = dir;
        ApplyGravityScale();
        gravityFlipGrace = GravityFlipGraceTime;

        UpdateVisualFlip();
        ApplyHitboxes();   // вертикальний зсув хітбоксів дзеркалиться разом із гравітацією

        // як у GD: після перевороту гравець одразу летить до нової "землі", а не зависає на інерції старого руху.
        // Якщо він і так рухається в той бік швидше за імпульс, швидкість лишається.
        float toward = -gravityDir;   // бік нової землі
        float vy = rb.linearVelocity.y;
        if (vy * toward < gravityFlipImpulse) vy = toward * gravityFlipImpulse;
        rb.linearVelocity = new Vector2(rb.linearVelocity.x, vy);

        // після перевороту старе "я стою на землі" й утримана кнопка не мають давати стрибок:
        // інакше FixedUpdate куба перебиває поштовх пада/орба власним стрибком у протилежний бік
        lastGroundedTime = -10f;
        jumpBufferTimer = 0f;
        holdConsumed = true;
    }

    private void UpdateVisualFlip()
    {
        if (visualModel == null) return;
        // корабель, UFO й Blink дивляться носом у бік руху й перевертаються разом із гравітацією; куб лише крутиться
        bool flat = mode == PlayerMode.Ship || mode == PlayerMode.UFO || mode == PlayerMode.Blink || mode == PlayerMode.Wave;
        float flipY = flat ? gravityDir : 1f;
        float flipX = flat ? moveDir : 1f;
        float k = SizeScale;
        visualModel.localScale = new Vector3(visualBaseScale.x * flipX * k, visualBaseScale.y * flipY * k, visualBaseScale.z);
    }

    // Поворот візуальної моделі (викликається з Update)
    private void HandleVisualRotation()
    {
        if (visualModel == null) return;

        if (mode == PlayerMode.Ship)
        {
            // корабель повертається носом за напрямком руху
            float target = Mathf.Atan2(rb.linearVelocity.y, Mathf.Max(0.01f, CurrentSpeed)) * Mathf.Rad2Deg * moveDir;
            float z = visualModel.localEulerAngles.z;
            float newZ = Mathf.LerpAngle(z, target, shipRotationLerp * Time.deltaTime);
            visualModel.localRotation = Quaternion.Euler(0f, 0f, newZ);
            return;
        }

        if (mode == PlayerMode.UFO)
        {
            // UFO злегка нахиляється за вертикальною швидкістю, але не крутиться
            float target = Mathf.Clamp(rb.linearVelocity.y * ufoTiltFactor, -ufoMaxTilt, ufoMaxTilt) * moveDir;
            float z = visualModel.localEulerAngles.z;
            float newZ = Mathf.LerpAngle(z, target, ufoRotationLerp * Time.deltaTime);
            visualModel.localRotation = Quaternion.Euler(0f, 0f, newZ);
            return;
        }

        if (mode == PlayerMode.Wave)
        {
            // хвиля повертається носом за напрямком руху (на підлозі, де вертикальна швидкість 0, лягає горизонтально)
            float target = Mathf.Atan2(rb.linearVelocity.y, Mathf.Max(0.01f, CurrentSpeed)) * Mathf.Rad2Deg * moveDir;
            float z = visualModel.localEulerAngles.z;
            float newZ = Mathf.LerpAngle(z, target, waveRotationLerp * Time.deltaTime);
            visualModel.localRotation = Quaternion.Euler(0f, 0f, newZ);
            return;
        }

        if (mode == PlayerMode.Ball)
        {
            // куля котиться: на землі за рухом, на стелі навпаки (через gravityDir), у повітрі продовжує крутитись
            float spin = ballRollSpeed * (CurrentSpeed / Mathf.Max(0.01f, moveSpeed));
            visualModel.Rotate(Vector3.forward, -spin * gravityDir * moveDir * Time.deltaTime);
            return;
        }

        if (mode == PlayerMode.Blink)
        {
            visualModel.localRotation = Quaternion.identity;   // у Blink гравець не крутиться
            return;
        }

        bool onGround = Time.time - lastGroundedTime <= VisualGroundGrace;

        if (!onGround)
        {
            visualModel.Rotate(Vector3.forward, -rotationSpeed * gravityDir * moveDir * Time.deltaTime);
        }
        else
        {
            // плавно докручуємо до найближчих 90 градусів
            float z = visualModel.localEulerAngles.z;
            float target = Mathf.Round(z / 90f) * 90f;
            float newZ = Mathf.MoveTowardsAngle(z, target, rotationSpeed * 2f * Time.deltaTime);
            visualModel.localRotation = Quaternion.Euler(0f, 0f, newZ);
        }
    }
}
