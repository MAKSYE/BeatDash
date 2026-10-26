using System.Collections;
using UnityEngine;

// Анімація появи панелі: збільшення з відскоком + виїжджання + плавна поява,
// а кнопки й заголовок з'являються по черзі. Працює на паузі (unscaled time).
// Повісь на корінь панелі (пауза, перемога). Раніше ця анімація запускалась так само, від OnEnable.
public class UIAnimator : MonoBehaviour
{
    [Header("Панель")]
    public float duration = 0.35f;                                   // тривалість появи
    public Vector3 startScale = new Vector3(0.7f, 0.7f, 0.7f);      // з якого розміру починаємо
    public Vector2 slideFrom = new Vector2(0f, -80f);               // звідки виїжджає (відносно місця панелі)
    public bool fadeIn = true;                                       // плавна поява з прозорості
    public float overshoot = 1.7f;                                   // сила "відскоку" (0 = без відскоку)

    [Header("Елементи по черзі")]
    public bool staggerChildren = true;                              // заголовок і кнопки з'являються один за одним
    public float firstDelay = 0.1f;                                  // пауза перед першим елементом
    public float staggerDelay = 0.08f;                               // пауза між елементами
    public float childDuration = 0.3f;
    public Transform[] staggerTargets;                               // якщо порожньо, беруться всі прямі діти панелі

    private RectTransform rect;
    private CanvasGroup group;
    private Vector2 restPos;
    private Transform[] targets;
    private Vector3[] targetScales;

    void Awake()
    {
        rect = transform as RectTransform;
        if (rect != null) restPos = rect.anchoredPosition;

        group = GetComponent<CanvasGroup>();
        if (group == null) group = gameObject.AddComponent<CanvasGroup>();

        // цілі для анімації по черзі
        if (staggerTargets != null && staggerTargets.Length > 0)
        {
            targets = staggerTargets;
        }
        else
        {
            targets = new Transform[transform.childCount];
            for (int i = 0; i < targets.Length; i++) targets[i] = transform.GetChild(i);
        }

        targetScales = new Vector3[targets.Length];
        for (int i = 0; i < targets.Length; i++)
            targetScales[i] = targets[i] != null ? targets[i].localScale : Vector3.one;
    }

    void OnEnable()
    {
        StopAllCoroutines();
        StartCoroutine(Play());
    }

    private IEnumerator Play()
    {
        // початковий стан
        transform.localScale = startScale;
        if (rect != null) rect.anchoredPosition = restPos + slideFrom;
        group.alpha = fadeIn ? 0f : 1f;

        if (staggerChildren)
        {
            for (int i = 0; i < targets.Length; i++)
            {
                if (targets[i] == null) continue;
                targets[i].localScale = Vector3.zero;
                StartCoroutine(PopChild(targets[i], targetScales[i], firstDelay + i * staggerDelay));
            }
        }

        float time = 0f;
        while (time < duration)
        {
            // unscaledDeltaTime: працює навіть коли гра на паузі (timeScale = 0)
            time += Time.unscaledDeltaTime;
            float k = Mathf.Clamp01(time / duration);

            transform.localScale = Vector3.LerpUnclamped(startScale, Vector3.one, EaseOutBack(k));
            if (rect != null)
                rect.anchoredPosition = Vector2.LerpUnclamped(restPos + slideFrom, restPos, EaseOutCubic(k));
            if (fadeIn) group.alpha = Mathf.Clamp01(k * 2f);

            yield return null;
        }

        transform.localScale = Vector3.one;
        if (rect != null) rect.anchoredPosition = restPos;
        group.alpha = 1f;
    }

    private IEnumerator PopChild(Transform child, Vector3 targetScale, float delay)
    {
        float wait = 0f;
        while (wait < delay)
        {
            wait += Time.unscaledDeltaTime;
            yield return null;
        }

        float time = 0f;
        while (time < childDuration)
        {
            time += Time.unscaledDeltaTime;
            float k = Mathf.Clamp01(time / childDuration);
            if (child != null) child.localScale = Vector3.LerpUnclamped(Vector3.zero, targetScale, EaseOutBack(k));
            yield return null;
        }

        if (child != null) child.localScale = targetScale;
    }

    // Швидкий старт, трохи "перелітає" ціль і повертається
    private float EaseOutBack(float t)
    {
        float c1 = overshoot;
        float c3 = c1 + 1f;
        float p = t - 1f;
        return 1f + c3 * p * p * p + c1 * p * p;
    }

    private float EaseOutCubic(float t)
    {
        float p = 1f - t;
        return 1f - p * p * p;
    }
}