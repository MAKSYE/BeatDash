using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Кнопка трохи збільшується при наведенні й стискається при натисканні. Працює на паузі (unscaled time).
// Повісь на об'єкт із Button. Не заважає UIAnimator: масштаб чіпається лише під час самої анімації наведення.
public class ButtonHover : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
{
    public float hoverScale = 1.08f;
    public float pressedScale = 0.95f;
    public float speed = 14f;

    [Header("Звуки (необов'язково)")]
    public AudioClip hoverSound;
    public AudioClip clickSound;
    [Range(0f, 1f)] public float volume = 0.6f;

    private Vector3 baseScale;
    private float current = 1f;
    private float target = 1f;
    private bool hovered;
    private Selectable selectable;

    void Awake()
    {
        baseScale = transform.localScale;
        selectable = GetComponent<Selectable>();
    }

    void OnEnable()
    {
        hovered = false;
        current = 1f;
        target = 1f;
    }

    void OnDisable()
    {
        transform.localScale = baseScale;
    }

    void Update()
    {
        if (Mathf.Abs(current - target) > 0.001f)
        {
            current = Mathf.Lerp(current, target, 1f - Mathf.Exp(-speed * Time.unscaledDeltaTime));
            transform.localScale = baseScale * current;
        }
        else if (current != target)
        {
            current = target;
            transform.localScale = baseScale * current;
        }
    }

    private bool Active { get { return selectable == null || selectable.interactable; } }

    public void OnPointerEnter(PointerEventData e)
    {
        if (!Active) return;
        hovered = true;
        target = hoverScale;
        Play(hoverSound);
    }

    public void OnPointerExit(PointerEventData e)
    {
        hovered = false;
        target = 1f;
    }

    public void OnPointerDown(PointerEventData e)
    {
        if (!Active) return;
        target = pressedScale;
        Play(clickSound);
    }

    public void OnPointerUp(PointerEventData e)
    {
        target = hovered ? hoverScale : 1f;
    }

    private void Play(AudioClip clip)
    {
        if (clip == null) return;
        UISound.Play(clip, volume);   // гучність ефектів множиться всередині UISound
    }
}