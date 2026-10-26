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
            default:
                solidSize = solidBaseSize;
                triggerSize = triggerBaseSize;
                break;
        }

        if (solidBox != null)
        {
            solidBox.size = solidSize;
            solidBox.offset = solidBaseOffset + solidExtra;
        }
        if (triggerBox != null)
        {
            triggerBox.size = triggerSize;
            triggerBox.offset = triggerBaseOffset + triggerExtra;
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
    }

    // Викликається порталами гравітації та синім орбом
    public void SetGravity(int dir)
    {
        if (dir == gravityDir) return;   // повторний виклик нічого не робить

        gravityDir = dir;
        ApplyGravityScale();
        gravityFlipGrace = GravityFlipGraceTime;

        UpdateVisualFlip();

        // частково гасимо вертикальну швидкість, щоб розворот був м'якшим
        rb.linearVelocity = new Vector2(rb.linearVelocity.x, rb.linearVelocity.y * 0.5f);
    }
    // Метод для інверсії гравітації (викликається синім падом та синьою сферою)
    public void FlipGravity()
    {
        SetGravity(-gravityDir);
    }
    private void UpdateVisualFlip()
    {
        if (visualModel == null) return;
        float flip = (mode == PlayerMode.Ship || mode == PlayerMode.UFO) ? gravityDir : 1f;
        visualModel.localScale = new Vector3(visualBaseScale.x, visualBaseScale.y * flip, visualBaseScale.z);
    }

    // Поворот візуальної моделі (викликається з Update)
    private void HandleVisualRotation()
    {
        if (visualModel == null) return;

        if (mode == PlayerMode.Ship)
        {
            // корабель повертається носом за напрямком руху
            float target = Mathf.Atan2(rb.linearVelocity.y, Mathf.Max(0.01f, moveSpeed)) * Mathf.Rad2Deg;
            float z = visualModel.localEulerAngles.z;
            float newZ = Mathf.LerpAngle(z, target, shipRotationLerp * Time.deltaTime);
            visualModel.localRotation = Quaternion.Euler(0f, 0f, newZ);
            return;
        }

        if (mode == PlayerMode.UFO)
        {
            // UFO не крутиться і не нахиляється
            visualModel.localRotation = Quaternion.identity;
            return;
        }

        bool onGround = Time.time - lastGroundedTime <= VisualGroundGrace;

        if (!onGround)
        {
            visualModel.Rotate(Vector3.forward, -rotationSpeed * gravityDir * Time.deltaTime);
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