using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using System.Collections;
// Картка рівня на екрані вибору: назва, спроби, прогрес, монети, значок "пройдено", замок.
// Клік по кнопці завантажує рівень. Дані беруться з LevelStats (зберігаються між запусками).
// Кнопку підключати в OnClick НЕ треба: картка сама підписується на Play Button.
public class LevelCard : MonoBehaviour
{
    [Header("Рівень")]
    [Tooltip("Назва файлу сцени рівня (вона має бути в Build Settings)")]
    public string sceneName = "StereoMadness";
    public string displayName = "Stereo Madness";
    [Tooltip("false = у рівня немає відсотка (наприклад, платформер): смужка ховається, пишеться лише 'Пройдено' або 'Не пройдено'")]
    public bool showPercent = true;

    [Header("Розблокування")]
    [Tooltip("Назва сцени попереднього рівня, який треба пройти. Порожньо = не потрібно")]
    public string requiresCompletionOf = "";
    [Tooltip("Скільки монет треба мати в сумі по всіх рівнях. 0 = не потрібно")]
    public int requiredCoins = 0;

    [Header("Монети рівня")]
    [Tooltip("Скільки монет у цьому рівні. 0 = не показувати лічильник")]
    public int coinsTotal = 3;
    [Tooltip("true = замість монет показувати найкращий час (для платформера)")]
    public bool showBestTime = false;

    [Header("UI")]
    public TMP_Text titleText;
    public TMP_Text attemptsText;
    public TMP_Text percentText;
    public TMP_Text coinsText;             // монети рівня АБО найкращий час (якщо Show Best Time)
    public TMP_Text starsText;             // необов'язково: зірки цього рівня
    public TMP_Text lockedText;            // пояснення, чому рівень закритий (лежить усередині lockedOverlay)
    public GameObject progressBarRoot;     // уся смужка (фон + заповнення), щоб ховати її, коли showPercent = false
    public Image progressFill;             // варіант 1: Image Type = Filled, Fill Method = Horizontal
    public Slider progressSlider;          // варіант 2: смужка зроблена зі Slider (достатньо одного з двох)
    public GameObject completedBadge;      // значок "пройдено" (зірка, галочка)
    public GameObject lockedOverlay;       // затемнення із замком, коли рівень закритий
    public Button playButton;              // кнопка запуску (може бути сама картка)

    [Header("Тексти")]
    public string attemptsFormat = "Спроби: {0}";
    public string percentFormat = "{0}%";
    public string coinsFormat = "Монети: {0}/{1}";
    public string bestTimeFormat = "Best time: {0}";
    public string noTimeText = "--:--";
    public string starsFormat = "Зірки: {0}/{1}";
    public int maxStars = 3;
    public string completedLabel = "Пройдено";
    public string notCompletedLabel = "Не пройдено";
    public string lockedPreviousText = "First, complete the previous level.";
    public string lockedCoinsFormat = "Потрібно монет: {0} (є {1})";

    private bool unlocked = true;

    void Awake()
    {
        if (playButton != null) playButton.onClick.AddListener(Play);

        if (progressSlider != null)
        {
            progressSlider.minValue = 0f;
            progressSlider.maxValue = 1f;
            progressSlider.interactable = false;   // це індикатор, його не можна тягнути
        }
    }

    void OnEnable()
    {
        LevelStats.Changed += Refresh;
        Refresh();
    }

    void OnDisable()
    {
        LevelStats.Changed -= Refresh;
    }

    public void Refresh()
    {
        bool previousDone = string.IsNullOrEmpty(requiresCompletionOf)
                            || LevelStats.GetCompletions(requiresCompletionOf) > 0;

        int totalCoins = LevelStats.GetTotalCoins();
        bool enoughCoins = totalCoins >= requiredCoins;

        unlocked = previousDone && enoughCoins;

        int attempts = LevelStats.GetAttempts(sceneName);
        float best = LevelStats.GetBestPercent(sceneName);
        bool done = LevelStats.GetCompletions(sceneName) > 0;

        if (titleText != null) titleText.text = displayName;
        if (attemptsText != null) attemptsText.text = string.Format(attemptsFormat, attempts);

        // прогрес
        if (progressBarRoot != null) progressBarRoot.SetActive(showPercent);

        if (showPercent)
        {
            float value = Mathf.Clamp01(best / 100f);
            if (progressFill != null) progressFill.fillAmount = value;
            if (progressSlider != null) progressSlider.value = value;
            if (percentText != null) percentText.text = string.Format(percentFormat, Mathf.FloorToInt(best));
        }
        else
        {
            if (percentText != null) percentText.text = done ? completedLabel : notCompletedLabel;
        }

        // монети рівня
        if (coinsText != null && showBestTime)
        {
            coinsText.gameObject.SetActive(true);
            float bestTime = LevelStats.GetBestTime(sceneName);
            coinsText.text = string.Format(bestTimeFormat, bestTime > 0f ? LevelStats.FormatTime(bestTime) : noTimeText);
        }
        else if (coinsText != null)
        {
            bool showCoins = coinsTotal > 0;
            coinsText.gameObject.SetActive(showCoins);
            if (showCoins)
                coinsText.text = string.Format(coinsFormat, Mathf.Min(LevelStats.GetCoins(sceneName), coinsTotal), coinsTotal);
        }

        // зірки рівня
        if (starsText != null)
            starsText.text = string.Format(starsFormat, LevelStats.GetStars(sceneName), maxStars);

        // замок й пояснення
        if (lockedOverlay != null) lockedOverlay.SetActive(!unlocked);
        if (lockedText != null)
        {
            string message = "";
            if (!previousDone) message = lockedPreviousText;
            if (!enoughCoins)
            {
                if (message.Length > 0) message += "\n";
                message += string.Format(lockedCoinsFormat, requiredCoins, totalCoins);
            }
            lockedText.text = message;
        }

        if (completedBadge != null) completedBadge.SetActive(done);
        if (playButton != null) playButton.interactable = unlocked;
    }

    public void Play()
    {
        if (!unlocked) return;

        if (!Application.CanStreamedLevelBeLoaded(sceneName))
        {
            Debug.LogError("LevelCard: сцени '" + sceneName + "' немає в Build Settings або назва неправильна.");
            return;
        }

        StartCoroutine(LoadSceneWithDelay());
    }

    private IEnumerator LoadSceneWithDelay()
    {
        yield return new WaitForSecondsRealtime(0.5f);

        Time.timeScale = 1f;
        SceneManager.LoadScene(sceneName);
    }
}