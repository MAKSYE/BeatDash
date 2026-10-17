using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class LevelProgress : MonoBehaviour
{
    [Header("Об'єкти")]
    public Transform player;
    public Transform finishLine; // Перетягни сюди об'єкт фінішу з ієрархії

    [Header("UI Елементи")]
    public Image progressBarFill;
    public TextMeshProUGUI progressText;

    private float startX;
    private float fullDistance;

    void Start()
    {
        if (player != null && finishLine != null)
        {
            // Запам'ятовуємо початкову позицію гравця
            startX = player.position.x;
            // Рахуємо загальну відстань від старту до фінішу
            fullDistance = finishLine.position.x - startX;
        }
        else
        {
            Debug.LogWarning("LevelProgress: Не призначено Player або FinishLine!");
        }
    }

    void Update()
    {
        if (player == null || finishLine == null || fullDistance <= 0) return;

        // Рахуємо скільки гравець пройшов по осі X
        float currentDistance = player.position.x - startX;
        
        // Вираховуємо прогрес від 0 до 1 (Clamp01 не дасть значенню вийти за ці межі)
        float progress = Mathf.Clamp01(currentDistance / fullDistance);

        // Оновлюємо UI смужку
        if (progressBarFill != null)
        {
            progressBarFill.fillAmount = progress;
        }

        // Оновлюємо текст у відсотках
        if (progressText != null)
        {
            int percent = Mathf.RoundToInt(progress * 100f);
            progressText.text = percent + "%";
        }
    }
}