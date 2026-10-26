using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Вибір рівня стрілками (як у GD): картки стоять у ряд, стрілки (або клавіші) плавно перемикають вибрану.
// Усе в ОДНІЙ сцені й на ОДНОМУ Canvas: окремі сцени чи Canvas на кожен рівень не потрібні.
public class LevelSelector : MonoBehaviour
{
    [Header("Картки (по порядку зліва направо)")]
    public RectTransform[] cards;

    [Header("Стрілки")]
    public Button leftArrow;
    public Button rightArrow;
    public bool wrapAround = false;          // true = після останнього рівня знову перший

    [Header("Розташування")]
    public float spacing = 1250f;            // відстань між центрами карток по X (ширина картки + проміжок)
    public bool showSideCards = true;        // false = видно лише вибрану картку
    public float sideScale = 0.8f;           // розмір сусідніх карток
    [Range(0f, 1f)] public float sideAlpha = 0.35f;   // прозорість сусідніх карток
    public float smoothSpeed = 10f;          // швидкість ковзання

    [Header("Індикатор (необов'язково)")]
    public TMP_Text counterText;             // "1 / 2"
    public Image[] dots;                     // крапки під картками
    public Color dotActive = Color.white;
    public Color dotInactive = new Color(1f, 1f, 1f, 0.3f);

    [Header("Керування")]
    public bool keyboard = true;             // ← → / A D для вибору, Enter для запуску
    public bool rememberSelection = true;    // при поверненні в меню відкривається останній вибраний рівень
    public int startIndex = 0;

    private const string PrefKey = "LevelSelect_Index";

    private CanvasGroup[] groups;
    private float cardY;
    private int current;
    private float position;                  // плавна позиція (дробове значення індексу)

    void Start()
    {
        if (cards == null || cards.Length == 0)
        {
            Debug.LogWarning("LevelSelector: не призначено картки.");
            enabled = false;
            return;
        }

        groups = new CanvasGroup[cards.Length];
        for (int i = 0; i < cards.Length; i++)
        {
            groups[i] = cards[i].GetComponent<CanvasGroup>();
            if (groups[i] == null) groups[i] = cards[i].gameObject.AddComponent<CanvasGroup>();
        }

        cardY = cards[0].anchoredPosition.y;   // усі картки стають у ряд на висоті першої

        int saved = rememberSelection ? PlayerPrefs.GetInt(PrefKey, startIndex) : startIndex;
        current = Mathf.Clamp(saved, 0, cards.Length - 1);
        position = current;

        if (leftArrow != null) leftArrow.onClick.AddListener(Previous);
        if (rightArrow != null) rightArrow.onClick.AddListener(Next);

        Layout();
        UpdateUI();
    }

    void Update()
    {
        if (keyboard)
        {
            if (Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.A)) Previous();
            if (Input.GetKeyDown(KeyCode.RightArrow) || Input.GetKeyDown(KeyCode.D)) Next();

            if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter))
            {
                LevelCard card = cards[current].GetComponent<LevelCard>();
                if (card != null) card.Play();
            }
        }

        position = Mathf.Lerp(position, current, 1f - Mathf.Exp(-smoothSpeed * Time.unscaledDeltaTime));
        if (Mathf.Abs(position - current) < 0.001f) position = current;

        Layout();
    }

    public void Next() { Move(1); }
    public void Previous() { Move(-1); }

    private void Move(int direction)
    {
        int next = current + direction;

        if (wrapAround) next = (next + cards.Length) % cards.Length;
        else next = Mathf.Clamp(next, 0, cards.Length - 1);

        if (next == current) return;

        current = next;
        if (rememberSelection) PlayerPrefs.SetInt(PrefKey, current);

        UpdateUI();
    }

    // Розставляє картки: вибрана по центру, сусідні збоку, менші й прозоріші
    private void Layout()
    {
        for (int i = 0; i < cards.Length; i++)
        {
            float offset = i - position;
            float a = Mathf.Min(1f, Mathf.Abs(offset));

            cards[i].anchoredPosition = new Vector2(offset * spacing, cardY);

            // масштаб не чіпаємо на вибраній картці, щоб працював ButtonHover
            if (a > 0.001f) cards[i].localScale = Vector3.one * Mathf.Lerp(1f, sideScale, a);

            groups[i].alpha = showSideCards ? Mathf.Lerp(1f, sideAlpha, a) : 1f - a;

            // натискатись може лише вибрана картка
            groups[i].blocksRaycasts = (i == current);
        }
    }

    private void UpdateUI()
    {
        if (leftArrow != null) leftArrow.gameObject.SetActive(wrapAround || current > 0);
        if (rightArrow != null) rightArrow.gameObject.SetActive(wrapAround || current < cards.Length - 1);

        if (counterText != null) counterText.text = (current + 1) + " / " + cards.Length;

        if (dots != null)
        {
            for (int i = 0; i < dots.Length; i++)
                if (dots[i] != null) dots[i].color = (i == current) ? dotActive : dotInactive;
        }
    }
}