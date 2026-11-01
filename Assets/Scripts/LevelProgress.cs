using UnityEngine;
using UnityEngine.UI;
using TMPro;

// Прогрес-бар рівня. Рахується по ПРОЙДЕНОМУ ШЛЯХУ, а не по X, тому працює й з орбами розвороту:
// шлях = старт -> орб розвороту №1 -> орб №2 -> ... -> фініш (див. LevelPath).
// Без орбів розвороту поводиться як раніше (відстань від старту до фінішу).
public class LevelProgress : MonoBehaviour
{
    [Header("Об'єкти")]
    public Transform player;
    public Transform finishLine; // Перетягни сюди об'єкт фінішу з ієрархії

    [Header("UI Елементи")]
    public Image progressBarFill;
    public TextMeshProUGUI progressText;

    private PlayerController playerController;
    private LevelPath path;
    private float startX;

    // Поточний прогрес 0-100 (його читає LevelStatsTracker для статистики)
    public float Percent { get; private set; }

    // true, якщо Player і FinishLine призначені й довжина шляху коректна
    public bool IsValid
    {
        get { return player != null && finishLine != null && path != null && path.Total > 0f; }
    }

    void Start()
    {
        if (player == null || finishLine == null)
        {
            Debug.LogWarning("LevelProgress: Не призначено Player або FinishLine!");
            return;
        }

        playerController = player.GetComponent<PlayerController>();

        // стартова позиція рівня (а не маркера StartPosition, який міг уже перенести гравця)
        startX = playerController != null ? playerController.LevelStartX : player.position.x;

        ReverseOrb[] orbs = FindObjectsByType<ReverseOrb>();
        path = new LevelPath(startX, finishLine.position.x, orbs, true);

        if (path.Total <= 0f)
            Debug.LogWarning("LevelProgress: довжина шляху 0 (фініш у тій самій точці, що й старт).");
    }

    void Update()
    {
        if (!IsValid) return;

        int leg = playerController != null ? playerController.ReverseCount : 0;
        float currentDistance = path.Distance(leg, player.position.x);

        // Прогрес від 0 до 1 (Clamp01 не дасть значенню вийти за ці межі)
        float progress = Mathf.Clamp01(currentDistance / path.Total);
        Percent = progress * 100f;

        // Оновлюємо UI смужку
        if (progressBarFill != null)
        {
            progressBarFill.fillAmount = progress;
        }

        // FloorToInt (а не RoundToInt), щоб 99.6% не показувало 100%, поки рівень не пройдено;
        // так само відсотки рахуються і в статистиці.
        if (progressText != null)
        {
            int percent = Mathf.FloorToInt(Percent);
            progressText.text = percent + "%";
        }
    }
}