using TMPro;
using UnityEngine;

// Оживляє логотип у меню: пульсація, легке погойдування й (за бажанням) перелив кольору, як у GD.
// Повісь на TMP-текст або картинку логотипу.
public class TitleAnimator : MonoBehaviour
{
    [Header("Пульсація")]
    public float pulseAmount = 0.04f;    // на скільки % збільшується
    public float pulseSpeed = 2f;

    [Header("Погойдування")]
    public float bobAmount = 10f;        // у пікселях Canvas
    public float bobSpeed = 1.5f;

    [Header("Перелив кольору (лише для TMP-тексту)")]
    public bool rainbow = false;
    public float rainbowSpeed = 0.1f;
    [Range(0f, 1f)] public float saturation = 0.6f;
    [Range(0f, 1f)] public float brightness = 1f;

    private RectTransform rect;
    private TMP_Text tmp;
    private Vector3 baseScale;
    private Vector2 basePos;

    void Awake()
    {
        rect = transform as RectTransform;
        tmp = GetComponent<TMP_Text>();
        baseScale = transform.localScale;
        if (rect != null) basePos = rect.anchoredPosition;
    }

    void Update()
    {
        float t = Time.unscaledTime;

        float s = 1f + Mathf.Sin(t * pulseSpeed) * pulseAmount;
        transform.localScale = baseScale * s;

        if (rect != null)
            rect.anchoredPosition = basePos + new Vector2(0f, Mathf.Sin(t * bobSpeed) * bobAmount);

        if (rainbow && tmp != null)
            tmp.color = Color.HSVToRGB(Mathf.Repeat(t * rainbowSpeed, 1f), saturation, brightness);
    }
}