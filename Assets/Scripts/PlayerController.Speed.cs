using UnityEngine;

// Швидкість гравця: базова Move Speed × множник від порталів швидкості (SpeedPortal).
public partial class PlayerController
{
    private float speedMultiplier = 1f;

    public float SpeedMultiplier { get { return speedMultiplier; } }

    // Поточна горизонтальна швидкість (модуль): її й треба використовувати замість moveSpeed
    public float CurrentSpeed { get { return moveSpeed * speedMultiplier; } }

    // Викликається SpeedPortal, респауном і тестовим стартом.
    // Швидкість застосовується в найближчому FixedUpdate (там кожен режим сам ставить velocity).
    public void SetSpeedMultiplier(float multiplier)
    {
        speedMultiplier = Mathf.Clamp(multiplier, 0.1f, 8f);
    }
}
