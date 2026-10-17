using UnityEngine;
using System.Collections;

public class UIAnimator : MonoBehaviour
{
    [Header("Налаштування анімації")]
    public float animationSpeed = 0.3f; // Час анімації в секундах
    public Vector3 startScale = new Vector3(0.2f, 0.2f, 0.2f); // З якого розміру починаємо
    
    // Графік анімації. За замовчуванням зробимо ефект "відскоку" (overshoot)
    public AnimationCurve animationCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);

    void OnEnable()
    {
        // Кожного разу, коли панель вмикається (SetActive(true)), запускається ця анімація
        StartCoroutine(PopUpAnimation());
    }

    private IEnumerator PopUpAnimation()
    {
        transform.localScale = startScale;
        float time = 0;
        Vector3 targetScale = Vector3.one; // Нормальний розмір (1, 1, 1)

        while (time < animationSpeed)
        {
            // Використовуємо unscaledDeltaTime, щоб анімація працювала навіть коли гра на паузі (timeScale = 0)
            time += Time.unscaledDeltaTime; 
            
            float t = time / animationSpeed;
            float curveValue = animationCurve.Evaluate(t);
            
            transform.localScale = Vector3.LerpUnclamped(startScale, targetScale, curveValue);
            yield return null;
        }

        transform.localScale = targetScale;
    }
}