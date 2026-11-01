using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

public class GameManager : MonoBehaviour
{
    public static GameManager instance; // Доступ до менеджера з будь-якого скрипта

    [Header("UI Panels")]
    public GameObject levelCompletePanel; // Панель перемоги
    public GameObject gameOverPanel;      // Панель програшу (платформер)

    [Header("Сцени")]
    [Tooltip("Куди веде кнопка Меню (наприклад, LevelSelect). Якщо сцени немає в Build Settings, відкривається сцена з індексом 0")]
    public string menuSceneName = "LevelSelect";

    [Header("Звуки")]
    public AudioClip levelCompleteSound;   // звук, коли з'являється панель перемоги
    public AudioClip gameOverSound;        // звук, коли з'являється панель програшу (платформер)

    [Header("Музика")]
    public float musicFadeTime = 1.5f;    // за скільки секунд музика затихає після проходження рівня (0 = обірвати одразу)

    [Header("Platformer: кристали")]
    public int gemsRequired = 0;          // скільки кристалів потрібно для виходу (0 = не потрібні)
    public TMP_Text gemsText;             // необов'язково: лічильник на екрані

    public int GemsCollected { get; private set; }
    public bool HasEnoughGems { get { return GemsCollected >= gemsRequired; } }

    void Awake()
    {
        // Налаштування синглтона
        if (instance == null) instance = this;
    }

    void Start()
    {
        UpdateGemsUI();
        Cursor.visible = false;   // під час гри курсор схований (у платформері теж)
    }

    // Цю функцію ми викличемо, коли гравець торкнеться фінішу
    public void ShowLevelComplete()
    {
        Cursor.visible = true;   // на екрані перемоги курсор потрібен для кнопок
        StartCoroutine(FadeOutMusic());
        UISound.Play(levelCompleteSound);

        // зараховуємо проходження (у практиці не рахується)
        if (!PlayerController.PracticeActive)
            LevelStats.RegisterCompletion(SceneManager.GetActiveScene().name);

        if (levelCompletePanel != null)
        {
            levelCompletePanel.SetActive(true); // Вмикаємо панель
        }
    }

    // Плавно приглушує музику на камері, а потім зупиняє її
    private IEnumerator FadeOutMusic()
    {
        if (Camera.main == null) yield break;

        AudioSource music = Camera.main.GetComponent<AudioSource>();
        if (music == null || !music.isPlaying) yield break;

        float startVolume = music.volume;
        float time = 0f;

        while (time < musicFadeTime)
        {
            time += Time.unscaledDeltaTime;   // працює і при timeScale = 0
            music.volume = Mathf.Lerp(startVolume, 0f, time / musicFadeTime);
            yield return null;
        }

        music.Stop();
        music.volume = startVolume;           // повертаємо гучність для наступного запуску
    }

    // Викликається, коли здоров'я гравця дійшло до нуля (платформер)
    public void ShowGameOver()
    {
        Cursor.visible = true;   // на екрані програшу курсор потрібен для кнопок

        UISound.Play(gameOverSound);

        if (gameOverPanel != null)
        {
            gameOverPanel.SetActive(true);
        }
    }

    public void AddGem(int amount = 1)
    {
        GemsCollected += amount;
        UpdateGemsUI();
    }

    private void UpdateGemsUI()
    {
        if (gemsText == null) return;

        gemsText.text = gemsRequired > 0
            ? "Кристали: " + GemsCollected + "/" + gemsRequired
            : "Кристали: " + GemsCollected;
    }

    // Цю функцію ми прив'яжемо до кнопки Restart
    public void RestartLevel()
    {
        Cursor.visible = false;   // нова спроба: знову ховаємо
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    // Кнопка "Меню" (сцена меню має індекс 0)
    public void GoToMenu()
    {
        Cursor.visible = true;
        Time.timeScale = 1f;

        if (!string.IsNullOrEmpty(menuSceneName) && Application.CanStreamedLevelBeLoaded(menuSceneName))
            SceneManager.LoadScene(menuSceneName);
        else
            SceneManager.LoadScene(0);
    }
}