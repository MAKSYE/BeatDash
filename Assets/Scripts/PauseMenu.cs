using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

public class PauseMenu : MonoBehaviour
{
    [Header("UI Panels")]
    public GameObject pauseMenuUI;

    [Header("Practice (лише класичні рівні)")]
    [Tooltip("Кнопка практики в меню паузи. У сценах без PlayerController (платформер) ховається сама")]
    public GameObject practiceButton;
    [Tooltip("Необов'язково: текст на кнопці, міняється залежно від стану практики")]
    public TMP_Text practiceButtonText;
    public string practiceOffLabel = "PRACTICE MODE";
    public string practiceOnLabel = "EXIT PRACTICE";

    public static bool isPaused = false;

    void Start()
    {
        Time.timeScale = 1f;
        AudioListener.pause = false; // Переконуємося, що звук увімкнений на старті
        isPaused = false;
        Cursor.visible = false;      // під час гри курсор схований

        if (pauseMenuUI != null)
        {
            pauseMenuUI.SetActive(false);
        }
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            if (isPaused)
            {
                Resume();
            }
            else
            {
                Pause();
            }
        }
    }

    public void Resume()
    {
        pauseMenuUI.SetActive(false);
        Time.timeScale = 1f;
        AudioListener.pause = false; // Відновлюємо відтворення музики
        isPaused = false;
        Cursor.visible = false;      // знову ховаємо курсор
    }

    public void Pause()
    {
        pauseMenuUI.SetActive(true);
        Time.timeScale = 0f;
        AudioListener.pause = true; // Ставимо всі звуки і музику на паузу
        isPaused = true;
        Cursor.visible = true;      // у меню курсор потрібен

        RefreshPracticeButton();
    }

    // Підключи до OnClick кнопки практики.
    // Увімкнути: знімає паузу й вмикає практику (P / Z / X працюють як зазвичай).
    // Вимкнути: знімає паузу й виходить із практики (рівень почнеться з початку, як на клавіші P).
    public void TogglePractice()
    {
        PlayerController player = FindAnyObjectByType<PlayerController>();
        if (player == null) return;

        bool turnOn = !PlayerController.PracticeActive;

        Resume();                    // спочатку знімаємо паузу, інакше рестарт піде при timeScale = 0
        player.SetPractice(turnOn);
    }

    private void RefreshPracticeButton()
    {
        bool hasPlayer = FindAnyObjectByType<PlayerController>() != null;

        if (practiceButton != null) practiceButton.SetActive(hasPlayer);

        if (hasPlayer && practiceButtonText != null)
            practiceButtonText.text = PlayerController.PracticeActive ? practiceOnLabel : practiceOffLabel;
    }

    public void Restart()
    {
        Time.timeScale = 1f;
        AudioListener.pause = false; // Обов'язково вмикаємо звук назад
        isPaused = false;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    public void LoadLevelSelectMenu(string menuSceneName)
    {
        Time.timeScale = 1f;
        AudioListener.pause = false; // Обов'язково вмикаємо звук перед переходом у меню
        isPaused = false;
        Cursor.visible = true;       // у головному меню курсор потрібен
        SceneManager.LoadScene(menuSceneName);
    }
}
