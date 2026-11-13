using UnityEngine;

// Розмір гравця: звичайний або міні (портал SizePortal). Міні зменшує хітбокс, спрайт і стрибок куба.
public partial class PlayerController
{
    [Header("Міні-режим")]
    [Tooltip("У скільки разів менший гравець у міні-режимі (у GD ≈ 0.6)")]
    public float miniScale = 0.6f;
    [Tooltip("Множник сили стрибка куба в міні-режимі")]
    public float miniJumpMultiplier = 0.8f;

    private bool isMini;

    public bool IsMini { get { return isMini; } }
    private float SizeScale { get { return isMini ? miniScale : 1f; } }
    private float JumpScale { get { return isMini ? miniJumpMultiplier : 1f; } }

    // Викликається SizePortal і респауном на чекпоінті
    public void SetMini(bool value)
    {
        if (isMini == value) return;
        isMini = value;

        ApplyHitboxes();
        UpdateVisualFlip();
    }
}
