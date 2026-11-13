using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

// Порядок збігається зі старим (Half, Normal, Double, Triple, Quad), тож збережені в сцені портали не зіб'ються
public enum SpeedPreset { Slow, Normal, Fast, VeryFast, ExtremelyFast }

// Портал швидкості (як у GD): 0.807x, 1x, 1.243x, 1.502x, 1.857x від базової швидкості Move Speed гравця.
// Налаштування: порожній об'єкт зі спрайтом, колайдером Is Trigger і цим скриптом.
// Щоб портал пульсував і давав кольоровий слід, додай на нього ще TriggerPulse.
// Колір спрайта ставиться автоматично за пресетом (вимкни Auto Color, щоб фарбувати руками).
[DefaultExecutionOrder(-50)]   // щоб колір виставився до того, як TriggerPulse запам'ятає колір для сліду
[RequireComponent(typeof(Collider2D))]
public class SpeedPortal : MonoBehaviour
{
    public SpeedPreset speed = SpeedPreset.Fast;

    [Tooltip("Свій множник замість пресета (0 = використати пресет)")]
    public float customMultiplier = 0f;

    [Tooltip("Лише для лінійки музики: скільки орбів розвороту гравець уже пройшов у цьому місці рівня. " +
             "0, якщо на рівні немає розворотів або портал стоїть на першій ділянці (до орба №1)")]
    public int afterReverseOrbs = 0;

    public AudioClip sound;

    [Header("Вигляд")]
    public bool autoColor = true;
    public SpriteRenderer sprite;   // порожньо = перший SpriteRenderer на об'єкті чи в дітях

    public float Multiplier
    {
        get
        {
            if (customMultiplier > 0f) return customMultiplier;
            return PresetMultiplier(speed);
        }
    }

    public static float PresetMultiplier(SpeedPreset p)
    {
        switch (p)
        {
            case SpeedPreset.Slow:          return 0.807f;
            case SpeedPreset.Fast:          return 1.243f;
            case SpeedPreset.VeryFast:      return 1.502f;
            case SpeedPreset.ExtremelyFast: return 1.857f;
            default:                        return 1f;
        }
    }

    // Колір за пресетом (як у GD): помаранчевий Slow, блакитний Normal, зелений Fast, рожевий Very Fast, червоний Extremely Fast
    public Color PresetColor
    {
        get
        {
            if (customMultiplier > 0f) return new Color(0.9f, 0.9f, 0.9f, 1f);

            switch (speed)
            {
                case SpeedPreset.Slow:          return new Color(1f, 0.65f, 0.1f, 1f);
                case SpeedPreset.Fast:          return new Color(0.3f, 1f, 0.4f, 1f);
                case SpeedPreset.VeryFast:      return new Color(1f, 0.3f, 0.8f, 1f);
                case SpeedPreset.ExtremelyFast: return new Color(1f, 0.25f, 0.25f, 1f);
                default:                        return new Color(0.3f, 0.7f, 1f, 1f);
            }
        }
    }

    void Awake()
    {
        ApplyColor();
    }

    void Reset()
    {
        Collider2D c = GetComponent<Collider2D>();
        if (c != null) c.isTrigger = true;
        sprite = GetComponentInChildren<SpriteRenderer>();
    }

    void OnValidate()
    {
        ApplyColor();   // колір одразу видно в Scene view при зміні пресета
    }

    private void ApplyColor()
    {
        if (!autoColor) return;
        if (sprite == null) sprite = GetComponentInChildren<SpriteRenderer>();
        if (sprite != null) sprite.color = PresetColor;
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        PlayerController pc = other.GetComponentInParent<PlayerController>();
        if (pc == null) return;

        float m = Multiplier;
        if (Mathf.Approximately(pc.SpeedMultiplier, m)) return;   // уже їдемо з цією швидкістю (другий колайдер гравця)

        pc.SetSpeedMultiplier(m);
        if (sound != null) UISound.Play(sound);
    }

#if UNITY_EDITOR
    void OnDrawGizmos()
    {
        Gizmos.color = PresetColor;
        Gizmos.DrawWireSphere(transform.position, 0.7f);
        Handles.Label(transform.position + Vector3.up * 1.1f, ">> x" + Multiplier.ToString("0.###"));
    }
#endif
}
