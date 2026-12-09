using TMPro;
using UnityEngine;

// Показує загальну кількість зірок (по всіх рівнях) у TextMeshPro-тексті, наприклад у головному меню.
// Повісь на текст (або на будь-який об'єкт і перетягни текст у поле Text). Оновлюється сама.
public class StarsDisplay : MonoBehaviour
{
    public TMP_Text text;

    [Tooltip("{0} = сума зірок по всіх рівнях")]
    public string format = "Зірки: {0}";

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
        if (text != null) text.text = string.Format(format, LevelStats.GetTotalStars());
    }
}
