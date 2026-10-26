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

    // Поточний прогрес 0-100 (його читає LevelStatsTracker для статистики)
    public float Percent { get; private set; }

    // true, якщо Player і FinishLine призначені й відстань коректна
    public bool IsValid
    {
        get { return player != null && finishLine != null && fullDistance > 0f; }
    }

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
        Percent = progress * 100f;

        // Оновлюємо UI смужку
        if (progressBarFill != null)
        {
            progressBarFill.fillAmount = progress;
        }

        // Оновлюємо текст у відсотках.
        // FloorToInt (а не RoundToInt), щоб 99.6% не показувало 100%, поки рівень не пройдено;
        // так само відсотки рахуються і в статистиці.
        if (progressText != null)
        {
            int percent = Mathf.FloorToInt(Percent);
            progressText.text = percent + "%";
        }
    }
}