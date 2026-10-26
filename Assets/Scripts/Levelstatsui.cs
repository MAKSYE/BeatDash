using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

// Показує статистику рівня в TextMeshPro-тексті й дає кнопки скидання (з підтвердженням).
// Повісь на текст (або будь-який об'єкт і перетягни текст у поле Text).
// У шаблоні Format працюють: {attempts} спроби, {best} найкращий відсоток, {done} кількість проходжень,
// {coins} монети цього рівня, {totalCoins} усі монети по всіх рівнях.
public class LevelStatsUI : MonoBehaviour
{
    public TMP_Text text;

    [Tooltip("Назва сцени рівня (файл сцени). Порожньо = поточна сцена")]
    public string levelSceneName = "";

    [TextArea(2, 4)]
    public string format = "Спроби: {attempts}\nНайкращий результат: {best}%";

    [Header("Скидання")]
    public GameObject confirmPanel;        // необов'язково: панель "Ви впевнені?" (за замовчуванням вимкнена)
    public bool resetAllLevels = false;    // true = кнопка скидає статистику ВСІХ рівнів

    private string Level
    {
        get { return string.IsNullOrEmpty(levelSceneName) ? SceneManager.GetActiveScene().name : levelSceneName; }
    }

    void Awake()
    {
        if (text == null) text = GetComponent<TMP_Text>();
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
        if (text == null) return;

        string level = Level;
        text.text = format
            .Replace("{attempts}", LevelStats.GetAttempts(level).ToString())
            .Replace("{best}", Mathf.FloorToInt(LevelStats.GetBestPercent(level)).ToString())
            .Replace("{done}", LevelStats.GetCompletions(level).ToString())
            .Replace("{coins}", LevelStats.GetCoins(level).ToString())
            .Replace("{totalCoins}", LevelStats.GetTotalCoins().ToString());
    }

    // ---------- кнопки ----------

    // Кнопка "Скинути статистику": показує підтвердження (або одразу скидає, якщо панелі немає)
    public void RequestReset()
    {
        if (confirmPanel != null) confirmPanel.SetActive(true);
        else DoReset();
    }

    // Кнопка "Так" на панелі підтвердження
    public void ConfirmReset()
    {
        DoReset();
        if (confirmPanel != null) confirmPanel.SetActive(false);
    }

    // Кнопка "Ні"
    public void CancelReset()
    {
        if (confirmPanel != null) confirmPanel.SetActive(false);
    }

    private void DoReset()
    {
        if (resetAllLevels) LevelStats.ResetAll();
        else LevelStats.ResetLevel(Level);
    }
}