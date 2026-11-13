using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

// Портал розміру: Mini робить гравця меншим, Normal повертає звичайний розмір.
// Налаштування: об'єкт зі спрайтом, колайдером Is Trigger і цим скриптом. Додай TriggerPulse для пульсації й сліду.
[DefaultExecutionOrder(-50)]
[RequireComponent(typeof(Collider2D))]
public class SizePortal : MonoBehaviour
{
    public bool mini = true;
    public AudioClip sound;

    [Header("Вигляд")]
    public bool autoColor = true;
    public SpriteRenderer sprite;

    private Color PortalColor { get { return mini ? new Color(1f, 0.4f, 0.8f, 1f) : new Color(0.3f, 1f, 0.5f, 1f); } }

    void Awake() { ApplyColor(); }
    void OnValidate() { ApplyColor(); }

    void Reset()
    {
        Collider2D c = GetComponent<Collider2D>();
        if (c != null) c.isTrigger = true;
        sprite = GetComponentInChildren<SpriteRenderer>();
    }

    private void ApplyColor()
    {
        if (!autoColor) return;
        if (sprite == null) sprite = GetComponentInChildren<SpriteRenderer>();
        if (sprite != null) sprite.color = PortalColor;
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        PlayerController pc = other.GetComponentInParent<PlayerController>();
        if (pc == null || pc.IsMini == mini) return;

        pc.SetMini(mini);
        if (sound != null) UISound.Play(sound);
    }

#if UNITY_EDITOR
    void OnDrawGizmos()
    {
        Gizmos.color = PortalColor;
        Gizmos.DrawWireSphere(transform.position, 0.7f);
        Handles.Label(transform.position + Vector3.up * 1.1f, mini ? "MINI" : "NORMAL SIZE");
    }
#endif
}
